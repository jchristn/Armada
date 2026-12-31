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
    using Armada.Core.Services.Hosting;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Startup cleanup: finds captains recorded as working whose agent process did not survive the Admiral's restart, and
    /// resumes, requeues or fails their missions as the recovery owner decides. Split from AdmiralService (AG-1.18).
    /// Thread safety: safe to call from any thread.
    /// </summary>
    internal sealed class AdmiralStaleCaptainCleanup
    {
        #region Private-Members

        private readonly string _Header = "[AdmiralStaleCaptainCleanup] ";
        private readonly AdmiralService _Admiral;
        private readonly ICaptainService _Captains;
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly IAgentProcessMonitor? _Processes;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal AdmiralStaleCaptainCleanup(AdmiralService admiral)
        {
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Captains = admiral.Captains;
            _Database = admiral.Database;
            _Logging = admiral.Logging;
            _Processes = admiral.Processes;
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Release every captain whose agent is gone and recover its missions, then ask for a dispatch pass.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        internal async Task CleanupAsync(CancellationToken token = default)
        {
            await _Database.Captains.ReconcileMissionSlotsAsync(token).ConfigureAwait(false);
            List<Captain> workingCaptains = await _Database.Captains.EnumerateByStateAsync(CaptainStateEnum.Working, token).ConfigureAwait(false);
            if (workingCaptains.Count == 0) return;

            int resetCount = 0;

            foreach (Captain storedCaptain in workingCaptains)
            foreach (Captain captain in await _Admiral.CaptainHealth.ExpandAssignmentsAsync(storedCaptain, token).ConfigureAwait(false))
            {
                // Verify liveness with PID identity: a process whose start time is later than the
                // mission launch is a recycled PID, not our agent, so the captain is treated as
                // stale rather than left stuck in Working forever.
                Mission? currentMission = null;
                if (!String.IsNullOrEmpty(captain.Assignment?.Id))
                {
                    currentMission = await _Database.Missions.ReadAsync(captain.Assignment!.Id!, token).ConfigureAwait(false);
                }

                if (currentMission?.Status == MissionStatusEnum.Verifying) continue; // Replayed by HealthCheckCaptainAsync after a restart.

                bool processAlive = captain.ProcessId.HasValue &&
                    (_Processes?.IsProcessTracked(captain.ProcessId.Value) == true ||
                     _Processes?.IsProcessExitHandled(captain.ProcessId.Value) == true ||
                     ProcessSupervisor.IsTrackedProcessAlive(captain.ProcessId.Value, currentMission?.StartedUtc,
                         currentMission?.ProcessStartedPid, currentMission?.ProcessStartedUtc));

                if (processAlive) continue;

                // The release, wakes and people start missions while the Admiral is still starting. One of those has no process for
                // a moment, and it is this Admiral's own: nothing was interrupted. A launch that ended since the rows were read shows
                // in the row now.
                if (currentMission != null && await IsOwnLaunchAsync(currentMission, token).ConfigureAwait(false)) continue;

                // RS-4.10: the Admiral can stop after an agent process started but before its id reached the captain and
                // mission rows. The launch handler records the process id and exact start time first, so a process that
                // outlived the Admiral is stopped here, before the mission resumes in that dock with a second agent.
                if (currentMission != null && (currentMission.Status == MissionStatusEnum.Assigned || currentMission.Status == MissionStatusEnum.InProgress))
                    StopOrphanedLaunch(currentMission);

                // An Assigned mission that never started an agent process (it was still waiting for its dock or launch
                // when the Admiral stopped) was not interrupted: it goes back to Pending without spending a redispatch
                // attempt, as orphan recovery already does (RS-2.7). A recorded launch intent means a process may have
                // started and worked in the dock, so that mission resumes there as interrupted instead.
                if (currentMission != null && currentMission.Status == MissionStatusEnum.Assigned
                    && !currentMission.ProcessId.HasValue && !currentMission.StartedUtc.HasValue && !currentMission.LaunchIntentUtc.HasValue)
                {
                    MissionStatusEnum observedStatus = currentMission.Status;
                    currentMission.CaptainId = null;
                    currentMission.DockId = null;
                    currentMission.ProcessId = null;
                    if (await _Admiral.Transitions.TryTransitionAsync(currentMission, new[] { observedStatus }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false))
                        _Logging.Info(_Header + "mission " + currentMission.Id + " never launched before the restart; returned to Pending without charging a redispatch");
                    await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
                    resetCount++;
                    continue;
                }

                // Dead local agents (or a Harbor job with no recoverable ownership record) represent an actual
                // interruption. Resume in the existing dock instead of quietly provisioning a fresh generation.
                // R17-2.5: the restart spends only the restart allowance; the recovery owner decides.
                if (currentMission != null && (currentMission.Status == MissionStatusEnum.InProgress || currentMission.Status == MissionStatusEnum.Assigned))
                {
                    FreezeHold? hold = await _Admiral.LandingHolds.FindAsync(currentMission, token).ConfigureAwait(false);
                    WorkRecoveryVerdict verdict = _Admiral.WorkRecovery.Decide(currentMission, RecoveryCauseEnum.AdmiralRestart, admission: AdmiralProcessExitHandler.AdmissionOf(hold));
                    if (verdict.Action == WorkRecoveryActionEnum.HoldWhileFrozen)
                        await _Admiral.ProcessExits.HoldFrozenAsync(captain, currentMission, hold!, verdict, token).ConfigureAwait(false);
                    else if (verdict.Action == WorkRecoveryActionEnum.Fail)
                        await _Admiral.ProcessExits.HandleTerminalProcessExitFailureAsync(captain, currentMission, currentMission.Id, verdict.Reason!, RuntimeFailureKindEnum.Transient, token,
                            step: BlackBoxStepEnum.Interrupted).ConfigureAwait(false);
                    else
                    {
                        await _Admiral.ProcessExits.HandleInterruptedProcessExitAsync(captain, currentMission, currentMission.Id, -1, token, RecoveryCauseEnum.AdmiralRestart).ConfigureAwait(false);
                    }
                    resetCount++;
                    continue;
                }

                // Reset active missions back to Pending for re-dispatch
                List<Mission> captainMissions = await _Database.Missions.EnumerateByCaptainAsync(captain.Id, token).ConfigureAwait(false);
                List<Mission> activeMissions = captainMissions.Where(m =>
                    (m.Status == MissionStatusEnum.InProgress ||
                    m.Status == MissionStatusEnum.Assigned) && !_Admiral.Missions.IsLaunchInFlight(m.Id)).ToList();

                foreach (Mission mission in activeMissions)
                {
                    MissionStatusEnum interruptedFrom = mission.Status;
                    FreezeHold? held = await _Admiral.LandingHolds.FindAsync(mission, token).ConfigureAwait(false);
                    WorkRecoveryVerdict restartVerdict = _Admiral.WorkRecovery.Decide(mission, RecoveryCauseEnum.AdmiralRestart, admission: AdmiralProcessExitHandler.AdmissionOf(held));
                    if (restartVerdict.Action == WorkRecoveryActionEnum.HoldWhileFrozen)
                    {
                        await _Admiral.ProcessExits.HoldFrozenAsync(captain.ForMission(mission), mission, held!, restartVerdict, token).ConfigureAwait(false);
                        continue;
                    }
                    // A stage whose agent never launched ran no command, so even one that runs once goes back to the queue.
                    bool neverLaunched = mission.Status == MissionStatusEnum.Assigned && !mission.ProcessId.HasValue && !mission.StartedUtc.HasValue && !mission.LaunchIntentUtc.HasValue;
                    if (restartVerdict.Action == WorkRecoveryActionEnum.Fail && !(neverLaunched && RecoveryDecisionTable.RunsOnce(mission)))
                    {
                        await _Admiral.ProcessExits.HandleTerminalProcessExitFailureAsync(captain, mission, mission.Id, restartVerdict.Reason!, RuntimeFailureKindEnum.Transient, token,
                            step: BlackBoxStepEnum.Interrupted).ConfigureAwait(false);
                        continue;
                    }
                    UnlandedWorkRecovery.Spend(mission, RecoveryCauseEnum.AdmiralRestart);
                    mission.RedispatchAttempts++;
                    mission.CaptainId = null;
                    mission.ProcessId = null;
                    mission.StartedUtc = null;
                    // Preserve DockId and BranchName so the next captain can continue
                    // from partial work in the existing worktree

                    if (!await _Admiral.Transitions.TryTransitionAsync(mission, new[] { interruptedFrom }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false)) continue;

                    if (!String.IsNullOrEmpty(mission.DockId))
                    {
                        _Logging.Info(_Header + "preserved dock " + mission.DockId + " for mission " + mission.Id + " (branch: " + (mission.BranchName ?? "none") + ")");

                        await _Admiral.EmitEventAsync("mission.dock_preserved", "Dock preserved for re-dispatch: " + mission.Id,
                            entityType: "mission", entityId: mission.Id,
                            missionId: mission.Id, token: token).ConfigureAwait(false);
                    }
                    else
                    {
                        _Logging.Info(_Header + "reset stale mission " + mission.Id + " to Pending (no dock to preserve)");
                    }
                }

                // Reset captain to Idle
                await _Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
                resetCount++;
                _Logging.Info(_Header + "reset stale captain " + captain.Id + " to Idle on startup (process " + (captain.ProcessId?.ToString() ?? "null") + " not running)");
            }

            if (resetCount > 0)
            {
                _Logging.Info(_Header + "startup cleanup: reset " + resetCount + " stale captain(s) to Idle");

                // Dispatch any pending missions that were freed up
                _Admiral.RequestDispatch();
            }
        }

        #endregion

        #region Private-Methods

        private async Task<bool> IsOwnLaunchAsync(Mission seen, CancellationToken token)
        {
            if (_Admiral.Missions.IsLaunchInFlight(seen.Id)) return true;
            Mission? now = await _Database.Missions.ReadAsync(seen.Id, token).ConfigureAwait(false);
            if (now == null || now.Status != seen.Status && now.Status != MissionStatusEnum.InProgress) return true;
            return now.ProcessId.HasValue && now.ProcessId != seen.ProcessId;
        }

        /// <summary>
        /// Stop an agent process an earlier Admiral run started but did not get to record on the captain.
        /// </summary>
        private void StopOrphanedLaunch(Mission mission)
        {
            if (!mission.ProcessStartedPid.HasValue || !mission.ProcessStartedUtc.HasValue) return;
            if (_Processes?.IsProcessTracked(mission.ProcessStartedPid.Value) == true) return;
            if (ProcessSupervisor.StopIfVerified(mission.ProcessStartedPid.Value, mission.ProcessStartedUtc.Value))
                _Logging.Warn(_Header + "stopped agent process " + mission.ProcessStartedPid.Value + " for mission " + mission.Id
                    + ", left running by an earlier Admiral run before its launch was recorded");
        }

        #endregion
    }
}
