namespace Armada.Server.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Publishing;
    using Armada.Core.Services.Publishing.GitHub;

    /// <summary>
    /// The services of dependent updates, toolchains, outward posts, remote protection, release workflows and the release audit
    /// (AG-8.16 to AG-8.21), built in one place, with the maintenance they need.
    /// </summary>
    internal sealed class ServerPublishing
    {
        #region Internal-Members

        internal FleetDependencyService Dependencies { get; }

        internal PropagationService Propagations { get; }

        internal ToolchainService Toolchains { get; }

        internal OutwardPostService Posts { get; }

        internal RemoteProtectionService Protection { get; }

        internal WorkflowReleaseService Workflows { get; }

        internal ReleaseAuditService Audits { get; }

        internal PublishingAccess Access { get; }

        #endregion

        #region Private-Members

        private const string _Header = "[ServerPublishing] ";
        private readonly ArmadaServerComponents _Components;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Build the services. Nothing calls out until a person, an employee or a release asks for it.
        /// </summary>
        /// <param name="components">Components, with fleet actions, releases, the vessel hosts and authority built.</param>
        /// <param name="github">Answers calls to GitHub instead of the network, or null.</param>
        /// <param name="executor">Runs the toolchain probes of this host, or null for the default.</param>
        /// <exception cref="ArgumentNullException">components is null.</exception>
        internal ServerPublishing(ArmadaServerComponents components, HttpMessageHandler? github = null, IHostCommandExecutor? executor = null)
        {
            _Components = components ?? throw new ArgumentNullException(nameof(components));
            GitHubApi api = new GitHubApi(components.Settings, github) { Database = components.Database };
            Dependencies = new FleetDependencyService(components.Database, new VesselManifestReader(components.Settings, components.VesselHosts), components.Logging);
            Propagations = new PropagationService(components.Database, components.Settings, components.Logging, components.LineageContext!, Dependencies, components.FleetActionService);
            Toolchains = new ToolchainService(components.Database, components.Settings, components.Logging, components.WorkflowProfileService, components.HarborConnectionManager, executor);
            Posts = new OutwardPostService(components.Database, components.Settings, components.Logging, components.Authority ?? new AuthorityService(components.Database), api);
            Protection = new RemoteProtectionService(api, components.Database);
            Workflows = new WorkflowReleaseService(components.Database, components.Logging, api, Protection, Propagations);
            Audits = new ReleaseAuditService(components.Database, components.Logging);
            Access = new PublishingAccess(components.Database, components.Settings, components.ReleaseService, components.LineageContext!, this);
            components.ReleaseService.DependentUpdates = Propagations;
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Move open propagations on and follow the workflows that run.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task AdvanceAsync(CancellationToken token)
        {
            await TryAsync("propagation", () => Propagations.AdvanceAsync(token)).ConfigureAwait(false);
            await TryAsync("outward post", () => Posts.SettleInterruptedAsync(token)).ConfigureAwait(false);
            await TryAsync("release workflow", () => Workflows.FollowAsync(token)).ConfigureAwait(false);
        }

        /// <summary>
        /// Ask the hosts whose answers are old for their tools.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal Task SweepAsync(CancellationToken token)
        {
            return TryAsync("toolchain", () => Toolchains.SweepAsync(token));
        }

        #endregion

        #region Private-Methods

        private async Task TryAsync(string what, Func<Task> act)
        {
            try
            {
                await act().ConfigureAwait(false);
            }
            catch (Exception e) when (!(e is OperationCanceledException && _Components.TokenSource.IsCancellationRequested))
            {
                _Components.Logging.Warn(_Header + what + " error: " + e.Message);
            }
        }

        #endregion
    }
}
