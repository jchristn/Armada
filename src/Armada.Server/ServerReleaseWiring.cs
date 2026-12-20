namespace Armada.Server
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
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

        /// <summary>
        /// Time between two looks at the keys of the registries.
        /// </summary>
        internal static readonly TimeSpan KeyInterval = TimeSpan.FromHours(1);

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
            registries.Harbors = new HarborLinkRegistryProbe(components.HarborConnectionManager);
            ReleasePreconditions preconditions = new ReleasePreconditions(components.Database, components.Settings, components.Authority, registries) { Keys = keys };
            PublishIntentService intents = new PublishIntentService(components.Database, components.Settings, events);
            ReleaseHosts hosts = new ReleaseHosts(components.Database, components.Settings, commands, components.HarborConnectionManager);
            ReleaseGit git = new ReleaseGit(components.Database, components.Settings, components.Git, hosts);
            ReleaseCommands runner = new ReleaseCommands(components.Settings, components.CheckRunService);
            ReleaseBuilder builder = new ReleaseBuilder(git, runner, components.WorkflowProfileService, components.Artifacts);
            PublishStageGate gate = new PublishStageGate(components.Database, preconditions, intents, components.Artifacts, keys, hosts);
            ReleaseParts parts = new ReleaseParts
            {
                Database = components.Database, Settings = components.Settings, Logging = components.Logging, Git = git, Http = http, Hosts = hosts, Proposer = new ReleaseProposer(components.Database, git), Builder = builder,
                Missions = new ReleaseMissions(components.Database, components.Admiral), Approvals = new ReleaseApprovalService(components.Database, events), Registries = registries, Intents = intents,
                Preconditions = preconditions, Gate = gate, Events = events, Keys = keys,
                Publisher = new PackagePublisher(components.Database, preconditions, intents, registries, http, components.Artifacts, hosts, runner, keys)
            };
            components.CommitSecrets = new Armada.Core.Services.Secrets.CommitSecretCheck(components.Database, components.Logging, components.SecretProviders, components.HarborConnectionManager);
            ReleaseConductor conductor = new ReleaseConductor(parts) { CommitSecrets = components.CommitSecrets, MergeQueue = components.MergeQueue, DependentUpdates = components.ReleaseService.DependentUpdates };
            components.Releases = new ReleasePipelineService(parts, conductor, components.WorkflowProfileService, components.LineageContext!);
            components.ReleaseSecretGate = gate;
            if (components.MergeQueue is MergeQueueService queue) queue.ReleaseBranches = new ReleaseBranchHosts(components.Database, git);
            components.AgentLifecycle.PublishStage = gate;
            components.ReleaseService.Approvals = parts.Approvals;
            if (components.Publishing == null) return;
            components.Publishing.Audits.Approvals = parts.Approvals;
            components.Publishing.Workflows.Approvals = parts.Approvals;
            components.Publishing.Workflows.FollowUp = new ReleaseWorkflowFollowUp(components.Releases);
            conductor.WorkflowStage = new ReleaseWorkflowStage(components.Database, components.Publishing.Workflows, parts.Intents, parts.Preconditions, parts.Registries);
            components.Publishing.Audits.Sources.Add(new PublishAuditSource(components.Database));
            components.Publishing.Dependencies.PublishedPackages = new PublishedPackageSource(components.Database);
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
            if (components.Publishing != null) components.Publishing.Posts.Redactor = components.SecretText;
            components.Database.Changes.OnChanged = change => components.WebSocketHub?.BroadcastRecordChange(change);
            releases.Parts.Events.OnEvent = evt =>
            {
                components.WebSocketHub?.BroadcastToTenant(evt.TenantId, evt.EventType, new
                {
                    id = evt.EntityId, entityType = evt.EntityType, message = evt.Message, vesselId = evt.VesselId, employeeId = evt.EmployeeId, missionId = evt.MissionId, lineageId = evt.LineageId
                });
                if (evt.EventType == ReleaseEvents.Approval) _ = TryAsync(components, "approval " + evt.EntityId, () => AnnounceAsync(components, evt));
                if (evt.EventType == ReleaseEvents.Progress) _ = TryAsync(components, "progress of " + evt.EntityId, () => AnnounceProgressAsync(components, evt.EntityId!));
            };
            // Every status change of a mission goes through the checked transition, so a release hears of its mission at once.
            Func<Mission, MissionStatusEnum, string, Task>? told = components.Transitions.StatusChanged;
            components.Transitions.StatusChanged = async (mission, previous, message) =>
            {
                if (told != null) await told(mission, previous, message).ConfigureAwait(false);
                if (ReleaseMissions.Ended(mission) || mission.Status == MissionStatusEnum.Pending) _ = TryAsync(components, "mission " + mission.Id, () => releases.MissionChangedAsync(mission));
            };

            CancellationToken stop = components.TokenSource.Token;
            _ = Task.Run(async () =>
            {
                DateTime keysDue = DateTime.MinValue;
                while (!stop.IsCancellationRequested)
                {
                    if (DateTime.UtcNow >= keysDue)
                    {
                        keysDue = DateTime.UtcNow.Add(KeyInterval);
                        await TryAsync(components, "keys", () => AnnounceKeysAsync(components, stop)).ConfigureAwait(false);
                    }

                    await TryAsync(components, "the sweep", () => releases.SweepAsync(stop)).ConfigureAwait(false);
                    try { await Task.Delay(SweepInterval, stop).ConfigureAwait(false); }
                    catch (OperationCanceledException) { break; }
                }
            });
        }

        private static async Task AnnounceAsync(ArmadaServerComponents components, ArmadaEvent evt)
        {
            ReleaseApproval? approval = await components.Database.ReleaseApprovals.ReadAsync(evt.TenantId, evt.EntityId!).ConfigureAwait(false);
            Vessel? vessel = approval?.VesselId == null ? null : await components.Database.Vessels.ReadAsync(approval.VesselId).ConfigureAwait(false);
            components.PushNotifications?.OnReleaseApproval(approval, vessel?.Name ?? approval?.ReleaseId ?? "");
        }

        private static async Task AnnounceProgressAsync(ArmadaServerComponents components, string releaseId)
        {
            ReleaseRun? run = components.PushNotifications == null ? null : await components.Database.ReleaseRuns.ReadAsync(releaseId).ConfigureAwait(false);
            Vessel? vessel = run == null ? null : await components.Database.Vessels.ReadAsync(run.VesselId).ConfigureAwait(false);
            components.PushNotifications?.OnReleaseMoved(run, vessel?.Name ?? run?.VesselId ?? "");
        }

        private static async Task AnnounceKeysAsync(ArmadaServerComponents components, CancellationToken token)
        {
            foreach (ArmadaEvent evt in await new Armada.Core.Services.Secrets.SecretExpiryWatch(components.Database).RecordAsync(token).ConfigureAwait(false)) components.WebSocketHub?.BroadcastSecretExpiring(evt);
            KeyExpiryNotifier notifier = new KeyExpiryNotifier(components.Database);
            foreach (TenantMetadata tenant in await components.Database.Tenants.EnumerateAsync(token).ConfigureAwait(false))
                foreach (RegistryKeyStatus key in await notifier.DueAsync(tenant.Id, token).ConfigureAwait(false)) components.PushNotifications?.OnKeyExpiry(tenant.Id, key);
        }

        private static async Task TryAsync(ArmadaServerComponents components, string what, Func<Task> work)
        {
            try
            {
                await work().ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                components.Logging.Warn(_Header + what + " could not be handled: " + ex.Message);
            }
            catch (OperationCanceledException)
            {
            }
        }
    }
}
