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
    /// The Admiral health phase for one working captain and its assignments: liveness, stall, maximum runtime,
    /// confirmed stops and verification. Split from AdmiralService (R17-3.2).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class AdmiralCaptainHealthCheck
    {
        #region Private-Members

        private readonly string _Header = "[AdmiralCaptainHealthCheck] ";
        private readonly AdmiralService _Admiral;
        private readonly ICaptainService _Captains;
        private readonly DatabaseDriver _Database;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<int, int> _ExitsInProgress;
        private readonly CaptainLinkMonitor _LinkMonitor;
        private readonly LoggingModule _Logging;
        private readonly IMissionService _Missions;
        private readonly IAgentProcessMonitor? _Processes;
        private readonly ArmadaSettings _Settings;
        private readonly TimeoutPolicyCache _Timeouts;
        private readonly ConcurrentDictionary<string, byte> _VerificationsInProgress;
        private readonly DateTime _StartedUtc;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal AdmiralCaptainHealthCheck(AdmiralService admiral)
        {
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Captains = admiral.Captains;
            _Database = admiral.Database;
            _ExitsInProgress = admiral.ExitsInProgress;
            _LinkMonitor = admiral.LinkMonitor;
            _Logging = admiral.Logging;
            _Missions = admiral.Missions;
            _Processes = admiral.Processes;
            _Settings = admiral.Settings;
            _Timeouts = admiral.Timeouts;
            _VerificationsInProgress = admiral.VerificationsInProgress;
            _StartedUtc = admiral.UtcNow();
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Process health check for a single captain. Isolated so exceptions in one captain
        /// do not prevent processing of other captains.
        /// </summary>
        internal async Task HealthCheckCaptainAsync(Captain captain, CancellationToken token)
        {
            // Exit handling owns stage checks and resume, including the period with no replacement PID.
            // Check before releasing a post-work captain, not only before probing its old process.
            if (_Admiral.IsExitBeingHandled(captain.Assignment?.Id)
                || (captain.ProcessId.HasValue && _ExitsInProgress.ContainsKey(captain.ProcessId.Value))) return;

            // Look up the mission carried by this explicit runtime context
            Mission? mission = null;
            if (!String.IsNullOrEmpty(captain.Assignment?.Id))
            {
                mission = await _Database.Missions.ReadAsync(captain.Assignment!.Id!, token).ConfigureAwait(false);
            }

            // Asked again after the read: an exit claimed in between is why the row has no process id.
            if (_Admiral.IsExitBeingHandled(mission?.Id)) return;

            if (mission?.Status == MissionStatusEnum.Verifying)
            {
                if (captain.ProcessId.HasValue)
                    await _Admiral.HandleProcessExitAsync(captain.ProcessId.Value, 0, captain.Id, mission.Id, token).ConfigureAwait(false);
                return;
            }

            if (mission != null)
            {
                // The captain's copy can be older than the row just read (a launch may have been stored in between). Everything
                // below judges, and stops, the run in the row.
                if (!String.IsNullOrEmpty(mission.CaptainId) && mission.CaptainId != captain.Id) return;
                captain.Assignment = mission;
                captain.ProcessId = mission.ProcessId ?? captain.ProcessId;
                captain.RecoveryAttempts = mission.StallRecoveryAttempts;
                captain.LastHeartbeatUtc = mission.LastHeartbeatUtc ?? mission.StartedUtc ?? mission.CreatedUtc;
            }

            if (mission != null && mission.Status == MissionStatusEnum.WorkProduced)
            {
                TimeSpan workProducedAge = DateTime.UtcNow - mission.LastUpdateUtc;
                if (workProducedAge < AdmiralService.WorkProducedReleaseGracePeriod)
                {
                    _Logging.Debug(_Header + "captain " + captain.Id + " mission " + captain.Assignment?.Id +
                        " is freshly WorkProduced (" + workProducedAge.TotalSeconds.ToString("F1") +
                        "s) - deferring captain release while handoff/landing completes");
                    return;
                }
            }

            // Check for terminal mission state (e.g. server restart between completion and release)
            if (mission != null &&
                MissionStateMachine.IsTerminalOrPostWork(mission.Status))
            {
                _Logging.Warn(_Header + "captain " + captain.Id + " has terminal/post-work mission " + captain.Assignment?.Id + " (status: " + mission.Status + ") - releasing to Idle");
                await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
                return;
            }

            bool isActive = mission != null &&
                (mission.Status == MissionStatusEnum.InProgress ||
                 mission.Status == MissionStatusEnum.Assigned ||
                 mission.Status == MissionStatusEnum.Review ||
                 mission.Status == MissionStatusEnum.Testing);

            if (!isActive && captain.ProcessId == null)
            {
                // Orphaned captain - Working state but no active mission and no process.
                _Logging.Warn(_Header + "captain " + captain.Id + " is Working but has no active mission or process - releasing to Idle");
                await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
                return;
            }

            // Determine the process ID to check
            int? processId = captain.ProcessId ?? mission?.ProcessId;
            if (processId.HasValue && _Processes?.IsProcessAwaitingReconnect(processId.Value) == true) return;

            if (processId == null && isActive && await HoldForLaunchAsync(captain, mission!, token).ConfigureAwait(false)) return;

            // A stall-recovery relaunch that was refused (requireHarborForLaunch with the user's Harbor offline) leaves
            // the captain Working on its active mission with no process and a spent recovery attempt. Treat it as a
            // live but silent process so the stall check below retries recovery (the Harbor may have reconnected) or
            // fails the mission once the attempts run out.
            bool awaitingRecoveryRelaunch = processId == null && isActive && captain.RecoveryAttempts > 0;
            if (processId == null && !awaitingRecoveryRelaunch) return;

            bool isAlive = false;
            int exitCode = -1;

            // An agent that outlived the Admiral that launched it: its output and its exit code went to the old process, so
            // only its calls to Armada and its process are left to judge it by.
            bool outlived = false;

            if (awaitingRecoveryRelaunch)
            {
                isAlive = true;
            }
            // A process this admiral launched and still tracks is owned by its runtime's exit callback, which reports the
            // real outcome. Probing the OS here would misread an in-process ApiEndpoint loop (synthetic process id) or a
            // Harbor-hosted process as vanished and race the callback with a second, conflicting exit decision.
            else if (_Processes != null && _Processes.IsProcessTracked(processId!.Value))
            {
                isAlive = true;
            }
            else if (_ExitsInProgress.ContainsKey(processId!.Value))
            {
                // This admiral's exit handler for the process is still running (a stage check can take many minutes):
                // it owns the outcome for as long as it runs, beyond the time-limited handled-exit record below.
                _Logging.Debug(_Header + "captain " + captain.Id + " process " + processId + " exit is still being handled -- skipping");
                return;
            }
            else if (_Processes != null && _Processes.IsProcessExitHandled(processId!.Value))
            {
                // The exit callback already fired for this process: its async handler owns the outcome, so the
                // health check must not race it with a second, conflicting decision.
                _Logging.Debug(_Header + "captain " + captain.Id + " process " + processId +
                    " exit callback already fired -- skipping health check to avoid racing its handler");
                return;
            }
            else
            {
                try
                {
                    System.Diagnostics.Process process = System.Diagnostics.Process.GetProcessById(processId!.Value);
                    if (process.HasExited)
                    {
                        isAlive = false;
                        try { exitCode = process.ExitCode; }
                        catch { }
                    }
                    else if (AdmiralProcessExitHandler.IsReusedRecordedProcess(processId.Value, mission))
                    {
                        // The id belongs to a later process than the recorded local launch: the agent is gone.
                        _Logging.Warn(_Header + "captain " + captain.Id + " process " + processId + " is a later process reusing the agent's id; treating the agent as exited");
                        isAlive = false;
                    }
                    else
                    {
                        isAlive = true;
                    }
                }
                catch (ArgumentException)
                {
                    // A missing PID could mean the agent crashed, was killed externally, or the OS
                    // recycled the PID. Only a confirmed clean exit should be treated as success.
                    isAlive = false;
                    exitCode = -1;
                }

                outlived = _Processes != null && mission?.ProcessStartedPid == processId;
            }

            // The result it handed in through a submit tool says that it finished, where its exit code cannot.
            if (!isAlive && exitCode < 0 && outlived && await HandedInAsync(mission!, token).ConfigureAwait(false)) exitCode = 0;

            string missionId = captain.Assignment?.Id ?? "unknown";

            if (!isAlive && exitCode != 0 && mission != null && mission.ProcessId.HasValue)
            {
                // Claim the exit so the callback (or a second health check) cannot also handle it.
                if (!await _Database.Missions.TryClaimProcessExitAsync(mission.Id, processId!.Value, token).ConfigureAwait(false))
                {
                    _Logging.Debug(_Header + "captain " + captain.Id + " process " + processId + " exit for mission " + mission.Id + " is already handled or belongs to an earlier attempt -- skipping");
                    return;
                }

                Mission? claimedMission = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                if (claimedMission == null || claimedMission.ProcessId.HasValue || claimedMission.CaptainId != captain.Id
                    || claimedMission.Status != mission.Status || claimedMission.StartedUtc != mission.StartedUtc) return;
                mission = claimedMission;
                captain.Assignment = mission;
                if (captain.Runtime == AgentRuntimeEnum.Pi || captain.Runtime == AgentRuntimeEnum.Codex)
                {
                    Dock? interruptedDock = await MissionDockResolver.ReadAsync(_Database, mission, token).ConfigureAwait(false);
                    if (interruptedDock != null && !DockHostResolver.IsHarborDock(interruptedDock) && !String.IsNullOrEmpty(interruptedDock.WorktreePath))
                    {
                        if (captain.Runtime == AgentRuntimeEnum.Pi) PiProjectMcpConfig.RemoveGenerated(interruptedDock.WorktreePath);
                        AdmiralRecoveryPhases.RemoveGeneratedInstructionsFile(interruptedDock.WorktreePath, MissionPromptBuilder.GetInstructionsFileName(captain.Runtime.ToString()));
                    }
                }
            }

            if (!isAlive)
            {
                if (exitCode == 0)
                {
                    // A clean exit still needs the same stage check as a runtime callback.
                    _Logging.Info(_Header + "captain " + captain.Id + " process " + processId + " completed successfully for mission " + missionId);

                    // Emit captain.completed event
                    await _Admiral.EmitEventAsync("captain.completed", "Captain " + captain.Id + " process " + processId + " exited successfully",
                        entityType: "captain", entityId: captain.Id,
                        captainId: captain.Id, missionId: missionId, token: token).ConfigureAwait(false);

                    await _Admiral.HandleProcessExitAsync(processId!.Value, 0, captain.Id, missionId, token).ConfigureAwait(false);
                }
                else
                {
                    _Logging.Warn(_Header + "captain " + captain.Id + " process " + processId + " exited with code " + exitCode + " for mission " + missionId);

                    // Emit captain.completed event (process exited, even if non-zero)
                    await _Admiral.EmitEventAsync("captain.completed", "Captain " + captain.Id + " process " + processId + " exited with code " + exitCode,
                        entityType: "captain", entityId: captain.Id,
                        captainId: captain.Id, missionId: missionId, token: token).ConfigureAwait(false);

                    // A negative exit code signals an interruption rather than a genuine agent failure:
                    // the runtime maps OperationCanceledException (a stop/shutdown) to -1, and the health
                    // monitor uses -1 for a vanished PID. Real agent/model/config failures exit with a
                    // positive code. Re-dispatch an interrupted mission (bounded by MaxNoOpRedispatchAttempts)
                    // instead of terminally failing the voyage, so a server/harbor restart or reconnect does
                    // not nuke an otherwise-fine pipeline. Genuine, repeatable interruptions still fail once
                    // the redispatch budget is exhausted.
                    RecoveryDecision lost = RecoveryPolicyEngine.Decide(new RecoveryFacts(RecoverySiteEnum.ProcessLost)
                    {
                        HasMission = mission != null,
                        MissionCancelled = mission?.Status == MissionStatusEnum.Cancelled,
                        ExitCode = exitCode,
                        Redispatches = mission?.ProcessExitRecoveries ?? 0,
                        RedispatchLimit = _Admiral.WorkRecovery.Limit(RecoveryCauseEnum.ProcessExit)
                    });
                    if (lost.First.Action == RecoveryActionEnum.Redispatch && mission != null)
                    {
                        await _Admiral.ProcessExits.HandleInterruptedProcessExitAsync(captain, mission, missionId, exitCode, token).ConfigureAwait(false);
                        return;
                    }

                    // The health monitor only knows the exit code (no structured provider error reached it).
                    RuntimeExitInfo healthExitInfo = RuntimeFailureClassifier.Decide(exitCode, null);
                    string healthReason = healthExitInfo.Describe();
                    bool interrupted = RuntimeFailureClassifier.IsInterruption(exitCode);
                    if (interrupted && mission != null && mission.Status != MissionStatusEnum.Cancelled && !_Admiral.WorkRecovery.HasAllowance(mission, RecoveryCauseEnum.ProcessExit))
                        healthReason = _Admiral.ProcessExits.ExhaustedInterruptionReason(mission, healthReason);
                    await _Admiral.ProcessExits.HandleTerminalProcessExitFailureAsync(captain, mission, missionId, healthReason, healthExitInfo.FailureKind, token,
                        step: interrupted ? BlackBoxStepEnum.RedispatchExhausted : null, exitCode: exitCode).ConfigureAwait(false);
                }
            }
            else
            {
                // Process is alive: do NOT update heartbeat here.
                // Heartbeat should only be updated when the agent produces actual output
                // (handled by HandleAgentOutput in ArmadaServer). Updating it here from the
                // health check would mask stalled agents that are technically running but
                // producing no output.

                // A captain on a Harbor that lost its link is unreachable, not stalled; a captain whose stop was not
                // confirmed waits (with backoff) instead of re-entering recovery on every health check.
                if (processId.HasValue && !awaitingRecoveryRelaunch)
                {
                    CaptainLinkCheck link = await _LinkMonitor.CheckLinkEpisodeAsync(captain, mission, processId.Value, token).ConfigureAwait(false);
                    if (_Admiral.IsExitBeingHandled(mission?.Id)) return;
                    if (link.ConfirmedStopPurpose.HasValue)
                        await ContinueAfterConfirmedStopAsync(captain, mission, link.ConfirmedStopPurpose.Value, token).ConfigureAwait(false);
                    if (link.Handled) return;
                }

                // RS-8.8: the stall threshold, tool-wait limit, maximum runtime and first-output time in effect for
                // this captain's model (profile override, else scaled from its measured speed, else the global setting).
                TimeoutPolicy timeouts = await _Timeouts.ResolveAsync(captain, token).ConfigureAwait(false);

                // Hard runaway backstop: force-fail a mission that has run past the configured
                // max-runtime ceiling, independent of stall detection (a mission emitting steady
                // output would never trip the stall path). 0 disables the cap.
                if (timeouts.MaxRuntimeMinutes > 0 &&
                    mission != null &&
                    mission.StartedUtc.HasValue &&
                    (DateTime.UtcNow - mission.StartedUtc.Value).TotalMinutes > timeouts.MaxRuntimeMinutes)
                {
                    _Logging.Warn(_Header + "captain " + captain.Id + " mission " + missionId +
                        " exceeded max runtime of " + timeouts.MaxRuntimeMinutes + " min - force-failing runaway");
                    string? work = captain.ProcessId.HasValue ? _Processes?.DescribeRunningWork(captain.ProcessId.Value) : null;

                    if (_Captains.OnStopAgent != null)
                    {
                        try { await _Captains.OnStopAgent.Invoke(captain).ConfigureAwait(false); }
                        catch (Exception ex)
                        {
                            await _LinkMonitor.RecordUnconfirmedStopAsync(captain, mission, CaptainStopPurposeEnum.MaxRuntime, ex, token).ConfigureAwait(false);
                            return;
                        }
                    }

                    await SettleConfirmedStopAsync(captain, mission, token).ConfigureAwait(false);
                    await FailMaxRuntimeAsync(captain, mission, token, timeouts.MaxRuntimeMinutes, work).ConfigureAwait(false);
                    return;
                }

                // R17-4.4: a stage that used its budget is handled by the overrun action before stall detection.
                StageTimeSettings? stageTime = null;
                if (mission != null)
                {
                    stageTime = await _Admiral.StageOverruns.ResolveAsync(captain, mission, token).ConfigureAwait(false);
                    if (await _Admiral.StageOverruns.CheckBudgetAsync(captain, mission, stageTime, token).ConfigureAwait(false)) return;
                }

                // Check for stall (no output for too long). Until the mission's first output the first-output time
                // applies instead of the stall threshold.
                DateTime? outputHeartbeat = LastRunActivityUtc(captain, mission);
                if (outlived && outputHeartbeat < _StartedUtc) outputHeartbeat = _StartedUtc;
                if (outputHeartbeat.HasValue)
                {
                    DateTime nowUtc = _Admiral.UtcNow();
                    TimeSpan elapsed = nowUtc - outputHeartbeat.Value;
                    DateTime? toolStarted = processId.HasValue ? _Processes?.GetToolWaitStartedUtc(processId.Value) : null;
                    bool awaitingFirstOutput = timeouts.FirstOutputMinutes != timeouts.StallThresholdMinutes && AwaitingFirstOutput(mission);
                    int stallMinutes = awaitingFirstOutput ? timeouts.FirstOutputMinutes : timeouts.StallThresholdMinutes;
                    // R17-4.5: an API captain enforces its own first-response timeout and reports it; the stall path waits
                    // past it, so one slow first response is not also counted as a model timeout.
                    int firstResponseMinutes = StageOverrunHandler.FirstResponseWaitMinutes(captain, stageTime);
                    if (AwaitingFirstOutput(mission) && firstResponseMinutes > stallMinutes)
                    {
                        awaitingFirstOutput = true;
                        stallMinutes = firstResponseMinutes;
                    }
                    // Its work between two calls to Armada cannot be seen, so it gets the time of one quiet tool call.
                    if (outlived) stallMinutes = Math.Max(stallMinutes, timeouts.ToolWaitHardLimitMinutes);
                    if (RuntimeToolWaitTracker.IsStalled(nowUtc, outputHeartbeat, toolStarted,
                        stallMinutes, timeouts.ToolWaitHardLimitMinutes))
                    {
                        if (mission != null && !await IsStillThisRunAsync(mission, token).ConfigureAwait(false))
                        {
                            _Logging.Debug(_Header + "mission " + mission.Id + " moved on while it was judged; the next health check judges the run it has now");
                            return;
                        }

                        _Logging.Warn(_Header + "captain " + captain.Id + " appears stalled (" + elapsed.TotalMinutes.ToString("F1") + " min since "
                            + (awaitingFirstOutput ? "launch with no output" : "last heartbeat") + ")");
                        ArmadaMetrics.CaptainStalls.Add(1);
                        string stallReason = StallReason(elapsed.TotalMinutes, stallMinutes, awaitingFirstOutput);
                        CaptainLinkEpisode? pending = _LinkMonitor.PendingStopEpisode(captain);
                        int retryDelay = pending != null ? CaptainLinkMonitor.NextRetryDelayMinutes(pending) : 1;
                        // R17-2.4: a stall spends the model-timeout allowance (also capped by the captain's MaxRecoveryAttempts).
                        int stallLimit = _Admiral.WorkRecovery.Limit(RecoveryCauseEnum.ModelTimeout);
                        // The captain's own attempts count too: a stop that could not be confirmed spends one before the
                        // relaunch, and the limit is never above the captain's MaxRecoveryAttempts.
                        int stallsUsed = Math.Max(mission?.ModelTimeoutRecoveries ?? 0, captain.RecoveryAttempts);
                        // An operations stage is stopped and fails: its commands may have taken effect.
                        bool runsOnce = mission != null && RecoveryDecisionTable.RunsOnce(mission);
                        bool underLimit = stallsUsed < stallLimit && !runsOnce;
                        string recovery;
                        if (pending != null)
                            recovery = (underLimit
                                ? "Automatic recovery " + (stallsUsed + 1) + " of " + stallLimit + " is attempted"
                                : "Automatic stall recovery is exhausted; stopping the process is attempted again")
                                + " after waiting for the stop of the previous job, requested " + pending.StopRequestedUtc!.Value.ToString("u") + ", which is still not confirmed. No replacement is launched until it is. ";
                        else
                            recovery = underLimit
                                ? "Automatic recovery " + (stallsUsed + 1) + " of " + stallLimit + " will be attempted. "
                                : runsOnce ? "It was not run again: " + RecoveryDecisionTable.RunsOnceReason + " "
                                : "Automatic stall recovery is exhausted. ";
                        CaptainStalledPayload stalledPayload = new CaptainStalledPayload
                        {
                            CaptainId = captain.Id,
                            MissionId = mission?.Id,
                            HarborId = _LinkMonitor.ProcessHarbor(processId),
                            ProcessId = processId,
                            IdleMinutes = Math.Round(elapsed.TotalMinutes, 1),
                            StallThresholdMinutes = stallMinutes,
                            Attempt = underLimit ? stallsUsed + 1 : 0,
                            MaxAttempts = stallLimit,
                            WaitingOnStop = pending != null,
                            RetryDelayMinutes = retryDelay,
                            NextRetryUtc = nowUtc.AddMinutes(retryDelay)
                        };
                        await _Admiral.EmitEventAsync("captain.stalled", stallReason + " " + recovery + AdmiralService.StallRemediation,
                            entityType: "captain", entityId: captain.Id, captainId: captain.Id,
                            missionId: mission?.Id, vesselId: mission?.VesselId, voyageId: mission?.VoyageId,
                            token: token, tenantId: mission?.TenantId ?? captain.TenantId,
                            userId: mission?.UserId ?? captain.UserId,
                            payload: System.Text.Json.JsonSerializer.Serialize(stalledPayload)).ConfigureAwait(false);

                        // Attempt auto-recovery if under the limit
                        if (underLimit)
                        {
                            ArmadaMetrics.CaptainRecoveries.Add(1);
                            // Kill the stalled process first
                            if (captain.ProcessId.HasValue && _Captains.OnStopAgent == null)
                            {
                                await _LinkMonitor.RecordUnconfirmedStopAsync(captain, mission, CaptainStopPurposeEnum.Recovery, null, token).ConfigureAwait(false);
                                return;
                            }
                            try
                            {
                                if (captain.ProcessId.HasValue && _Captains.OnStopAgent != null)
                                    await _Captains.OnStopAgent.Invoke(captain).ConfigureAwait(false);
                            }
                            catch (Exception ex)
                            {
                                await _LinkMonitor.RecordUnconfirmedStopAsync(captain, mission, CaptainStopPurposeEnum.Recovery, ex, token).ConfigureAwait(false);
                                return;
                            }

                            await SettleConfirmedStopAsync(captain, mission, token).ConfigureAwait(false);
                            if (_Admiral.IsExitBeingHandled(mission?.Id)) return; // it ended by itself before the stop
                            await SpendModelTimeoutAsync(mission, token).ConfigureAwait(false);
                            await _Captains.TryRecoverAsync(captain, RecoveryCauseEnum.ModelTimeout, token).ConfigureAwait(false);
                        }
                        else
                        {
                            if (_Captains.OnStopAgent != null)
                            {
                                try { await _Captains.OnStopAgent.Invoke(captain).ConfigureAwait(false); }
                                catch (Exception ex)
                                {
                                    await _LinkMonitor.RecordUnconfirmedStopAsync(captain, mission, CaptainStopPurposeEnum.RecoveryExhausted, ex, token).ConfigureAwait(false);
                                    return;
                                }
                            }

                            await SettleConfirmedStopAsync(captain, mission, token).ConfigureAwait(false);
                            if (_Admiral.IsExitBeingHandled(mission?.Id)) return;
                            await FailStallRecoveryExhaustedAsync(captain, mission, stallReason, outputHeartbeat, token).ConfigureAwait(false);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// A stop that was pending is now confirmed: close the episode so the next stop starts a new one.
        /// </summary>
        internal async Task SettleConfirmedStopAsync(Captain captain, Mission? mission, CancellationToken token)
        {
            CaptainLinkEpisode? episode = _LinkMonitor.PendingStopEpisode(captain);
            if (episode == null) return;
            string? harborId = episode.HarborId;
            DateTime? reconnected = harborId != null ? _Admiral.HarborLinks?.GetLinkedSinceUtc(harborId) : null;
            await _LinkMonitor.CloseEpisodeAsync(captain, mission, episode, CaptainReconcileOutcomeEnum.Stopped, reconnected, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Fail a mission that ran past MaxMissionRuntimeMinutes once its process is stopped, and release its captain.
        /// </summary>
        internal async Task FailMaxRuntimeAsync(Captain captain, Mission mission, CancellationToken token, int? ceilingMinutes = null, string? work = null)
        {
            int ceiling = ceilingMinutes ?? _Settings.MaxMissionRuntimeMinutes;
            if (!MissionStateMachine.IsTerminalOrPostWork(mission.Status))
            {
                MissionStatusEnum runtimeStatusBefore = mission.Status;
                mission.FailureReason = "Mission exceeded max runtime of " + ceiling + " minutes" + (work == null ? "" : ", " + work);
                mission.FailureKind = MissionFailureKindEnum.MaxRuntimeExceeded;
                mission.ProcessId = null;
                mission.CompletedUtc = DateTime.UtcNow;
                if (!await _Admiral.Transitions.TryTransitionAsync(mission, new[] { runtimeStatusBefore }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false)) return;
                ArmadaMetrics.MissionRuntimeExceeded.Add(1);
                ArmadaMetrics.MissionsFailed.Add(1);
                await _Admiral.BlackBox.RecordMissionFailureAsync(mission, runtimeStatusBefore, BlackBoxStepEnum.MaxRuntime, context =>
                {
                    context.Captain = captain;
                    context.Note = "Ran " + (int)(DateTime.UtcNow - (mission.StartedUtc ?? DateTime.UtcNow)).TotalMinutes + " minutes; the ceiling is " + ceiling + ".";
                }, token).ConfigureAwait(false);

                await _Admiral.EmitEventAsync("mission.failed", "Mission failed: " + mission.Title + " (exceeded max runtime)",
                    entityType: "mission", entityId: mission.Id,
                    captainId: captain.Id, missionId: mission.Id, token: token).ConfigureAwait(false);
            }

            await _Admiral.Recovery.ReclaimDockAsync(captain, mission, token).ConfigureAwait(false);
            await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Fail the mission of a stalled captain whose automatic recovery is exhausted, once its process is stopped, and
        /// release the captain for new work.
        /// </summary>
        internal async Task SpendModelTimeoutAsync(Mission? mission, CancellationToken token)
        {
            if (mission == null) return;
            Mission? current = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
            if (current == null || MissionStateMachine.IsTerminalOrPostWork(current.Status)) return;
            UnlandedWorkRecovery.Spend(current, RecoveryCauseEnum.ModelTimeout);
            await _Database.Missions.UpdateAsync(current, token).ConfigureAwait(false);
            mission.ModelTimeoutRecoveries = current.ModelTimeoutRecoveries;
        }

        internal async Task FailStallRecoveryExhaustedAsync(Captain captain, Mission? mission, string stallReason, DateTime? outputHeartbeat, CancellationToken token)
        {
            // R17-2.3: the recovery owner decides; a work stage tries a stronger captain before it fails (the table's
            // stage_failure_tier_up row), and the reason names the cause that ran out (R17-2.6).
            WorkRecoveryVerdict? verdict = mission != null && RecoveryDecisionTable.StoppedStatuses.Contains(mission.Status)
                ? _Admiral.WorkRecovery.Decide(mission, RecoveryCauseEnum.ModelTimeout, LandingModeEnum.MergeAndPush, stallReason.Trim().TrimEnd('.'))
                : null;
            if (mission != null && verdict?.Action == WorkRecoveryActionEnum.TierUp
                && await _Admiral.ProcessExits.TryTierUpAsync(captain, mission, new TierUpMemory(stallReason, BlackBoxStepEnum.Stall), new StageAttemptCapture(), token).ConfigureAwait(false))
            {
                _Admiral.RequestDispatch();
                return;
            }

            // Mark the active mission as Failed
            if (mission != null &&
                !MissionStateMachine.IsTerminalOrPostWork(mission.Status))
            {
                MissionStatusEnum stallStatusBefore = mission.Status;
                mission.FailureReason = "Captain stalled, recovery exhausted. " + (verdict?.Reason ?? stallReason) + " " + AdmiralService.StallRemediation;
                mission.FailureKind = MissionFailureKindEnum.StallRecoveryExhausted;
                mission.ProcessId = null;
                mission.CompletedUtc = DateTime.UtcNow;
                if (!await _Admiral.Transitions.TryTransitionAsync(mission, new[] { stallStatusBefore }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false)) return;
                ArmadaMetrics.MissionsFailed.Add(1);
                _Logging.Warn(_Header + "mission " + mission.Id + " marked failed (captain stalled, recovery exhausted)");
                await _Admiral.BlackBox.RecordMissionFailureAsync(mission, stallStatusBefore, BlackBoxStepEnum.Stall, context =>
                {
                    context.Captain = captain;
                    context.Note = "Model timeouts: " + mission.ModelTimeoutRecoveries + " of " + _Admiral.WorkRecovery.Limit(RecoveryCauseEnum.ModelTimeout) + "; recovery attempts: " + captain.RecoveryAttempts + " of " + _Settings.MaxRecoveryAttempts + "; last output heartbeat " + (outputHeartbeat.HasValue ? outputHeartbeat.Value.ToString("o") : "none") + ".";
                }, token).ConfigureAwait(false);

                // Emit mission.failed event
                await _Admiral.EmitEventAsync("mission.failed", "Mission failed: " + mission.Title + " (captain stalled, recovery exhausted)",
                    entityType: "mission", entityId: mission.Id,
                    captainId: captain.Id, missionId: mission.Id, token: token).ConfigureAwait(false);
            }

            // Reclaim the dock worktree so it doesn't leak
            await _Admiral.Recovery.ReclaimDockAsync(captain, mission, token).ConfigureAwait(false);

            // Release the captain to Idle instead of Stalled so it can pick up new work.
            // The mission is already marked Failed -- no need to also block the captain.
            await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
            _Logging.Info(_Header + "captain " + captain.Id + " released to Idle after stall recovery exhaustion");
        }

        /// <summary>Emit an event to the event log database.</summary>
        internal async Task RecordStageCheckAsync(Mission mission, Captain captain, StageCheckResult check, CancellationToken token)
        {
            try
            {
                await _Database.Events.CreateAsync(StageCheckEvents.Build(mission, captain, check), token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not record the stage check for mission " + mission.Id + ": " + ex.Message);
            }
        }

        internal string StallReason(double idleMinutes, int? thresholdMinutes = null, bool firstOutput = false)
        {
            int threshold = thresholdMinutes ?? _Settings.StallThresholdMinutes;
            if (firstOutput)
                return "No output for " + idleMinutes.ToString("F1") + " min since launch (first-output limit for this model: " + threshold + " min).";
            return "No activity for " + idleMinutes.ToString("F1") + " min (configured stall threshold: " + threshold + " min).";
        }

        // A mission has had no output in this run when its output heartbeat is unset or older than its start.
        internal static bool AwaitingFirstOutput(Mission? mission)
        {
            if (mission == null || !mission.StartedUtc.HasValue) return false;
            return !mission.LastHeartbeatUtc.HasValue || mission.LastHeartbeatUtc.Value < mission.StartedUtc.Value;
        }

        internal async Task ContinueAfterConfirmedStopAsync(Captain captain, Mission? mission, CaptainStopPurposeEnum purpose, CancellationToken token)
        {
            if (purpose == CaptainStopPurposeEnum.MaxRuntime)
            {
                if (mission != null) await FailMaxRuntimeAsync(captain, mission, token).ConfigureAwait(false);
                return;
            }

            if (purpose == CaptainStopPurposeEnum.StageOverrun)
            {
                if (mission != null) await _Admiral.StageOverruns.ContinueAfterConfirmedStopAsync(captain, mission, token).ConfigureAwait(false);
                return;
            }

            if (purpose == CaptainStopPurposeEnum.Recovery && captain.RecoveryAttempts > 0)
            {
                // The attempt was counted when its stop could not be confirmed; TryRecoverAsync counts it again as it
                // relaunches, so it is handed the count from before that attempt.
                captain.RecoveryAttempts--;
                await _Captains.TryRecoverAsync(captain, token).ConfigureAwait(false);
                return;
            }

            DateTime? heartbeat = LastRunActivityUtc(captain, mission);
            double idle = heartbeat.HasValue ? (_Admiral.UtcNow() - heartbeat.Value).TotalMinutes : 0;
            await FailStallRecoveryExhaustedAsync(captain, mission, StallReason(idle), heartbeat, token).ConfigureAwait(false);
        }

        // When the current run last showed activity. A mission keeps the heartbeat of its earlier run until the agent of the new one
        // reports, so that one counts only when it is later than the launch.
        private static DateTime? LastRunActivityUtc(Captain captain, Mission? mission)
        {
            DateTime? latest = captain.LastHeartbeatUtc;
            foreach (DateTime? begun in new[] { mission?.LaunchIntentUtc, mission?.StartedUtc })
                if (begun.HasValue && (!latest.HasValue || begun.Value > latest.Value)) latest = begun;
            return latest;
        }

        // An active mission without a process id is either being launched, or it waits for a relaunch that was refused. Only the
        // second has no agent. True while the first holds: nothing may be launched next to an agent that may be running.
        private async Task<bool> HoldForLaunchAsync(Captain captain, Mission mission, CancellationToken token)
        {
            // The intent is stored before the process exists and cleared in the write that stores the process id.
            bool mayRun = mission.Status == MissionStatusEnum.Assigned && mission.LaunchIntentUtc.HasValue;
            if (!mayRun) return _Missions.IsLaunchInFlight(mission.Id);

            TimeoutPolicy timeouts = await _Timeouts.ResolveAsync(captain, token).ConfigureAwait(false);
            DateTime nowUtc = _Admiral.UtcNow();
            int silentMinutes = Math.Max(timeouts.StallThresholdMinutes, timeouts.FirstOutputMinutes);
            if (!RuntimeToolWaitTracker.IsStalled(nowUtc, LastRunActivityUtc(captain, mission), null, silentMinutes, timeouts.ToolWaitHardLimitMinutes)) return true;

            CaptainLinkEpisode? pending = _LinkMonitor.PendingStopEpisode(captain);
            if (pending != null && nowUtc < pending.NextStopRetryUtc) return true;
            if (!await IsStillThisRunAsync(mission, token, duringLaunch: true).ConfigureAwait(false)) return true;

            // Silent past the limit, with no process id to stop: its end cannot be confirmed, so the recovery waits.
            await _LinkMonitor.RecordUnconfirmedStopAsync(captain, mission, CaptainStopPurposeEnum.Recovery,
                new InvalidOperationException("The launch of the agent was requested at " + mission.LaunchIntentUtc!.Value.ToString("u") + " and its process id was never stored, so its end cannot be confirmed."), token).ConfigureAwait(false);
            return true;
        }

        // Whether the stored mission still has the run that was judged, with no launch, exit or resume of it under way.
        private async Task<bool> IsStillThisRunAsync(Mission judged, CancellationToken token, bool duringLaunch = false)
        {
            if (_Admiral.IsExitBeingHandled(judged.Id) || (!duringLaunch && _Missions.IsLaunchInFlight(judged.Id))) return false;
            Mission? now = await _Database.Missions.ReadAsync(judged.Id, token).ConfigureAwait(false);
            return now != null && now.CaptainId == judged.CaptainId && now.Status == judged.Status && now.ProcessId == judged.ProcessId
                && now.StartedUtc == judged.StartedUtc && now.LaunchIntentUtc == judged.LaunchIntentUtc;
        }

        private async Task<bool> HandedInAsync(Mission mission, CancellationToken token)
        {
            if (!mission.StartedUtc.HasValue) return false;
            return await _Database.StageSubmissions.ReadLatestForAttemptAsync(mission.Id, HandoffArtifact.AttemptIdFor(mission.Id, mission.StartedUtc), token).ConfigureAwait(false) != null;
        }

        internal async Task<List<Captain>> ExpandAssignmentsAsync(Captain captain, CancellationToken token)
        {
            List<Mission> missions = await _Database.Missions.EnumerateByCaptainAsync(captain.Id, token).ConfigureAwait(false);
            List<Captain> result = new List<Captain>();
            foreach (Mission mission in missions.Where(m => m.Status == MissionStatusEnum.Assigned || m.Status == MissionStatusEnum.InProgress || m.Status == MissionStatusEnum.Verifying))
            {
                Captain scoped = captain.ForMission(mission);
                if (mission.Status == MissionStatusEnum.Verifying && !scoped.ProcessId.HasValue)
                    scoped.ProcessId = await _Database.Captains.ReadMissionProcessAsync(captain.Id, mission.Id, token).ConfigureAwait(false);
                result.Add(scoped);
            }
            return result.Count == 0 ? new List<Captain> { captain } : result;
        }

        internal async Task HealthCheckAssignmentsAsync(Captain captain, CancellationToken token)
        {
            List<Captain> assignments = await ExpandAssignmentsAsync(captain, token).ConfigureAwait(false);
            foreach (Captain assignment in assignments)
            {
                try { await HealthCheckCaptainAsync(assignment, token).ConfigureAwait(false); }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
                catch (Exception ex) { _Logging.Warn(_Header + "mission health check " + assignment.Assignment?.Id + " failed: " + ex.Message); }
            }
            if (assignments.Count > 1 && assignments.All(c => c.State == CaptainStateEnum.Stalled))
                await _Database.Captains.UpdateStateAsync(captain.Id, CaptainStateEnum.Stalled, token).ConfigureAwait(false);
        }

        internal async Task FinishVerificationAsync(Captain captain, Mission mission, int processId, StageAttemptCapture capture, CancellationToken token)
        {
            if (!_VerificationsInProgress.TryAdd(mission.Id, 0)) { capture.Claimed = false; return; }
            try
            {
                DateTime version = mission.LastUpdateUtc;
                if (!await _Database.Captains.ReleaseVerificationCapacityAsync(captain.Id, mission.Id, processId, version, token).ConfigureAwait(false))
                { capture.Claimed = false; return; }
                captain = captain.ForMission(mission);
                captain.RecoveryAttempts = mission.StallRecoveryAttempts;
                EnumerationResult<ArmadaEvent> prior = await _Database.Events.EnumerateAsync(new EnumerationQuery
                { MissionId = mission.Id, EventType = StageCheckEvents.EventType, MaxResults = 1, Order = EnumerationOrderEnum.CreatedDescending }, token).ConfigureAwait(false);
                StageCheckResult? check = null;
                ArmadaEvent? saved = prior.Objects.FirstOrDefault();
                if (saved?.Payload != null)
                {
                    DateTime? stamp = StageCheckEvents.ReadVerificationVersion(saved);
                    if (stamp.HasValue && stamp.Value == version)
                        check = StageCheckEvents.Read(saved);
                }
                if (check == null)
                {
                    await _Admiral.EmitEventAsync("mission.stage_check_started", "Stage check queued or running for " + mission.Id,
                        entityType: "mission", entityId: mission.Id, captainId: captain.Id, missionId: mission.Id,
                        vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token).ConfigureAwait(false);
                    check = await _Missions.CheckStageWorkAsync(mission, captain, token).ConfigureAwait(false);
                    await RecordStageCheckAsync(mission, captain, check, token).ConfigureAwait(false);
                }
                capture.StageCheck = check;
                Mission? after = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                if (after == null || after.Status != MissionStatusEnum.Verifying || after.ProcessId.HasValue
                    || after.LastUpdateUtc != version || after.StartedUtc != mission.StartedUtc)
                {
                    await _Admiral.EmitEventAsync("mission.stage_check_stale", "Ignoring a late stage check result for " + mission.Id,
                        entityType: "mission", entityId: mission.Id, missionId: mission.Id, token: token).ConfigureAwait(false);
                    return;
                }
                capture.StartedUtc = mission.StartedUtc;
                capture.DockId = mission.DockId;
                capture.OutputRepairAttemptsBefore = mission.OutputRepairAttempts;
                capture.RedispatchAttemptsBefore = mission.RedispatchAttempts;
                capture.Claimed = true;
                capture.Captain = captain;
                if (check.IsBlocking)
                {
                    string failure = check.FailureMessage ?? "The stage check failed (" + check.Status + "/" + check.Reason + "). Rerun the configured checks.";
                    if (captain.RecoveryAttempts < _Settings.MaxRecoveryAttempts)
                    {
                        if (!await _Missions.TryAdmitVerificationResumeAsync(after, captain, token).ConfigureAwait(false))
                        { capture.Claimed = false; return; }
                        Mission? resumed = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                        if (resumed == null) return;
                        after = resumed;
                        if (await _Admiral.ProcessExits.TryResumeInPlaceAsync(captain, resumed, failure, token).ConfigureAwait(false)) return;
                    }
                    TierUpMemory checkMemory = new TierUpMemory(failure, BlackBoxStepEnum.StageCheck) { RuntimeFailureKind = RuntimeFailureKindEnum.TaskFailure, ExitCode = check.ExitCode };
                    if (await _Admiral.ProcessExits.TryTierUpAsync(captain, after, checkMemory, capture, token).ConfigureAwait(false))
                    { _Admiral.RequestDispatch(); return; }
                    await _Admiral.ProcessExits.HandleTerminalProcessExitFailureAsync(captain, after, after.Id, failure, RuntimeFailureKindEnum.TaskFailure, token,
                        step: BlackBoxStepEnum.StageCheck, check: check, exitCode: 0).ConfigureAwait(false);
                    return;
                }
                await _Admiral.ProcessExits.ForgetTransientOutageAsync(mission.Id).ConfigureAwait(false);
                await _Missions.HandleClaimedCompletionAsync(captain, mission.Id, version, token).ConfigureAwait(false);
            }
            finally { _VerificationsInProgress.TryRemove(mission.Id, out _); }
        }

        #endregion
    }
}
