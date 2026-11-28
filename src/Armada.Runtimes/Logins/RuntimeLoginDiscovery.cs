namespace Armada.Runtimes.Logins
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Finds login locations on this host (ML-3.4): the host default login of every installed harness, and every directory
    /// under the managed root whose contents identify a harness (for example <c>.credentials.json</c> or <c>.claude.json</c>
    /// for Claude Code, <c>auth.json</c> for Codex, <c>.gemini</c> for Gemini, <c>antigravity-cli</c> for Antigravity,
    /// <c>endpoints.json</c> for Mux). Each candidate is probed. Directories that are links are skipped. The Admiral removes
    /// the candidates it already tracks. Thread safe once configured.
    /// </summary>
    public class RuntimeLoginDiscovery
    {
        #region Public-Members

        /// <summary>
        /// The prober (its planner, executables and runner apply).
        /// </summary>
        public RuntimeLoginProber Prober { get; }

        /// <summary>
        /// Harnesses whose host default login is offered when the CLI is installed. Default: Claude Code, Codex, Gemini,
        /// Antigravity, Cursor, OpenCode, Pi and Mux. Null resets to the default.
        /// </summary>
        public List<AgentRuntimeEnum> Runtimes
        {
            get => _Runtimes;
            set => _Runtimes = value ?? DefaultRuntimes();
        }

        /// <summary>
        /// Most directories under the managed root inspected. Default 200, minimum 1.
        /// </summary>
        public int MaxDirectories
        {
            get => _MaxDirectories;
            set => _MaxDirectories = value < 1 ? 1 : value;
        }

        #endregion

        #region Private-Members

        private List<AgentRuntimeEnum> _Runtimes = DefaultRuntimes();
        private int _MaxDirectories = 200;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="prober">The prober.</param>
        /// <exception cref="ArgumentNullException">prober is null.</exception>
        public RuntimeLoginDiscovery(RuntimeLoginProber prober)
        {
            Prober = prober ?? throw new ArgumentNullException(nameof(prober));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// List and probe the candidates on this host.
        /// </summary>
        /// <param name="managedRoot">The managed root as configured, or null for the platform's.</param>
        /// <param name="timeoutSeconds">Deadline per status command, or 0 for the prober's default.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The candidates, host defaults first.</returns>
        /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
        public async Task<List<RuntimeLoginCandidate>> DiscoverAsync(string? managedRoot, int timeoutSeconds = 0, CancellationToken token = default)
        {
            List<RuntimeLoginCandidate> candidates = new List<RuntimeLoginCandidate>();
            foreach (AgentRuntimeEnum runtime in _Runtimes)
            {
                token.ThrowIfCancellationRequested();
                if (!IsInstalled(runtime)) continue;
                candidates.Add(await ProbeAsync(runtime, RuntimeLoginModeEnum.HostDefault, null, timeoutSeconds, token).ConfigureAwait(false));
            }

            foreach (string directory in ManagedDirectories(managedRoot))
            {
                token.ThrowIfCancellationRequested();
                RuntimeLoginModeEnum mode = File.Exists(Prober.Planner.ApiKeyFilePath(directory)) ? RuntimeLoginModeEnum.ApiKey : RuntimeLoginModeEnum.ConfigDirectory;
                foreach (AgentRuntimeEnum runtime in Identify(directory))
                    candidates.Add(await ProbeAsync(runtime, mode, directory, timeoutSeconds, token).ConfigureAwait(false));
            }

            return candidates;
        }

        /// <summary>
        /// The harnesses a login directory's contents identify.
        /// </summary>
        /// <param name="directory">The directory.</param>
        /// <returns>The harnesses, possibly empty.</returns>
        /// <exception cref="ArgumentNullException">directory is null or empty.</exception>
        public static List<AgentRuntimeEnum> Identify(string directory)
        {
            if (String.IsNullOrWhiteSpace(directory)) throw new ArgumentNullException(nameof(directory));
            List<AgentRuntimeEnum> found = new List<AgentRuntimeEnum>();
            if (File.Exists(Path.Combine(directory, ClaudeCredentialStore.CredentialFileName)) || File.Exists(Path.Combine(directory, ".claude.json")))
                found.Add(AgentRuntimeEnum.ClaudeCode);
            bool pi = File.Exists(Path.Combine(directory, "models-store.json"));
            if (pi) found.Add(AgentRuntimeEnum.Pi);
            if (!pi && (File.Exists(Path.Combine(directory, "auth.json")) || File.Exists(Path.Combine(directory, "config.toml"))))
                found.Add(AgentRuntimeEnum.Codex);
            if (Directory.Exists(Path.Combine(directory, ".gemini"))) found.Add(AgentRuntimeEnum.Gemini);
            if (Directory.Exists(Path.Combine(directory, "antigravity-cli"))) found.Add(AgentRuntimeEnum.Antigravity);
            if (File.Exists(Path.Combine(directory, "endpoints.json"))) found.Add(AgentRuntimeEnum.Mux);
            if (Directory.Exists(Path.Combine(directory, "data", "opencode"))) found.Add(AgentRuntimeEnum.OpenCode);
            if (Directory.Exists(Path.Combine(directory, ".cursor"))) found.Add(AgentRuntimeEnum.Cursor);
            return found;
        }

        #endregion

        #region Private-Methods

        private bool IsInstalled(AgentRuntimeEnum runtime)
        {
            string? executable = Prober.ExecutableFor(runtime) ?? DefaultCommand(runtime);
            if (executable == null) return false;
            return Prober.Runner.Resolver.Find(executable) != null;
        }

        private async Task<RuntimeLoginCandidate> ProbeAsync(AgentRuntimeEnum runtime, RuntimeLoginModeEnum mode, string? directory, int timeoutSeconds, CancellationToken token)
        {
            RuntimeLoginProbeResult result = await Prober.ProbeAsync(runtime, null, mode, directory, false, timeoutSeconds, token).ConfigureAwait(false);
            return new RuntimeLoginCandidate
            {
                Runtime = runtime,
                Mode = mode,
                ConfigDirectory = directory,
                Status = result.Status,
                AccountEmail = result.AccountEmail,
                AccountPlan = result.AccountPlan,
                ProbedUtc = DateTime.UtcNow
            };
        }

        private List<string> ManagedDirectories(string? managedRoot)
        {
            List<string> directories = new List<string>();
            IRuntimeLoginPlatform platform = Prober.Planner.Platform;
            string root;
            try
            {
                root = String.IsNullOrWhiteSpace(managedRoot) ? platform.ManagedRoot : platform.ResolveDirectory(managedRoot!);
                if (!Directory.Exists(root)) return directories;
                platform.EnsureNoLinks(root);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is IOException || ex is UnauthorizedAccessException)
            {
                return directories;
            }

            List<string> children;
            try
            {
                children = new List<string>(Directory.EnumerateDirectories(root));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return directories;
            }

            children.Sort(StringComparer.Ordinal);
            foreach (string child in children)
            {
                if (directories.Count >= _MaxDirectories) break;
                try
                {
                    if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) != 0) continue;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    continue;
                }

                directories.Add(child);
            }

            return directories;
        }

        private static string? DefaultCommand(AgentRuntimeEnum runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.OpenCode: return "opencode";
                case AgentRuntimeEnum.Pi: return "pi";
                case AgentRuntimeEnum.ClaudeCode: return "claude";
                case AgentRuntimeEnum.Codex: return "codex";
                case AgentRuntimeEnum.Gemini: return "gemini";
                case AgentRuntimeEnum.Antigravity: return "agy";
                case AgentRuntimeEnum.Cursor: return "cursor-agent";
                case AgentRuntimeEnum.Mux: return "mux";
                case AgentRuntimeEnum.ApiEndpoint:
                case AgentRuntimeEnum.Custom:
                default:
                    return null;
            }
        }

        private static List<AgentRuntimeEnum> DefaultRuntimes()
        {
            return new List<AgentRuntimeEnum>
            {
                AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Antigravity,
                AgentRuntimeEnum.Cursor, AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi, AgentRuntimeEnum.Mux
            };
        }

        #endregion
    }
}
