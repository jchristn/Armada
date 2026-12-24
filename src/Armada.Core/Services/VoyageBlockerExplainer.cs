namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// Why a voyage is not finished (R17-6.2): computes one blocker per unfinished stage from current state (mission
    /// statuses, the assignment blocker each Pending stage would get, open waits, the merge queue, stage budgets and the
    /// captains of running stages). It reads; it never acts. Thread safe.
    /// </summary>
    public sealed class VoyageBlockerExplainer
    {
        #region Public-Members

        /// <summary>
        /// The DetailCode of an AwaitingAnswer stage that is a review waiting for the decision of a dispute over one of its findings.
        /// </summary>
        public const string DisputeDetail = "Dispute";

        #endregion

        #region Private-Members

        private const int _MaxReason = 300;
        private readonly DatabaseDriver _Database;
        private readonly IMissionService? _Missions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="missions">Mission service, which explains why a Pending stage waits; without it a Pending stage is reported as waiting for capacity.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public VoyageBlockerExplainer(DatabaseDriver database, IMissionService? missions)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Missions = missions;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Explain a voyage.
        /// </summary>
        /// <param name="voyage">The voyage, already read in the caller's scope.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report; a finished voyage has no blockers.</returns>
        /// <exception cref="ArgumentNullException">Thrown when voyage is null.</exception>
        public async Task<VoyageBlockerReport> ExplainAsync(Voyage voyage, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(voyage);
            DateTime now = DateTime.UtcNow;
            VoyageBlockerReport report = new VoyageBlockerReport { VoyageId = voyage.Id, VoyageStatus = voyage.Status, ComputedUtc = now };
            if (voyage.Status == VoyageStatusEnum.Complete || voyage.Status == VoyageStatusEnum.Failed || voyage.Status == VoyageStatusEnum.Cancelled)
            {
                report.Finished = true;
                report.Say(new ServerMessage(voyage.Status == VoyageStatusEnum.Complete ? ServerMessages.VoyageIsComplete
                    : voyage.Status == VoyageStatusEnum.Failed ? ServerMessages.VoyageIsFailed : ServerMessages.VoyageIsCancelled));
                return report;
            }

            List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false);
            Dictionary<string, Mission> byId = missions.ToDictionary(m => m.Id, StringComparer.Ordinal);
            Dictionary<string, MergeEntry> merges = await ReadMergeEntriesAsync(byId, token).ConfigureAwait(false);
            List<VoyageBlocker> blockers = new List<VoyageBlocker>();
            int unfinished = 0;
            foreach (Mission mission in missions)
            {
                if (mission.Status == MissionStatusEnum.Complete || mission.Status == MissionStatusEnum.Cancelled) continue;
                unfinished++;
                VoyageBlocker? blocker = await ExplainMissionAsync(mission, byId, merges, now, token).ConfigureAwait(false);
                if (blocker == null)
                {
                    report.RunningMissions++;
                    continue;
                }
                blocker.Actions = VoyageBlockerRules.ActionsFor(blocker.Reason, mission, blocker.DetailCode).Take(VoyageBlocker.MaxActions).ToList();
                blockers.Add(blocker);
            }

            if (blockers.Count == 0 && report.RunningMissions == 0)
            {
                // The tested last resort: an open voyage that no stage explains.
                blockers.Add(new VoyageBlocker
                {
                    Reason = VoyageBlockerReasonEnum.Unknown,
                    SinceUtc = voyage.LastUpdateUtc
                }.Say(new ServerMessage(missions.Count == 0 ? ServerMessages.VoyageNoStages : ServerMessages.VoyageCloses)));
            }

            List<VoyageBlocker> ordered = VoyageBlockerRules.Order(blockers);
            report.BlockerCount = ordered.Count;
            report.Blockers = ordered.Take(VoyageBlockerReport.MaxListed).ToList();
            if (report.Blockers.Count > 0)
            {
                report.MainReason = report.Blockers[0].Reason;
                report.Summary = report.Blockers[0].Summary;
                report.SummaryKey = report.Blockers[0].SummaryKey;
                report.SummaryParams = report.Blockers[0].SummaryParams;
            }
            else
            {
                report.Say(report.RunningMissions == 1 ? new ServerMessage(ServerMessages.VoyageOneRuns)
                    : new ServerMessage(ServerMessages.VoyageRuns, "count", report.RunningMissions.ToString(CultureInfo.InvariantCulture)));
            }

            return report;
        }

        #endregion

        #region Private-Methods

        private async Task<Dictionary<string, MergeEntry>> ReadMergeEntriesAsync(Dictionary<string, Mission> byId, CancellationToken token)
        {
            Dictionary<string, MergeEntry> result = new Dictionary<string, MergeEntry>(StringComparer.Ordinal);
            if (!byId.Values.Any(m => m.Status == MissionStatusEnum.WorkProduced || m.Status == MissionStatusEnum.PullRequestOpen)) return result;
            foreach (MergeStatusEnum status in new[] { MergeStatusEnum.Queued, MergeStatusEnum.Testing, MergeStatusEnum.Passed, MergeStatusEnum.Failed })
            {
                foreach (MergeEntry entry in await _Database.MergeEntries.EnumerateByStatusAsync(status, token).ConfigureAwait(false))
                {
                    if (String.IsNullOrEmpty(entry.MissionId) || !byId.ContainsKey(entry.MissionId)) continue;
                    if (!result.TryGetValue(entry.MissionId, out MergeEntry? known) || entry.CreatedUtc > known.CreatedUtc) result[entry.MissionId] = entry;
                }
            }
            return result;
        }

        private async Task<VoyageBlocker?> ExplainMissionAsync(Mission mission, Dictionary<string, Mission> byId, Dictionary<string, MergeEntry> merges, DateTime now, CancellationToken token)
        {
            VoyageBlocker blocker = new VoyageBlocker
            {
                MissionId = mission.Id,
                MissionTitle = mission.Title,
                EmployeeName = mission.EmployeeName,
                MissionStatus = mission.Status,
                CaptainId = mission.CaptainId,
                SinceUtc = mission.LastUpdateUtc
            };
            string stage = mission.Title;
            switch (mission.Status)
            {
                case MissionStatusEnum.Pending:
                    return await ExplainPendingAsync(mission, blocker, stage, byId, token).ConfigureAwait(false);

                case MissionStatusEnum.Assigned:
                case MissionStatusEnum.InProgress:
                case MissionStatusEnum.Testing:
                case MissionStatusEnum.Verifying:
                    return await ExplainRunningAsync(mission, blocker, stage, now, token).ConfigureAwait(false);

                case MissionStatusEnum.WorkProduced:
                case MissionStatusEnum.PullRequestOpen:
                    if (merges.TryGetValue(mission.Id, out MergeEntry? entry))
                    {
                        blocker.Reason = VoyageBlockerRules.ForMergeEntry(entry.Status);
                        blocker.DetailCode = entry.Status.ToString();
                        blocker.SinceUtc = blocker.Reason == VoyageBlockerReasonEnum.LandingInProgress ? (entry.TestStartedUtc ?? entry.LastUpdateUtc) : entry.CreatedUtc;
                        return blocker.Say(entry.Status == MergeStatusEnum.Testing ? new ServerMessage(ServerMessages.StageTesting, "stage", stage)
                            : blocker.Reason == VoyageBlockerReasonEnum.LandingInProgress ? new ServerMessage(ServerMessages.StageMerging, "stage", stage)
                            : blocker.Reason != VoyageBlockerReasonEnum.LandingFailed ? new ServerMessage(ServerMessages.StageMergeQueued, "stage", stage)
                            : entry.TestExitCode.HasValue ? new ServerMessage(ServerMessages.StageMergeTestsFailed, "stage", stage, "code", entry.TestExitCode.Value.ToString(CultureInfo.InvariantCulture))
                            : new ServerMessage(ServerMessages.StageMergeFailed, "stage", stage));
                    }
                    blocker.Reason = VoyageBlockerReasonEnum.AwaitingLanding;
                    if (mission.Status == MissionStatusEnum.WorkProduced && EffectiveLanding.IsHeld(mission))
                    {
                        blocker.DetailCode = "LandingHeld";
                        return blocker.Say(new ServerMessage(ServerMessages.StageLandingHeld, "stage", stage));
                    }
                    return blocker.Say(mission.Status != MissionStatusEnum.PullRequestOpen ? new ServerMessage(ServerMessages.StageWaitsToLand, "stage", stage)
                        : String.IsNullOrEmpty(mission.PrUrl) ? new ServerMessage(ServerMessages.StagePullRequest, "stage", stage)
                        : new ServerMessage(ServerMessages.StagePullRequestUrl, "stage", stage, "url", mission.PrUrl));

                case MissionStatusEnum.Review:
                    blocker.Reason = VoyageBlockerReasonEnum.HeldForReview;
                    blocker.SinceUtc = mission.ReviewRequestedUtc ?? mission.LastUpdateUtc;
                    blocker.EstimatedClearUtc = mission.ReviewDeadlineUtc;
                    return blocker.Say(!mission.ReviewDeadlineUtc.HasValue ? new ServerMessage(ServerMessages.StageInReview, "stage", stage)
                        : new ServerMessage(ServerMessages.StageInReviewUntil, "stage", stage, "time", mission.ReviewDeadlineUtc.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)));

                case MissionStatusEnum.WaitingForApproval:
                    blocker.Reason = VoyageBlockerReasonEnum.WaitingForApproval;
                    return blocker.Say(new ServerMessage(ServerMessages.StageWaitsForPrompt, "stage", stage));

                case MissionStatusEnum.AwaitingAnswer:
                    blocker.Reason = VoyageBlockerReasonEnum.AwaitingAnswer;
                    MissionWait? wait = await _Database.MissionWaits.ReadAsync(mission.Id, token).ConfigureAwait(false);
                    if (DisputeWaits.IsDispute(wait))
                    {
                        // A review whose blocking finding is in dispute: the decision of a manager or a person starts it again.
                        blocker.DetailCode = DisputeDetail;
                        blocker.SinceUtc = wait!.SinceUtc;
                        return blocker.Say(new ServerMessage(ServerMessages.StageWaitsForDispute, "stage", stage, "finding", wait.ReferenceId!));
                    }
                    return blocker.Say(new ServerMessage(ServerMessages.StageWaitsForAnswer, "stage", stage));

                case MissionStatusEnum.AwaitingAmendment:
                    blocker.Reason = VoyageBlockerReasonEnum.AwaitingAmendment;
                    return blocker.Say(new ServerMessage(ServerMessages.StageWaitsForPlan, "stage", stage));

                case MissionStatusEnum.LandingFailed:
                    blocker.Reason = VoyageBlockerReasonEnum.LandingFailed;
                    return blocker.Say(Because(ServerMessages.StageLandingFailed, ServerMessages.StageLandingFailedWhy, stage, mission.FailureReason));

                case MissionStatusEnum.Blocked:
                    if (mission.FailureKind == MissionFailureKindEnum.MaxRuntimeExceeded)
                    {
                        blocker.Reason = VoyageBlockerReasonEnum.OverBudget;
                        blocker.DetailCode = MissionFailureKindEnum.MaxRuntimeExceeded.ToString();
                        return blocker.Say(mission.StageBudgetMinutes.HasValue
                            ? new ServerMessage(ServerMessages.StageBudgetSpent, "stage", stage, "minutes", mission.StageBudgetMinutes.Value.ToString(CultureInfo.InvariantCulture))
                            : new ServerMessage(ServerMessages.StageBudgetSpentNoLimit, "stage", stage));
                    }
                    blocker.Reason = VoyageBlockerReasonEnum.PausedForPerson;
                    blocker.DetailCode = mission.FailureKind?.ToString();
                    return blocker.Say(Because(ServerMessages.StageBlocked, ServerMessages.StageBlockedWhy, stage, mission.FailureReason));

                case MissionStatusEnum.Failed:
                    blocker.Reason = VoyageBlockerReasonEnum.PausedForPerson;
                    blocker.DetailCode = mission.FailureKind?.ToString();
                    return blocker.Say(Because(ServerMessages.StageFailed, ServerMessages.StageFailedWhy, stage, mission.FailureReason));

                default:
                    blocker.Reason = VoyageBlockerReasonEnum.Unknown;
                    return blocker.Say(new ServerMessage(ServerMessages.StageUnexplained, "stage", stage, "status", mission.Status.ToString()));
            }
        }

        private async Task<VoyageBlocker> ExplainPendingAsync(Mission mission, VoyageBlocker blocker, string stage, Dictionary<string, Mission> byId, CancellationToken token)
        {
            MissionAssignmentBlocker? assignment = _Missions == null ? null : await _Missions.GetAssignmentBlockerAsync(mission, token).ConfigureAwait(false);
            List<MissionWaitInterval> waits = await _Database.MissionWaitIntervals.EnumerateByMissionAsync(mission.Id, mission.TenantId, token).ConfigureAwait(false);
            DateTime? openSince = waits.Where(w => w.EndedUtc == null).Select(w => (DateTime?)w.StartedUtc).Min();
            blocker.SinceUtc = openSince ?? mission.ReadyUtc ?? mission.CreatedUtc;
            if (assignment == null)
            {
                blocker.Reason = VoyageBlockerReasonEnum.WaitingForCapacity;
                return blocker.Say(new ServerMessage(ServerMessages.StageReady, "stage", stage));
            }

            blocker.Reason = VoyageBlockerRules.ForAssignment(assignment.Reason);
            blocker.DetailCode = assignment.Reason.ToString();
            blocker.EstimatedClearUtc = assignment.UntilUtc ?? assignment.SelectionNextReconsiderUtc;
            string? why = assignment.Summary;
            switch (blocker.Reason)
            {
                case VoyageBlockerReasonEnum.WaitingOnDependency:
                    string? upstreamId = assignment.DependsOnMissionId ?? mission.DependsOnMissionId ?? mission.ParentMissionId;
                    return blocker.Say(upstreamId != null && byId.TryGetValue(upstreamId, out Mission? upstream)
                        ? new ServerMessage(ServerMessages.StageAfterStage, "stage", stage, "upstream", upstream.Title)
                        : Because(ServerMessages.StageAfterEarlier, ServerMessages.StageAfterEarlierWhy, stage, why));
                case VoyageBlockerReasonEnum.NoEligibleCaptain:
                    return blocker.Say(Because(ServerMessages.StageNoCaptain, ServerMessages.StageNoCaptainWhy, stage, why));
                case VoyageBlockerReasonEnum.Frozen:
                    return blocker.Say(Because(ServerMessages.StageFrozen, ServerMessages.StageFrozenWhy, stage, why));
                case VoyageBlockerReasonEnum.BackingOff:
                    return blocker.Say(Because(ServerMessages.StageBacksOff, ServerMessages.StageBacksOffWhy, stage, why));
                case VoyageBlockerReasonEnum.PausedForPerson:
                    return blocker.Say(Because(ServerMessages.StageNeedsPerson, ServerMessages.StageNeedsPersonWhy, stage, why));
                default:
                    return blocker.Say(Because(ServerMessages.StageWaitsForCapacity, ServerMessages.StageWaitsForCapacityWhy, stage, why));
            }
        }

        private async Task<VoyageBlocker?> ExplainRunningAsync(Mission mission, VoyageBlocker blocker, string stage, DateTime now, CancellationToken token)
        {
            bool needsCaptain = mission.Status == MissionStatusEnum.Assigned || mission.Status == MissionStatusEnum.InProgress;
            if (!String.IsNullOrEmpty(mission.CaptainId) || needsCaptain)
            {
                Captain? captain = String.IsNullOrEmpty(mission.CaptainId) ? null : await _Database.Captains.ReadAsync(mission.CaptainId!, token).ConfigureAwait(false);
                if (captain == null || captain.State == CaptainStateEnum.Stalled || captain.State == CaptainStateEnum.Stopping
                    || captain.State == CaptainStateEnum.Quarantined || captain.State == CaptainStateEnum.Idle)
                {
                    blocker.Reason = VoyageBlockerReasonEnum.RecoveryPending;
                    blocker.DetailCode = captain == null ? "CaptainMissing" : captain.State.ToString();
                    blocker.SinceUtc = captain?.LastUpdateUtc ?? mission.LastUpdateUtc;
                    return blocker.Say(new ServerMessage(captain == null ? ServerMessages.StageLostCaptain : ServerMessages.StageCaptainStopped, "stage", stage));
                }
            }

            if (mission.StageBudgetMinutes.HasValue)
            {
                TimeSpan budget = TimeSpan.FromMinutes(mission.StageBudgetMinutes.Value);
                TimeSpan elapsed = mission.StageElapsed(now);
                if (elapsed >= budget)
                {
                    blocker.Reason = VoyageBlockerReasonEnum.OverBudget;
                    blocker.SinceUtc = now - (elapsed - budget);
                    return blocker.Say(new ServerMessage(ServerMessages.StagePastBudget, "stage", stage, "minutes", mission.StageBudgetMinutes.Value.ToString(CultureInfo.InvariantCulture),
                        "elapsed", StageSpeedService.Describe((long)elapsed.TotalMilliseconds)));
                }
            }

            return null;
        }

        // Stored text is quoted as it was written, in the language it was written in.
        private static ServerMessage Because(string key, string keyWithReason, string stage, string? reason)
        {
            if (String.IsNullOrWhiteSpace(reason)) return new ServerMessage(key, "stage", stage);
            string text = reason.Trim();
            if (text.Length > _MaxReason) text = text.Substring(0, _MaxReason) + "...";
            return new ServerMessage(keyWithReason, "stage", stage, "reason", text.TrimEnd('.'));
        }

        #endregion
    }
}
