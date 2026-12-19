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

    /// <summary>
    /// Why a voyage is not finished (R17-6.2): computes one blocker per unfinished stage from current state (mission
    /// statuses, the assignment blocker each Pending stage would get, open waits, the merge queue, stage budgets and the
    /// captains of running stages). It reads; it never acts. Thread safe.
    /// </summary>
    public sealed class VoyageBlockerExplainer
    {
        #region Private-Members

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
                report.Summary = "The voyage is finished (" + voyage.Status + ").";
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
                blocker.Actions = VoyageBlockerRules.ActionsFor(blocker.Reason, mission).Take(VoyageBlocker.MaxActions).ToList();
                blockers.Add(blocker);
            }

            if (blockers.Count == 0 && report.RunningMissions == 0)
            {
                // The tested last resort: an open voyage that no stage explains.
                blockers.Add(new VoyageBlocker
                {
                    Reason = VoyageBlockerReasonEnum.Unknown,
                    SinceUtc = voyage.LastUpdateUtc,
                    Summary = missions.Count == 0
                        ? "The voyage has no stages, so nothing will finish it; add a mission or cancel it."
                        : "Every stage has finished; the voyage closes on the next dispatch pass."
                });
            }

            List<VoyageBlocker> ordered = VoyageBlockerRules.Order(blockers);
            report.BlockerCount = ordered.Count;
            report.Blockers = ordered.Take(VoyageBlockerReport.MaxListed).ToList();
            if (report.Blockers.Count > 0)
            {
                report.MainReason = report.Blockers[0].Reason;
                report.Summary = report.Blockers[0].Summary;
            }
            else
            {
                report.Summary = "Nothing blocks the voyage: " + report.RunningMissions + (report.RunningMissions == 1 ? " stage is" : " stages are") + " running.";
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
            string stage = "Stage \"" + mission.Title + "\"";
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
                        blocker.Summary = blocker.Reason == VoyageBlockerReasonEnum.LandingInProgress
                            ? stage + " is landing: the merge queue is " + (entry.Status == MergeStatusEnum.Testing ? "testing" : "merging") + " its work."
                            : blocker.Reason == VoyageBlockerReasonEnum.LandingFailed
                                ? stage + " could not land: its merge queue entry failed" + (entry.TestExitCode.HasValue ? " (tests exited " + entry.TestExitCode.Value.ToString(CultureInfo.InvariantCulture) + ")" : "") + "."
                                : stage + " is waiting in the merge queue to land.";
                        return blocker;
                    }
                    blocker.Reason = VoyageBlockerReasonEnum.AwaitingLanding;
                    if (mission.Status == MissionStatusEnum.WorkProduced && EffectiveLanding.IsHeld(mission))
                    {
                        blocker.DetailCode = "LandingHeld";
                        blocker.Summary = stage + " produced work that waits for someone to allow its landing, because the employee that asked for it may not land it.";
                        return blocker;
                    }
                    blocker.Summary = mission.Status == MissionStatusEnum.PullRequestOpen
                        ? stage + " is waiting for its pull request to merge" + (String.IsNullOrEmpty(mission.PrUrl) ? "." : " (" + mission.PrUrl + ").")
                        : stage + " produced work that is waiting to land.";
                    return blocker;

                case MissionStatusEnum.Review:
                    blocker.Reason = VoyageBlockerReasonEnum.HeldForReview;
                    blocker.SinceUtc = mission.ReviewRequestedUtc ?? mission.LastUpdateUtc;
                    blocker.EstimatedClearUtc = mission.ReviewDeadlineUtc;
                    blocker.Summary = stage + " is held for review" + (mission.ReviewDeadlineUtc.HasValue
                        ? "; its default answer applies at " + mission.ReviewDeadlineUtc.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC."
                        : " and waits for a person to approve or deny it.");
                    return blocker;

                case MissionStatusEnum.WaitingForApproval:
                    blocker.Reason = VoyageBlockerReasonEnum.WaitingForApproval;
                    blocker.Summary = stage + " waits for a person to answer a command prompt. Its work is kept, and the answer in Needs You starts it again.";
                    return blocker;

                case MissionStatusEnum.AwaitingAnswer:
                    blocker.Reason = VoyageBlockerReasonEnum.AwaitingAnswer;
                    blocker.Summary = stage + " waits for the answer to a question it raised. Its work is kept, and the answer starts it again.";
                    return blocker;

                case MissionStatusEnum.AwaitingAmendment:
                    blocker.Reason = VoyageBlockerReasonEnum.AwaitingAmendment;
                    blocker.Summary = stage + " waits for a change to the plan. Its work is kept, and the change, or its refusal, starts it again.";
                    return blocker;

                case MissionStatusEnum.LandingFailed:
                    blocker.Reason = VoyageBlockerReasonEnum.LandingFailed;
                    blocker.Summary = stage + " could not land" + Reason(mission.FailureReason);
                    return blocker;

                case MissionStatusEnum.Blocked:
                    if (mission.FailureKind == MissionFailureKindEnum.MaxRuntimeExceeded)
                    {
                        blocker.Reason = VoyageBlockerReasonEnum.OverBudget;
                        blocker.DetailCode = MissionFailureKindEnum.MaxRuntimeExceeded.ToString();
                        blocker.Summary = stage + " used its time budget" + (mission.StageBudgetMinutes.HasValue ? " of " + mission.StageBudgetMinutes.Value.ToString(CultureInfo.InvariantCulture) + " min" : "")
                            + " and no other captain can take it; it waits for you to extend the budget, choose a captain, or cancel.";
                        return blocker;
                    }
                    blocker.Reason = VoyageBlockerReasonEnum.PausedForPerson;
                    blocker.DetailCode = mission.FailureKind?.ToString();
                    blocker.Summary = stage + " is blocked and needs a person" + Reason(mission.FailureReason);
                    return blocker;

                case MissionStatusEnum.Failed:
                    blocker.Reason = VoyageBlockerReasonEnum.PausedForPerson;
                    blocker.DetailCode = mission.FailureKind?.ToString();
                    blocker.Summary = stage + " failed and needs a person to restart it or cancel the voyage" + Reason(mission.FailureReason);
                    return blocker;

                default:
                    blocker.Reason = VoyageBlockerReasonEnum.Unknown;
                    blocker.Summary = stage + " is " + mission.Status + ", which no rule explains.";
                    return blocker;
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
                blocker.Summary = stage + " is ready and starts on the next dispatch pass.";
                return blocker;
            }

            blocker.Reason = VoyageBlockerRules.ForAssignment(assignment.Reason);
            blocker.DetailCode = assignment.Reason.ToString();
            blocker.EstimatedClearUtc = assignment.UntilUtc ?? assignment.SelectionNextReconsiderUtc;
            string detail = String.IsNullOrWhiteSpace(assignment.Summary) ? "" : ": " + assignment.Summary.Trim().TrimEnd('.') + ".";
            switch (blocker.Reason)
            {
                case VoyageBlockerReasonEnum.WaitingOnDependency:
                    string? upstreamId = assignment.DependsOnMissionId ?? mission.DependsOnMissionId ?? mission.ParentMissionId;
                    blocker.Summary = upstreamId != null && byId.TryGetValue(upstreamId, out Mission? upstream)
                        ? stage + " is waiting for stage \"" + upstream.Title + "\" to finish."
                        : stage + " is waiting for an earlier stage" + detail;
                    if (!blocker.Summary.EndsWith(".", StringComparison.Ordinal)) blocker.Summary += ".";
                    break;
                case VoyageBlockerReasonEnum.NoEligibleCaptain:
                    blocker.Summary = stage + " has no captain that can take it" + detail;
                    break;
                case VoyageBlockerReasonEnum.BackingOff:
                    blocker.Summary = stage + " is backing off after failed launches" + detail;
                    break;
                case VoyageBlockerReasonEnum.PausedForPerson:
                    blocker.Summary = stage + " needs a person" + detail;
                    break;
                default:
                    blocker.Summary = stage + " is waiting for capacity" + detail;
                    break;
            }
            return blocker;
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
                    blocker.Summary = stage + (captain == null
                        ? " lost its captain; recovery requeues it."
                        : " has a captain that is " + captain.State.ToString().ToLowerInvariant() + "; recovery relaunches or reroutes it.");
                    return blocker;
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
                    blocker.Summary = stage + " is past its " + mission.StageBudgetMinutes.Value.ToString(CultureInfo.InvariantCulture) + " min budget and still running ("
                        + StageSpeedService.Describe((long)elapsed.TotalMilliseconds) + " so far).";
                    return blocker;
                }
            }

            return null;
        }

        private static string Reason(string? failureReason)
        {
            if (String.IsNullOrWhiteSpace(failureReason)) return ".";
            string text = failureReason.Trim();
            if (text.Length > 300) text = text.Substring(0, 300) + "...";
            return ": " + text.TrimEnd('.') + ".";
        }

        #endregion
    }
}
