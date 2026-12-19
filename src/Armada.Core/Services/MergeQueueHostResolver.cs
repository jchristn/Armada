namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Collections.Concurrent;
    using System.Diagnostics;
    using System.Globalization;
    using System.Text.Json;
    using SyslogLogging;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Where a merge queue entry runs: the Admiral host or the Harbor that holds the entry's branch, and whether to
    /// wait for a Harbor that is away. Split from MergeQueueService (R17-3.2).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class MergeQueueHostResolver
    {
        #region Private-Members

        private readonly string _Header = "[MergeQueueHostResolver] ";
        private readonly MergeQueueService _Queue;

        #endregion

        #region Internal-Members

        /// <summary>
        /// Test seam: runs after the Harbor check of an entry and before its host is resolved, so a test can drop the
        /// Harbor in that window. Null in production.
        /// </summary>
        internal Func<CancellationToken, Task>? AfterHarborCheck { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal MergeQueueHostResolver(MergeQueueService admiral)
        {
            _Queue = admiral ?? throw new ArgumentNullException(nameof(admiral));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Resolve where a merge entry is processed. An entry that has to wait (its parent has not landed, or its
        /// Harbor is away) is left Queued with the reason, and one that cannot be processed at all is marked Failed
        /// (and its mission LandingFailed); both return null.
        /// </summary>
        internal async Task<MergeQueueHost?> ResolveEntryHostAsync(MergeEntry entry, MergeQueuePass pass, CancellationToken token)
        {
            MergeQueueHost? host;
            try
            {
                Mission? mission = await _Queue.ReadMissionAsync(entry.MissionId, entry.TenantId, token).ConfigureAwait(false);
                // A hierarchy child lands after its parent (section 7.4): its entry stays queued until the parent's
                // terminal stage has landed.
                string? parentWait = await _Queue.FreezeWaitAsync(mission, token).ConfigureAwait(false) ?? await _Queue.ParentLandingWaitAsync(mission, token).ConfigureAwait(false);
                if (parentWait != null)
                {
                    await WaitForHarborAsync(entry, parentWait, token).ConfigureAwait(false);
                    return null;
                }
                Dock? dock = await FindBranchDockAsync(entry, mission, token).ConfigureAwait(false);
                if (IsWaitingOnHarbor(dock))
                {
                    string waitReason = await HarborWaitReasonAsync(entry, dock!.HarborId!, dock.RepositoryPath, token).ConfigureAwait(false);
                    await WaitForHarborAsync(entry, waitReason, token).ConfigureAwait(false);
                    return null;
                }

                if (AfterHarborCheck != null) await AfterHarborCheck(token).ConfigureAwait(false);
                host = await ResolveHostAsync(entry, dock, token).ConfigureAwait(false);
            }
            catch (MergeQueueHarborAwayException ex)
            {
                // The Harbor dropped after the check above: the entry waits for it like any other entry whose Harbor is away.
                await WaitForHarborAsync(entry, ex.Message, token).ConfigureAwait(false);
                return null;
            }
            catch (InvalidOperationException ex)
            {
                await _Queue.FailUnprocessedAsync(entry, ex.Message, token).ConfigureAwait(false);
                return null;
            }

            if (host == null)
            {
                await _Queue.FailUnprocessedAsync(entry, "Unable to resolve repository path for vessel " + entry.VesselId, token).ConfigureAwait(false);
                return null;
            }

            await _Queue.GitRunner.PruneLeftoverIntegrationsAsync(host, pass, token).ConfigureAwait(false);
            return host;
        }

        /// <summary>
        /// Where an entry is processed: the Harbor whose dock produced the branch, else the Admiral's clone. Null when
        /// the vessel cannot be found. Callers check <see cref="IsWaitingOnHarbor"/> first.
        /// </summary>
        /// <exception cref="InvalidOperationException">Thrown when the Admiral has no clone of the vessel.</exception>
        /// <exception cref="MergeQueueHarborAwayException">Thrown when the Harbor that holds the branch is not connected.</exception>
        /// <exception cref="HostedModeRefusedException">Thrown on a hosted Admiral when the branch is not in a Harbor dock.</exception>
        internal async Task<MergeQueueHost?> ResolveHostAsync(MergeEntry entry, Dock? dock, CancellationToken token)
        {
            if (dock != null && _Queue.DockHosts != null && DockHostResolver.IsHarborDock(dock))
            {
                string harborId = dock.HarborId!;
                if (_Queue.DockHosts.Harbors == null || !_Queue.DockHosts.Harbors.IsConnected(harborId))
                    throw new MergeQueueHarborAwayException(await HarborWaitReasonAsync(entry, harborId, dock.RepositoryPath, token).ConfigureAwait(false));

                Harbor? harbor = await _Queue.Database.Harbors.ReadAsync(harborId, token).ConfigureAwait(false);
                DockHost dockHost = _Queue.DockHosts.ForDock(dock);
                string worktreePath = dock.WorktreePath ?? dock.RepositoryPath!;
                int cut = Math.Max(worktreePath.LastIndexOf('/'), worktreePath.LastIndexOf('\\'));
                string integrationRoot = cut > 0 ? worktreePath.Substring(0, cut) : dock.RepositoryPath!;
                bool windows = FleetActionShellCommandBuilder.IsWindowsPlatform(harbor?.OsPlatform);
                return new MergeQueueHost(dock.RepositoryPath!, integrationRoot, harborId, dockHost.Commands, windows);
            }

            // A hosted Admiral (2.0.0) never tests or merges a branch on its own host: only an entry whose branch was made
            // in a Harbor dock is processed, on that Harbor.
            if (_Queue.Settings.HostedMode)
                throw new HostedModeRefusedException("The merge queue", "Only a branch made by a mission on a Harbor can be merged through the queue; land it from that Harbor.");

            string? repoPath = await GetRepoPathAsync(entry, token).ConfigureAwait(false);
            if (repoPath == null) return null;
            if (!Directory.Exists(repoPath))
                throw new InvalidOperationException("The Admiral has no clone of this vessel at " + repoPath
                    + " (missions on it ran elsewhere, or none has run on this server yet), so the merge queue cannot process branch "
                    + entry.BranchName + " here.");
            return new MergeQueueHost(repoPath, Path.Combine(_Queue.Settings.DocksDirectory, "_merge-queue"), null, null, OperatingSystem.IsWindows());
        }

        /// <summary>
        /// The dock that made the entry's branch: the most recent dock of the vessel on that branch (so a manual entry
        /// without a mission, or a mission whose DockId was cleared, still finds the Harbor that holds the branch), else
        /// the mission's own dock.
        /// </summary>
        internal async Task<Dock?> FindBranchDockAsync(MergeEntry entry, Mission? mission, CancellationToken token)
        {
            Dock? release = _Queue.ReleaseBranches == null ? null : await _Queue.ReleaseBranches.FindAsync(entry, token).ConfigureAwait(false);
            if (release != null) return release;
            string? vesselId = !String.IsNullOrEmpty(entry.VesselId) ? entry.VesselId : mission?.VesselId;
            if (!String.IsNullOrEmpty(vesselId) && !String.IsNullOrEmpty(entry.BranchName))
            {
                List<Dock> docks = await _Queue.Database.Docks.EnumerateByVesselAsync(vesselId, token).ConfigureAwait(false);
                Dock? latest = null;
                foreach (Dock candidate in docks)
                {
                    if (!String.Equals(candidate.BranchName, entry.BranchName, StringComparison.Ordinal)) continue;
                    if (latest == null || candidate.CreatedUtc >= latest.CreatedUtc) latest = candidate;
                }

                if (latest != null) return latest;
            }

            if (mission == null || String.IsNullOrEmpty(mission.DockId)) return null;
            return await _Queue.Database.Docks.ReadAsync(mission.DockId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether the branch is on a Harbor that is not connected right now (the entry then waits for it).
        /// </summary>
        internal bool IsWaitingOnHarbor(Dock? dock)
        {
            if (dock == null || _Queue.DockHosts == null || !DockHostResolver.IsHarborDock(dock)) return false;
            return _Queue.DockHosts.Harbors == null || !_Queue.DockHosts.Harbors.IsConnected(dock.HarborId!);
        }

        /// <summary>
        /// Whether a Harbor host has disconnected (always false for the Admiral's own host).
        /// </summary>
        internal bool HarborGone(MergeQueueHost host)
        {
            if (!host.IsHarbor) return false;
            return _Queue.DockHosts?.Harbors == null || !_Queue.DockHosts.Harbors.IsConnected(host.HarborId!);
        }

        internal async Task<string> HarborWaitReasonAsync(MergeEntry entry, string harborId, string? repoPath, CancellationToken token)
        {
            string harborName = harborId;
            try
            {
                Harbor? harbor = await _Queue.Database.Harbors.ReadAsync(harborId, token).ConfigureAwait(false);
                if (harbor != null && !String.IsNullOrWhiteSpace(harbor.Name)) harborName = harbor.Name;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Queue.Logging.Debug(_Header + "could not read Harbor " + harborId + ": " + ex.Message);
            }

            return "Waiting for Harbor " + harborName + " to reconnect: branch " + entry.BranchName + " is in its repository "
                + (repoPath ?? "(unknown)") + ", and that Harbor is not connected. Start Harbor on that computer and connect it;"
                + " the queue will retry this entry on its next pass.";
        }

        /// <summary>
        /// Leave an entry Queued while the Harbor holding its branch is away, recording why on the entry. Logged and
        /// stored only when the reason changes, so a long outage does not log on every pass.
        /// </summary>
        internal async Task WaitForHarborAsync(MergeEntry entry, string reason, CancellationToken token)
        {
            if (entry.Status == MergeStatusEnum.Queued && String.Equals(entry.TestOutput, reason, StringComparison.Ordinal)) return;

            _Queue.Logging.Info(_Header + "entry " + entry.Id + " stays queued: " + reason);
            entry.Status = MergeStatusEnum.Queued;
            entry.TestOutput = reason;
            entry.TestExitCode = null;
            entry.TestStartedUtc = null;
            entry.CompletedUtc = null;
            if (!await _Queue.Database.MergeEntries.TryUpdateIfUnchangedAsync(entry, entry.LastUpdateUtc, token).ConfigureAwait(false)) return;
        }

        internal IGitService HostGit(MergeQueueHost host)
        {
            return host.Commands == null ? new GitService(_Queue.Logging) : new GitService(_Queue.Logging, host.Commands);
        }

        internal async Task<string?> GetRepoPathAsync(MergeEntry entry, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(entry.VesselId))
            {
                Vessel? vessel = !String.IsNullOrEmpty(entry.TenantId)
                    ? await _Queue.Database.Vessels.ReadAsync(entry.TenantId, entry.VesselId, token).ConfigureAwait(false)
                    : await _Queue.Database.Vessels.ReadAsync(entry.VesselId, token).ConfigureAwait(false);
                if (vessel == null)
                {
                    _Queue.Logging.Warn(_Header + "vessel not found for vessel ID " + entry.VesselId);
                    return null;
                }
                if (!String.IsNullOrEmpty(vessel.LocalPath))
                    return vessel.LocalPath;

                // Fallback to default path, same as DockService
                string defaultPath = Path.Combine(_Queue.Settings.ReposDirectory, vessel.Name + ".git");
                _Queue.Logging.Warn(_Header + "vessel LocalPath is empty for vessel " + vessel.Name + ", falling back to default: " + defaultPath);
                return defaultPath;
            }
            return _Queue.Settings.ReposDirectory;
        }

        #endregion
    }
}
