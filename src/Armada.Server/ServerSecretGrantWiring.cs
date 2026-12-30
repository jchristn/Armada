namespace Armada.Server
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Builds secret grants and their delivery (AG-8.4 to AG-8.8) and hands them to the services that start processes. Called once
    /// the launch path, the check runs and the Harbor link exist. A release pipeline sets ReleaseSecretGate before it.
    /// </summary>
    internal static class ServerSecretGrantWiring
    {
        /// <summary>
        /// Build the services into the components.
        /// </summary>
        /// <param name="components">Server components, with the vault, CommitSecrets, MissionLanding, MergeQueue, Admiral, Authority, Containment, AgentLifecycle, CheckRunService and VesselReadinessService set.</param>
        /// <param name="missions">Mission service, for the checks of a stage.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        internal static void Wire(ArmadaServerComponents components, MissionService missions)
        {
            ArgumentNullException.ThrowIfNull(components);
            ArgumentNullException.ThrowIfNull(missions);
            SecretDeliveryPlanner planner = new SecretDeliveryPlanner(components.Database, components.ReleaseSecretGate) { Hosted = components.Settings.HostedMode };
            SecretDeliveryService delivery = new SecretDeliveryService(components.Database, components.SecretProviders) { HarborWatch = components.HarborConnectionManager == null ? null : new HarborSecretWatch(components.HarborConnectionManager) };
            SecretRunHosts hosts = new SecretRunHosts();
            CheckRunSecrets checks = new CheckRunSecrets(planner, delivery);
            components.SecretPlanner = planner;
            components.SecretDelivery = delivery;
            components.SecretGrants = new SecretGrantService(components.Database, components.Authority ?? new AuthorityService(components.Database), planner) { Containment = components.Containment, Release = components.ReleaseSecretGate, OnChanged = (evt, grant) => components.WebSocketHub?.BroadcastSecretGrant(evt, grant) };
            components.SecretText = new SecretTextRedactor(components.Database, components.SecretProviders);
            components.MissionLanding.CommitSecrets = components.CommitSecrets;
            if (components.MergeQueue is MergeQueueService queue) queue.CommitSecrets = components.CommitSecrets;
            if (components.Admiral.Captains is CaptainService captains) captains.CommitSecrets = components.CommitSecrets;
            components.CheckRunService.Secrets = checks;
            missions.CheckSecrets = checks;
            components.VesselReadinessService.Inputs = new WorkflowInputCheck(components.Database, components.SecretProviders);
            components.AgentLifecycle.SecretDelivery = new MissionSecretDelivery(components.Database, planner, delivery, components.Logging, components.ReleaseSecretGate, components.HarborConnectionManager, hosts);
            components.SecretFetch = new SecretFetchService(components.Database, planner, delivery, hosts, components.Logging, components.ReleaseSecretGate);
            components.TurnSecrets = new TurnSecretDelivery(components.Database, planner, delivery, hosts, components.Logging, components.HarborConnectionManager);
        }

        /// <summary>
        /// At start: remove the secret files that a stopped Admiral left, and redact the values of recent runs again.
        /// </summary>
        /// <param name="components">Server components, wired.</param>
        /// <returns>Task.</returns>
        internal static async Task StartAsync(ArmadaServerComponents components)
        {
            ArgumentNullException.ThrowIfNull(components);
            await components.SecretDelivery.RestoreAsync().ConfigureAwait(false);
        }
    }
}
