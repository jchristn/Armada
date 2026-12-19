namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Chooses the computer a release runs on and opens it (AG-8.22). A release runs where the keys of its registries are. A hosted
    /// Admiral runs none itself, and a Harbor only runs those of its own tenant.
    /// </summary>
    public sealed class ReleaseHosts
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly HarborConnectionManager? _Harbors;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="commands">Runs commands on the Admiral's computer.</param>
        /// <param name="harbors">Connected Harbors, or null.</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public ReleaseHosts(DatabaseDriver database, ArmadaSettings settings, IHostCommandExecutor commands, HarborConnectionManager? harbors = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Commands = commands ?? throw new ArgumentNullException(nameof(commands));
            _Harbors = harbors;
            Admiral = new LocalReleaseHost(Path.Combine(settings.DataDirectory, "releases"), commands);
        }

        #endregion

        #region Public-Members

        /// <summary>
        /// The Admiral's own computer.
        /// </summary>
        public LocalReleaseHost Admiral { get; }

        /// <summary>
        /// Runs commands on the Admiral's computer.
        /// </summary>
        public IHostCommandExecutor Commands { get; }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Choose where a release of a vessel runs.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="tenantId">Tenant of the release.</param>
        /// <param name="registries">The registries it publishes to.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The place, or why there is none now.</returns>
        public async Task<ReleasePlacement> ChooseAsync(Vessel vessel, string tenantId, List<PackageRegistry> registries, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            ArgumentNullException.ThrowIfNull(registries);
            // A workflow of the repository has its own key and pushes by itself.
            bool agent = vessel.ReleasePublisher == ReleasePublisherEnum.Agent;
            List<string> harbors = new List<string>();
            List<string> admiral = new List<string>();
            foreach (PackageRegistry registry in registries.Where(r => r.SecretId != null))
            {
                Secret? secret = await _Database.VaultSecrets.ReadAsync(tenantId, registry.SecretId!, token).ConfigureAwait(false);
                if (secret?.HarborId == null) admiral.Add(registry.Name);
                else if (!harbors.Contains(secret.HarborId)) harbors.Add(secret.HarborId);
            }

            if (agent && harbors.Count > 1) return Refuse("The keys of its registries are on different Harbors (" + String.Join(", ", harbors.Select(Name)) + "), and a release runs on one. Keep them on the same Harbor.");
            if (agent && harbors.Count == 1 && admiral.Count > 0) return Refuse("Harbor " + Name(harbors[0]) + " holds the key of one registry and the Admiral holds that of " + String.Join(", ", admiral) + ". A release runs on one computer. Keep the keys together on the Harbor.");
            if (agent && _Settings.HostedMode && admiral.Count > 0) return Refuse("This Admiral is hosted and hands out no key that it keeps itself (" + String.Join(", ", admiral) + "). Keep the key on the Harbor that has the repository.");
            if (harbors.Count == 1)
            {
                string? problem = await ProblemAsync(harbors[0], tenantId, vessel, registries, token).ConfigureAwait(false);
                if (problem == null) return new ReleasePlacement { HarborId = harbors[0] };
                return agent || _Settings.HostedMode ? Refuse(problem) : new ReleasePlacement();
            }

            bool elsewhere = _Settings.HostedMode || agent && admiral.Count == 0 && _Settings.RequireHarborForLaunch;
            return elsewhere ? await AnyAsync(vessel, tenantId, registries, token).ConfigureAwait(false) : new ReleasePlacement();
        }

        /// <summary>
        /// Open the host of a release.
        /// </summary>
        /// <param name="harborId">The Harbor it was placed on, or null for the Admiral.</param>
        /// <param name="tenantId">Tenant of the release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The host.</returns>
        /// <exception cref="ReleaseHostAwayException">Thrown when the Harbor is not connected now.</exception>
        /// <exception cref="ReleaseBlockedException">Thrown when the release may not run there.</exception>
        public async Task<IReleaseHost> OpenAsync(string? harborId, string tenantId, CancellationToken token = default)
        {
            if (harborId != null) return await HarborAsync(harborId, tenantId, token).ConfigureAwait(false);
            if (_Settings.HostedMode) throw new ReleaseBlockedException(ReleaseConditionEnum.PublishingHost, ReleaseGit.HostedRefusal);
            return Admiral;
        }

        /// <summary>
        /// Open the Harbor of a release.
        /// </summary>
        /// <param name="harborId">The Harbor.</param>
        /// <param name="tenantId">Tenant of the release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The host.</returns>
        /// <exception cref="ReleaseHostAwayException">Thrown when the Harbor is not connected now.</exception>
        /// <exception cref="ReleaseBlockedException">Thrown when the release may not run there.</exception>
        public async Task<HarborReleaseHost> HarborAsync(string harborId, string tenantId, CancellationToken token = default)
        {
            Harbor? harbor = await _Database.Harbors.ReadAsync(harborId, token).ConfigureAwait(false);
            string? problem = harbor == null || _Harbors == null ? "Harbor " + harborId + ", where this release runs, is gone. Cancel the release and start it again." : RecordProblem(harbor, tenantId);
            if (problem != null) throw new ReleaseBlockedException(ReleaseConditionEnum.PublishingHost, problem);
            if (!_Harbors!.IsConnected(harborId)) throw new ReleaseHostAwayException("The release waits for Harbor " + harbor!.Name + ", where it runs. It is not connected.");
            if (!_Harbors.Supports(harborId, HarborCapabilityFlags.ReleasePublish)) throw new ReleaseBlockedException(ReleaseConditionEnum.PublishingHost, Old(harbor!.Name));
            return new HarborReleaseHost(_Harbors, harborId, tenantId, FleetActionShellCommandBuilder.IsWindowsPlatform(harbor!.OsPlatform), _Settings.Publishing.CommandMinutes);
        }

        /// <summary>
        /// The Harbors that are connected now.
        /// </summary>
        /// <returns>Their identifiers.</returns>
        public IReadOnlyCollection<string> Connected()
        {
            return _Harbors?.ConnectedHarborIds ?? Array.Empty<string>();
        }

        /// <summary>
        /// Whether a captain's harness on a Harbor can send every command to Armada before it runs.
        /// </summary>
        /// <param name="harborId">The Harbor.</param>
        /// <param name="runtime">Harness.</param>
        /// <returns>True when it can.</returns>
        public bool CanAsk(string harborId, AgentRuntimeEnum runtime)
        {
            return _Harbors != null && CliPermissionPolicyResolver.CanAskEveryTool(runtime) && _Harbors.CanPrompt(harborId, runtime);
        }

        #endregion

        #region Private-Methods

        private static ReleasePlacement Refuse(string problem)
        {
            return new ReleasePlacement { Problem = problem };
        }

        private static string Old(string harbor)
        {
            return "Harbor " + harbor + " cannot build and publish a release. Update it.";
        }

        private string Name(string harborId)
        {
            return _Harbors?.Describe(harborId) ?? harborId;
        }

        // A shared Harbor belongs to no tenant, so it runs no tenant's release.
        private static string? RecordProblem(Harbor harbor, string tenantId)
        {
            if (String.IsNullOrEmpty(tenantId) || !String.Equals(harbor.TenantId, tenantId, StringComparison.Ordinal)) return "Harbor " + harbor.Id + " does not belong to the tenant of this release, so the release does not run there.";
            return harbor.Enabled ? null : "Harbor " + harbor.Name + " is turned off. Turn it on to release there.";
        }

        private async Task<string?> ProblemAsync(string harborId, string tenantId, Vessel vessel, List<PackageRegistry> registries, CancellationToken token)
        {
            try
            {
                await HarborAsync(harborId, tenantId, token).ConfigureAwait(false);
            }
            catch (ReleaseHostAwayException)
            {
                return "Harbor " + Name(harborId) + " holds the key of the registry and is not connected. Start Harbor there.";
            }
            catch (ReleaseBlockedException ex)
            {
                return ex.Message;
            }

            PackageRegistry? folder = registries.FirstOrDefault(r => RegistryHttp.FolderOf(r.Url) != null);
            if (folder != null) return folder.Name + " is a folder. Only a release on the Admiral's own computer publishes into one.";
            HarborDockResult? found = await ResolveAsync(harborId, vessel, token).ConfigureAwait(false);
            return found?.Success == true ? null : "Harbor " + Name(harborId) + " cannot serve vessel " + vessel.Name + ": " + (found?.Message ?? "it did not say whether it has the repository.");
        }

        private async Task<HarborDockResult?> ResolveAsync(string harborId, Vessel vessel, CancellationToken token)
        {
            try
            {
                return await new HarborDockClient(_Harbors!).ResolveAsync(harborId, vessel, token).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                return new HarborDockResult { Message = ex.Message };
            }
        }

        // No key decides, so the Harbor that has a checkout of the vessel comes before one that would clone it.
        private async Task<ReleasePlacement> AnyAsync(Vessel vessel, string tenantId, List<PackageRegistry> registries, CancellationToken token)
        {
            List<Harbor> own = (await _Database.Harbors.EnumerateAsync(tenantId, token).ConfigureAwait(false)).Where(h => h.Enabled && h.TenantId == tenantId).OrderBy(h => h.PublishingHost ? 0 : 1).ThenBy(h => h.Name, StringComparer.Ordinal).ThenBy(h => h.Id, StringComparer.Ordinal).ToList();
            List<string> problems = new List<string>();
            string? clone = null;
            foreach (Harbor harbor in own.Where(h => _Harbors?.IsConnected(h.Id) == true))
            {
                string? problem = await ProblemAsync(harbor.Id, tenantId, vessel, registries, token).ConfigureAwait(false);
                if (problem != null) problems.Add(problem);
                else if ((await ResolveAsync(harbor.Id, vessel, token).ConfigureAwait(false))?.Source != HarborRepositorySourceEnum.Clone) return new ReleasePlacement { HarborId = harbor.Id };
                else clone ??= harbor.Id;
            }

            if (clone != null) return new ReleasePlacement { HarborId = clone };
            string why = _Settings.HostedMode ? ReleaseGit.HostedRefusal : "This Admiral starts captains on Harbors only (requireHarborForLaunch), and no Harbor can run this release.";
            return Refuse(why + (problems.Count == 0 ? " No Harbor of this tenant is connected." : " " + String.Join(" ", problems)));
        }

        #endregion
    }
}
