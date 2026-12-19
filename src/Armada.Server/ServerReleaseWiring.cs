namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Releases;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Builds the release pipeline (AG-8.9 to AG-8.15) and connects it to launches, prompts, missions and sockets.
    /// </summary>
    internal static class ServerReleaseWiring
    {
        /// <summary>
        /// Time between two looks at the releases whose time may have come.
        /// </summary>
        internal static readonly TimeSpan SweepInterval = TimeSpan.FromSeconds(15);

        private const string _Header = "[ServerReleaseWiring] ";

        /// <summary>
        /// Build the services into the components. Call before the secret grants are wired, which ask the gate.
        /// </summary>
        /// <param name="components">Server components, with the vault, Admiral, AgentLifecycle, Authority, Artifacts and Publishing set.</param>
        /// <exception cref="ArgumentNullException">Thrown when components is null.</exception>
        internal static void Wire(ArmadaServerComponents components)
        {
            ArgumentNullException.ThrowIfNull(components);
            LocalHostCommandExecutor commands = new LocalHostCommandExecutor();
            RegistryHttp http = new RegistryHttp(components.Settings);
            ReleaseEvents events = new ReleaseEvents(components.Database, components.Logging);
            RegistryService registries = new RegistryService(components.Database, components.Settings, new RegistryProbe(components.Settings, http), components.Logging);
            GrantedReleaseKeys keys = new GrantedReleaseKeys(components.Database, new SecretDeliveryService(components.Database, components.SecretProviders), components.SecretProviders, components.Containment);
            registries.Keys = keys;
            ReleasePreconditions preconditions = new ReleasePreconditions(components.Database, components.Settings, components.Authority, registries) { Keys = keys };
            PublishIntentService intents = new PublishIntentService(components.Database, components.Settings, events);
            ReleaseGit git = new ReleaseGit(components.Database, components.Settings, components.Git, commands);
            ReleaseCommands runner = new ReleaseCommands(components.Settings, commands, components.CheckRunService);
            ReleaseBuilder builder = new ReleaseBuilder(components.Settings, git, runner, components.WorkflowProfileService, components.Artifacts);
            PublishStageGate gate = new PublishStageGate(components.Database, preconditions, intents, components.Artifacts, keys);
            ReleaseParts parts = new ReleaseParts
            {
                Database = components.Database, Settings = components.Settings, Logging = components.Logging, Git = git, Proposer = new ReleaseProposer(components.Database, git), Builder = builder,
                Missions = new ReleaseMissions(components.Database, components.Admiral), Approvals = new ReleaseApprovalService(components.Database, events), Registries = registries, Intents = intents,
                Preconditions = preconditions, Gate = gate, Events = events, Keys = keys,
                Publisher = new PackagePublisher(components.Database, preconditions, intents, registries, http, components.Artifacts, builder, runner, keys)
            };
            ReleaseConductor conductor = new ReleaseConductor(parts) { MergeQueue = components.MergeQueue, DependentUpdates = components.ReleaseService.DependentUpdates };
            components.Releases = new ReleasePipelineService(parts, conductor, components.WorkflowProfileService, components.LineageContext!);
            components.ReleaseSecretGate = gate;
            components.AgentLifecycle.PublishStage = gate;
            components.ReleaseService.Approvals = parts.Approvals;
        }

        /// <summary>
        /// Follow the missions of releases, tell the sockets and go on with every release after a restart. Call once the sockets exist.
        /// </summary>
        /// <param name="components">Server components, wired.</param>
        /// <exception cref="ArgumentNullException">Thrown when components is null.</exception>
        internal static void Apply(ArmadaServerComponents components)
        {
            ArgumentNullException.ThrowIfNull(components);
            ReleasePipelineService releases = components.Releases ?? throw new InvalidOperationException("The release pipeline was not built.");
            components.CliPermissions.PublishStage = releases.Parts.Gate;
            releases.Parts.Events.OnEvent = evt => components.WebSocketHub?.BroadcastToTenant(evt.TenantId, evt.EventType, new
            {
                id = evt.EntityId, entityType = evt.EntityType, message = evt.Message, vesselId = evt.VesselId, employeeId = evt.EmployeeId, missionId = evt.MissionId, lineageId = evt.LineageId
            });
            if (components.WebSocketHub != null)
            {
                components.WebSocketHub.EntityChanged += (entityType, entityId) =>
                {
                    if (entityType == "mission") _ = TryAsync(components, "mission " + entityId, () => MissionAsync(components, releases, entityId));
                };
            }

            CancellationToken stop = components.TokenSource.Token;
            _ = Task.Run(async () =>
            {
                while (!stop.IsCancellationRequested)
                {
                    await TryAsync(components, "the sweep", () => releases.SweepAsync(stop)).ConfigureAwait(false);
                    try { await Task.Delay(SweepInterval, stop).ConfigureAwait(false); }
                    catch (OperationCanceledException) { break; }
                }
            });
        }

        private static async Task MissionAsync(ArmadaServerComponents components, ReleasePipelineService releases, string missionId)
        {
            Mission? mission = await components.Database.Missions.ReadAsync(missionId).ConfigureAwait(false);
            if (mission != null) await releases.MissionChangedAsync(mission).ConfigureAwait(false);
        }

        private static async Task TryAsync(ArmadaServerComponents components, string what, Func<Task> work)
        {
            try
            {
                await work().ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                components.Logging.Warn(_Header + "releases of " + what + " failed: " + ex.Message);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }
}
