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
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// How the Admiral handles an agent process that exited: resume in place, re-dispatch, reroute, tier up or fail,
    /// with the crash-loop quarantine and transient-outage grace. Split from AdmiralService (R17-3.2).
    /// Thread safety: safe to call from any thread; per-mission state lives in the Admiral's concurrent maps.
    /// </summary>
    internal sealed class AdmiralProcessExitHandler
    {
        #region Private-Members

        private readonly string _Header = "[AdmiralProcessExitHandler] ";
        private readonly AdmiralService _Admiral;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, List<long>> _CaptainCrashTimes;
        private readonly ICaptainService _Captains;
        private readonly DatabaseDriver _Database;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> _IterationLimitExits;
        private readonly LoggingModule _Logging;
        private readonly ICaptainLoginVerifier? _LoginVerifier;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> _MalformedToolCallExits;
        private readonly IMissionService _Missions;
        private readonly IAdmiralNotifications? _Notifications;
        private readonly RecoveryStateStore _RecoveryState;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> _ResumingMissions;
        private readonly ArmadaSettings _Settings;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, DateTime> _TransientOutageStarts;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal AdmiralProcessExitHandler(AdmiralService admiral)
        {
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _CaptainCrashTimes = admiral.CaptainCrashTimes;
            _Captains = admiral.Captains;
            _Database = admiral.Database;
            _IterationLimitExits = admiral.IterationLimitExits;
            _Logging = admiral.Logging;
            _LoginVerifier = admiral.LoginVerifier;
            _MalformedToolCallExits = admiral.MalformedToolCallExits;
            _Missions = admiral.Missions;
            _Notifications = admiral.Notifications;
            _RecoveryState = admiral.RecoveryState;
            _ResumingMissions = admiral.ResumingMissions;
            _Settings = admiral.Settings;
            _TransientOutageStarts = admiral.TransientOutageStarts;
        }

        #endregion

        #region Internal-Methods

        internal async Task HandleProcessExitCoreAsync(int processId, RuntimeExitInfo exitInfo, string captainId, string missionId, StageAttemptCapture capture, CancellationToken token)
        {
            int? exitCode = exitInfo.ExitCode;

            // System-scoped: process exit handler receives only IDs with no tenant context;
            // tenant is unknown until the entity is read.
            Captain? captain = await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
            if (captain == null)
            {
                _Logging.Warn(_Header + "captain " + captainId + " not found during process exit handling");
                return;
            }

            // Use captain's tenant to scope the mission read when available.
            // Fall back to unscoped read if tenant-scoped read fails (tenant mismatch).
            Mission? mission = null;
            if (!String.IsNullOrEmpty(captain.TenantId))
            {
                mission = await _Database.Missions.ReadAsync(captain.TenantId, missionId, token).ConfigureAwait(false);
            }
            if (mission == null)
            {
                mission = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            }
            if (mission == null)
            {
                _Logging.Warn(_Header + "mission " + missionId + " not found during process exit handling");
                return;
            }

            using IDisposable logScope = RunLogScope.Push(RunWork.Of(mission));

            // A fast in-process captain (an ApiEndpoint loop against a quick or failing endpoint) can exit before
            // the launch path records the mission as InProgress. Assigned cannot move to WorkProduced or Failed, and
            // the launch would then overwrite the outcome with InProgress, leaving the mission stuck with no process.
            // Wait briefly for the launch to be recorded before handling the exit.
            if (mission.Status == MissionStatusEnum.Assigned)
            {
                // Measured on the monotonic clock: a wall-clock deadline expired at once when the host slept and woke,
                // and the exit was then handled against a mission the launch path was about to mark InProgress.
                long waitStarted = _Admiral.Time.GetTimestamp();
                TimeSpan waitFor = TimeSpan.FromSeconds(30);
                while (mission != null && mission.Status == MissionStatusEnum.Assigned && _Admiral.Time.GetElapsedTime(waitStarted) < waitFor)
                {
                    await Task.Delay(100, token).ConfigureAwait(false);
                    mission = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
                }

                if (mission == null)
                {
                    _Logging.Warn(_Header + "mission " + missionId + " disappeared while waiting for its launch to be recorded");
                    return;
                }

                if (mission.Status == MissionStatusEnum.Assigned)
                    _Logging.Warn(_Header + "mission " + missionId + " is still Assigned 30s after agent process " + processId + " exited; handling the exit anyway");

                Captain? refreshedCaptain = await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
                if (refreshedCaptain != null) captain = refreshedCaptain;
            }

            if (mission.Status == MissionStatusEnum.Verifying)
            {
                int? retained = await _Database.Captains.ReadMissionProcessAsync(captain.Id, mission.Id, token).ConfigureAwait(false);
                if (retained == processId)
                    await _Admiral.CaptainHealth.FinishVerificationAsync(captain.ForMission(mission), mission, processId, capture, token).ConfigureAwait(false);
                return;
            }

            // If the mission is already in a terminal state, nothing to do: the health check
            // or another handler already processed this completion/failure.
            if (MissionStateMachine.IsTerminalOrPostWork(mission.Status))
            {
                _Logging.Debug(_Header + "mission " + missionId + " already in terminal/post-work state " + mission.Status + ", skipping process exit handling");
                if (mission.Status == MissionStatusEnum.Cancelled || mission.Status == MissionStatusEnum.Failed) await RecordSpentTokensAsync(captain, mission, token).ConfigureAwait(false);
                return;
            }

            // If the captain is no longer working on this mission, skip
            if (!captain.HoldsMission(missionId))
            {
                _Logging.Debug(_Header + "captain " + captainId + " is no longer assigned to mission " + missionId + ", skipping process exit handling");
                return;
            }

            captain = captain.ForMission(mission);

            // Exactly one handler owns a process exit. The claim is a conditional write on the mission's recorded
            // process, so a concurrent health check (or an exit from an earlier attempt) cannot also act on it.
            string? exitUsageExecutionKey = mission.UsageAdmissionExecutionKey;
            if (!await _Database.Missions.TryClaimProcessExitAsync(missionId, processId, token).ConfigureAwait(false))
            {
                _Logging.Debug(_Header + "exit of agent process " + processId + " for mission " + missionId + " is already handled or belongs to an earlier attempt -- skipping");
                return;
            }

            capture.Claimed = true;
            capture.Captain = captain;
            capture.StatusBefore = mission.Status;
            capture.OutputRepairAttemptsBefore = mission.OutputRepairAttempts;
            capture.RedispatchAttemptsBefore = mission.RedispatchAttempts;
            capture.StartedUtc = mission.StartedUtc;
            capture.DockId = mission.DockId;
            capture.EndedUtc = DateTime.UtcNow;
            mission.ProcessId = null;
            Mission? exitSnapshot = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (exitSnapshot == null || exitSnapshot.ProcessId.HasValue || exitSnapshot.StartedUtc != mission.StartedUtc
                || MissionStateMachine.IsTerminalOrPostWork(exitSnapshot.Status)) return;
            mission = exitSnapshot;

            try { await new UsageSelectionCooldownService(_Database, _Settings).RecordAsync(mission, exitInfo, exitUsageExecutionKey, DateTime.UtcNow, token).ConfigureAwait(false); }
            catch (System.Data.Common.DbException) { _Logging.Warn(_Header + "shared-account cooldown could not be persisted for mission " + mission.Id + "; retaining captain quarantine"); }

            await _Admiral.EmitEventAsync("captain.process_exited",
                "Agent process " + processId + " exited with code " + (exitCode?.ToString() ?? "unknown") + " for captain " + captain.Name,
                entityType: "captain", entityId: captain.Id,
                captainId: captain.Id, missionId: missionId,
                vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);

            // Feed the shared endpoint circuit breaker: a clean run closes it, an endpoint-level failure (the model
            // server unreachable, overloaded or missing the model) counts toward opening it. Task failures and crashes
            // say nothing about the endpoint.
            try
            {
                if (exitCode == 0)
                    await _Missions.RecordEndpointOutcomeAsync(captain, true, token).ConfigureAwait(false);
                else if (exitInfo.FailureKind == RuntimeFailureKindEnum.Transient || exitInfo.FailureKind == RuntimeFailureKindEnum.ModelUnavailable)
                    await _Missions.RecordEndpointOutcomeAsync(captain, false, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Debug(_Header + "could not record the endpoint outcome for captain " + captain.Id + ": " + ex.Message);
            }

            // A completion records the tokens of its run with its output; a run that failed or was stopped spent them too.
            if (exitCode != 0) await RecordSpentTokensAsync(captain, mission, token).ConfigureAwait(false);

            if (exitCode == 0)
            {
                // A local model that says it is done is checked first: when the vessel's build or unit tests fail in
                // the dock, the captain is resumed with the output (or the stage tiered up to the voyage's planner)
                // instead of handing broken code to the next stage.
                if (mission != null)
                {
                    Mission? claimed = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                    if (claimed == null || claimed.ProcessId.HasValue || claimed.StartedUtc != mission.StartedUtc
                        || (claimed.Status != MissionStatusEnum.InProgress && claimed.Status != MissionStatusEnum.Testing)) return;
                    DateTime claimVersion = claimed.LastUpdateUtc;
                    if (claimed.CaptainId == null)
                    {
                        // The explicit execution owner was checked above; retain this mission’s recovery budget too.
                        claimed.CaptainId = captain.Id;
                        claimed.StallRecoveryAttempts = Math.Max(claimed.StallRecoveryAttempts, captain.RecoveryAttempts);
                    }
                    MissionTransitionRequest verifying = new MissionTransitionRequest { To = MissionStatusEnum.Verifying, ExpectedLastUpdateUtc = claimVersion };
                    verifying.AllowedFrom.Add(MissionStatusEnum.InProgress);
                    verifying.AllowedFrom.Add(MissionStatusEnum.Testing);
                    if (!await _Admiral.Transitions.TryTransitionAsync(claimed, verifying, token).ConfigureAwait(false)) return;
                    mission = await _Database.Missions.ReadAsync(claimed.Id, token).ConfigureAwait(false);
                    if (mission == null || mission.Status != MissionStatusEnum.Verifying) return;
                    await _Admiral.CaptainHealth.FinishVerificationAsync(captain, mission, processId, capture, token).ConfigureAwait(false);
                    return;
                }

                // Clean exit: delegate to the normal completion flow
                await ForgetTransientOutageAsync(missionId).ConfigureAwait(false);
                _MalformedToolCallExits.TryRemove(missionId, out int _);
                _IterationLimitExits.TryRemove(missionId, out int _);
                _Logging.Info(_Header + "agent process " + processId + " exited cleanly for mission " + missionId + ", handling completion");
                await _Missions.HandleClaimedCompletionAsync(captain, missionId, mission!.LastUpdateUtc, token).ConfigureAwait(false);
            }
            else
            {
                // Non-zero or unknown exit code: fail the mission deterministically.
                // Process exits should not bounce between recovery paths; preserve the
                // captured runtime error, halt the voyage, and only stall the captain
                // when the failure indicates the runtime itself is unavailable.
                _Logging.Warn(_Header + "agent process " + processId + " exited with code " + (exitCode?.ToString() ?? "unknown") + " for mission " + missionId);

                // UT-01: a bound captain's auth failure or unexplained exit may mean its login signed out since the last
                // scheduled check. When a probe now finds it signed out, the mission goes back to routing (another login
                // within its target, or a wait for a strict login target) and the voyage keeps running.
                if (mission != null && await TryRerouteAfterLoginSignOutAsync(captain, mission, missionId, exitInfo, token).ConfigureAwait(false))
                {
                    _Admiral.RequestDispatch();
                    return;
                }

                // R17-4.5: a missed first response is counted per captain; at the configured count the stage overruns
                // (reroute, tier up or hold) instead of resuming on the same slow captain.
                if (mission != null && exitInfo.ProviderError?.FirstResponseTimeout == true
                    && await _Admiral.StageOverruns.HandleFirstResponseTimeoutAsync(captain, mission, capture, token).ConfigureAwait(false))
                    return;

                // RS-5.10: RecoveryPolicyEngine decides; this path gathers the facts and carries out the first step it can.
                string failureReason = exitInfo.Describe();
                RecoveryPolicy policy = await RecoveryPolicyResolver.ResolveAsync(_Database, _Settings, captain, token).ConfigureAwait(false);
                RecoveryDecision decision = await DecideRuntimeExitAsync(captain, mission, missionId, exitCode, exitInfo, policy, token).ConfigureAwait(false);
                foreach (RecoveryStep step in decision.Steps)
                {
                    if (mission == null) break;
                    if (step.Action == RecoveryActionEnum.Redispatch)
                    {
                        // A negative exit code is an interruption (the runtime maps OperationCanceledException from a stop or
                        // shutdown to -1, and a vanished PID reports -1). Re-dispatch it (bounded by MaxNoOpRedispatchAttempts)
                        // so a server or Harbor restart does not fail an otherwise-fine pipeline.
                        await HandleInterruptedProcessExitAsync(captain, mission, missionId, exitCode!.Value, token).ConfigureAwait(false);
                        _Admiral.RequestDispatch();
                        return;
                    }
                    if (step.Action == RecoveryActionEnum.Resume)
                    {
                        // Relaunch the captain in the same dock, where its edits so far still are, with a note about the
                        // earlier attempt. A transient failure waits a backoff first.
                        if (await TryResumeInPlaceAsync(captain, mission, failureReason, token,
                            exitInfo.FailureKind == RuntimeFailureKindEnum.Transient ? TransientResumeDelay(captain.RecoveryAttempts, exitInfo.ProviderError?.RetryAfterSeconds) : TimeSpan.Zero).ConfigureAwait(false))
                            return;
                        continue;
                    }
                    if (step.Action == RecoveryActionEnum.TierUp)
                    {
                        // Hand the attempt, on the same branch with the work so far, to the next rung of the tier-up ladder.
                        string trigger = step.Reason == null ? failureReason : failureReason + " (" + step.Reason + ")";
                        if (await TryTierUpAsync(captain, mission, TierUpTrigger(trigger, exitInfo), capture, token).ConfigureAwait(false))
                        {
                            _MalformedToolCallExits.TryRemove(missionId, out int _);
                            _IterationLimitExits.TryRemove(missionId, out int _);
                            _Admiral.RequestDispatch();
                            return;
                        }
                        continue;
                    }
                    break;
                }

                // Provider usage-limit / auth failures will just fail again immediately, and a crash loop (N non-clean
                // failures inside the window) means the captain keeps dying on work: quarantine it out of the dispatch
                // pool. The decision is made before the captain is released, so it goes straight from Working to
                // Quarantined and is never Idle in between.
                RuntimeFailureKindEnum failureKind = exitInfo.FailureKind;
                bool interrupted = RuntimeFailureClassifier.IsInterruption(exitCode);
                bool quarantine = failureKind == RuntimeFailureKindEnum.UsageLimit || failureKind == RuntimeFailureKindEnum.AuthFailure
                    || (!interrupted && (failureKind == RuntimeFailureKindEnum.Crash || failureKind == RuntimeFailureKindEnum.Unclassified) && RecordCrashAndCheckLoop(captainId));
                // R17-2.6: an interruption that ran out of allowance names the cause and its count.
                if (interrupted && mission != null && mission.Status != MissionStatusEnum.Cancelled && !_Admiral.WorkRecovery.HasAllowance(mission, RecoveryCauseEnum.ProcessExit))
                    failureReason = ExhaustedInterruptionReason(mission, failureReason);
                else if (mission != null && RecoveryDecisionTable.RunsOnce(mission))
                    failureReason = failureReason.TrimEnd().TrimEnd('.') + ". It was not run again: " + RecoveryDecisionTable.RunsOnceReason;
                await HandleTerminalProcessExitFailureAsync(captain, mission, missionId, failureReason, exitInfo.FailureKind, token,
                    null, quarantine, exitInfo.ProviderError,
                    step: interrupted ? BlackBoxStepEnum.RedispatchExhausted : null, exitCode: exitCode).ConfigureAwait(false);
            }

            // Try to dispatch any pending missions now that capacity may have freed up
            _Admiral.RequestDispatch();
        }

        internal string ExhaustedInterruptionReason(Mission mission, string lastExit)
        {
            if (!MissionStateMachine.IsTerminalOrPostWork(mission.Status) && RecoveryDecisionTable.StoppedStatuses.Contains(mission.Status))
            {
                WorkRecoveryVerdict verdict = _Admiral.WorkRecovery.Decide(mission, RecoveryCauseEnum.ProcessExit, LandingModeEnum.MergeAndPush, "last: " + lastExit);
                if (verdict.Reason != null) return verdict.Reason;
            }
            return lastExit;
        }

        internal async Task HandleInterruptedProcessExitAsync(
            Captain captain,
            Mission mission,
            string missionId,
            int exitCode,
            CancellationToken token,
            RecoveryCauseEnum cause = RecoveryCauseEnum.ProcessExit)
        {
            // The recovery owner decides whether a freeze holds the work (AG-2.48); this site only carries the hold out.
            FreezeHold? hold = await _Admiral.LandingHolds.FindAsync(mission, token).ConfigureAwait(false);
            WorkRecoveryVerdict held = _Admiral.WorkRecovery.Decide(mission, cause, admission: AdmissionOf(hold));
            if (held.Action == WorkRecoveryActionEnum.HoldWhileFrozen)
            {
                await HoldFrozenAsync(captain, mission, hold!, held, token).ConfigureAwait(false);
                return;
            }

            // A Fail is carried out here too (a Release or Operate stage whatever allowance is left, AG-8.13: it may have taken effect), so
            // no caller starts the stage again from an allowance count alone.
            if (held.Action == WorkRecoveryActionEnum.Fail)
            {
                await HandleTerminalProcessExitFailureAsync(captain, mission, missionId, held.Reason!, RuntimeFailureKindEnum.Transient, token,
                    step: BlackBoxStepEnum.Interrupted).ConfigureAwait(false);
                return;
            }

            // The caller asked the recovery owner (R17-2.3); carrying the action out counts it against the cause only.
            UnlandedWorkRecovery.Spend(mission, cause);
            Dock? interruptedDock = String.IsNullOrEmpty(mission.DockId) ? null : await _Database.Docks.ReadAsync(mission.DockId, token).ConfigureAwait(false);
            if (interruptedDock != null && interruptedDock.Active && !String.IsNullOrEmpty(interruptedDock.WorktreePath))
            {
                // Bounded by the cause's allowance, which every caller checks with the recovery owner before entering.
                string stopped = cause == RecoveryCauseEnum.AdmiralRestart
                    ? "The Admiral restarted while the agent was running (Admiral restarts: " + mission.AdmiralRestartRecoveries + " of " + _Admiral.WorkRecovery.Limit(RecoveryCauseEnum.AdmiralRestart) + ")"
                    : "The agent process ended without reporting an exit (exit " + exitCode + "), for example after a server or Harbor restart";
                await TryResumeInPlaceAsync(captain, mission, stopped, token, default, cause).ConfigureAwait(false);
                return;
            }

            // Reclaim the dock and release the captain before resetting the mission (ReclaimDockAsync keys off
            // the explicit mission dock, so do it before clearing that reference).
            MissionStatusEnum observedStatus = mission.Status;
            await _Admiral.Recovery.ReclaimDockAsync(captain, mission, token).ConfigureAwait(false);
            await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);

            mission.RedispatchAttempts++;
            mission.CaptainId = null;
            mission.DockId = null;
            mission.ProcessId = null;
            mission.FailureReason = null;
            mission.FailureKind = null;
            mission.StartedUtc = null;
            mission.CompletedUtc = null;
            mission.TotalRuntimeMs = null;
            if (!await _Admiral.Transitions.TryTransitionAsync(mission, new[] { observedStatus }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false))
            {
                _Logging.Warn(_Header + "mission " + missionId + " left " + observedStatus + " while its interrupted exit was handled -- not re-dispatching");
                return;
            }

            _Logging.Warn(_Header + "mission " + missionId + " interrupted (process exit code " + exitCode +
                ", treated as a stop/restart cancellation rather than a failure); re-dispatching (" + RecoveryDecisionTable.CauseLabel(cause) + " " +
                UnlandedWorkRecovery.Used(mission, cause) + " of " + _Admiral.WorkRecovery.Limit(cause) + ") and leaving the voyage running");

            await _Admiral.EmitEventAsync("mission.redispatched",
                "Mission re-dispatched after interruption (exit code " + exitCode + "): " + mission.Title,
                entityType: "mission", entityId: mission.Id,
                captainId: captain.Id, missionId: mission.Id,
                vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);
        }

        internal async Task HandleTerminalProcessExitFailureAsync(
            Captain captain,
            Mission? mission,
            string missionId,
            string failureReason,
            RuntimeFailureKindEnum runtimeFailureKind,
            CancellationToken token,
            MissionFailureKindEnum? missionFailureKind = null,
            bool quarantineCaptain = false,
            RuntimeProviderError? providerError = null,
            BlackBoxStepEnum? step = null,
            StageCheckResult? check = null,
            int? exitCode = null)
        {
            bool missionFailed = false;
            MissionStatusEnum terminalStatusBefore = mission?.Status ?? MissionStatusEnum.InProgress;
            if (mission != null)
            {
                if (String.IsNullOrEmpty(mission.AgentOutput) && _Missions.OnGetMissionOutput != null)
                {
                    string? agentOutput = _Missions.OnGetMissionOutput(mission.Id);
                    if (!String.IsNullOrEmpty(agentOutput)) mission.AgentOutput = agentOutput;
                }

                MissionStatusEnum observedStatus = mission.Status;
                int? observedProcess = mission.ProcessId;
                for (int attempt = 1; attempt <= 3 && !missionFailed; attempt++)
                {
                    if (attempt > 1)
                    {
                        // An edit made while the exit was handled must not leave the mission running with no process.
                        Mission? edited = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
                        if (edited == null || !IsSameStoppedRun(edited, mission, observedStatus, observedProcess)) break;
                        edited.AgentOutput = mission.AgentOutput;
                        mission = edited;
                    }

                    DateTime observedVersion = mission.LastUpdateUtc;
                    mission.FailureReason = failureReason;
                    mission.FailureKind = missionFailureKind ?? FailureKindMapper.FromRuntimeExit(runtimeFailureKind, exitCode);
                    mission.ProcessId = null;
                    mission.CompletedUtc = DateTime.UtcNow;
                    MissionTransitionRequest exitFailure = new MissionTransitionRequest { To = MissionStatusEnum.Failed, ExpectedLastUpdateUtc = observedVersion };
                    exitFailure.AllowedFrom.Add(observedStatus);
                    missionFailed = await _Admiral.Transitions.TryTransitionAsync(mission, exitFailure, token).ConfigureAwait(false);
                }

                if (!missionFailed)
                {
                    _Logging.Warn(_Header + "mission " + missionId + " left " + observedStatus + " before its failed process exit was recorded -- keeping the newer state");
                    await _Admiral.EmitEventAsync("mission.exit_handler_stale", "Ignored a stale failure result for " + missionId,
                        entityType: "mission", entityId: missionId, missionId: missionId, token: token).ConfigureAwait(false);
                    return;
                }
            }

            if (mission != null && missionFailed)
            {
                _Logging.Warn(_Header + "mission " + missionId + " marked failed after process exit");
                await _Admiral.BlackBox.RecordMissionFailureAsync(mission, terminalStatusBefore, step ?? BlackBoxSiteFacts.ExecutionStepOf(runtimeFailureKind), context =>
                {
                    context.Captain = captain;
                    context.ExitCode = exitCode;
                    context.RuntimeFailureKind = runtimeFailureKind;
                    if (check != null)
                    {
                        context.CheckResults.Add(check);
                        context.FailingCommand = check.FailedCommand;
                        context.CommandExitCode = check.ExitCode;
                    }
                    if (providerError != null) context.Note = "Provider error: HTTP " + (providerError.HttpStatusCode?.ToString() ?? "?") + " " + (providerError.ErrorType ?? "") + " " + (providerError.Message ?? "");
                    if (quarantineCaptain) context.Note = (context.Note == null ? "" : context.Note + " ") + "Captain " + captain.Id + " was quarantined.";
                }, token).ConfigureAwait(false);

                await _Admiral.EmitEventAsync("mission.failed", "Mission failed: " + mission.Title + " (" + failureReason + ")",
                    entityType: "mission", entityId: mission.Id,
                    captainId: captain.Id, missionId: mission.Id,
                    vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);

                if (!String.IsNullOrEmpty(mission.VoyageId))
                {
                    await _Admiral.Recovery.HaltVoyageAsync(mission.VoyageId, mission.Id, failureReason, token).ConfigureAwait(false);
                }
            }

            await _Admiral.Recovery.ReclaimDockAsync(captain, mission, token).ConfigureAwait(false);

            // Decide the captain's next state first and write it once. Releasing to Idle and then marking it Stalled or
            // Quarantined left a gap in which dispatch could hand the broken captain another mission.
            bool captainUnavailable = RuntimeFailureClassifier.IsCaptainUnavailable(runtimeFailureKind);
            if (quarantineCaptain)
            {
                await QuarantineCaptainAsync(captain.Id, runtimeFailureKind, token, providerError).ConfigureAwait(false);
            }
            else if (captainUnavailable)
            {
                captain.State = CaptainStateEnum.Stalled;
                captain.Assignment = null;
                captain.ProcessId = null;
                captain.RecoveryAttempts = 0;
                captain.LastUpdateUtc = DateTime.UtcNow;
                await _Database.Captains.UpdateAsync(captain, token).ConfigureAwait(false);
                _Logging.Warn(_Header + "captain " + captain.Id + " marked Stalled after non-retryable runtime failure on mission " + missionId);
            }
            else
            {
                await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
                _Logging.Info(_Header + "captain " + captain.Id + " released to Idle after mission failure " + missionId);
            }

            await _Database.Captains.TryReleaseFromMissionAsync(captain.Id, missionId, token,
                emptyState: captainUnavailable ? CaptainStateEnum.Stalled : null).ConfigureAwait(false);

        }

        internal async Task<RecoveryDecision> DecideRuntimeExitAsync(Captain captain, Mission? mission, string missionId, int? exitCode,
            RuntimeExitInfo exitInfo, RecoveryPolicy policy, CancellationToken token)
        {
            RecoveryFacts facts = new RecoveryFacts(RecoverySiteEnum.RuntimeExit)
            {
                HasMission = mission != null,
                MissionCancelled = mission?.Status == MissionStatusEnum.Cancelled,
                RunsOnce = mission != null && RecoveryDecisionTable.RunsOnce(mission),
                RuntimeFailureKind = exitInfo.FailureKind,
                ExitCode = exitCode,
                // An interruption spends only the process-exit allowance (R17-2.4); the owner holds the limit.
                Redispatches = mission?.ProcessExitRecoveries ?? 0,
                RedispatchLimit = _Admiral.WorkRecovery.Limit(RecoveryCauseEnum.ProcessExit),
                Resumes = captain.RecoveryAttempts
            };
            RecoveryDecision interrupted = RecoveryPolicyEngine.Decide(facts, policy);
            if (interrupted.First.Action == RecoveryActionEnum.Redispatch) return interrupted;

            // The rest of the facts cost a read or update tracking state, so they are gathered only for a real failure.
            bool transient = exitInfo.FailureKind == RuntimeFailureKindEnum.Transient;
            if (!transient) await ForgetTransientOutageAsync(missionId).ConfigureAwait(false);
            facts.RepeatedMalformedToolCalls = TrackRepeatedExit(_MalformedToolCallExits, missionId,
                String.Equals(exitInfo.ProviderError?.ErrorType, OpenModelErrorPatterns.ToolCallParseError, StringComparison.OrdinalIgnoreCase));
            facts.RepeatedIterationLimit = TrackRepeatedExit(_IterationLimitExits, missionId, RuntimeFailureClassifier.IsIterationLimit(exitInfo.ProviderError));
            if (mission != null && transient)
            {
                facts.WithinOutageGrace = await WithinTransientOutageGraceAsync(mission.Id, policy.TransientGraceMinutes).ConfigureAwait(false);
                facts.EndpointBreakerOpen = _Settings.TierUpOnOpenEndpointBreaker && await _Missions.IsEndpointBreakerOpenAsync(captain, token).ConfigureAwait(false);
            }
            RecoveryDecision decision = RecoveryPolicyEngine.Decide(facts, policy);
            _Logging.Debug(_Header + "recovery for mission " + missionId + " after " + exitInfo.FailureKind + ": " + decision);
            return decision;
        }

        internal static bool TrackRepeatedExit(System.Collections.Concurrent.ConcurrentDictionary<string, int> exits, string missionId, bool matches)
        {
            if (!matches)
            {
                exits.TryRemove(missionId, out int _);
                return false;
            }
            return exits.AddOrUpdate(missionId, 1, (_, count) => count + 1) >= 2;
        }

        internal async Task ForgetTransientOutageAsync(string missionId)
        {
            if (_TransientOutageStarts.TryRemove(missionId, out DateTime _))
                await _RecoveryState.DeleteAsync(RecoveryStateKinds.TransientOutage, missionId, CancellationToken.None).ConfigureAwait(false);
        }

        internal TimeSpan TransientResumeDelay(int recoveryAttempts, int? retryAfterSeconds = null)
        {
            int baseSeconds = _Settings.TransientResumeDelaySeconds;
            TimeSpan backoff = TimeSpan.Zero;
            if (baseSeconds > 0)
            {
                double seconds = Math.Min(60, baseSeconds * Math.Pow(2, Math.Max(0, recoveryAttempts)));
                backoff = TimeSpan.FromSeconds(seconds * (0.75 + Random.Shared.NextDouble() * 0.5));
            }

            // RS-5.4: a rate-limited endpoint's Retry-After is honored, up to the cap past which the exit is a usage limit.
            if (!retryAfterSeconds.HasValue || retryAfterSeconds.Value <= 0) return backoff;
            TimeSpan stated = TimeSpan.FromSeconds(Math.Min(retryAfterSeconds.Value, RuntimeFailureClassifier.MaxTransientRetryAfterSeconds));
            return stated > backoff ? stated : backoff;
        }

        internal static RecoveryAdmissionStateEnum AdmissionOf(FreezeHold? hold)
        {
            return hold == null ? RecoveryAdmissionStateEnum.Open : RecoveryAdmissionStateEnum.Frozen;
        }

        // Carries out HoldWhileFrozen, which the recovery owner decided: keep what the work did on its branch, give the dock
        // and the captain back, and leave the mission Pending, where the dispatcher holds it as Frozen until the freeze is
        // released. Nothing is spent.
        internal async Task HoldFrozenAsync(Captain captain, Mission mission, FreezeHold hold, WorkRecoveryVerdict verdict, CancellationToken token)
        {
            await KeepDockWorkAsync(captain, mission, "before its freeze takes its dock", token).ConfigureAwait(false);
            MissionStatusEnum heldFrom = mission.Status;
            await _Admiral.Recovery.ReclaimDockAsync(captain, mission, token).ConfigureAwait(false);
            await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
            mission.CaptainId = null;
            mission.DockId = null;
            mission.ProcessId = null;
            mission.StartedUtc = null;
            if (!await _Admiral.Transitions.TryTransitionAsync(mission, new[] { heldFrom }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false)) return;
            _Logging.Info(_Header + "mission " + mission.Id + " stopped while freeze " + hold.FreezeId + " holds it; its work stays on branch "
                + (mission.BranchName ?? "(none)") + " and it waits until the freeze is released (" + verdict.Row.Name + ")");
            await _Admiral.EmitEventAsync(verdict.Row.EventType!, "Mission held by freeze " + hold.FreezeId + " after it stopped: " + mission.Title,
                entityType: "mission", entityId: mission.Id, missionId: mission.Id, vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);
        }

        // Commits what the captain had written to the mission's branch, before its dock goes.
        // Taking the telemetry forgets it, so a run is counted once whichever path handles its end.
        private async Task RecordSpentTokensAsync(Captain captain, Mission mission, CancellationToken token)
        {
            ChatTurnTelemetryRecorder? reported = _Missions.OnTakeMissionTelemetry?.Invoke(mission.Id);
            if (reported == null || (!reported.InputTokens.HasValue && !reported.OutputTokens.HasValue)) return;
            await TokenUsageCapture.CaptureAsync(
                _Database, _Logging, "mission",
                model: reported.Model ?? captain.Model,
                runtime: captain.Runtime.ToString(),
                tenantId: mission.TenantId,
                userId: null,
                vesselId: String.IsNullOrEmpty(mission.VesselId) ? null : mission.VesselId,
                captainId: captain.Id,
                sourceId: mission.Id,
                inputTokens: reported.InputTokens ?? 0,
                outputTokens: reported.OutputTokens ?? 0,
                cachedTokens: reported.CachedTokens,
                inputText: null,
                outputText: null,
                token: token,
                harborId: mission.AssignedHarborId).ConfigureAwait(false);
        }

        private async Task KeepDockWorkAsync(Captain captain, Mission mission, string when, CancellationToken token)
        {
            Dock? dock = String.IsNullOrEmpty(mission.DockId) ? null : await _Database.Docks.ReadAsync(mission.DockId, token).ConfigureAwait(false);
            if (dock == null || !dock.Active || String.IsNullOrEmpty(dock.WorktreePath)) return;
            try
            {
                await _Missions.CommitDockWorkAsync(mission, captain, dock, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is IOException || ex is TimeoutException)
            {
                _Logging.Warn(_Header + "could not commit mission " + mission.Id + "'s work " + when + ": " + ex.Message);
            }
        }

        // Whether the stored mission is still the run that this exit ended: an edit moved its version, nothing else.
        private static bool IsSameStoppedRun(Mission stored, Mission handled, MissionStatusEnum status, int? processId)
        {
            return stored.Status == status && stored.ProcessId == processId && stored.StartedUtc == handled.StartedUtc
                && String.Equals(stored.CaptainId, handled.CaptainId, StringComparison.Ordinal)
                && String.Equals(stored.DockId, handled.DockId, StringComparison.Ordinal);
        }

        internal async Task<bool> TryResumeInPlaceAsync(Captain captain, Mission mission, string failureReason, CancellationToken token, TimeSpan delay = default, RecoveryCauseEnum? cause = null)
        {
            // One resume per mission at a time: two paths (a stage-check result and an exit observed by the health check)
            // reaching here for the same stop must not launch two agents into one dock.
            if (!_ResumingMissions.TryAdd(mission.Id, 0))
            {
                _Logging.Info(_Header + "mission " + mission.Id + " is already being resumed; not resuming again (" + failureReason + ")");
                return true;
            }

            try
            {
                return await ResumeInPlaceAsync(captain, mission, failureReason, token, delay, cause).ConfigureAwait(false);
            }
            finally
            {
                _ResumingMissions.TryRemove(mission.Id, out _);
            }
        }

        internal async Task<bool> ResumeInPlaceAsync(Captain captain, Mission mission, string failureReason, CancellationToken token, TimeSpan delay, RecoveryCauseEnum? cause = null)
        {
            if (delay > TimeSpan.Zero)
            {
                // Back off before hitting the endpoint again. The captain keeps holding the mission meanwhile (its old
                // process is recorded as handled, so health checks do not relaunch it), and the resume stands down if the
                // mission was cancelled, stopped or reassigned during the wait.
                _Logging.Info(_Header + "mission " + mission.Id + " resumes in " + delay.TotalSeconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s after a transient failure");
                await Task.Delay(delay, token).ConfigureAwait(false);

                Mission? current = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                Captain? holder = await _Database.Captains.ReadAsync(captain.Id, token).ConfigureAwait(false);
                if (current == null || holder == null
                    || (current.Status != MissionStatusEnum.InProgress && current.Status != MissionStatusEnum.Assigned)
                    || !holder.HoldsMission(mission.Id))
                {
                    _Logging.Info(_Header + "mission " + mission.Id + " moved on while waiting to resume; not relaunching");
                    return true;
                }

                mission = current;
                captain = holder.ForMission(mission);
            }

            // A resume that finished just before this one already attached a new agent (a process other than the one this
            // call is replacing): the stop this call reports is handled, so launching again would put a second agent into
            // the dock.
            Mission? latest = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
            if (latest == null || MissionStateMachine.IsTerminalOrPostWork(latest.Status)) return true;
            if (latest.ProcessId.HasValue && latest.ProcessId != mission.ProcessId)
            {
                _Logging.Info(_Header + "mission " + mission.Id + " already has agent process " + latest.ProcessId.Value + "; not resuming again (" + failureReason + ")");
                return true;
            }

            if (latest.LastUpdateUtc != mission.LastUpdateUtc && IsSameStoppedRun(latest, mission, mission.Status, mission.ProcessId))
            {
                // Someone edited the mission while its stop was handled: resume the edited one, with what this stop counted.
                latest.ModelTimeoutRecoveries = mission.ModelTimeoutRecoveries;
                latest.ProcessExitRecoveries = mission.ProcessExitRecoveries;
                latest.AdmiralRestartRecoveries = mission.AdmiralRestartRecoveries;
                latest.HostLostRecoveries = mission.HostLostRecoveries;
                latest.NoOpRedispatchAttempts = mission.NoOpRedispatchAttempts;
                latest.RemoteUnavailableRecoveries = mission.RemoteUnavailableRecoveries;
                mission = latest;
            }

            Dock? dock = String.IsNullOrEmpty(mission.DockId) ? null : await _Database.Docks.ReadAsync(mission.DockId!, token).ConfigureAwait(false);
            bool dockless = mission.WorkspaceKind != WorkspaceKindEnum.Dock;
            if (!dockless && (dock == null || String.IsNullOrEmpty(dock.WorktreePath))) return false;

            int attempt = captain.RecoveryAttempts + 1;
            string note = dockless ? ScratchResumeNote(attempt, failureReason) : ResumeNote(attempt, failureReason);
            // An outage ridden out over many resumes repeats one failure; record it once instead of once per attempt.
            string? earlier = MissionNotes.Get(mission, MissionNoteKindEnum.Resume);
            if (earlier == null || !earlier.Contains(FailureReasonText.ForPrompt(failureReason.Trim()), StringComparison.Ordinal))
                MissionNotes.Set(mission, MissionNoteKindEnum.Resume, earlier == null ? note : earlier + "\n\n" + note);
            DateTime resumeVersion = mission.LastUpdateUtc;
            mission.ProcessId = null;
            mission.LastUpdateUtc = DateTime.UtcNow;
            if (!await _Database.Missions.TryUpdateIfUnchangedAsync(mission, resumeVersion, new[] { MissionStatusEnum.InProgress, MissionStatusEnum.Assigned, MissionStatusEnum.Testing }, token).ConfigureAwait(false)) return true;

            try
            {
                // A mission without a dock goes through Pending, and its launch writes the instructions.
                if (dock != null) await _Missions.RegenerateInstructionsAsync(mission, captain, dock, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is IOException || ex is TimeoutException)
            {
                _Logging.Warn(_Header + "could not rewrite the instructions for mission " + mission.Id + " before resuming: " + ex.Message);
            }

            _Logging.Warn(_Header + "mission " + mission.Id + " stopped (" + failureReason + "); resuming captain " + captain.Id + " in the same " + (dockless ? "workspace" : "dock") + " (attempt " + attempt + ")");
            await _Admiral.EmitEventAsync("mission.resumed", "Mission resumed in place after: " + failureReason,
                entityType: "mission", entityId: mission.Id, captainId: captain.Id, missionId: mission.Id,
                vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);

            if (cause.HasValue) await _Captains.TryRecoverAsync(captain, cause.Value, token).ConfigureAwait(false);
            else await _Captains.TryRecoverAsync(captain, token).ConfigureAwait(false);
            Mission? after = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
            return after != null && after.Status != MissionStatusEnum.Failed;
        }

        private static string ScratchResumeNote(int attempt, string failureReason)
        {
            return "## Earlier attempt " + attempt + " stopped\n" + FailureReasonText.ForPrompt(failureReason.Trim())
                + "\nThe files you wrote are still in your workspace, if you had one. Look at them first and continue from there.";
        }

        // What the relaunched captain reads about the attempt that stopped.
        internal static string ResumeNote(int attempt, string failureReason)
        {
            return "## Earlier attempt " + attempt + " stopped\n" + FailureReasonText.ForPrompt(failureReason.Trim())
                + "\nYour work so far is still in the working tree. Run git status and git diff to see it, keep what is right, and continue the mission from there. Do not start over."
                + " Every line in git diff was written by you during this mission: you may change or remove it, even where the instructions say not to change existing lines (that means lines that were there before the mission started)."
                + " Write files with plain content only, never with the line numbers that read_file shows.";
        }

        internal static TierUpMemory TierUpTrigger(string reason, RuntimeExitInfo exitInfo)
        {
            return new TierUpMemory(reason, BlackBoxSiteFacts.ExecutionStepOf(exitInfo.FailureKind))
            {
                RuntimeFailureKind = exitInfo.FailureKind,
                ExitCode = exitInfo.ExitCode
            };
        }

        internal async Task<bool> TryTierUpAsync(Captain captain, Mission mission, TierUpMemory memory, StageAttemptCapture capture, CancellationToken token)
        {
            // RS-5.6: the next rung of the employee's tier-up ladder, or a strictly stronger captain; standalone missions
            // tier up too, up to MaxTierUps hops.
            TierUpChoice? choice = await _Missions.ChooseTierUpAsync(mission, captain.Id, token).ConfigureAwait(false);
            if (choice == null) return false;

            // Keep the work so far on the branch before the dock goes.
            Dock? dock = String.IsNullOrEmpty(mission.DockId) ? null : await _Database.Docks.ReadAsync(mission.DockId!, token).ConfigureAwait(false);
            if (dock != null)
            {
                try
                {
                    await _Missions.CommitDockWorkAsync(mission, captain, dock, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is IOException || ex is TimeoutException)
                {
                    _Logging.Warn(_Header + "could not commit mission " + mission.Id + "'s work before tiering up: " + ex.Message);
                }

                // The tier-up record compares this commit with the finished branch (kept or replaced).
                capture.TieredUpCommit = await TryReadDockHeadAsync(dock, token).ConfigureAwait(false);
            }

            if (!await _Missions.ApplyTierUpAsync(mission, captain, choice, memory, token).ConfigureAwait(false))
                return true;

            await _Admiral.Recovery.ReclaimDockAsync(captain, mission, token).ConfigureAwait(false);
            await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);

            capture.TieredUpToCaptainId = choice.Captain.Id;
            await _Admiral.EmitEventAsync("mission.tiered_up", "Mission tiered up to " + choice.Captain.Name + " (" + choice.Describe() + ") after " + captain.Name + " could not finish: " + mission.Title,
                entityType: "mission", entityId: mission.Id, captainId: choice.Captain.Id, missionId: mission.Id,
                vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);
            try
            {
                _Notifications?.MissionTieredUp(mission, choice.Captain);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "tier-up notification for mission " + mission.Id + " failed: " + ex.Message);
            }

            return true;
        }

        internal async Task<string?> TryReadDockHeadAsync(Dock dock, CancellationToken token)
        {
            if (String.IsNullOrEmpty(dock.WorktreePath)) return null;
            DockHostResolver? hosts = (_Missions as MissionService)?.DockHosts;
            if (hosts == null) return null;
            try
            {
                return await hosts.ForDock(dock).Git.GetHeadCommitHashAsync(dock.WorktreePath!, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Debug(_Header + "could not read the head of dock " + dock.Id + ": " + ex.Message);
                return null;
            }
        }

        internal async Task<bool> TryRerouteAfterLoginSignOutAsync(Captain captain, Mission mission, string missionId, RuntimeExitInfo exitInfo, CancellationToken token)
        {
            if (!RuntimeLoginLaunchFailure.ShouldVerify(captain, exitInfo.FailureKind)) return false;
            // The process ran, so an operations stage may have changed something: another login does not take it up.
            if (RecoveryDecisionTable.RunsOnce(mission)) return false;
            ICaptainLoginVerifier? verify = _LoginVerifier;
            if (verify == null) return false;
            if (!_Admiral.WorkRecovery.HasAllowance(mission, RecoveryCauseEnum.ProcessExit)) return false;

            RuntimeLogin? login;
            try
            {
                login = await verify.VerifyCaptainLoginAsync(captain, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not verify runtime login " + captain.LoginId + " after mission " + missionId + " failed: " + ex.GetType().Name);
                return false;
            }

            if (login == null || !RuntimeLoginLaunchFailure.IsSignedOut(login.Status)) return false;

            MissionStatusEnum observedStatus = mission.Status;
            await KeepDockWorkAsync(captain, mission, "before giving its dock back", token).ConfigureAwait(false);
            await _Admiral.Recovery.ReclaimDockAsync(captain, mission, token).ConfigureAwait(false);
            await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);

            UnlandedWorkRecovery.Spend(mission, RecoveryCauseEnum.ProcessExit);
            mission.RedispatchAttempts++;
            mission.CaptainId = null;
            mission.DockId = null;
            mission.ProcessId = null;
            mission.FailureReason = null;
            mission.FailureKind = null;
            mission.StartedUtc = null;
            mission.CompletedUtc = null;
            mission.TotalRuntimeMs = null;
            if (!await _Admiral.Transitions.TryTransitionAsync(mission, new[] { observedStatus }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false))
            {
                _Logging.Warn(_Header + "mission " + missionId + " left " + observedStatus + " while its signed-out login was handled -- not re-dispatching");
                return true;
            }

            // The probe's gate skipped this captain while it held the mission; now that it is idle, hold it with the
            // login's other captains until the login verifies again.
            await RuntimeLoginCaptainGate.ApplyAsync(_Database, login, token).ConfigureAwait(false);

            _Logging.Warn(_Header + "mission " + missionId + " failed on captain " + captain.Id + " because runtime login " + login.Id + " is " + login.Status
                + "; returned it to routing (process exits " + mission.ProcessExitRecoveries + " of " + _Admiral.WorkRecovery.Limit(RecoveryCauseEnum.ProcessExit) + ") and left the voyage running");
            await _Admiral.EmitEventAsync("mission.redispatched",
                "Mission re-dispatched because runtime login " + login.Name + " is " + login.Status + ": " + mission.Title,
                entityType: "mission", entityId: mission.Id,
                captainId: captain.Id, missionId: mission.Id,
                vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Handle an interrupted (cancelled/vanished) captain process by re-dispatching its mission instead of
        /// terminally failing it. Used for negative exit codes (a stop/shutdown cancellation or a missing PID),
        /// which are not genuine agent failures. The dock and captain are reclaimed, the mission is reset to
        /// Pending for a fresh assignment, and the voyage is left running. Bounded by the caller against
        /// <see cref="ArmadaSettings.MaxNoOpRedispatchAttempts"/>.
        /// </summary>
        internal async Task<bool> WithinTransientOutageGraceAsync(string missionId, int? graceMinutesOverride = null)
        {
            int graceMinutes = graceMinutesOverride ?? _Settings.TransientOutageGraceMinutes;
            if (graceMinutes <= 0) return false;
            DateTime now = DateTime.UtcNow;
            DateTime started = _TransientOutageStarts.GetOrAdd(missionId, now);
            // The start is kept across a restart, so restarting the Admiral during an outage does not grant a new grace.
            if (started == now)
                await _RecoveryState.SaveAsync(RecoveryStateKinds.TransientOutage, missionId, new TransientOutageRecord { StartedUtc = started },
                    started.AddMinutes(graceMinutes).AddDays(1), CancellationToken.None).ConfigureAwait(false);
            if (now - started < TimeSpan.FromMinutes(graceMinutes)) return true;
            await ForgetTransientOutageAsync(missionId).ConfigureAwait(false);
            return false;
        }

        /// <summary>
        /// Move a captain into the Quarantined state for the configured window so tier selection stops
        /// handing it work until its provider condition clears. Re-reads the captain to override any
        /// release-to-Idle that just happened during failure handling.
        /// </summary>
        /// <summary>
        /// Record a captain crash and report whether it has now crashed at least the configured threshold of
        /// times within the configured window (a crash loop). Clears the record once the loop is detected so
        /// the counter restarts after quarantine. Tracking is in-memory: a restart resets the counter, which
        /// is the intended behavior for a fresh process.
        /// </summary>
        internal bool RecordCrashAndCheckLoop(string captainId)
        {
            int threshold = _Settings.CaptainCrashLoopThreshold;
            if (threshold <= 0) return false;

            // Crash times are monotonic timestamps: on the wall clock a sleep/wake jump between two crashes pushed the
            // earlier one out of the window, and a backward step kept old crashes in it.
            long now = _Admiral.Time.GetTimestamp();
            TimeSpan window = TimeSpan.FromMinutes(Math.Max(1, _Settings.CaptainCrashLoopWindowMinutes));

            List<long> times = _CaptainCrashTimes.GetOrAdd(captainId, _ => new List<long>());
            lock (times)
            {
                times.RemoveAll(t => _Admiral.Time.GetElapsedTime(t, now) > window);
                times.Add(now);
                if (times.Count >= threshold)
                {
                    times.Clear();
                    return true;
                }
                return false;
            }
        }

        internal async Task QuarantineCaptainAsync(string captainId, RuntimeFailureKindEnum kind, CancellationToken token, RuntimeProviderError? providerError = null)
        {
            Captain? captain = await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
            if (captain == null) return;

            string reason = kind switch
            {
                RuntimeFailureKindEnum.AuthFailure => "provider auth failure",
                RuntimeFailureKindEnum.Crash => "crash loop",
                RuntimeFailureKindEnum.Unclassified => "crash loop",
                _ => "provider usage limit"
            };

            // Prefer the provider's stated reset time (from the structured provider error: an explicit reset time
            // or Retry-After) over the configured backoff, but never trust an out-of-range value into the window.
            DateTime nowUtc = DateTime.UtcNow;
            DateTime until = nowUtc.AddMinutes(_Settings.CaptainQuarantineMinutes);
            if (ProviderResetParser.TryGetResetUtc(providerError, nowUtc, out DateTime? resetUtc) && resetUtc.HasValue)
            {
                until = resetUtc.Value;
                reason += " (provider reset time)";
            }

            captain.State = CaptainStateEnum.Quarantined;
            captain.QuarantineReason = reason;
            captain.QuarantineUntilUtc = until;
            captain.Assignment = null;
            captain.ProcessId = null;
            captain.LastUpdateUtc = DateTime.UtcNow;
            await _Database.Captains.UpdateAsync(captain, token).ConfigureAwait(false);

            _Logging.Warn(_Header + "quarantined captain " + captain.Id + " (" + reason + ") until " + captain.QuarantineUntilUtc.Value.ToString("o"));
            await _Admiral.EmitEventAsync("captain.quarantined",
                "Captain " + captain.Name + " quarantined: " + reason,
                entityType: "captain", entityId: captain.Id, captainId: captain.Id, token: token).ConfigureAwait(false);

            // A usage limit belongs to the captain's runtime login: its idle siblings on that login wait for the same
            // reset, and captains on other logins keep working.
            if (kind == RuntimeFailureKindEnum.UsageLimit && captain.LoginId != null)
            {
                string siblingReason = reason + " on shared login";
                List<Captain> siblings = await RuntimeLoginSiblingQuarantine.QuarantineAsync(_Database, captain, siblingReason, until, token).ConfigureAwait(false);
                RuntimeLoginTelemetry.Cooldown(captain.Runtime, siblings.Count + 1);
                foreach (Captain sibling in siblings)
                {
                    _Logging.Warn(_Header + "quarantined captain " + sibling.Id + " (" + siblingReason + ") until " + until.ToString("o"));
                    await _Admiral.EmitEventAsync("captain.quarantined",
                        "Captain " + sibling.Name + " quarantined: " + siblingReason,
                        entityType: "captain", entityId: sibling.Id, captainId: sibling.Id, token: token).ConfigureAwait(false);
                }
            }
        }

        internal static bool IsReusedRecordedProcess(int processId, Mission? mission)
        {
            // Only an exact start time recorded for this very process id can prove reuse here; without one these checks
            // keep their existing plain liveness behavior.
            if (mission?.ProcessStartedPid != processId || !mission.ProcessStartedUtc.HasValue) return false;
            return ProcessSupervisor.CheckIdentity(processId, null, mission.ProcessStartedPid, mission.ProcessStartedUtc) == ProcessIdentityEnum.Reused;
        }

        #endregion
    }
}
