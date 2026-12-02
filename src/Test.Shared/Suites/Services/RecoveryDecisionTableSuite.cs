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

            cases.Add(Case("every_situation_matches_exactly_one_row", "Every status, landing mode, cause, allowance state and stage kind matches exactly one row", () =>
            {
                int keys = 0;
                foreach (RecoveryTableKey key in AllKeys())
                {
                    List<RecoveryTableRow> matches = RecoveryDecisionTable.Rows.Where(row => row.Matches(key)).ToList();
                    AssertEqual(1, matches.Count, key + " matches " + String.Join(", ", matches.Select(m => m.Name)));
                    keys++;
                }
                int expected = RecoveryDecisionTable.Statuses.Count * Enum.GetValues<LandingModeEnum>().Length * Enum.GetValues<RecoveryCauseEnum>().Length
                    * Enum.GetValues<RecoveryBudgetStateEnum>().Length * Enum.GetValues<RecoveryPersonaKindEnum>().Length;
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
                    bool needsReason = row.Action == WorkRecoveryActionEnum.Fail || row.Action == WorkRecoveryActionEnum.HoldForPerson || row.Action == WorkRecoveryActionEnum.Escalate;
                    AssertEqual(needsReason, row.ReasonTemplate != null, row.Name + " has a reason exactly when it fails, holds or escalates");
                    AssertEqual(row.Action == WorkRecoveryActionEnum.NoAction, row.EventType == null, row.Name + " emits an event exactly when it acts");
                }
                AssertEqual(_Expected.Count, RecoveryDecisionTable.Rows.Count, "no documented row is missing from the table");
            }));

            cases.Add(Case("reasons_name_the_cause_that_ran_out", "A failure reason names the cause, its count and limit, and the history", () =>
            {
                RecoveryTableRow row = RecoveryDecisionTable.Find(Key(MissionStatusEnum.InProgress, RecoveryCauseEnum.ModelTimeout, RecoveryBudgetStateEnum.Exhausted, RecoveryPersonaKindEnum.Review));
                AssertEqual(WorkRecoveryActionEnum.Fail, row.Action);
                string? reason = RecoveryDecisionTable.RenderReason(row, RecoveryCauseEnum.ModelTimeout, 3, 3, ": first response over 300 s at 04:28, 04:31, 04:39");
                AssertEqual("Model timeouts used up (3 of 3: first response over 300 s at 04:28, 04:31, 04:39).", reason);
            }));

            cases.Add(Case("restart_never_fails_work_with_allowance_left", "An Admiral restart with restart allowance left never fails or holds a stage (R17-2.5)", () =>
            {
                foreach (RecoveryTableKey key in AllKeys().Where(k => k.Cause == RecoveryCauseEnum.AdmiralRestart && k.Budget == RecoveryBudgetStateEnum.Within))
                {
                    WorkRecoveryActionEnum action = RecoveryDecisionTable.Find(key).Action;
                    AssertTrue(action != WorkRecoveryActionEnum.Fail && action != WorkRecoveryActionEnum.HoldForPerson, key + " is not failed by a restart");
                }
            }));

            cases.Add(Case("lost_landing_resumes_in_every_publishing_mode", "A landing lost to a restart resumes in MergeAndPush, LocalMerge, PullRequest and MergeQueue; None waits for a person", () =>
            {
                foreach (LandingModeEnum mode in Enum.GetValues<LandingModeEnum>())
                {
                    RecoveryTableKey key = Key(MissionStatusEnum.WorkProduced, RecoveryCauseEnum.AdmiralRestart, RecoveryBudgetStateEnum.Within, RecoveryPersonaKindEnum.Work);
                    key.LandingMode = mode;
                    WorkRecoveryActionEnum expected = mode == LandingModeEnum.None ? WorkRecoveryActionEnum.NoAction : WorkRecoveryActionEnum.ResumeLanding;
                    AssertEqual(expected, RecoveryDecisionTable.Find(key).Action, mode.ToString());
                }
            }));

            cases.Add(Case("persona_kinds", "Judge reviews; Architect, ProductManager and Recorder plan; every other persona does the work", () =>
            {
                AssertEqual(RecoveryPersonaKindEnum.Review, RecoveryDecisionTable.PersonaKindOf(PersonaCatalog.Judge));
                AssertEqual(RecoveryPersonaKindEnum.Planning, RecoveryDecisionTable.PersonaKindOf(PersonaCatalog.Architect));
                AssertEqual(RecoveryPersonaKindEnum.Planning, RecoveryDecisionTable.PersonaKindOf(PersonaCatalog.ProductManager));
                AssertEqual(RecoveryPersonaKindEnum.Planning, RecoveryDecisionTable.PersonaKindOf(PersonaCatalog.Recorder));
                AssertEqual(RecoveryPersonaKindEnum.Work, RecoveryDecisionTable.PersonaKindOf(PersonaCatalog.Worker));
                AssertEqual(RecoveryPersonaKindEnum.Work, RecoveryDecisionTable.PersonaKindOf(PersonaCatalog.TestEngineer));
                AssertEqual(RecoveryPersonaKindEnum.Work, RecoveryDecisionTable.PersonaKindOf("SecurityAuditor"));
                AssertEqual(RecoveryPersonaKindEnum.Work, RecoveryDecisionTable.PersonaKindOf(null));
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
            ["restart_relaunch"] = new ExpectedRow(WorkRecoveryActionEnum.Relaunch, "mission.resumed"),
            ["restart_exhausted"] = new ExpectedRow(WorkRecoveryActionEnum.Fail, "mission.failed"),
            ["stage_failure_relaunch"] = new ExpectedRow(WorkRecoveryActionEnum.Relaunch, "mission.resumed"),
            ["stage_failure_escalate"] = new ExpectedRow(WorkRecoveryActionEnum.Escalate, "mission.escalated"),
            ["stage_failure_fail"] = new ExpectedRow(WorkRecoveryActionEnum.Fail, "mission.failed"),
            ["host_lost_relaunch"] = new ExpectedRow(WorkRecoveryActionEnum.Relaunch, "mission.resumed"),
            ["host_lost_exhausted"] = new ExpectedRow(WorkRecoveryActionEnum.Fail, "mission.failed"),
            ["no_op_not_yet_complete"] = new ExpectedRow(WorkRecoveryActionEnum.NoAction, null),
            ["restart_resume_landing"] = new ExpectedRow(WorkRecoveryActionEnum.ResumeLanding, "mission.landing_handoff_resumed"),
            ["restart_requeue_merge_entry"] = new ExpectedRow(WorkRecoveryActionEnum.ResumeLanding, "mission.landing_handoff_requeued"),
            ["restart_landing_held"] = new ExpectedRow(WorkRecoveryActionEnum.HoldForPerson, "mission.landing_handoff_missing"),
            ["manual_landing_waits"] = new ExpectedRow(WorkRecoveryActionEnum.NoAction, null),
            ["settled_landing_restart"] = new ExpectedRow(WorkRecoveryActionEnum.NoAction, null),
            ["no_op_requeue"] = new ExpectedRow(WorkRecoveryActionEnum.Requeue, "mission.redispatched"),
            ["no_op_escalate"] = new ExpectedRow(WorkRecoveryActionEnum.Escalate, "mission.escalated"),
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
                            foreach (RecoveryPersonaKindEnum kind in Enum.GetValues<RecoveryPersonaKindEnum>())
                                yield return new RecoveryTableKey { Status = status, LandingMode = mode, Cause = cause, Budget = budget, PersonaKind = kind };
        }

        private static RecoveryTableKey Key(MissionStatusEnum status, RecoveryCauseEnum cause, RecoveryBudgetStateEnum budget, RecoveryPersonaKindEnum kind)
        {
            return new RecoveryTableKey { Status = status, LandingMode = LandingModeEnum.MergeAndPush, Cause = cause, Budget = budget, PersonaKind = kind };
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
