namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Publishing;

    /// <summary>
    /// The Publish stage of a vessel whose releases a workflow of its repository publishes (AG-8.20). The workflow builds and
    /// pushes; Armada claims the versions first, starts it once, and never starts it again for the same release after it ran.
    /// </summary>
    public sealed class ReleaseWorkflowStage
    {
        private readonly DatabaseDriver _Database;
        private readonly WorkflowReleaseService _Workflows;
        private readonly PublishIntentService _Intents;
        private readonly ReleasePreconditions _Preconditions;
        private readonly RegistryService _Registries;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="workflows">Starts and follows workflows.</param>
        /// <param name="intents">Claims on versions.</param>
        /// <param name="preconditions">What has to hold before a publish.</param>
        /// <param name="registries">Registries.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ReleaseWorkflowStage(DatabaseDriver database, WorkflowReleaseService workflows, PublishIntentService intents, ReleasePreconditions preconditions, RegistryService registries)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Workflows = workflows ?? throw new ArgumentNullException(nameof(workflows));
            _Intents = intents ?? throw new ArgumentNullException(nameof(intents));
            _Preconditions = preconditions ?? throw new ArgumentNullException(nameof(preconditions));
            _Registries = registries ?? throw new ArgumentNullException(nameof(registries));
        }

        /// <summary>
        /// Whether a workflow builds and pushes the packages of a release, so Armada holds no file to compare with.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <returns>True for a workflow's release.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the release is null.</exception>
        public static bool Published(ReleaseRun run)
        {
            ArgumentNullException.ThrowIfNull(run);
            return run.Packages.Count > 0 && run.Packages.All(p => p.ArtifactId == null);
        }

        /// <summary>
        /// Take the approved commit as the one that is released. A workflow publishes a commit as it is, so its version has to say
        /// the approved one already.
        /// </summary>
        /// <param name="run">The release, changed.</param>
        /// <param name="vessel">Its vessel.</param>
        /// <param name="settings">Where its version is written.</param>
        /// <param name="registries">Where it publishes.</param>
        /// <param name="read">Reads a file at the approved commit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ReleaseStoppedException">Thrown when the commit says another version.</exception>
        public async Task AdoptAsync(ReleaseRun run, Vessel vessel, VesselReleaseSettings settings, List<PackageRegistry> registries, Func<string, Task<string?>> read, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(vessel);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(registries);
            ArgumentNullException.ThrowIfNull(read);
            token.ThrowIfCancellationRequested();
            Dictionary<string, string?> files = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (string path in settings.Locations.Select(l => l.Path).Distinct(StringComparer.Ordinal)) files[path] = await read(path).ConfigureAwait(false);
            List<string> wrong = VersionGuard.Mismatches(settings.Locations, run.ApprovedVersion!, path => files[path]);
            if (wrong.Count > 0)
                throw new ReleaseStoppedException("The workflow publishes commit " + run.BaseCommit + " as it is, and its version is not " + run.ApprovedVersion + ". " + String.Join(" ", wrong) + " Let an objective write " + run.ApprovedVersion + ", land it, and release again.", failed: true);
            run.ReleaseCommit = run.BaseCommit;
            run.VerifiedCommit = null;
            run.Packages = new List<ReleasePackage>();
            foreach (PackageRegistry registry in registries)
                foreach (RegistryPackage package in registry.Packages.Where(p => p.VesselId == vessel.Id))
                    run.Packages.Add(new ReleasePackage { ReleaseId = run.ReleaseId, Ordinal = run.Packages.Count, RegistryId = registry.Id, Package = package.Package });
        }

        /// <summary>
        /// Start the workflow once, or look how it stands.
        /// </summary>
        /// <param name="run">The release, changed.</param>
        /// <param name="vessel">Its vessel.</param>
        /// <param name="registries">Where it publishes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What it waits for, or null when the workflow published.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ReleaseBlockedException">Thrown when a condition does not hold.</exception>
        /// <exception cref="ReleaseStoppedException">Thrown when a person has to look.</exception>
        public async Task<string?> AdvanceAsync(ReleaseRun run, Vessel vessel, List<PackageRegistry> registries, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(vessel);
            ArgumentNullException.ThrowIfNull(registries);
            if (run.Packages.Any(p => p.ArtifactId != null)) throw new ReleaseBlockedException(ReleaseConditionEnum.ArtifactHashes, "This release was built to be published by an employee, and " + vessel.Name + " is published by a workflow now. Cancel it and release again.");
            ReleaseWorkflow? workflow = await _Database.ReleaseWorkflows.ReadAsync(run.TenantId, run.ReleaseId, token).ConfigureAwait(false);
            if (workflow?.State == ReleaseWorkflowStateEnum.Succeeded)
            {
                foreach (PublishIntent intent in await HeldAsync(run, token).ConfigureAwait(false)) await _Intents.MarkPushedAsync(intent, registries.First(r => r.Id == intent.RegistryId), token).ConfigureAwait(false);
                return null;
            }

            bool ran = workflow != null && workflow.State == ReleaseWorkflowStateEnum.Failed && workflow.RunId != null;
            if (workflow != null && workflow.State != ReleaseWorkflowStateEnum.Failed) return "The workflow " + workflow.Workflow + " runs" + (workflow.RunUrl == null ? "." : ": " + workflow.RunUrl);
            await _Preconditions.RequireWorkflowAsync(run, registries, token).ConfigureAwait(false);
            await ClaimAsync(run, registries, token).ConfigureAwait(false);
            List<PublishIntent> intents = await HeldAsync(run, token).ConfigureAwait(false);
            List<string> absent = new List<string>();
            foreach (PublishIntent intent in intents)
            {
                PackageRegistry registry = registries.First(r => r.Id == intent.RegistryId);
                RegistryProbeResult probe = await _Registries.ProbeAsync(registry, intent.Package, intent.Version, run.ReleaseId, token).ConfigureAwait(false);
                if (probe.State == RegistryVersionStateEnum.Unreachable || probe.State == RegistryVersionStateEnum.NeedsCredential) return probe.Message;
                if (probe.State == RegistryVersionStateEnum.Absent)
                {
                    if (probe.RemovedForever) throw new ReleaseStoppedException(intent.Package + " " + intent.Version + " was deleted at " + registry.Name + ", which never takes it again. Release another version.", failed: true, condition: ReleaseConditionEnum.PublishIntent);
                    absent.Add(intent.Package + " at " + registry.Name);
                }
                else if (!intent.PushStartedUtc.HasValue && !run.PublishConsent)
                    throw new ReleaseStoppedException(registry.Name + " already holds " + intent.Package + " " + intent.Version + ", and this release did not start the workflow yet. Find out who pushed it.", condition: ReleaseConditionEnum.PublishIntent);
            }

            if (ran)
            {
                // A workflow that failed may have published. The registries say, and it is not started again.
                if (absent.Count > 0) throw new ReleaseStoppedException("The workflow failed: " + workflow!.Message + " Not published: " + String.Join(", ", absent) + ". Run it again on GitHub and retry here when it ended, or cancel this release and release another version.");
                foreach (PublishIntent intent in intents) await _Intents.MarkPushedAsync(intent, registries.First(r => r.Id == intent.RegistryId), token).ConfigureAwait(false);
                return null;
            }

            // The push counts as begun before anything is asked of GitHub, so a crash in between is asked about and not repeated.
            foreach (PublishIntent intent in intents.Where(i => !i.PushStartedUtc.HasValue))
                if (!await _Intents.TryStartPushAsync(intent, null, token).ConfigureAwait(false)) throw new ReleaseBlockedException(ReleaseConditionEnum.PublishIntent, "Another run may push " + intent.Package + " " + intent.Version + " now.");
            AuthContext publisher = new AuthContext { IsAuthenticated = true, TenantId = run.TenantId, UserId = run.UserId, EmployeeId = run.EmployeeId, LineageId = run.LineageId };
            PublishingOutcome<ReleaseWorkflow> started = await _Workflows.StartAsync(publisher, vessel.Id, run.ReleaseId, token).ConfigureAwait(false);
            if (started.Value == null || started.Value.State == ReleaseWorkflowStateEnum.Failed)
            {
                // Refused before anything ran, so the versions are as free as they were.
                foreach (PublishIntent intent in (await HeldAsync(run, token).ConfigureAwait(false)).Where(i => i.PushStartedUtc.HasValue)) await _Database.PublishIntents.TryClearPushAsync(intent.Id, intent.Attempts, token).ConfigureAwait(false);
                throw new ReleaseStoppedException("The workflow was not started: " + (started.Message ?? started.Value?.Message));
            }

            run.PublishAttempts++;
            return "The workflow " + vessel.ReleaseWorkflow + " was started.";
        }

        private async Task<List<PublishIntent>> HeldAsync(ReleaseRun run, CancellationToken token)
        {
            return (await _Database.PublishIntents.EnumerateByReleaseAsync(run.ReleaseId, token).ConfigureAwait(false)).Where(i => i.ClaimKey != null && i.State != PublishIntentStateEnum.Confirmed).ToList();
        }

        private async Task ClaimAsync(ReleaseRun run, List<PackageRegistry> registries, CancellationToken token)
        {
            foreach (ReleasePackage package in run.Packages)
            {
                PublishClaim claim = await _Intents.ClaimAsync(run, registries.First(r => r.Id == package.RegistryId), package.Package, null, null, run.EmployeeId, token).ConfigureAwait(false);
                if (!claim.Held) throw new ReleaseBlockedException(ReleaseConditionEnum.PublishIntent, claim.Message);
                package.PublishIntentId = claim.Intent.Id;
            }

            await _Database.ReleaseRuns.UpdateAsync(run, token).ConfigureAwait(false);
        }
    }
}
