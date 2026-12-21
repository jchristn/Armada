namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Knows which of the tools that publishing relies on each host has, and in which version (AG-8.17). Asks the Admiral's host
    /// and every connected Harbor with one short command per tool, and says which hosts cannot run a vessel's release commands.
    /// Thread safe.
    /// </summary>
    public class ToolchainService
    {
        /// <summary>
        /// Host id of the Admiral's own host.
        /// </summary>
        public const string AdmiralHostId = "admiral";

        /// <summary>
        /// How long an answer is used before the host is asked again.
        /// </summary>
        public static readonly TimeSpan FreshFor = TimeSpan.FromHours(6);

        /// <summary>
        /// The tools that are asked for, in order.
        /// </summary>
        public static readonly IReadOnlyList<string> Tools = new[] { "dotnet", "node", "npm", "docker", "docker-buildx", "git", "gh", "python", "twine" };

        private const int _TimeoutMs = 20000;
        private const int NotInstalledExitCode = 127;
        private const string _TwineScript = "import importlib.util, sys; importlib.util.find_spec('twine') or sys.exit(127); from importlib.metadata import version; print('twine ' + version('twine'))";
        private static readonly Regex _Number = new Regex(@"\d+(?:\.\d+)+[A-Za-z0-9.+-]*", RegexOptions.Compiled);
        private readonly string _Header = "[ToolchainService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly WorkflowProfileService _Profiles;
        private readonly HarborConnectionManager? _Harbors;
        private readonly IHostCommandExecutor _Local;
        private readonly Func<string, IHostCommandExecutor>? _Remote;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings. A hosted Admiral never asks its own host.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="profiles">Finds the release commands of a vessel.</param>
        /// <param name="harbors">Harbor connections, or null without any.</param>
        /// <param name="local">Runs commands on the Admiral's host, or null for the default.</param>
        /// <param name="remote">Runs commands on a Harbor, by its id, or null to use the Harbor link.</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public ToolchainService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, WorkflowProfileService profiles, HarborConnectionManager? harbors, IHostCommandExecutor? local = null, Func<string, IHostCommandExecutor>? remote = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
            _Harbors = harbors;
            _Local = local ?? new LocalHostCommandExecutor();
            _Remote = remote ?? (harbors == null ? null : id => new RemoteHostCommandExecutor(harbors, id));
        }

        /// <summary>
        /// One page of tools, by host.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="query">Paging.</param>
        /// <param name="hostId">One host, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        public Task<EnumerationResult<HostToolchain>> EnumerateAsync(string? tenantId, EnumerationQuery query, string? hostId = null, CancellationToken token = default)
        {
            return _Database.HostToolchains.EnumerateAsync(query, tenantId, !_Settings.HostedMode, hostId, token);
        }

        /// <summary>
        /// Ask every host that can be reached and whose last answer is older than <see cref="FreshFor"/>.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many hosts answered.</returns>
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            return await ProbeAsync(await HostsAsync(null, token).ConfigureAwait(false), DateTime.UtcNow - FreshFor, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Ask every host of a tenant now, the Admiral's among them.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every host.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many hosts answered.</returns>
        public async Task<int> ProbeAsync(string? tenantId, CancellationToken token = default)
        {
            return await ProbeAsync(await HostsAsync(tenantId, token).ConfigureAwait(false), null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The tools that the release commands of a vessel name.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="commands">Commands beside those of its workflow profile, such as the publish command of a registry, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Tools of <see cref="Tools"/>, in that order.</returns>
        /// <exception cref="ArgumentNullException">vessel is null.</exception>
        public async Task<List<string>> RequiredAsync(Vessel vessel, IEnumerable<string?>? commands = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            AuthContext owner = AuthContext.Authenticated(vessel.TenantId ?? Constants.DefaultTenantId, vessel.UserId ?? Constants.DefaultUserId, false, true, "Toolchains");
            WorkflowProfile? profile = await _Profiles.ResolveForVesselAsync(owner, vessel, null, token).ConfigureAwait(false);
            return ToolsOf(new[] { profile?.PackageCommand, profile?.PublishArtifactCommand, profile?.ReleaseVersioningCommand, profile?.ChangelogGenerationCommand }.Concat(commands ?? Array.Empty<string?>()));
        }

        /// <summary>
        /// The hosts that lack a tool a vessel's release commands name, each with the reason. A host that never answered is not
        /// in it, because nothing is known against it.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="commands">Commands beside those of its workflow profile, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Reason by host id; <see cref="AdmiralHostId"/> for the Admiral's host.</returns>
        /// <exception cref="ArgumentNullException">vessel is null.</exception>
        public async Task<Dictionary<string, string>> UnfitHostsAsync(Vessel vessel, IEnumerable<string?>? commands = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            Dictionary<string, string> unfit = new Dictionary<string, string>(StringComparer.Ordinal);
            List<string> required = await RequiredAsync(vessel, commands, token).ConfigureAwait(false);
            if (required.Count == 0) return unfit;
            List<Harbor> hosts = await HostsAsync(vessel.TenantId, token).ConfigureAwait(false);

            // A host that was never asked is asked now, so that the first release does not go to a host by luck.
            await ProbeAsync(hosts, DateTime.MinValue, token).ConfigureAwait(false);
            foreach (Harbor host in hosts)
            {
                List<HostToolchain> tools = await _Database.HostToolchains.ListByHostAsync(host.Id, token).ConfigureAwait(false);
                List<string> missing = required.Where(r => tools.Any(t => t.Tool == r && !t.Available)).ToList();
                if (missing.Count > 0) unfit[host.Id] = host.Name + " lacks " + String.Join(", ", missing) + ", which the release commands of " + vessel.Name + " use";
            }

            return unfit;
        }

        /// <summary>
        /// The known tools that some commands start.
        /// </summary>
        /// <param name="commands">Shell commands.</param>
        /// <returns>Tools of <see cref="Tools"/>, in that order.</returns>
        /// <exception cref="ArgumentNullException">commands is null.</exception>
        public static List<string> ToolsOf(IEnumerable<string?> commands)
        {
            ArgumentNullException.ThrowIfNull(commands);
            HashSet<string> found = new HashSet<string>(StringComparer.Ordinal);
            foreach (string? command in commands)
            {
                if (String.IsNullOrWhiteSpace(command)) continue;
                foreach (string dependency in VesselReadinessService.ExtractPrimaryDependencies(command))
                {
                    string name = Path.GetFileNameWithoutExtension(dependency.Replace('\\', '/')).ToLowerInvariant();
                    found.Add(name == "python3" || name == "py" || name == "pip" || name == "pip3" ? "python" : name == "npx" ? "npm" : name);
                }

                if (Regex.IsMatch(command, @"\bdocker\s+buildx\b")) found.Add("docker-buildx");
                if (Regex.IsMatch(command, @"\bpython3?\s+-m\s+twine\b")) found.Add("twine");
            }

            return Tools.Where(found.Contains).ToList();
        }

        /// <summary>
        /// Ask one host for the versions of its tools. Nothing is stored.
        /// </summary>
        /// <param name="host">The host.</param>
        /// <param name="commands">Runs commands on it.</param>
        /// <param name="windows">Whether it runs Windows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One row for each of <see cref="Tools"/>, in that order.</returns>
        /// <exception cref="ArgumentNullException">host or commands is null.</exception>
        /// <exception cref="InvalidOperationException">A tool did not answer in time.</exception>
        public static async Task<List<HostToolchain>> ReadHostAsync(Harbor host, IHostCommandExecutor commands, bool windows, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(host);
            ArgumentNullException.ThrowIfNull(commands);
            List<HostToolchain> tools = new List<HostToolchain>();
            foreach (string tool in Tools) tools.Add(await ProbeToolAsync(host, commands, windows, tool, token).ConfigureAwait(false));
            return tools;
        }

        private async Task<List<Harbor>> HostsAsync(string? tenantId, CancellationToken token)
        {
            List<Harbor> harbors = tenantId == null
                ? await _Database.Harbors.EnumerateAsync(token).ConfigureAwait(false)
                : (await _Database.Harbors.EnumerateAsync(token).ConfigureAwait(false)).Where(h => h.TenantId == null || h.TenantId == tenantId).ToList();
            if (!_Settings.HostedMode) harbors.Insert(0, new Harbor { Id = AdmiralHostId, Name = "The Admiral", TenantId = null });
            return harbors;
        }

        private async Task<int> ProbeAsync(List<Harbor> hosts, DateTime? staleBefore, CancellationToken token)
        {
            int answered = 0;
            foreach (Harbor host in hosts)
            {
                bool admiral = host.Id == AdmiralHostId;
                if (!admiral && (_Remote == null || _Harbors != null && !_Harbors.IsConnected(host.Id))) continue;
                if (staleBefore != null)
                {
                    List<HostToolchain> known = await _Database.HostToolchains.ListByHostAsync(host.Id, token).ConfigureAwait(false);
                    if (known.Count == Tools.Count && known.All(t => t.ProbedUtc >= staleBefore)) continue;
                }

                try
                {
                    IHostCommandExecutor commands = admiral ? _Local : _Remote!(host.Id);
                    bool windows = admiral ? OperatingSystem.IsWindows() : FleetActionShellCommandBuilder.IsWindowsPlatform(host.OsPlatform);
                    List<HostToolchain> tools = await ReadHostAsync(host, commands, windows, token).ConfigureAwait(false);
                    await _Database.HostToolchains.ReplaceForHostAsync(host.Id, tools, token).ConfigureAwait(false);
                    answered++;
                    // One quiet line per host and probe: a missing optional tool is an answer, not an error.
                    List<string> missing = tools.Where(t => !t.Available).Select(t => t.Tool).ToList();
                    if (missing.Count > 0) _Logging.Debug(_Header + host.Id + " does not have " + String.Join(", ", missing));
                }
                catch (Exception e) when (!(e is OperationCanceledException))
                {
                    // What was known stays. A Harbor that went away between two commands says nothing about its tools.
                    _Logging.Warn(_Header + "could not ask " + host.Id + " for its tools: " + e.Message);
                }
            }

            return answered;
        }

        private static async Task<HostToolchain> ProbeToolAsync(Harbor host, IHostCommandExecutor commands, bool windows, string tool, CancellationToken token)
        {
            HostToolchain row = new HostToolchain { TenantId = host.TenantId, HostId = host.Id, HostName = host.Name, Tool = tool };
            // twine is found by asking python3 whether the module is there (exit 127 when not), so a host without it is not
            // made to run a module that does not exist.
            string[][] attempts = tool == "docker-buildx" ? new[] { new[] { "docker", "buildx", "version" } }
                : tool == "python" ? new[] { new[] { "python3", "--version" }, new[] { "python", "--version" } }
                : tool == "twine" ? new[] { new[] { "twine", "--version" }, new[] { "python3", "-c", _TwineScript } }
                : new[] { new[] { tool, "--version" } };
            string? broken = null;
            foreach (string[] attempt in attempts)
            {
                // A shell says a program is not there with exit 127: an inventory answer, which a Harbor does not log as a
                // failure. Any other non-zero exit means the tool is there and broken, and stays a failure.
                HostCommandRequest request = new HostCommandRequest
                {
                    TimeoutMs = _TimeoutMs,
                    Executable = windows ? attempt[0] : "/bin/sh",
                    Arguments = windows ? attempt.Skip(1).ToList() : new List<string> { "-lc", "\"$0\" \"$@\"" },
                    ExpectedExitCodes = new List<int> { NotInstalledExitCode }
                };
                if (!windows) request.Arguments.AddRange(attempt);
                HostCommandResult result;
                try
                {
                    result = await commands.RunAsync(request, token).ConfigureAwait(false);
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    // Windows throws for a program that is not there; a shell says so with an exit code.
                    continue;
                }

                if (result.TimedOut) throw new InvalidOperationException(attempt[0] + " did not answer in time.");
                if (!result.Success)
                {
                    if (result.ExitCode != NotInstalledExitCode && broken == null)
                    {
                        string detail = FirstLine(String.IsNullOrWhiteSpace(result.StandardError) ? result.StandardOutput : result.StandardError);
                        string command = attempt[1] == "-c" ? attempt[0] + " (looking for the " + tool + " module)" : String.Join(" ", attempt);
                        broken = attempt[0] + " is installed, but " + command + " failed (exit " + result.ExitCode + ")" + (detail.Length > 0 ? ": " + detail : "");
                    }

                    continue;
                }

                string line = FirstLine(String.IsNullOrWhiteSpace(result.StandardOutput) ? result.StandardError : result.StandardOutput);
                Match number = _Number.Match(line);
                row.Available = true;
                row.Version = number.Success ? number.Value : line;
                return row;
            }

            row.Message = broken ?? tool + " is not installed on this host.";
            return row;
        }

        private static string FirstLine(string? text)
        {
            string line = (text ?? "").Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) ?? "";
            return line.Length > 100 ? line.Substring(0, 100) : line;
        }
    }
}
