namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// The Admiral health phases that recover work after a restart or a lost host: overdue reviews, lost landing
    /// handoffs, pull request reconciliation, orphaned missions and docks, halted voyages, stalled captains and
    /// quarantines. Split from AdmiralService (R17-3.2).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class AdmiralRecoveryPhases
    {
        #region Private-Members

        // Not "mission.landing...": the black box counts those events as landing attempts.
        private const string _RestingEventType = "mission.resting";

        private readonly string _Header = "[AdmiralRecoveryPhases] ";
        private readonly AdmiralService _Admiral;
        private readonly ICaptainService _Captains;
        private readonly DatabaseDriver _Database;
        private readonly IDockService _Docks;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<int, int> _ExitsInProgress;
        private readonly ILandingHost? _Landing;
        private readonly LoggingModule _Logging;
        private readonly IMissionService _Missions;
        private readonly IAgentProcessMonitor? _Processes;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> _ResumingMissions;
        private readonly ArmadaSettings _Settings;
        private readonly VoyageCreationService _VoyageCreation;
        private string? _LastPullRequestMissionId = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal AdmiralRecoveryPhases(AdmiralService admiral)
        {
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Captains = admiral.Captains;
            _Database = admiral.Database;
            _Docks = admiral.Docks;
            _ExitsInProgress = admiral.ExitsInProgress;
            _Landing = admiral.Landing;
            _Logging = admiral.Logging;
            _Missions = admiral.Missions;
            _Processes = admiral.Processes;
            _ResumingMissions = admiral.ResumingMissions;
            _Settings = admiral.Settings;
            _VoyageCreation = admiral.VoyageCreation;
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Release the captain held by a mission whose review has awaited action past the configured
        /// timeout. The mission stays in Review and its dock is preserved for the reviewer; only the
        /// scarce captain is freed so a forgotten review cannot pin capacity forever. Fires once per
        /// overdue mission (the deadline is cleared after handling).
        /// </summary>
        internal async Task RecoverOverdueReviewsAsync(CancellationToken token)
        {
            try
            {
                List<Mission> reviews = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Review, token).ConfigureAwait(false);
                DateTime now = DateTime.UtcNow;

                foreach (Mission listed in reviews)
                {
                    if (!listed.ReviewDeadlineUtc.HasValue || listed.ReviewDeadlineUtc.Value > now) continue;
                    // An approval handled before this one can take minutes, and the reviewer may have answered meanwhile.
                    Mission? mission = await _Database.Missions.ReadAsync(listed.Id, token).ConfigureAwait(false);
                    if (mission == null || mission.Status != MissionStatusEnum.Review) continue;
                    if (!mission.ReviewDeadlineUtc.HasValue || mission.ReviewDeadlineUtc.Value > now) continue;

                    Voyage? approvalVoyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
                    RunApprovalOptions? options = approvalVoyage?.ApprovalOptions;
                    if (options == null && _Settings.ReviewTimeoutMinutes <= 0) continue;
                    if (options != null && mission.RequiresReview)
                    {
                        // Re-read through the review service so a human decision that already won is preserved.
                        try
                        {
                            string comment = "Approval timer expired; applied run default: " + options.TimeoutDecision + ".";
                            if (options.TimeoutDecision == ApprovalTimeoutDecisionEnum.Approve)
                                await _Missions.ApproveReviewAsync(mission.Id, null, comment, token: token).ConfigureAwait(false);
                            else
                                await _Missions.DenyReviewAsync(mission.Id, null, comment, ReviewDenyActionEnum.FailPipeline, token: token).ConfigureAwait(false);
                        }
                        catch (InvalidOperationException) { /* A concurrent reviewer already resolved it. */ }
                        continue;
                    }

                    // Clear the deadline first, so the watchdog fires once and never writes over a reviewer's decision; the
                    // mission remains in Review.
                    string? heldBy = mission.CaptainId;
                    mission.ReviewDeadlineUtc = null;
                    if (!await _Database.Missions.TryUpdateIfUnchangedAsync(mission, mission.LastUpdateUtc, new[] { MissionStatusEnum.Review }, token).ConfigureAwait(false)) continue;
                    _Logging.Warn(_Header + "review overdue for mission " + mission.Id +
                        " -- releasing held captain (mission and dock preserved for the reviewer)");

                    if (!String.IsNullOrEmpty(heldBy))
                    {
                        Captain? captain = await _Database.Captains.ReadAsync(heldBy, token).ConfigureAwait(false);
                        if (captain != null && captain.State == CaptainStateEnum.Working && captain.HoldsMission(mission.Id))
                        {
                            await _Captains.ReleaseAsync(captain.ForMission(mission), token).ConfigureAwait(false);
                        }
                    }

                    ArmadaMetrics.ReviewsOverdue.Add(1);

                    await _Admiral.EmitEventAsync("mission.review_overdue",
                        "Review overdue: " + mission.Title + " -- held captain released, awaiting reviewer",
                        entityType: "mission", entityId: mission.Id,
                        captainId: mission.CaptainId, missionId: mission.Id,
                        vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error recovering overdue reviews: " + ex.ToString());
            }
        }

        // A restart or an exception after WorkProduced was persisted can lose the landing callback. In merge queue mode the
        // mission's branch is enqueued again; in the other publishing modes its landing is run again. Either happens at
        // most MergeQueueRequeueLimit times (RS-9.1; counted from events so a restart does not reset it); after that, or
        // without a branch, it is flagged LandingFailed for the operator. Found in 1.7.0: an Admiral restarted while a
        // MergeAndPush Judge was fetching under the vessel lock left the mission WorkProduced, holding its voyage open.
        internal async Task FlagMissingLandingHandoffsAsync(DateTime utcNow, CancellationToken token)
        {
            List<Mission> produced = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.WorkProduced, token).ConfigureAwait(false);
            foreach (Mission mission in produced)
            {
                if (utcNow - mission.LastUpdateUtc < TimeSpan.FromMinutes(5)
                    || _Missions.IsCompletionInFlight(mission.Id) || _Landing?.IsLanding(mission.Id) == true
                    || MissionModeContract.IsReadOnly(mission.Mode) || (mission.RequiresReview && !mission.ReviewedUtc.HasValue)) continue;
                // Its checks are not over, so nothing may land yet.
                if (await _Database.RecoveryState.ReadAsync(RecoveryStateKinds.Completion, mission.Id, token).ConfigureAwait(false) != null) continue;
                // A freeze holds the landing: nothing was lost, and it runs when the freeze is released.
                if (await _Admiral.LandingHolds.FindAsync(mission, token).ConfigureAwait(false) != null) continue;
                Vessel? vessel = String.IsNullOrEmpty(mission.VesselId) ? null : await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
                Voyage? voyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
                LandingModeEnum landingMode = EffectiveLanding.Configured(voyage, vessel, _Settings);
                bool mergeQueue = landingMode == LandingModeEnum.MergeQueue;
                // A stage with a downstream stage hands off instead of landing (StageCompletionHandler); it rests here.
                List<Mission> stages = voyage == null ? new List<Mission>() : await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false);
                if (stages.Any(m => m.DependsOnMissionId == mission.Id))
                {
                    await RecordRestingStageAsync(mission.Id, stages, token).ConfigureAwait(false);
                    continue;
                }
                if (mission.WorkspaceKind != WorkspaceKindEnum.Dock)
                {
                    // AG-6.7: nothing to land, so nothing was lost but the last step. The recovery owner says to finish it.
                    WorkRecoveryVerdict finish = _Admiral.WorkRecovery.Decide(mission, RecoveryCauseEnum.AdmiralRestart, landingMode);
                    if (finish.Action == WorkRecoveryActionEnum.FinishWithoutLanding && await _Missions.FinishWithoutLandingAsync(mission, token).ConfigureAwait(false))
                        _Logging.Info(_Header + "finished mission " + mission.Id + ", which had produced its work in a " + mission.WorkspaceKind + " workspace");
                    continue;
                }
                // Work that mode None left for a person is not lost either, whatever the mode is now.
                if (await ParkedWork.IsParkedAsync(_Database, mission, token).ConfigureAwait(false)) continue;
                // A held landing is not lost. A proposal that could not be filed is filed here.
                if (await _Admiral.HeldLandings.HoldAsync(mission, token).ConfigureAwait(false)) continue;
                if (mergeQueue)
                {
                    // A live entry is landing it, and a Landed one completes it (landing reconciliation); an entry that
                    // failed leaves the mission to be enqueued again (R17-2.3, gap 2). A cancelled one is a person's answer.
                    EnumerationResult<MergeEntry> entries = await _Database.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = mission.Id, MaxResults = 100 }, token).ConfigureAwait(false);
                    if (entries.Objects.Any(e => e.Status != MergeStatusEnum.Failed && e.Status != MergeStatusEnum.Cancelled)) continue;
                    MergeEntry? last = entries.Objects.OrderByDescending(e => e.CreatedUtc).FirstOrDefault();
                    if (last?.Status == MergeStatusEnum.Cancelled)
                    {
                        await new UnlandedWorkHold(_Database, _Logging).HoldAsync(_Admiral.Transitions, mission, MissionStatusEnum.WorkProduced, UnlandedWorkHold.MergeCancelled(last), token).ConfigureAwait(false);
                        continue;
                    }
                }
                EnumerationResult<ArmadaEvent> checks = await _Database.Events.EnumerateAsync(new EnumerationQuery
                {
                    MissionId = mission.Id, EventType = StageCheckEvents.EventType, MaxResults = 1,
                    Order = EnumerationOrderEnum.CreatedDescending
                }, token).ConfigureAwait(false);
                StageCheckResult? check = StageCheckEvents.Read(checks.Objects.FirstOrDefault());
                if (check == null || check.IsBlocking) continue;
                // The check of an earlier run says nothing about this run's work.
                if (mission.StartedUtc.HasValue && checks.Objects[0].CreatedUtc < mission.StartedUtc.Value.AddSeconds(-1)) continue;

                // R17-2.3: the recovery owner decides; this phase carries the action out.
                int landingRuns = await CountEventsAsync(mission.Id, mergeQueue ? AdmiralService.LandingHandoffRequeuedEventType : AdmiralService.LandingHandoffResumedEventType, token).ConfigureAwait(false);
                WorkRecoveryVerdict verdict = _Admiral.WorkRecovery.DecideLostLanding(mission, landingMode, landingRuns);
                if (verdict.Action == WorkRecoveryActionEnum.NoAction) continue;
                if (verdict.Action == WorkRecoveryActionEnum.ResumeLanding)
                {
                    if (mergeQueue
                        ? await RequeueLostMergeHandoffAsync(mission, vessel, landingRuns, token).ConfigureAwait(false)
                        : await ResumeLostLandingAsync(mission, landingMode, landingRuns, token).ConfigureAwait(false)) continue;
                }
                DateTime version = mission.LastUpdateUtc;
                mission.FailureKind = FailureKindMapper.FromLostLandingHandoff();
                mission.FailureReason = verdict.Action == WorkRecoveryActionEnum.HoldForPerson && verdict.Reason != null
                    ? "Stage check was nonblocking, but " + Char.ToLowerInvariant(verdict.Reason[0]) + verdict.Reason.Substring(1)
                    : mergeQueue
                    ? "Stage check was nonblocking, but no merge queue entry was recorded within five minutes. Inspect the preserved branch and enqueue landing manually."
                    : "Stage check was nonblocking, but the " + landingMode + " landing did not finish within five minutes and could not be run again. Inspect the preserved branch and retry landing.";
                MissionTransitionRequest handoffMissing = new MissionTransitionRequest { To = MissionStatusEnum.LandingFailed, ExpectedLastUpdateUtc = version };
                handoffMissing.AllowedFrom.Add(MissionStatusEnum.WorkProduced);
                if (await _Admiral.Transitions.TryTransitionAsync(mission, handoffMissing, token).ConfigureAwait(false))
                {
                    await _Admiral.EmitEventAsync("mission.landing_handoff_missing", mission.FailureReason,
                        entityType: "mission", entityId: mission.Id, missionId: mission.Id, vesselId: mission.VesselId,
                        voyageId: mission.VoyageId, tenantId: mission.TenantId, userId: mission.UserId, token: token).ConfigureAwait(false);
                    await _Admiral.BlackBox.RecordMissionFailureAsync(mission, MissionStatusEnum.WorkProduced, BlackBoxStepEnum.MissingMergeHandoff, context =>
                    {
                        context.Vessel = vessel;
                        context.Voyage = voyage;
                        context.CheckResults.Add(check);
                    }, token).ConfigureAwait(false);
                }
            }

            await ParkedWork.ForgetEndedAsync(_Database, produced, token).ConfigureAwait(false);
        }

        // SR-3 (gap 3): a finished stage rests for ever when every stage that depends on it is Cancelled, Blocked or Failed.
        // One event names them. The stored event is what stops a second one, so a restart does not repeat it; only another
        // set of stages, or a new run of this stage or of one of them, is a new rest.
        private async Task RecordRestingStageAsync(string missionId, List<Mission> stages, CancellationToken token)
        {
            // The sweep may have spent minutes on an earlier mission; the stages were read just now.
            Mission? mission = stages.FirstOrDefault(m => m.Id == missionId);
            if (mission == null || mission.Status != MissionStatusEnum.WorkProduced) return;
            List<Mission> dependents = stages.Where(m => m.DependsOnMissionId == missionId).OrderBy(m => m.Id, StringComparer.Ordinal).ToList();
            if (dependents.Any(m => m.Status != MissionStatusEnum.Cancelled && m.Status != MissionStatusEnum.Blocked && m.Status != MissionStatusEnum.Failed)) return;

            string payload = JsonSerializer.Serialize(new { DependentMissionIds = dependents.Select(m => m.Id).ToList() });
            EnumerationResult<ArmadaEvent> recorded = await _Database.Events.EnumerateAsync(new EnumerationQuery
            {
                MissionId = missionId, EventType = _RestingEventType, MaxResults = 1,
                Order = EnumerationOrderEnum.CreatedDescending
            }, token).ConfigureAwait(false);
            ArmadaEvent? last = recorded.Objects.FirstOrDefault();
            if (last != null && last.Payload == payload
                && !dependents.Append(mission).Any(m => m.StartedUtc.HasValue && m.StartedUtc.Value > last.CreatedUtc)) return;

            string message = "The stage is finished but rests: no stage that depends on it can run. "
                + String.Join("; ", dependents.Select(m => m.Title + " (" + m.Id + ") is " + m.Status)) + ".";
            _Logging.Info(_Header + "mission " + missionId + ": " + message);
            await _Admiral.EmitEventAsync(_RestingEventType, message,
                entityType: "mission", entityId: missionId, missionId: missionId, vesselId: mission.VesselId,
                voyageId: mission.VoyageId, tenantId: mission.TenantId, userId: mission.UserId, payload: payload, token: token).ConfigureAwait(false);
        }

        // Run the landing of a mission whose handoff was lost again, unless it has been run again MergeQueueRequeueLimit
        // times already. The event is recorded first, so a landing that takes the Admiral down again still counts.
        // Returns true when a landing ran (it records its own outcome, failed or not).
        private async Task<int> CountEventsAsync(string missionId, string eventType, CancellationToken token)
        {
            EnumerationResult<ArmadaEvent> events = await _Database.Events.EnumerateAsync(new EnumerationQuery
            {
                MissionId = missionId, EventType = eventType, MaxResults = 1
            }, token).ConfigureAwait(false);
            return (int)events.TotalRecords;
        }

        // Count the lost landing against the restart allowance before running it, so a landing that takes the Admiral
        // down again still counts.
        private async Task SpendRestartAsync(Mission mission, CancellationToken token)
        {
            Mission? current = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
            if (current == null || current.Status != MissionStatusEnum.WorkProduced) return;
            UnlandedWorkRecovery.Spend(current, RecoveryCauseEnum.AdmiralRestart);
            await _Database.Missions.UpdateAsync(current, token).ConfigureAwait(false);
            mission.AdmiralRestartRecoveries = current.AdmiralRestartRecoveries;
            mission.LastUpdateUtc = current.LastUpdateUtc;
        }

        internal async Task<bool> ResumeLostLandingAsync(Mission mission, LandingModeEnum landingMode, int landingRuns, CancellationToken token)
        {
            if (_Landing == null || String.IsNullOrEmpty(mission.BranchName)) return false;
            await SpendRestartAsync(mission, token).ConfigureAwait(false);
            string message = "The " + landingMode + " landing did not finish within five minutes of a passing stage check (an Admiral restart "
                + "loses it); running it again (" + (landingRuns + 1) + " of " + _Settings.MergeQueueRequeueLimit + "; Admiral restarts "
                + mission.AdmiralRestartRecoveries + " of " + _Admiral.WorkRecovery.Limit(RecoveryCauseEnum.AdmiralRestart) + ").";
            _Logging.Info(_Header + "mission " + mission.Id + ": " + message);
            await _Admiral.EmitEventAsync(AdmiralService.LandingHandoffResumedEventType, message,
                entityType: "mission", entityId: mission.Id, missionId: mission.Id, vesselId: mission.VesselId,
                voyageId: mission.VoyageId, tenantId: mission.TenantId, userId: mission.UserId, token: token).ConfigureAwait(false);
            try
            {
                bool completed = await _Landing.ResumeLandingAsync(mission.Id, token).ConfigureAwait(false);
                if (completed) return true;
                // A landing that moved the mission on (a pull request opened, or its own failure recorded) ran; only one
                // that left it WorkProduced did not (R17-2.3, gap 1).
                Mission? after = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                return after == null || after.Status != MissionStatusEnum.WorkProduced;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "running the lost landing of mission " + mission.Id + " again failed: " + ex.Message);
                return true;
            }
        }

        // Enqueue the branch of a mission whose merge queue handoff was lost, unless it has been requeued
        // MergeQueueRequeueLimit times already. Returns true when an entry was created.
        internal async Task<bool> RequeueLostMergeHandoffAsync(Mission mission, Vessel? vessel, int landingRuns, CancellationToken token)
        {
            if (String.IsNullOrEmpty(mission.BranchName)) return false;
            await SpendRestartAsync(mission, token).ConfigureAwait(false);

            string targetBranch = String.IsNullOrWhiteSpace(vessel?.DefaultBranch) ? "main" : vessel!.DefaultBranch!;
            MergeEntry entry = new MergeEntry(mission.BranchName!, targetBranch)
            {
                MissionId = mission.Id,
                VesselId = mission.VesselId,
                TenantId = mission.TenantId,
                UserId = mission.UserId,
                Status = MergeStatusEnum.Queued,
                CreatedUtc = DateTime.UtcNow,
                LastUpdateUtc = DateTime.UtcNow
            };
            await _Database.MergeEntries.CreateAsync(entry, token).ConfigureAwait(false);
            string message = "No merge queue entry was recorded within five minutes of a passing stage check; enqueued "
                + mission.BranchName + " -> " + targetBranch + " as " + entry.Id + " (" + (landingRuns + 1) + " of " + _Settings.MergeQueueRequeueLimit + ").";
            _Logging.Info(_Header + "mission " + mission.Id + ": " + message);
            await _Admiral.EmitEventAsync(AdmiralService.LandingHandoffRequeuedEventType, message,
                entityType: "mission", entityId: mission.Id, missionId: mission.Id, vesselId: mission.VesselId,
                voyageId: mission.VoyageId, tenantId: mission.TenantId, userId: mission.UserId, token: token).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Reconcile missions in PullRequestOpen status by checking if their PRs have been merged.
        /// This replaces the fire-and-forget 5-minute poller with a persistent, restart-safe check.
        /// Rate-limited to at most 10 missions per health check cycle.
        /// </summary>
        internal async Task ReconcilePullRequestMissionsAsync(CancellationToken token)
        {
            if (_Landing == null) return;

            try
            {
                List<Mission> prMissions = await _Database.Missions.EnumerateByStatusAsync(
                    MissionStatusEnum.PullRequestOpen, token).ConfigureAwait(false);

                if (prMissions.Count == 0) return;

                // Rate-limit: check at most 10 per cycle to avoid hammering the git host API
                // Each cycle goes on after the last one checked, so pull requests that stay open do not hide the others.
                int checked_count = 0;
                List<Mission> ordered = prMissions.OrderBy(m => m.Id, StringComparer.Ordinal).ToList();
                int start = ordered.FindIndex(m => String.CompareOrdinal(m.Id, _LastPullRequestMissionId) > 0);
                foreach (Mission mission in ordered.Skip(Math.Max(start, 0)).Concat(ordered.Take(Math.Max(start, 0))).Take(10))
                {
                    _LastPullRequestMissionId = mission.Id;

                    try
                    {
                        await _Landing.ReconcilePullRequestAsync(mission, token).ConfigureAwait(false);
                        checked_count++;
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "error reconciling PR for mission " + mission.Id + ": " + ex.ToString());
                    }
                }

                if (checked_count > 0)
                    _Logging.Debug(_Header + "reconciled " + checked_count + " PullRequestOpen mission(s)");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error in PR reconciliation: " + ex.ToString());
            }
        }

        /// <summary>
        /// Detect and recover orphaned missions: missions stuck in InProgress, Assigned,
        /// Review, or Testing whose captain has moved on to a different mission. This handles
        /// the edge case where a captain was reassigned before the health check could detect
        /// the old process exit.
        /// </summary>
        internal async Task RecoverOrphanedMissionsAsync(CancellationToken token)
        {
            List<Mission> inProgressMissions = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.InProgress, token).ConfigureAwait(false);
            List<Mission> assignedMissions = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Assigned, token).ConfigureAwait(false);
            List<Mission> reviewMissions = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Review, token).ConfigureAwait(false);
            List<Mission> testingMissions = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Testing, token).ConfigureAwait(false);
            List<Mission> activeMissions = inProgressMissions.Concat(assignedMissions).Concat(reviewMissions).Concat(testingMissions).ToList();

            foreach (Mission mission in activeMissions)
            {
                try
                {
                    await RecoverOrphanedMissionAsync(mission, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "error checking mission " + mission.Id + " for orphan recovery: " + ex.ToString());
                }
            }
        }

        internal async Task RecoverOrphanedMissionAsync(Mission mission, CancellationToken token)
        {
            {
                // A claimed exit clears ProcessId before checking the stage or relaunching. It is not evidence
                // of a completed agent. In particular, do not race the gap before a resume attaches its new PID.
                if (_ResumingMissions.ContainsKey(mission.Id)) return;
                Mission? current = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                if (current == null || current.Status != mission.Status || current.ProcessId != mission.ProcessId) return;
                if (mission.ProcessId.HasValue && _ExitsInProgress.ContainsKey(mission.ProcessId.Value)) return;
                if (!mission.ProcessId.HasValue && mission.StartedUtc.HasValue) return;

                if (mission.Status == MissionStatusEnum.Review &&
                    mission.RequiresReview &&
                    mission.ReviewRequestedUtc.HasValue &&
                    !mission.ProcessId.HasValue)
                {
                    return;
                }

                if (String.IsNullOrEmpty(mission.CaptainId)) return;

                Captain? captain = await _Database.Captains.ReadAsync(mission.CaptainId, token).ConfigureAwait(false);
                if (captain == null) return;

                // If the captain's current mission is different, this mission is orphaned
                if (!captain.HoldsMission(mission.Id))
                {
                    bool assignmentLaunchStillPending =
                        mission.Status == MissionStatusEnum.Assigned &&
                        !mission.ProcessId.HasValue &&
                        !mission.StartedUtc.HasValue;

                    if (assignmentLaunchStillPending)
                    {
                        TimeSpan assignmentAge = DateTime.UtcNow - mission.LastUpdateUtc;
                        if (assignmentAge < AdmiralService.AssignedOrphanRecoveryGracePeriod)
                        {
                            _Logging.Debug(_Header + "skipping orphan recovery for freshly assigned mission " + mission.Id +
                                " (" + assignmentAge.TotalSeconds.ToString("F1") + "s since assignment)");
                            return;
                        }
                    }

                    _Logging.Warn(_Header + "orphaned mission detected: " + mission.Id + " is " + mission.Status +
                        " but captain " + captain.Id + " is working on " + (captain.Assignment?.Id ?? "nothing") +
                        ", checking if work was completed");

                    // Only recover missions that actually launched an agent process.
                    // Assigned-but-never-started missions can be legitimately re-routed while still pending.
                    if (!mission.ProcessId.HasValue && !mission.StartedUtc.HasValue)
                    {
                        // A recorded launch intent means an agent may have started, so work that runs once is not started
                        // again: the recovery owner fails it. A launch this Admiral is still making decides for itself.
                        if (current.LaunchIntentUtc.HasValue && RecoveryDecisionTable.RunsOnce(current))
                        {
                            if (_Admiral.Missions.IsLaunchInFlight(current.Id)) return;
                            await RestartOrphanedStageAsync(captain, current, null, token).ConfigureAwait(false);
                            return;
                        }

                        _Logging.Warn(_Header + "orphaned mission " + mission.Id +
                            " never started an agent process -- reverting to Pending instead of completing");
                        MissionStatusEnum observedStatus = mission.Status;
                        mission.CaptainId = null;
                        mission.DockId = null;
                        mission.ProcessId = null;
                        await _Admiral.Transitions.TryTransitionAsync(mission, new[] { observedStatus }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false);
                        return;
                    }

                    // Check if the mission's process exited (work may already be done)
                    bool processAlive = false;
                    if (mission.ProcessId.HasValue && _Processes != null && _Processes.IsProcessTracked(mission.ProcessId.Value))
                    {
                        // Still running under its runtime's exit callback, which owns its outcome.
                        processAlive = true;
                    }
                    else if (mission.ProcessId.HasValue)
                    {
                        try
                        {
                            System.Diagnostics.Process process = System.Diagnostics.Process.GetProcessById(mission.ProcessId.Value);
                            processAlive = !process.HasExited && !AdmiralProcessExitHandler.IsReusedRecordedProcess(mission.ProcessId.Value, mission);
                        }
                        catch (ArgumentException)
                        {
                            // Process no longer exists
                        }
                    }

                    if (!processAlive)
                    {
                        // Process exited: check if there are commits on the branch (work was done)
                        Dock? dock = null;
                        if (!String.IsNullOrEmpty(mission.DockId))
                        {
                            dock = await _Database.Docks.ReadAsync(mission.DockId, token).ConfigureAwait(false);
                        }

                        if (mission.ProcessId.HasValue &&
                            !await _Database.Missions.TryClaimProcessExitAsync(mission.Id, mission.ProcessId.Value, token).ConfigureAwait(false))
                        {
                            _Logging.Debug(_Header + "orphaned mission " + mission.Id + " exit is already handled -- skipping");
                            return;
                        }

                        // A pi launch whose exit was never handled may have left its generated .pi/mcp.json in the dock
                        // (it is git-excluded and holds no token, but it must not linger). A pi or Codex launch may have
                        // left its generated AGENTS.override.md, which either runtime would load ahead of the repository's
                        // AGENTS.md and the next mission generation would read back as the dock's own instructions.
                        if ((captain.Runtime == AgentRuntimeEnum.Pi || captain.Runtime == AgentRuntimeEnum.Codex) && dock != null && !String.IsNullOrEmpty(dock.WorktreePath))
                        {
                            if (captain.Runtime == AgentRuntimeEnum.Pi && PiProjectMcpConfig.RemoveGenerated(dock.WorktreePath))
                                _Logging.Info(_Header + "removed the generated .pi/mcp.json left in orphaned mission " + mission.Id + "'s dock");
                            if (AdmiralRecoveryPhases.RemoveGeneratedInstructionsFile(dock.WorktreePath, MissionPromptBuilder.GetInstructionsFileName(captain.Runtime.ToString())))
                                _Logging.Info(_Header + "removed the generated mission instructions left in orphaned mission " + mission.Id + "'s dock");
                        }

                        // A vanished process has no confirmed exit result or stage check, so its stage has no result either:
                        // nothing may land or be handed on. The recovery owner decides, as for any stage that stopped.
                        Mission? recovered = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                        if (recovered == null || recovered.Status != mission.Status || recovered.ProcessId.HasValue) return;
                        await RestartOrphanedStageAsync(captain, recovered, mission.ProcessId, token).ConfigureAwait(false);
                    }
                }
            }
        }

        // The captain works on something else, so the stage goes back to the queue with its dock and branch instead of being
        // resumed in place; whoever takes it goes on from the work so far, and its checks run after that run.
        private async Task RestartOrphanedStageAsync(Captain captain, Mission mission, int? processId, CancellationToken token)
        {
            Captain scoped = captain.ForMission(mission);
            FreezeHold? hold = await _Admiral.LandingHolds.FindAsync(mission, token).ConfigureAwait(false);
            WorkRecoveryVerdict verdict = _Admiral.WorkRecovery.Decide(mission, RecoveryCauseEnum.ProcessExit,
                history: "agent process " + (processId?.ToString() ?? "(unknown)") + " was gone and captain " + captain.Name + " had moved on",
                admission: AdmiralProcessExitHandler.AdmissionOf(hold));
            if (verdict.Action == WorkRecoveryActionEnum.HoldWhileFrozen)
            {
                await _Admiral.ProcessExits.HoldFrozenAsync(scoped, mission, hold!, verdict, token).ConfigureAwait(false);
                return;
            }

            if (verdict.Action == WorkRecoveryActionEnum.Relaunch)
            {
                MissionStatusEnum stoppedFrom = mission.Status;
                UnlandedWorkRecovery.Spend(mission, RecoveryCauseEnum.ProcessExit);
                mission.RedispatchAttempts++;
                mission.CaptainId = null;
                mission.StartedUtc = null;
                mission.CompletedUtc = null;
                mission.FailureKind = null;
                mission.FailureReason = null;
                if (!await _Admiral.Transitions.TryTransitionAsync(mission, new[] { stoppedFrom }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false)) return;
                await _Admiral.EmitEventAsync("mission.orphan_recovered",
                    "Started again, because nothing confirmed how its run ended: " + mission.Title + " (captain " + captain.Id + " had moved on; process exits "
                        + mission.ProcessExitRecoveries + " of " + verdict.Limit + ")",
                    entityType: "mission", entityId: mission.Id,
                    captainId: captain.Id, missionId: mission.Id,
                    vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);
                _Admiral.RequestDispatch();
                return;
            }

            string reason = verdict.Reason ?? "The agent process was gone and nothing confirmed how its run ended.";
            if (verdict.Action == WorkRecoveryActionEnum.TierUp
                && await _Admiral.ProcessExits.TryTierUpAsync(scoped, mission, new TierUpMemory(reason, BlackBoxStepEnum.OrphanedExit), new StageAttemptCapture(), token).ConfigureAwait(false))
            {
                _Admiral.RequestDispatch();
                return;
            }

            await _Admiral.ProcessExits.HandleTerminalProcessExitFailureAsync(scoped, mission, mission.Id, reason, RuntimeFailureKindEnum.Transient, token,
                missionFailureKind: MissionFailureKindEnum.Infra, step: BlackBoxStepEnum.OrphanedExit).ConfigureAwait(false);
        }

        internal static bool RemoveGeneratedInstructionsFile(string worktreePath, string fileName)
        {
            // Only a file Armada generated (it carries the mission instructions heading); never the repository's own.
            try
            {
                string path = System.IO.Path.Combine(worktreePath, fileName);
                if (!System.IO.File.Exists(path)) return false;
                if (!System.IO.File.ReadAllText(path).Contains("# Mission Instructions", StringComparison.Ordinal)) return false;
                System.IO.File.Delete(path);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Reclaim docks that have been active for too long without an associated working captain.
        /// This catches docks leaked by failed launches or agent crashes. Docks whose release is pending are retried first.
        /// </summary>
        internal async Task ReclaimOrphanedDocksAsync(CancellationToken token)
        {
            await RetryPendingReclaimsAsync(token).ConfigureAwait(false);
            try
            {
                List<Dock> allDocks = await _Database.Docks.EnumerateAsync(token).ConfigureAwait(false);
                DateTime threshold = DateTime.UtcNow.AddMinutes(-5);
                HashSet<string>? preservedDockIds = null;

                foreach (Dock dock in allDocks)
                {
                    // A dock that is already being released is retried with a backoff of its own.
                    if (!dock.Active || dock.State == DockStateEnum.Reclaiming) continue;

                    // Skip recently created docks (may still be in the provisioning process)
                    if (dock.CreatedUtc > threshold) continue;

                    // Check if any captain is actively using this dock
                    bool inUse = false;
                    if (!String.IsNullOrEmpty(dock.CaptainId))
                    {
                        Captain? captain = await _Database.Captains.ReadAsync(dock.CaptainId, token).ConfigureAwait(false);
                        if (captain != null && (captain.ActiveMissionIds.Count > 0 || captain.CurrentSessionId != null) && ((await _Database.Missions.EnumerateByCaptainAsync(captain.Id, token).ConfigureAwait(false)).Any(m => m.DockId == dock.Id && (m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress || m.Status == MissionStatusEnum.Verifying)) || (captain.CurrentSessionId != null && (await CaptainContextResolver.ReadDockAsync(_Database, captain, token).ConfigureAwait(false))?.Id == dock.Id)))
                        {
                            inUse = true;
                        }
                    }

                    if (!inUse)
                    {
                        // Preserve the dock if a Pending mission is holding it for re-dispatch, or an
                        // in-review mission is retaining its worktree for the reviewer (the held
                        // captain may have been released by the review-timeout watchdog). The five
                        // status scans run once per sweep, on the first dock that needs them (RS-10.1).
                        if (preservedDockIds == null)
                            preservedDockIds = await LoadPreservedDockIdsAsync(token).ConfigureAwait(false);
                        bool preservedForMission = preservedDockIds.Contains(dock.Id);
                        if (preservedForMission)
                        {
                            _Logging.Debug(_Header + "skipping reclaim of dock " + dock.Id + " -- preserved for a pending re-dispatch or an in-review mission");
                            continue;
                        }

                        _Logging.Info(_Header + "reclaiming orphaned dock " + dock.Id + " (created " + dock.CreatedUtc + ", no active captain)");
                        try
                        {
                            await _Docks.ReclaimAsync(dock.Id, token: token).ConfigureAwait(false);
                        }
                        catch (Exception ex)
                        {
                            _Logging.Warn(_Header + "error reclaiming orphaned dock " + dock.Id + ": " + ex.ToString());
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error in orphaned dock reclamation: " + ex.ToString());
            }
        }

        private async Task RetryPendingReclaimsAsync(CancellationToken token)
        {
            try
            {
                // The branches of the released docks are free, and the dispatch of this same health pass comes later.
                int released = await _Docks.RetryPendingReclaimsAsync(null, token).ConfigureAwait(false);
                if (released > 0) _Logging.Info(_Header + "released " + released + " dock(s) that waited for their worktree to be removed");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "error retrying pending dock releases: " + ex.ToString());
            }
        }

        /// <summary>
        /// Ids of docks a mission still holds: Pending (re-dispatch), the waiting statuses (kept for a set time), Review (reviewer worktree), LandingFailed and
        /// WorkProduced (unlanded work for retry_landing), and Failed after exhausted stall recovery.
        /// </summary>
        internal async Task<HashSet<string>> LoadPreservedDockIdsAsync(CancellationToken token)
        {
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            MissionStatusEnum[] holding = new MissionStatusEnum[]
            {
                MissionStatusEnum.Pending,
                MissionStatusEnum.Review,
                MissionStatusEnum.LandingFailed,
                MissionStatusEnum.WorkProduced
            };
            foreach (MissionStatusEnum status in holding.Concat(MissionStateMachine.WaitingStatuses))
            {
                List<Mission> missions = await _Database.Missions.EnumerateByStatusAsync(status, token).ConfigureAwait(false);
                foreach (Mission m in missions)
                    if (!String.IsNullOrEmpty(m.DockId)) ids.Add(m.DockId);
            }
            List<Mission> failed = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Failed, token).ConfigureAwait(false);
            foreach (Mission m in failed)
                if (!String.IsNullOrEmpty(m.DockId) && m.FailureKind == MissionFailureKindEnum.StallRecoveryExhausted) ids.Add(m.DockId);
            return ids;
        }

        /// <summary>
        /// Reclaim the dock associated with a captain and/or mission.
        /// Clears the mission DockId once the dock is released or its release is pending; captain records have no dock pointer.
        /// Handles gracefully if the dock or worktree is already gone.
        /// </summary>
        internal async Task ReclaimDockAsync(Captain captain, Mission? mission, CancellationToken token,
            [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
        {
            string? dockId = captain.Assignment?.DockId;
            if (String.IsNullOrEmpty(dockId) && mission != null)
            {
                dockId = mission.DockId;
            }

            if (String.IsNullOrEmpty(dockId)) return;
            // A stalled captain may have valuable edits even after an earlier commit. Retain the entire dock,
            // including untracked files, rather than relying on the best-effort leftover-work commit path.
            if (mission?.FailureKind == MissionFailureKindEnum.StallRecoveryExhausted)
            {
                _Logging.Warn(_Header + "retaining dock " + dockId + " for stalled mission " + mission.Id + "; recover work before deleting the dock");
                return;
            }

            bool reclaimed = true;
            try
            {
                reclaimed = await _Docks.ReclaimAsync(dockId, token: token, caller: caller).ConfigureAwait(false);
                if (reclaimed) _Logging.Info(_Header + "let go of dock " + dockId + " for captain " + captain.Id);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error reclaiming dock " + dockId + " for captain " + captain.Id + ": " + ex.ToString());
            }

            // A refused reclaim means the dock still holds unlanded work (its lease); the mission keeps pointing at it.
            if (reclaimed && mission != null && !String.IsNullOrEmpty(mission.DockId))
            {
                // Conditional on the status this caller holds: a stale copy must never move the mission back.
                mission.DockId = null;
                if (!await _Database.Missions.TryUpdateIfStatusAsync(mission, new MissionStatusEnum[] { mission.Status }, token).ConfigureAwait(false))
                    _Logging.Debug(_Header + "mission " + mission.Id + " changed status while its dock was reclaimed -- not overwriting it");
            }
        }

        internal async Task HaltVoyageAsync(string voyageId, string failedMissionId, string failureReason, CancellationToken token)
        {
            Voyage? voyage = await _Database.Voyages.ReadAsync(voyageId, token).ConfigureAwait(false);
            if (voyage == null) return;
            if (voyage.Status == VoyageStatusEnum.Cancelled || voyage.Status == VoyageStatusEnum.Complete) return;
            VoyageStatusEnum voyageStatusBefore = voyage.Status;

            List<Mission> voyageMissions = await _Database.Missions.EnumerateByVoyageAsync(voyageId, token).ConfigureAwait(false);

            // A pipeline voyage (stages chained by dependency, Architect fan-out) halts only the failed stage's own
            // chain: sibling chains keep running, and the voyage settles as Failed once nothing is left active. A
            // voyage of independent missions halts as a whole, as before.
            bool pipelineVoyage = voyageMissions.Any(m => !String.IsNullOrEmpty(m.DependsOnMissionId));
            HashSet<string>? chain = null;
            if (pipelineVoyage)
            {
                chain = new HashSet<string>(StringComparer.Ordinal) { failedMissionId };
                bool grew = true;
                while (grew)
                {
                    grew = false;
                    foreach (Mission candidate in voyageMissions)
                    {
                        if (chain.Contains(candidate.Id) || String.IsNullOrEmpty(candidate.DependsOnMissionId) || !chain.Contains(candidate.DependsOnMissionId!)) continue;
                        chain.Add(candidate.Id);
                        grew = true;
                    }
                }
            }
            else
            {
                voyage.Status = VoyageStatusEnum.Cancelled;
                voyage.CompletedUtc = DateTime.UtcNow;
                voyage.LastUpdateUtc = DateTime.UtcNow;
                await _Database.Voyages.UpdateAsync(voyage, token).ConfigureAwait(false);
            }

            foreach (Mission otherMission in voyageMissions)
            {
                if (otherMission.Id == failedMissionId) continue;
                if (chain != null && !chain.Contains(otherMission.Id)) continue;

                // Work waiting for a person's review is kept for that person to decide.
                if (otherMission.Status == MissionStatusEnum.Review) continue;

                bool isTerminal =
                    otherMission.Status == MissionStatusEnum.Complete ||
                    otherMission.Status == MissionStatusEnum.Failed ||
                    otherMission.Status == MissionStatusEnum.Cancelled ||
                    otherMission.Status == MissionStatusEnum.LandingFailed ||
                    otherMission.Status == MissionStatusEnum.PullRequestOpen ||
                    otherMission.Status == MissionStatusEnum.WorkProduced;

                if (isTerminal) continue;

                bool running = (otherMission.Status == MissionStatusEnum.InProgress || otherMission.Status == MissionStatusEnum.Assigned)
                    && !String.IsNullOrEmpty(otherMission.CaptainId);
                if (otherMission.Status == MissionStatusEnum.Blocked) continue;
                if (running)
                {
                    try
                    {
                        await _Admiral.CancelMissionAsync(otherMission, new MissionCancelOptions
                        {
                            FailureKind = MissionFailureKindEnum.DependencyFailed,
                            FailureReason = "Voyage halted after mission " + failedMissionId + " failed: " + failureReason,
                            BlackBoxStep = BlackBoxStepEnum.DependencyCancelled,
                            ConfigureCapture = context => { context.Voyage = voyage; context.Note = "Cancelled after stopping this mission's owned process."; }
                        }, token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                    {
                        _Logging.Warn(_Header + "could not stop halted mission " + otherMission.Id + "; retaining its execution ownership: " + ex.Message);
                    }
                    continue;
                }
                // A pipeline stage still waiting on the failed one is held as Blocked when that is configured.
                bool block = pipelineVoyage && _Settings.BlockDependentsOfFailedStages && otherMission.Status == MissionStatusEnum.Pending;
                MissionStatusEnum haltedStatusBefore = otherMission.Status;
                otherMission.FailureReason = block
                    ? "Blocked by failed dependency " + failedMissionId + " (" + failureReason + "). Restart that mission to continue, or cancel the voyage."
                    : "Voyage halted after mission " + failedMissionId + " failed: " + failureReason;
                otherMission.FailureKind = MissionFailureKindEnum.DependencyFailed;
                otherMission.ProcessId = null;
                otherMission.CompletedUtc = block ? null : DateTime.UtcNow;
                if (!await _Admiral.Transitions.TryTransitionAsync(otherMission, new[] { haltedStatusBefore }, block ? MissionStatusEnum.Blocked : MissionStatusEnum.Cancelled, null, token).ConfigureAwait(false)) continue;
                await _Admiral.BlackBox.RecordMissionFailureAsync(otherMission, haltedStatusBefore, BlackBoxStepEnum.DependencyCancelled, context =>
                {
                    context.Voyage = voyage;
                    context.Note = (block ? "Non-terminal: held as Blocked" : "Cancelled") + " when the voyage halted after mission " + failedMissionId + " failed.";
                }, token).ConfigureAwait(false);


            }

            if (pipelineVoyage)
            {
                List<Mission> after = await _Database.Missions.EnumerateByVoyageAsync(voyageId, token).ConfigureAwait(false);
                bool anyActive = after.Any(m => m.Status == MissionStatusEnum.Pending || m.Status == MissionStatusEnum.Blocked || m.Status == MissionStatusEnum.Assigned
                    || m.Status == MissionStatusEnum.InProgress || m.Status == MissionStatusEnum.Verifying || m.Status == MissionStatusEnum.WorkProduced || m.Status == MissionStatusEnum.Review
                    || m.Status == MissionStatusEnum.PullRequestOpen || m.Status == MissionStatusEnum.Testing || MissionStateMachine.IsWaiting(m.Status));
                if (!anyActive)
                {
                    voyage.Status = after.Any(m => m.Status == MissionStatusEnum.Complete) ? VoyageStatusEnum.Complete : VoyageStatusEnum.Failed;
                    if (after.Any(m => m.Status == MissionStatusEnum.Failed || m.Status == MissionStatusEnum.LandingFailed)) voyage.Status = VoyageStatusEnum.Failed;
                    voyage.CompletedUtc = DateTime.UtcNow;
                    voyage.LastUpdateUtc = DateTime.UtcNow;
                    await _Database.Voyages.UpdateAsync(voyage, token).ConfigureAwait(false);
                    if (voyage.Status == VoyageStatusEnum.Failed)
                    {
                        await _Admiral.BlackBox.RecordVoyageFailureAsync(voyage, voyageStatusBefore, BlackBoxStepEnum.StageFailed,
                            "Pipeline stage " + failedMissionId + " failed and nothing else is active: " + failureReason, context =>
                            {
                                context.RootMissionId = failedMissionId;
                                context.HaltReason = failureReason;
                                context.SettlementRule = "A failed pipeline stage halts its own chain; the voyage settles once no mission is active.";
                            }, token).ConfigureAwait(false);
                    }
                }

                await _Admiral.EmitEventAsync("voyage.stage_failed", "Pipeline stage " + failedMissionId + " failed; its following stages were cancelled",
                    entityType: "voyage", entityId: voyage.Id, missionId: failedMissionId, voyageId: voyage.Id, token: token).ConfigureAwait(false);
                return;
            }

            await _Admiral.EmitEventAsync("voyage.cancelled", "Voyage halted after mission " + failedMissionId + " failed",
                entityType: "voyage", entityId: voyage.Id, missionId: failedMissionId, voyageId: voyage.Id, token: token).ConfigureAwait(false);
            await _Admiral.BlackBox.RecordVoyageFailureAsync(voyage, voyageStatusBefore, BlackBoxStepEnum.Halted,
                "Voyage halted after mission " + failedMissionId + " failed: " + failureReason, context =>
                {
                    context.RootMissionId = failedMissionId;
                    context.HaltReason = failureReason;
                }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Return quarantined captains whose window has passed to the Idle pool so they can pick up work.
        /// </summary>
        internal async Task ReleaseRecoveredStalledCaptainsAsync(CancellationToken token)
        {
            // A captain is marked Stalled after a provider condition (usage limit, auth failure, model unavailable).
            // Those usually clear on their own; without this a Stalled captain never takes work again, and every
            // employee routed only to it (with Wait) stays Pending indefinitely.
            List<Captain> stalled = await _Database.Captains.EnumerateByStateAsync(CaptainStateEnum.Stalled, token).ConfigureAwait(false);
            foreach (Captain captain in stalled)
            {
                if (captain.ActiveMissionCount > 0 || captain.CurrentSessionId != null) continue;
                if (DateTime.UtcNow - captain.LastUpdateUtc < AdmiralService.StalledCaptainRetryAfter) continue;

                await _Database.Captains.UpdateStateAsync(captain.Id, CaptainStateEnum.Idle, token).ConfigureAwait(false);
                _Logging.Info(_Header + "returned stalled captain " + captain.Id + " to Idle after " + AdmiralService.StalledCaptainRetryAfter.TotalMinutes.ToString("0") + " minutes; it is tried again with the next mission");
                await _Admiral.EmitEventAsync("captain.stall_released", "Captain " + captain.Name + " returned to Idle after being stalled for " + AdmiralService.StalledCaptainRetryAfter.TotalMinutes.ToString("0") + " minutes",
                    entityType: "captain", entityId: captain.Id, captainId: captain.Id, token: token).ConfigureAwait(false);
            }
        }

        // RS-4.3: a Building voyage that no creation in this process is writing was interrupted (the create threw, or the
        // Admiral stopped part-way). None of its missions was admitted; they are cancelled and the voyage fails.
        internal async Task FailInterruptedVoyageCreationsAsync(CancellationToken token)
        {
            List<Voyage> building = await _Database.Voyages.EnumerateByStatusAsync(VoyageStatusEnum.Building, token).ConfigureAwait(false);
            foreach (Voyage voyage in building)
            {
                if (_VoyageCreation.IsCreating(voyage.Id)) continue;
                const string reason = "Voyage creation did not finish (an error or a restart while its missions were being written); nothing was started.";
                List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false);
                int cancelled = 0;
                foreach (Mission mission in missions.Where(m => m.Status == MissionStatusEnum.Pending))
                {
                    try
                    {
                        await _Admiral.CancelMissionAsync(mission, new MissionCancelOptions
                        {
                            BlackBoxStep = BlackBoxStepEnum.VoyageParentNotRunnable,
                            FailureKind = MissionFailureKindEnum.Infra,
                            FailureReason = reason,
                            ConfigureCapture = context => context.Reason = reason
                        }, token).ConfigureAwait(false);
                        cancelled++;
                    }
                    catch (InvalidOperationException ex)
                    {
                        _Logging.Warn(_Header + "could not cancel mission " + mission.Id + " of interrupted voyage " + voyage.Id + ": " + ex.Message);
                    }
                }

                Voyage? current = await _Database.Voyages.ReadAsync(voyage.Id, token).ConfigureAwait(false);
                if (current == null) continue;
                VoyageStatusEnum statusBefore = VoyageStatusEnum.Building;
                current.Status = VoyageStatusEnum.Failed;
                current.CompletedUtc = DateTime.UtcNow;
                current.LastUpdateUtc = DateTime.UtcNow;
                current = await _Database.Voyages.UpdateAsync(current, token).ConfigureAwait(false);
                await _Admiral.BlackBox.RecordVoyageFailureAsync(current, statusBefore, BlackBoxStepEnum.Halted, reason, null, token).ConfigureAwait(false);
                _Logging.Warn(_Header + "voyage " + voyage.Id + " was still Building with no creation running; failed it and cancelled " + cancelled + " of " + missions.Count + " mission(s)");
            }
        }

        internal async Task LiftExpiredQuarantinesAsync(CancellationToken token)
        {
            List<Captain> quarantined = await _Database.Captains.EnumerateByStateAsync(CaptainStateEnum.Quarantined, token).ConfigureAwait(false);
            foreach (Captain captain in quarantined)
            {
                if (!captain.QuarantineUntilUtc.HasValue || captain.QuarantineUntilUtc.Value > DateTime.UtcNow) continue;

                captain.State = CaptainStateEnum.Idle;
                captain.QuarantineUntilUtc = null;
                captain.QuarantineReason = null;
                captain.LastUpdateUtc = DateTime.UtcNow;
                await _Database.Captains.UpdateAsync(captain, token).ConfigureAwait(false);
                _Logging.Info(_Header + "lifted quarantine for captain " + captain.Id);
                await _Admiral.EmitEventAsync("captain.quarantine_lifted", "Captain " + captain.Name + " quarantine lifted",
                    entityType: "captain", entityId: captain.Id, captainId: captain.Id, token: token).ConfigureAwait(false);
            }
        }

        #endregion
    }
}
