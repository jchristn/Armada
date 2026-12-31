namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// R17-2.7: the recovery decision table covers every situation exactly once, and each row's action, event and
    /// reason are the documented ones. A new status, landing mode, cause, allowance state or stage kind without a row
    /// fails this suite.
    /// </summary>
    public sealed class RecoveryDecisionTableSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.RecoveryDecisionTable";

        // Statuses that never need recovery: not started, or finished for good.
        private static readonly MissionStatusEnum[] _OutsideTable =
        {
            MissionStatusEnum.Pending, MissionStatusEnum.Complete, MissionStatusEnum.Failed, MissionStatusEnum.Cancelled, MissionStatusEnum.Blocked
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("every_status_is_in_the_table_or_outside_it", "Every mission status is either covered by the table or listed as needing no recovery", () =>
            {
                foreach (MissionStatusEnum status in Enum.GetValues<MissionStatusEnum>())
                {
                    bool inTable = RecoveryDecisionTable.Statuses.Contains(status);
                    bool outside = _OutsideTable.Contains(status);
                    AssertTrue(inTable ^ outside, status + " must be in the recovery table or in the outside list, not both or neither");
                }
            }));

            cases.Add(Case("every_situation_matches_exactly_one_row", "Every status, landing mode, cause, allowance state, stage kind and admission state matches exactly one row", () =>
            {
                int keys = 0;
                foreach (RecoveryTableKey key in AllKeys())
                {
                    List<RecoveryTableRow> matches = RecoveryDecisionTable.Rows.Where(row => row.Matches(key)).ToList();
                    AssertEqual(1, matches.Count, key + " matches " + String.Join(", ", matches.Select(m => m.Name)));
                    keys++;
                }
                int expected = RecoveryDecisionTable.Statuses.Count * Enum.GetValues<LandingModeEnum>().Length * Enum.GetValues<RecoveryCauseEnum>().Length
                    * Enum.GetValues<RecoveryBudgetStateEnum>().Length * Enum.GetValues<RecoveryDutyKindEnum>().Length * Enum.GetValues<RecoveryAdmissionStateEnum>().Length * Enum.GetValues<WorkspaceKindEnum>().Length;
                AssertEqual(expected, keys, "every combination was checked");
            }));

            cases.Add(Case("every_row_is_reachable_and_named_once", "Every row covers at least one situation, and row names are unique", () =>
            {
                HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
                foreach (RecoveryTableRow row in RecoveryDecisionTable.Rows)
                {
                    AssertTrue(names.Add(row.Name), "row name is unique: " + row.Name);
                    AssertTrue(AllKeys().Any(key => RecoveryDecisionTable.Find(key) == row), row.Name + " is reachable");
                }
            }));

            cases.Add(Case("rows_have_the_documented_action_event_and_reason", "Each row's action, event and reason are the documented ones", () =>
            {
                foreach (RecoveryTableRow row in RecoveryDecisionTable.Rows)
                {
                    AssertTrue(_Expected.ContainsKey(row.Name), "row " + row.Name + " is documented in the test");
                    ExpectedRow expected = _Expected[row.Name];
                    AssertEqual(expected.Action, row.Action, row.Name + " action");
                    AssertEqual(expected.EventType, row.EventType, row.Name + " event");
                    bool needsReason = row.Action == WorkRecoveryActionEnum.Fail || row.Action == WorkRecoveryActionEnum.HoldForPerson || row.Action == WorkRecoveryActionEnum.TierUp;
                    AssertEqual(needsReason, row.ReasonTemplate != null, row.Name + " has a reason exactly when it fails, holds or tiers up");
                    AssertEqual(row.Action == WorkRecoveryActionEnum.NoAction, row.EventType == null, row.Name + " emits an event exactly when it acts");
                }
                AssertEqual(_Expected.Count, RecoveryDecisionTable.Rows.Count, "no documented row is missing from the table");
            }));

            cases.Add(Case("reasons_name_the_cause_that_ran_out", "A failure reason names the cause, its count and limit, and the history", () =>
            {
                RecoveryTableRow row = RecoveryDecisionTable.Find(Key(MissionStatusEnum.InProgress, RecoveryCauseEnum.ModelTimeout, RecoveryBudgetStateEnum.Exhausted, RecoveryDutyKindEnum.Review));
                AssertEqual(WorkRecoveryActionEnum.Fail, row.Action);
                string? reason = RecoveryDecisionTable.RenderReason(row, RecoveryCauseEnum.ModelTimeout, 3, 3, ": first response over 300 s at 04:28, 04:31, 04:39");
                AssertEqual("Model timeouts used up (3 of 3: first response over 300 s at 04:28, 04:31, 04:39).", reason);
            }));

            cases.Add(Case("restart_never_fails_work_with_allowance_left", "An Admiral restart with restart allowance left never fails or holds a stage (R17-2.5)", () =>
            {
                foreach (RecoveryTableKey key in AllKeys().Where(k => k.Cause == RecoveryCauseEnum.AdmiralRestart && k.Budget == RecoveryBudgetStateEnum.Within && k.DutyKind != RecoveryDutyKindEnum.Release && k.DutyKind != RecoveryDutyKindEnum.Operate))
                {
                    WorkRecoveryActionEnum action = RecoveryDecisionTable.Find(key).Action;
                    AssertTrue(action != WorkRecoveryActionEnum.Fail && action != WorkRecoveryActionEnum.HoldForPerson, key + " is not failed by a restart");
                }
            }));

            cases.Add(Case("lost_landing_resumes_in_every_publishing_mode", "A landing lost to a restart resumes in MergeAndPush, LocalMerge, PullRequest and MergeQueue; None waits for a person", () =>
            {
                foreach (LandingModeEnum mode in Enum.GetValues<LandingModeEnum>())
                {
                    RecoveryTableKey key = Key(MissionStatusEnum.WorkProduced, RecoveryCauseEnum.AdmiralRestart, RecoveryBudgetStateEnum.Within, RecoveryDutyKindEnum.Work);
                    key.LandingMode = mode;
                    WorkRecoveryActionEnum expected = mode == LandingModeEnum.None ? WorkRecoveryActionEnum.NoAction : WorkRecoveryActionEnum.ResumeLanding;
                    AssertEqual(expected, RecoveryDecisionTable.Find(key).Action, mode.ToString());
                }
            }));

            cases.Add(Case("without_a_dock_nothing_lands", "A stage without a dock is never told to land, hold or resume a landing: finished work finishes in every landing mode, and a stopped stage starts again as any other (AG-6.7)", () =>
            {
                foreach (RecoveryTableKey key in AllKeys().Where(k => k.Workspace != WorkspaceKindEnum.Dock))
                {
                    WorkRecoveryActionEnum action = RecoveryDecisionTable.Find(key).Action;
                    AssertTrue(action != WorkRecoveryActionEnum.ResumeLanding && action != WorkRecoveryActionEnum.HoldForPerson, key + " is not landed");
                    AssertEqual(key.Status == MissionStatusEnum.WorkProduced && key.Cause == RecoveryCauseEnum.AdmiralRestart, action == WorkRecoveryActionEnum.FinishWithoutLanding, key + " finishes exactly when its work was cut off before it settled");
                }
                foreach (RecoveryTableKey key in AllKeys().Where(k => k.Workspace == WorkspaceKindEnum.Dock))
                    AssertTrue(RecoveryDecisionTable.Find(key).Action != WorkRecoveryActionEnum.FinishWithoutLanding, key + " lands or waits as before");

                Mission scratch = new Mission { Status = MissionStatusEnum.WorkProduced, WorkspaceKind = WorkspaceKindEnum.Scratch };
                AssertEqual(WorkRecoveryActionEnum.FinishWithoutLanding, new UnlandedWorkRecovery(new Armada.Core.Settings.ArmadaSettings()).DecideLostLanding(scratch, LandingModeEnum.MergeAndPush, 99).Action, "the owner reads the mission's workspace kind");
            }));

            cases.Add(Case("frozen_stage_is_held_not_recovered", "A stopped stage a freeze holds is held, whatever the cause and allowance, and spends nothing; a freeze changes nothing else (AG-2.48)", () =>
            {
                foreach (RecoveryTableKey key in AllKeys())
                {
                    RecoveryTableRow row = RecoveryDecisionTable.Find(key);
                    bool stoppedByARun = RecoveryDecisionTable.StoppedStatuses.Contains(key.Status) && key.Cause != RecoveryCauseEnum.NoOp && key.DutyKind != RecoveryDutyKindEnum.Release && key.DutyKind != RecoveryDutyKindEnum.Operate;
                    bool expectHold = stoppedByARun && key.Admission == RecoveryAdmissionStateEnum.Frozen;
                    AssertEqual(expectHold, row.Action == WorkRecoveryActionEnum.HoldWhileFrozen, key + " is held exactly when a freeze holds a stopped stage");
                    if (key.Admission == RecoveryAdmissionStateEnum.Frozen && !stoppedByARun)
                    {
                        RecoveryTableKey open = new RecoveryTableKey { Status = key.Status, LandingMode = key.LandingMode, Cause = key.Cause, Budget = key.Budget, DutyKind = key.DutyKind, Workspace = key.Workspace };
                        AssertEqual(RecoveryDecisionTable.Find(open).Name, row.Name, key + " decides as it would without the freeze");
                    }
                }

                // Through the owner: a restart with no allowance left holds frozen work instead of failing it, and counts nothing.
                Armada.Core.Settings.ArmadaSettings settings = new Armada.Core.Settings.ArmadaSettings();
                UnlandedWorkRecovery recovery = new UnlandedWorkRecovery(settings);
                Mission mission = new Mission { Status = MissionStatusEnum.InProgress, AdmiralRestartRecoveries = settings.MaxAdmiralRestartRecoveries };
                AssertEqual(WorkRecoveryActionEnum.Fail, recovery.Decide(mission, RecoveryCauseEnum.AdmiralRestart).Action, "open and exhausted fails");
                WorkRecoveryVerdict held = recovery.Decide(mission, RecoveryCauseEnum.AdmiralRestart, admission: RecoveryAdmissionStateEnum.Frozen);
                AssertEqual(WorkRecoveryActionEnum.HoldWhileFrozen, held.Action, "frozen and exhausted is held");
                AssertEqual("frozen_stage_held", held.Row.Name);
                AssertEqual(null, held.Reason, "a hold is not a failure");
                AssertEqual(settings.MaxAdmiralRestartRecoveries, mission.AdmiralRestartRecoveries, "deciding spends nothing");
            }));

            cases.Add(Case("a_release_stage_is_never_started_again", "A stopped Release stage fails whatever stopped it, whatever allowance is left and whether or not a freeze holds it, because it may have published already (AG-8.13)", () =>
            {
                AssertEqual(RecoveryDutyKindEnum.Release, RecoveryDecisionTable.KindOf(DutyEnum.Release));
                WorkRecoveryActionEnum[] starts = { WorkRecoveryActionEnum.Relaunch, WorkRecoveryActionEnum.Requeue, WorkRecoveryActionEnum.TierUp, WorkRecoveryActionEnum.HoldWhileFrozen };
                foreach (RecoveryTableKey key in AllKeys().Where(k => k.DutyKind == RecoveryDutyKindEnum.Release))
                {
                    RecoveryTableRow row = RecoveryDecisionTable.Find(key);
                    AssertFalse(starts.Contains(row.Action), key + " does not start again: " + row.Name);
                    bool stopped = RecoveryDecisionTable.StoppedStatuses.Contains(key.Status) && key.Cause != RecoveryCauseEnum.NoOp;
                    AssertEqual(stopped, row.Name == "release_never_relaunched", key.ToString());
                }

                Mission mission = new Mission { Status = MissionStatusEnum.InProgress, Duty = DutyEnum.Release };
                UnlandedWorkRecovery recovery = new UnlandedWorkRecovery(new Armada.Core.Settings.ArmadaSettings());
                foreach (RecoveryCauseEnum cause in Enum.GetValues<RecoveryCauseEnum>().Where(c => c != RecoveryCauseEnum.NoOp))
                    AssertEqual(WorkRecoveryActionEnum.Fail, recovery.Decide(mission, cause).Action, cause.ToString());
            }));

            cases.Add(Case("an_operate_stage_is_never_started_again", "A stopped Operate stage fails whatever stopped it, whatever allowance is left and whether or not a freeze holds it, and an overrun moves it to no other captain, because its commands may have taken effect", () =>
            {
                WorkRecoveryActionEnum[] starts = { WorkRecoveryActionEnum.Relaunch, WorkRecoveryActionEnum.Requeue, WorkRecoveryActionEnum.TierUp, WorkRecoveryActionEnum.Reroute, WorkRecoveryActionEnum.HoldWhileFrozen };
                int seen = 0;
                foreach (RecoveryTableKey key in AllKeys().Where(k => k.DutyKind == RecoveryDutyKindEnum.Operate))
                {
                    seen++;
                    RecoveryTableRow row = RecoveryDecisionTable.Find(key);
                    AssertFalse(starts.Contains(row.Action), key + " does not start again: " + row.Name);
                    bool stopped = RecoveryDecisionTable.StoppedStatuses.Contains(key.Status) && key.Cause != RecoveryCauseEnum.NoOp;
                    AssertEqual(stopped, row.Name == "operate_never_relaunched", key.ToString());
                    AssertFalse(row.Name == "release_never_relaunched", "a release settles with its registries, an operation does not");
                }

                AssertTrue(seen > 0, "the table is asked about Operate stages");
                Mission mission = new Mission { Status = MissionStatusEnum.InProgress, Duty = DutyEnum.Operate };
                AssertTrue(RecoveryDecisionTable.RunsOnce(mission));
                AssertFalse(RecoveryDecisionTable.RunsOnce(new Mission { Duty = DutyEnum.Build }));
                UnlandedWorkRecovery recovery = new UnlandedWorkRecovery(new Armada.Core.Settings.ArmadaSettings());
                foreach (RecoveryCauseEnum cause in Enum.GetValues<RecoveryCauseEnum>().Where(c => c != RecoveryCauseEnum.NoOp))
                {
                    WorkRecoveryVerdict verdict = recovery.Decide(mission, cause);
                    AssertEqual(WorkRecoveryActionEnum.Fail, verdict.Action, cause.ToString());
                    AssertContains("restart the mission yourself", verdict.Reason ?? "", cause.ToString());
                }

                mission.Status = MissionStatusEnum.WorkProduced;
                AssertEqual(WorkRecoveryActionEnum.NoAction, recovery.Decide(mission, RecoveryCauseEnum.NoOp).Action, "a run without a diff is no failure");

                mission.Status = MissionStatusEnum.InProgress;
                StageRerouteOptions free = new StageRerouteOptions { AlternativeEligible = true };
                StageTimeSettings time = new StageTimeSettings { OverrunAction = StageOverrunActionEnum.RerouteThenTierUp };
                AssertEqual(WorkRecoveryActionEnum.Fail, recovery.DecideOverrun(mission, time, StageOverrunTriggerEnum.Budget, free, true, DateTime.UtcNow).Action);
                time.OverrunAction = StageOverrunActionEnum.WarnOnly;
                AssertEqual(WorkRecoveryActionEnum.NoAction, recovery.DecideOverrun(mission, time, StageOverrunTriggerEnum.Budget, free, true, DateTime.UtcNow).Action, "a warning leaves it running");
            }));

            cases.Add(Case("a_review_waiting_on_a_dispute_is_left_alone", "A review that waits for the decision of a dispute (AwaitingAnswer) is never started again, failed or charged by any cause; the decision starts it", () =>
            {
                foreach (RecoveryTableKey key in AllKeys().Where(k => k.Status == MissionStatusEnum.AwaitingAnswer && k.DutyKind == RecoveryDecisionTable.KindOf(DutyEnum.Judge)))
                    AssertEqual(WorkRecoveryActionEnum.NoAction, RecoveryDecisionTable.Find(key).Action, key.ToString());

                Armada.Core.Settings.ArmadaSettings settings = new Armada.Core.Settings.ArmadaSettings();
                UnlandedWorkRecovery recovery = new UnlandedWorkRecovery(settings);
                Mission review = new Mission { Status = MissionStatusEnum.AwaitingAnswer, Duty = DutyEnum.Judge, AdmiralRestartRecoveries = settings.MaxAdmiralRestartRecoveries };
                foreach (RecoveryCauseEnum cause in Enum.GetValues<RecoveryCauseEnum>())
                {
                    WorkRecoveryVerdict verdict = recovery.Decide(review, cause);
                    AssertEqual(WorkRecoveryActionEnum.NoAction, verdict.Action, cause + ": " + verdict.Row.Name);
                    AssertEqual(null, verdict.Reason, cause + " is not a failure");
                }

                AssertEqual(settings.MaxAdmiralRestartRecoveries, review.AdmiralRestartRecoveries, "deciding spends nothing");
                AssertEqual(0, review.ModelTimeoutRecoveries + review.ProcessExitRecoveries + review.HostLostRecoveries, "nor any other allowance");
            }));

            cases.Add(Case("employee_kinds", "Judge reviews; Architect, ProductManager and Recorder plan; every other employee does the work", () =>
            {
                AssertEqual(RecoveryDutyKindEnum.Review, RecoveryDecisionTable.KindOf(DutyEnum.Judge));
                AssertEqual(RecoveryDutyKindEnum.Planning, RecoveryDecisionTable.KindOf(DutyEnum.Plan));
                AssertEqual(RecoveryDutyKindEnum.Planning, RecoveryDecisionTable.KindOf(DutyEnum.Specify));
                AssertEqual(RecoveryDutyKindEnum.Planning, RecoveryDecisionTable.KindOf(DutyEnum.Record));
                AssertEqual(RecoveryDutyKindEnum.Work, RecoveryDecisionTable.KindOf(DutyEnum.Build));
                AssertEqual(RecoveryDutyKindEnum.Work, RecoveryDecisionTable.KindOf(DutyEnum.Test));
                AssertEqual(RecoveryDutyKindEnum.Work, RecoveryDecisionTable.KindOf(DutyEnum.General));
                AssertEqual(RecoveryDutyKindEnum.Work, RecoveryDecisionTable.KindOf(DutyEnum.General));
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Recovery decision table",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static readonly Dictionary<string, ExpectedRow> _Expected = new Dictionary<string, ExpectedRow>(StringComparer.Ordinal)
        {
            ["restart_requeue_unlaunched"] = new ExpectedRow(WorkRecoveryActionEnum.Requeue, "mission.redispatched"),
            ["waiting_restart"] = new ExpectedRow(WorkRecoveryActionEnum.NoAction, null),
            ["waiting_dock_lost"] = new ExpectedRow(WorkRecoveryActionEnum.NoAction, null),
            ["waiting_no_process"] = new ExpectedRow(WorkRecoveryActionEnum.NoAction, null),
            ["release_never_relaunched"] = new ExpectedRow(WorkRecoveryActionEnum.Fail, "mission.failed"),
            ["operate_never_relaunched"] = new ExpectedRow(WorkRecoveryActionEnum.Fail, "mission.failed"),
            ["restart_relaunch"] = new ExpectedRow(WorkRecoveryActionEnum.Relaunch, "mission.resumed"),
            ["restart_exhausted"] = new ExpectedRow(WorkRecoveryActionEnum.Fail, "mission.failed"),
            ["stage_failure_relaunch"] = new ExpectedRow(WorkRecoveryActionEnum.Relaunch, "mission.resumed"),
            ["stage_failure_tier_up"] = new ExpectedRow(WorkRecoveryActionEnum.TierUp, "mission.tiered_up"),
            ["stage_failure_fail"] = new ExpectedRow(WorkRecoveryActionEnum.Fail, "mission.failed"),
            ["host_lost_relaunch"] = new ExpectedRow(WorkRecoveryActionEnum.Relaunch, "mission.resumed"),
            ["host_lost_exhausted"] = new ExpectedRow(WorkRecoveryActionEnum.Fail, "mission.failed"),
            ["frozen_stage_held"] = new ExpectedRow(WorkRecoveryActionEnum.HoldWhileFrozen, "mission.held_by_freeze"),
            ["remote_unavailable_requeue"] = new ExpectedRow(WorkRecoveryActionEnum.Requeue, "mission.redispatched"),
            ["remote_unavailable_exhausted"] = new ExpectedRow(WorkRecoveryActionEnum.Fail, "mission.failed"),
            ["no_op_not_yet_complete"] = new ExpectedRow(WorkRecoveryActionEnum.NoAction, null),
            ["restart_resume_landing"] = new ExpectedRow(WorkRecoveryActionEnum.ResumeLanding, "mission.landing_handoff_resumed"),
            ["restart_requeue_merge_entry"] = new ExpectedRow(WorkRecoveryActionEnum.ResumeLanding, "mission.landing_handoff_requeued"),
            ["restart_landing_held"] = new ExpectedRow(WorkRecoveryActionEnum.HoldForPerson, "mission.landing_handoff_missing"),
            ["manual_landing_waits"] = new ExpectedRow(WorkRecoveryActionEnum.NoAction, null),
            ["workspace_finish"] = new ExpectedRow(WorkRecoveryActionEnum.FinishWithoutLanding, "mission.finished_without_landing"),
            ["settled_landing_restart"] = new ExpectedRow(WorkRecoveryActionEnum.NoAction, null),
            ["no_op_requeue"] = new ExpectedRow(WorkRecoveryActionEnum.Requeue, "mission.redispatched"),
            ["no_op_tier_up"] = new ExpectedRow(WorkRecoveryActionEnum.TierUp, "mission.tiered_up"),
            ["no_op_not_a_work_stage"] = new ExpectedRow(WorkRecoveryActionEnum.NoAction, null),
            ["no_op_settled"] = new ExpectedRow(WorkRecoveryActionEnum.NoAction, null),
            ["finished_run_unaffected"] = new ExpectedRow(WorkRecoveryActionEnum.NoAction, null)
        };

        private static IEnumerable<RecoveryTableKey> AllKeys()
        {
            foreach (MissionStatusEnum status in RecoveryDecisionTable.Statuses)
                foreach (LandingModeEnum mode in Enum.GetValues<LandingModeEnum>())
                    foreach (RecoveryCauseEnum cause in Enum.GetValues<RecoveryCauseEnum>())
                        foreach (RecoveryBudgetStateEnum budget in Enum.GetValues<RecoveryBudgetStateEnum>())
                            foreach (RecoveryDutyKindEnum kind in Enum.GetValues<RecoveryDutyKindEnum>())
                                foreach (RecoveryAdmissionStateEnum admission in Enum.GetValues<RecoveryAdmissionStateEnum>())
                                    foreach (WorkspaceKindEnum workspace in Enum.GetValues<WorkspaceKindEnum>())
                                        yield return new RecoveryTableKey { Status = status, LandingMode = mode, Cause = cause, Budget = budget, DutyKind = kind, Admission = admission, Workspace = workspace };
        }

        private static RecoveryTableKey Key(MissionStatusEnum status, RecoveryCauseEnum cause, RecoveryBudgetStateEnum budget, RecoveryDutyKindEnum kind)
        {
            return new RecoveryTableKey { Status = status, LandingMode = LandingModeEnum.MergeAndPush, Cause = cause, Budget = budget, DutyKind = kind };
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => { body(); return Task.CompletedTask; },
                tags: new List<string> { TestTags.Positive });
        }

        #endregion

        #region Private-Types

        private sealed class ExpectedRow
        {
            public WorkRecoveryActionEnum Action { get; }

            public string? EventType { get; }

            public ExpectedRow(WorkRecoveryActionEnum action, string? eventType)
            {
                Action = action;
                EventType = eventType;
            }
        }

        #endregion
    }
}
