namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The complete recovery decision table for interrupted and unlanded work (R17-2.2), as data: every situation in
    /// <see cref="Statuses"/> by every landing mode, cause, allowance state, stage kind, admission state and workspace kind matches exactly one row. The
    /// table decides; the recovery owner (R17-2.3) and the services it calls only carry the action out. See
    /// docs/RECOVERY.md for the sites it replaces.
    /// </summary>
    public static class RecoveryDecisionTable
    {
        #region Public-Members

        /// <summary>
        /// Statuses of a stage that stopped without a result.
        /// </summary>
        public static readonly IReadOnlyList<MissionStatusEnum> StoppedStatuses = new[]
        {
            MissionStatusEnum.Assigned, MissionStatusEnum.InProgress, MissionStatusEnum.Testing, MissionStatusEnum.Review, MissionStatusEnum.Verifying
        };

        /// <summary>
        /// Statuses of work that exists but is not on its target branch.
        /// </summary>
        public static readonly IReadOnlyList<MissionStatusEnum> UnlandedStatuses = new[]
        {
            MissionStatusEnum.WorkProduced, MissionStatusEnum.LandingFailed, MissionStatusEnum.PullRequestOpen
        };

        /// <summary>
        /// Statuses of a stage that waits for something other than a captain. It has no process to lose, so no cause touches it.
        /// </summary>
        public static readonly IReadOnlyList<MissionStatusEnum> WaitingStatuses = MissionStateMachine.WaitingStatuses;

        /// <summary>
        /// Every status the table covers.
        /// </summary>
        public static readonly IReadOnlyList<MissionStatusEnum> Statuses = StoppedStatuses.Concat(UnlandedStatuses).Concat(WaitingStatuses).ToArray();

        /// <summary>
        /// The rows.
        /// </summary>
        public static IReadOnlyList<RecoveryTableRow> Rows => _Rows;

        /// <summary>
        /// Why a stage that runs once (<see cref="RunsOnce"/>) is not started again, and what a person does next.
        /// </summary>
        public const string RunsOnceReason = "an operations stage is never started again on its own, because its commands may have taken effect already. Check what was pushed, deployed or changed, then restart the mission yourself if anything is left to do.";

        #endregion

        #region Private-Members

        private static readonly LandingModeEnum[] _AllModes = Enum.GetValues<LandingModeEnum>();
        private static readonly LandingModeEnum[] _LandingModes = _AllModes.Where(m => m != LandingModeEnum.None).ToArray();
        private static readonly RecoveryBudgetStateEnum[] _AnyBudget = Enum.GetValues<RecoveryBudgetStateEnum>();
        private static readonly RecoveryDutyKindEnum[] _AnyKind = Enum.GetValues<RecoveryDutyKindEnum>();
        private static readonly RecoveryBudgetStateEnum[] _Within = { RecoveryBudgetStateEnum.Within };
        private static readonly RecoveryBudgetStateEnum[] _Exhausted = { RecoveryBudgetStateEnum.Exhausted };
        private static readonly RecoveryAdmissionStateEnum[] _Open = { RecoveryAdmissionStateEnum.Open };
        private static readonly RecoveryAdmissionStateEnum[] _Frozen = { RecoveryAdmissionStateEnum.Frozen };
        private static readonly WorkspaceKindEnum[] _Dock = { WorkspaceKindEnum.Dock };
        private static readonly WorkspaceKindEnum[] _WithoutDock = Enum.GetValues<WorkspaceKindEnum>().Where(k => k != WorkspaceKindEnum.Dock).ToArray();

        // Built last: it reads every field above (static initializers run in declaration order).
        private static readonly IReadOnlyList<RecoveryTableRow> _Rows = BuildRows();

        #endregion

        #region Public-Methods

        /// <summary>
        /// The row for a situation.
        /// </summary>
        /// <param name="key">The situation.</param>
        /// <returns>The row.</returns>
        /// <exception cref="ArgumentNullException">Thrown when key is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when no row covers the key (a status outside <see cref="Statuses"/>).</exception>
        public static RecoveryTableRow Find(RecoveryTableKey key)
        {
            ArgumentNullException.ThrowIfNull(key);
            foreach (RecoveryTableRow row in Rows)
                if (row.Matches(key)) return row;
            throw new InvalidOperationException("No recovery table row covers " + key + ".");
        }

        /// <summary>
        /// The stage kind of a duty (<see cref="DutyDefinition.RecoveryKind"/>): Judge reviews; Plan, Specify and Record plan
        /// or record; Release and Operate act outside Armada; every other duty does the work.
        /// </summary>
        /// <param name="duty">Duty of the stage.</param>
        /// <returns>The kind.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the duty has no row.</exception>
        public static RecoveryDutyKindEnum KindOf(DutyEnum duty)
        {
            return DutyCatalog.For(duty).RecoveryKind;
        }

        /// <summary>
        /// Whether a stage's work acts outside Armada in a way that a second run could repeat (<see cref="RecoveryDutyKindEnum.Operate"/>).
        /// Once its captain has run, nothing starts such a stage again but a person: no resume, repair, rework, tier-up or rescue.
        /// </summary>
        /// <param name="mission">The stage.</param>
        /// <returns>True when it runs once.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public static bool RunsOnce(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            return KindOf(DutyResolver.Of(mission)) == RecoveryDutyKindEnum.Operate;
        }

        /// <summary>
        /// The plural label of a cause used in failure reasons, for example "Model timeouts".
        /// </summary>
        /// <param name="cause">The cause.</param>
        /// <returns>The label.</returns>
        public static string CauseLabel(RecoveryCauseEnum cause)
        {
            switch (cause)
            {
                case RecoveryCauseEnum.ModelTimeout: return "Model timeouts";
                case RecoveryCauseEnum.ProcessExit: return "Process exits";
                case RecoveryCauseEnum.AdmiralRestart: return "Admiral restarts";
                case RecoveryCauseEnum.HostLost: return "Host losses";
                case RecoveryCauseEnum.NoOp: return "No-op completions";
                case RecoveryCauseEnum.RemoteUnavailable: return "Unreachable remote employees";
                default: return cause.ToString();
            }
        }

        /// <summary>
        /// Render a row's reason.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <param name="cause">The cause that applied.</param>
        /// <param name="used">Attempts used for the cause.</param>
        /// <param name="limit">The cause's limit.</param>
        /// <param name="history">History text starting with ": " (for example ": first response over 300 s at 04:28"), or empty.</param>
        /// <returns>The reason, or null when the row has none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when row is null.</exception>
        public static string? RenderReason(RecoveryTableRow row, RecoveryCauseEnum cause, int used, int limit, string? history)
        {
            ArgumentNullException.ThrowIfNull(row);
            if (row.ReasonTemplate == null) return null;
            return row.ReasonTemplate
                .Replace("{cause}", CauseLabel(cause), StringComparison.Ordinal)
                .Replace("{used}", used.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
                .Replace("{limit}", limit.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
                .Replace("{history}", history ?? String.Empty, StringComparison.Ordinal);
        }

        #endregion

        #region Private-Methods

        private static IReadOnlyList<RecoveryTableRow> BuildRows()
        {
            MissionStatusEnum[] stopped = StoppedStatuses.ToArray();
            MissionStatusEnum[] running = { MissionStatusEnum.InProgress, MissionStatusEnum.Testing, MissionStatusEnum.Review, MissionStatusEnum.Verifying };
            MissionStatusEnum[] workProduced = { MissionStatusEnum.WorkProduced };
            MissionStatusEnum[] settled = { MissionStatusEnum.LandingFailed, MissionStatusEnum.PullRequestOpen };
            MissionStatusEnum[] unlanded = UnlandedStatuses.ToArray();
            RecoveryCauseEnum[] restart = { RecoveryCauseEnum.AdmiralRestart };
            RecoveryCauseEnum[] stageFailure = { RecoveryCauseEnum.ModelTimeout, RecoveryCauseEnum.ProcessExit };
            RecoveryCauseEnum[] hostLost = { RecoveryCauseEnum.HostLost };
            RecoveryCauseEnum[] noOp = { RecoveryCauseEnum.NoOp };
            RecoveryCauseEnum[] remote = { RecoveryCauseEnum.RemoteUnavailable };
            RecoveryCauseEnum[] afterRun = { RecoveryCauseEnum.ModelTimeout, RecoveryCauseEnum.ProcessExit, RecoveryCauseEnum.HostLost, RecoveryCauseEnum.RemoteUnavailable };
            RecoveryDutyKindEnum[] work = { RecoveryDutyKindEnum.Work };
            RecoveryDutyKindEnum[] notWork = { RecoveryDutyKindEnum.Review, RecoveryDutyKindEnum.Planning };
            RecoveryDutyKindEnum[] release = { RecoveryDutyKindEnum.Release };
            RecoveryDutyKindEnum[] operate = { RecoveryDutyKindEnum.Operate };
            RecoveryDutyKindEnum[] relaunchable = _AnyKind.Except(release).Except(operate).ToArray();
            const string UsedUp = "{cause} used up ({used} of {limit}{history}).";

            return new List<RecoveryTableRow>
            {
                // A Release stage that stopped without a result (AG-8.13). It may have pushed a package, and a push cannot be
                // undone, so no allowance starts it again as it was: it fails, and the release asks every registry what is there
                // before it decides whether anything is left to push. A freeze holds nothing here, because nothing would start.
                new RecoveryTableRow("release_never_relaunched", stopped, _AllModes, restart.Concat(stageFailure).Concat(hostLost).Concat(remote).ToArray(), _AnyBudget, release,
                    WorkRecoveryActionEnum.Fail, "mission.failed", "{cause}: a release stage is never started again as it was, because it may have published already. The release asks each registry what is there first."),

                // An Operate stage that stopped without a result. Its commands may have pushed an image or changed a server, and
                // nothing here can ask what took effect, so it fails and waits for a person. A captain that never launched is not
                // decided here: its mission goes back to Pending before the table is asked.
                new RecoveryTableRow("operate_never_relaunched", stopped, _AllModes, restart.Concat(stageFailure).Concat(hostLost).Concat(remote).ToArray(), _AnyBudget, operate,
                    WorkRecoveryActionEnum.Fail, "mission.failed", "{cause}: " + RunsOnceReason),

                // A stage that stopped without a result. A stage without a dock is covered by the same rows: it starts again
                // in the scratch workspace it already has, through Pending, because there is no worktree to relaunch in.
                new RecoveryTableRow("restart_requeue_unlaunched", new[] { MissionStatusEnum.Assigned }, _AllModes, restart, _Within, relaunchable,
                    WorkRecoveryActionEnum.Requeue, "mission.redispatched", null, _Open),
                new RecoveryTableRow("restart_relaunch", running, _AllModes, restart, _Within, relaunchable,
                    WorkRecoveryActionEnum.Relaunch, "mission.resumed", null, _Open),
                new RecoveryTableRow("restart_exhausted", stopped, _AllModes, restart, _Exhausted, relaunchable,
                    WorkRecoveryActionEnum.Fail, "mission.failed", UsedUp, _Open),
                new RecoveryTableRow("stage_failure_relaunch", stopped, _AllModes, stageFailure, _Within, relaunchable,
                    WorkRecoveryActionEnum.Relaunch, "mission.resumed", null, _Open),
                new RecoveryTableRow("stage_failure_tier_up", stopped, _AllModes, stageFailure, _Exhausted, work,
                    WorkRecoveryActionEnum.TierUp, "mission.tiered_up", "{cause} used up ({used} of {limit}{history}); no stronger captain was available.", _Open),
                new RecoveryTableRow("stage_failure_fail", stopped, _AllModes, stageFailure, _Exhausted, notWork,
                    WorkRecoveryActionEnum.Fail, "mission.failed", UsedUp, _Open),
                new RecoveryTableRow("host_lost_relaunch", stopped, _AllModes, hostLost, _Within, relaunchable,
                    WorkRecoveryActionEnum.Relaunch, "mission.resumed", null, _Open),
                new RecoveryTableRow("host_lost_exhausted", stopped, _AllModes, hostLost, _Exhausted, relaunchable,
                    WorkRecoveryActionEnum.Fail, "mission.failed", UsedUp, _Open),
                // A freeze holds the stage (AG-2.48): whatever stopped it and whatever allowance is left, it does not start again
                // until a person releases the freeze, and nothing is spent.
                new RecoveryTableRow("frozen_stage_held", stopped, _AllModes, restart.Concat(stageFailure).Concat(hostLost).Concat(remote).ToArray(), _AnyBudget, relaunchable,
                    WorkRecoveryActionEnum.HoldWhileFrozen, "mission.held_by_freeze", null, _Frozen),
                new RecoveryTableRow("no_op_not_yet_complete", stopped, _AllModes, noOp, _AnyBudget, _AnyKind,
                    WorkRecoveryActionEnum.NoAction, null, null),

                // A stage of a remote employee whose agent could not be reached (AG-4.13): sent again while the allowance
                // lasts, counted apart from every other cause, then failed.
                new RecoveryTableRow("remote_unavailable_requeue", stopped, _AllModes, remote, _Within, relaunchable,
                    WorkRecoveryActionEnum.Requeue, "mission.redispatched", null, _Open),
                new RecoveryTableRow("remote_unavailable_exhausted", stopped, _AllModes, remote, _Exhausted, relaunchable,
                    WorkRecoveryActionEnum.Fail, "mission.failed", UsedUp, _Open),

                // A stage that waits for an answer: the answer starts it again, and nothing else does. A restart finds it waiting and
                // the sweep delivers an answer given meanwhile. Its work was committed when it began to wait, so a dock lost
                // while it waits costs nothing: the next run gets a dock built from the branch.
                new RecoveryTableRow("waiting_restart", WaitingStatuses.ToArray(), _AllModes, restart, _AnyBudget, _AnyKind,
                    WorkRecoveryActionEnum.NoAction, null, null),
                new RecoveryTableRow("waiting_dock_lost", WaitingStatuses.ToArray(), _AllModes, hostLost, _AnyBudget, _AnyKind,
                    WorkRecoveryActionEnum.NoAction, null, null),
                new RecoveryTableRow("waiting_no_process", WaitingStatuses.ToArray(), _AllModes, stageFailure.Concat(noOp).Concat(remote).ToArray(), _AnyBudget, _AnyKind,
                    WorkRecoveryActionEnum.NoAction, null, null),

                // Work that exists but is not landed.
                new RecoveryTableRow("restart_resume_landing", workProduced, _LandingModes.Where(m => m != LandingModeEnum.MergeQueue).ToArray(), restart, _Within, _AnyKind,
                    WorkRecoveryActionEnum.ResumeLanding, "mission.landing_handoff_resumed", null, null, _Dock),
                new RecoveryTableRow("restart_requeue_merge_entry", workProduced, new[] { LandingModeEnum.MergeQueue }, restart, _Within, _AnyKind,
                    WorkRecoveryActionEnum.ResumeLanding, "mission.landing_handoff_requeued", null, null, _Dock),
                new RecoveryTableRow("restart_landing_held", workProduced, _LandingModes, restart, _Exhausted, _AnyKind,
                    WorkRecoveryActionEnum.HoldForPerson, "mission.landing_handoff_missing",
                    "The landing did not finish and was not run again: " + UsedUp + " Inspect the preserved branch and retry landing.", null, _Dock),
                new RecoveryTableRow("manual_landing_waits", workProduced, new[] { LandingModeEnum.None }, restart, _AnyBudget, _AnyKind,
                    WorkRecoveryActionEnum.NoAction, null, null, null, _Dock),
                // AG-6.7: without a dock there is nothing to land, whatever the landing mode and allowance say. Landing mode None
                // keeps its meaning for docks, where finished work waits for a person to merge it.
                new RecoveryTableRow("workspace_finish", workProduced, _AllModes, restart, _AnyBudget, _AnyKind,
                    WorkRecoveryActionEnum.FinishWithoutLanding, WorkspaceEvents.FinishedWithoutLanding, null, null, _WithoutDock),
                new RecoveryTableRow("settled_landing_restart", settled, _AllModes, restart, _AnyBudget, _AnyKind,
                    WorkRecoveryActionEnum.NoAction, null, null),
                new RecoveryTableRow("no_op_requeue", workProduced, _AllModes, noOp, _Within, work,
                    WorkRecoveryActionEnum.Requeue, "mission.redispatched", null),
                new RecoveryTableRow("no_op_tier_up", workProduced, _AllModes, noOp, _Exhausted, work,
                    WorkRecoveryActionEnum.TierUp, "mission.tiered_up", "{cause} used up ({used} of {limit}{history}); no stronger captain was available."),
                new RecoveryTableRow("no_op_not_a_work_stage", workProduced, _AllModes, noOp, _AnyBudget, notWork.Concat(release).Concat(operate).ToArray(),
                    WorkRecoveryActionEnum.NoAction, null, null),
                new RecoveryTableRow("no_op_settled", settled, _AllModes, noOp, _AnyBudget, _AnyKind,
                    WorkRecoveryActionEnum.NoAction, null, null),
                new RecoveryTableRow("finished_run_unaffected", unlanded, _AllModes, afterRun, _AnyBudget, _AnyKind,
                    WorkRecoveryActionEnum.NoAction, null, null)
            };
        }

        #endregion
    }
}
