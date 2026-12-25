namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// The one rule for when a voyage is finished, shared by the background voyage check and the completion path so the
    /// two can never disagree.
    /// </summary>
    public static class VoyageSettlement
    {
        /// <summary>
        /// Decide whether a voyage's missions have settled and, if so, its terminal status. A voyage is still running
        /// while any mission is Pending, Blocked, Assigned, InProgress, Testing, Review or PullRequestOpen, while a WorkProduced
        /// mission is still being completed (its handoff, rework or landing is being decided), or while a WorkProduced
        /// mission still has an unsettled merge-queue entry, or while a WorkProduced mission's landing waits for its approvers
        /// (held, proposed for its current run, and neither allowed nor denied; a held landing with landing mode None is never
        /// proposed and does not wait). A settled voyage is Failed when any mission is Failed or
        /// LandingFailed. It is Cancelled when every mission is Cancelled. It is Failed when any mission is Cancelled
        /// and no mission is Complete. It is Complete when at least one mission is Complete, and when the settled
        /// missions are only WorkProduced.
        /// </summary>
        /// <param name="missions">The voyage's missions.</param>
        /// <param name="isCompletionInFlight">Whether a WorkProduced mission's completion is still running, or null.</param>
        /// <param name="activeMergeEntryMissionIds">Reads the IDs of missions with unsettled merge-queue entries; called only when needed.</param>
        /// <param name="isLandingDenied">Whether a person denied a held mission's landing (<see cref="HeldLandingDenials"/>), or null
        /// when nothing can tell; then a held landing keeps waiting.</param>
        /// <returns>The terminal status, or null while the voyage is still running (or has no missions).</returns>
        /// <exception cref="ArgumentNullException">Thrown when missions or activeMergeEntryMissionIds is null.</exception>
        public static async Task<VoyageStatusEnum?> DecideAsync(
            IReadOnlyList<Mission> missions,
            Func<string, bool>? isCompletionInFlight,
            Func<Task<HashSet<string>>> activeMergeEntryMissionIds,
            Func<Mission, Task<bool>>? isLandingDenied = null)
        {
            if (missions == null) throw new ArgumentNullException(nameof(missions));
            if (activeMergeEntryMissionIds == null) throw new ArgumentNullException(nameof(activeMergeEntryMissionIds));
            if (missions.Count == 0) return null;

            bool anyActive = missions.Any(m =>
                m.Status == MissionStatusEnum.Pending ||
                m.Status == MissionStatusEnum.Blocked ||
                MissionStateMachine.IsWaiting(m.Status) ||
                m.Status == MissionStatusEnum.Assigned ||
                m.Status == MissionStatusEnum.InProgress ||
                m.Status == MissionStatusEnum.Testing ||
                m.Status == MissionStatusEnum.Review ||
                m.Status == MissionStatusEnum.PullRequestOpen ||
                (m.Status == MissionStatusEnum.WorkProduced && isCompletionInFlight != null && isCompletionInFlight(m.Id)));
            if (anyActive) return null;

            // WorkProduced counts as done here: an intermediate pipeline stage that already handed off.
            bool allDone = missions.All(m =>
                m.Status == MissionStatusEnum.Complete ||
                m.Status == MissionStatusEnum.Failed ||
                m.Status == MissionStatusEnum.Cancelled ||
                m.Status == MissionStatusEnum.LandingFailed ||
                m.Status == MissionStatusEnum.WorkProduced);
            if (!allDone) return null;

            // A WorkProduced mission still waiting in the merge queue has not landed yet (F14).
            if (missions.Any(m => m.Status == MissionStatusEnum.WorkProduced))
            {
                HashSet<string> queued = await activeMergeEntryMissionIds().ConfigureAwait(false);
                if (missions.Any(m => m.Status == MissionStatusEnum.WorkProduced && queued.Contains(m.Id))) return null;

                // A WorkProduced mission whose landing waits for its approvers has not landed either.
                foreach (Mission held in missions.Where(m => m.Status == MissionStatusEnum.WorkProduced && WaitsForApprovers(m)))
                {
                    if (isLandingDenied == null || !await isLandingDenied(held).ConfigureAwait(false)) return null;
                }
            }

            bool anyFailed = missions.Any(m => m.Status == MissionStatusEnum.Failed || m.Status == MissionStatusEnum.LandingFailed);
            if (anyFailed) return VoyageStatusEnum.Failed;

            if (missions.All(m => m.Status == MissionStatusEnum.Cancelled)) return VoyageStatusEnum.Cancelled;

            if (missions.Any(m => m.Status == MissionStatusEnum.Cancelled) &&
                !missions.Any(m => m.Status == MissionStatusEnum.Complete))
            {
                return VoyageStatusEnum.Failed;
            }

            return VoyageStatusEnum.Complete;
        }

        /// <summary>
        /// Whether a mission's landing waits for its approvers: held, and proposed for the run it is in.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <returns>True while the proposal of its current run waits.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static bool WaitsForApprovers(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (!EffectiveLanding.IsHeld(mission) || !mission.LandingProposedUtc.HasValue) return false;
            return !mission.StartedUtc.HasValue || mission.LandingProposedUtc.Value >= mission.StartedUtc.Value;
        }

        /// <summary>
        /// Record a voyage's terminal status and, for a completed voyage, settle its intermediate pipeline stages. A
        /// voyage that changes to Complete also records one <c>voyage.completed</c> event in the voyage owner's scope;
        /// settling a voyage that is already Complete does not record it again.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="voyage">The voyage.</param>
        /// <param name="status">Terminal status from <see cref="DecideAsync"/>.</param>
        /// <param name="missions">The voyage's missions.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="blackBox">Black box capture, or null. A Failed voyage is recorded with its roll-up and the mission
        /// at the root of the cascade (the earliest failed mission).</param>
        /// <param name="logging">Logging module, or null. A <c>voyage.completed</c> event that cannot be stored is logged
        /// here as a warning; the voyage's status stays saved either way.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database, voyage or missions is null.</exception>
        public static async Task ApplyAsync(DatabaseDriver database, Voyage voyage, VoyageStatusEnum status, List<Mission> missions, CancellationToken token = default, IBlackBoxCapture? blackBox = null, LoggingModule? logging = null)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (voyage == null) throw new ArgumentNullException(nameof(voyage));
            if (missions == null) throw new ArgumentNullException(nameof(missions));

            VoyageStatusEnum statusBefore = voyage.Status;

            // The stages settle before the voyage is saved Complete, so that nobody who reads a Complete voyage (a client,
            // the voyage.completed event) finds its stages still WorkProduced, without their completion time.
            if (status == VoyageStatusEnum.Complete) await PipelineStageSettler.SettleAsync(database, missions, token).ConfigureAwait(false);
            voyage.Status = status;
            voyage.CompletedUtc = DateTime.UtcNow;
            voyage.LastUpdateUtc = DateTime.UtcNow;
            await database.Voyages.UpdateAsync(voyage, token).ConfigureAwait(false);
            if (status == VoyageStatusEnum.Complete && statusBefore != VoyageStatusEnum.Complete)
                await RecordCompletedEventAsync(database, voyage, logging, token).ConfigureAwait(false);

            if (status == VoyageStatusEnum.Failed && blackBox != null)
            {
                List<Mission> failed = missions
                    .Where(m => m.Status == MissionStatusEnum.Failed || m.Status == MissionStatusEnum.LandingFailed)
                    .OrderBy(m => m.CompletedUtc ?? m.LastUpdateUtc)
                    .ThenBy(m => m.Id, StringComparer.Ordinal)
                    .ToList();
                Mission? root = failed.FirstOrDefault();
                string reason = root != null
                    ? failed.Count + " of " + missions.Count + " mission(s) failed; the first was " + root.Id + " (" + root.Status + "): " + root.FailureReason
                    : "The voyage settled as Failed.";
                await blackBox.RecordVoyageFailureAsync(voyage, statusBefore, BlackBoxStepEnum.SettlementFailed, reason, context =>
                {
                    context.RootMissionId = root?.Id;
                    context.SettlementRule = "No mission is active and at least one mission ended Failed or LandingFailed.";
                }, token).ConfigureAwait(false);
            }
        }

        private static async Task RecordCompletedEventAsync(DatabaseDriver database, Voyage voyage, LoggingModule? logging, CancellationToken token)
        {
            ArmadaEvent evt = new ArmadaEvent("voyage.completed", "Voyage " + voyage.Id + " completed")
            {
                TenantId = voyage.TenantId,
                UserId = voyage.UserId,
                EntityType = "voyage",
                EntityId = voyage.Id,
                VoyageId = voyage.Id
            };

            try
            {
                await database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                logging?.Warn("[VoyageSettlement] could not record voyage.completed for voyage " + voyage.Id + ": " + ex.Message);
            }
        }
    }
}
