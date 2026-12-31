namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Descriptors for <see cref="RecoveryPolicyEngine"/> (RS-5.10): one engine chooses redispatch, resume, repair, rework,
    /// tier up, rescue, wait or fail for every recovery site, from the failure kind, the attempts spent and the policy.
    /// </summary>
    public sealed class RecoveryPolicyEngineSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the recovery policy engine suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("interruption_redispatches_until_limit", "A negative exit redispatches while the budget lasts, unless cancelled", TestTags.Positive, () =>
            {
                RecoveryFacts facts = Exit(RuntimeFailureKindEnum.Crash, -1);
                facts.RedispatchLimit = 3;
                AssertEqual("Redispatch, Fail", Plan(facts));
                facts.MissionCancelled = true;
                AssertEqual("Fail", Plan(facts), "a cancelled mission is not redispatched");
                facts.MissionCancelled = false;
                facts.Redispatches = 3;
                AssertEqual("Fail", Plan(facts), "the budget is spent");
                facts.Site = RecoverySiteEnum.ProcessLost;
                facts.Redispatches = 0;
                AssertEqual("Redispatch, Fail", Plan(facts));
                facts.ExitCode = 1;
                AssertEqual("Fail", Plan(facts), "a lost process with a positive exit only fails");
            }));

            cases.Add(Case("a_stage_that_runs_once_only_fails", "A failed operations stage is not resumed, repaired or tiered up, whatever the exit was", TestTags.Negative, () =>
            {
                RecoveryPolicy policy = new RecoveryPolicy { MaxResumes = 3, UnclassifiedResumes = 3, OutputRepairAttempts = 3, TierUpAfterResumes = 3 };
                foreach (RuntimeFailureKindEnum kind in Enum.GetValues<RuntimeFailureKindEnum>())
                {
                    RecoveryFacts facts = Exit(kind, 1);
                    facts.WithinOutageGrace = true;
                    facts.EndpointBreakerOpen = true;
                    facts.RepeatedMalformedToolCalls = true;
                    facts.RepeatedIterationLimit = true;
                    AssertNotEqual("Fail", RecoveryPolicyEngine.Decide(facts, policy).First.Action.ToString(), "another stage goes on after " + kind);
                    facts.RunsOnce = true;
                    AssertEqual(RecoveryActionEnum.Fail, RecoveryPolicyEngine.Decide(facts, policy).First.Action, kind.ToString());
                }

                RecoveryFacts output = new RecoveryFacts(RecoverySiteEnum.OutputContract);
                AssertEqual(RecoveryActionEnum.Repair, RecoveryPolicyEngine.Decide(output, policy).First.Action);
                output.RunsOnce = true;
                AssertEqual(RecoveryActionEnum.Fail, RecoveryPolicyEngine.Decide(output, policy).First.Action);
            }));

            cases.Add(Case("a_windows_crash_is_no_interruption", "A Windows crash status is read as a negative exit and fails like death by a signal; a killed or lost process redispatches", TestTags.Negative, () =>
            {
                RecoveryFacts facts = Exit(RuntimeFailureKindEnum.Crash, -1);
                facts.RedispatchLimit = 3;
                foreach (uint status in new uint[] { 0xC0000005, 0xC0000409, 0x80000003, 0xE0434352 })
                {
                    facts.ExitCode = unchecked((int)status);
                    AssertTrue(RuntimeFailureClassifier.IsAbnormalExit(facts.ExitCode), status.ToString("X"));
                    AssertFalse(RuntimeFailureClassifier.IsInterruption(facts.ExitCode), status.ToString("X"));
                    AssertEqual("Fail", Plan(facts), status.ToString("X"));
                }

                foreach (int code in new[] { -1, -2, unchecked((int)0xC000013A) })
                {
                    facts.ExitCode = code;
                    AssertTrue(RuntimeFailureClassifier.IsInterruption(code), code.ToString());
                    AssertEqual("Redispatch, Fail", Plan(facts), code.ToString());
                }

                foreach (int? code in new int?[] { null, 0, 1, 137 }) AssertFalse(RuntimeFailureClassifier.IsInterruption(code), code.ToString() ?? "none");
            }));

            cases.Add(Case("task_failure_resumes_then_tiers up_then_fails", "A task failure resumes in place, then tiers up, then fails", TestTags.Positive, () =>
            {
                RecoveryPolicy policy = Policy();
                RecoveryFacts facts = Exit(RuntimeFailureKindEnum.TaskFailure, 1);
                AssertEqual("Resume, TierUp, Fail", Plan(facts, policy));
                facts.Resumes = 3;
                AssertEqual("TierUp, Fail", Plan(facts, policy));
                policy.TierUpAfterResumes = 1;
                facts.Resumes = 1;
                AssertEqual("TierUp, Fail", Plan(facts, policy), "TierUpAfterResumes skips the remaining resumes");
            }));

            cases.Add(Case("transient_keeps_resuming_in_grace", "A transient outage ignores TierUpAfterResumes and resumes within its grace", TestTags.Positive, () =>
            {
                RecoveryPolicy policy = Policy();
                policy.TierUpAfterResumes = 0;
                RecoveryFacts facts = Exit(RuntimeFailureKindEnum.Transient, 1);
                facts.Resumes = 1;
                AssertEqual("Resume, TierUp, Fail", Plan(facts, policy));
                facts.Resumes = 3;
                AssertEqual("TierUp, Fail", Plan(facts, policy));
                facts.WithinOutageGrace = true;
                AssertEqual("Resume, TierUp, Fail", Plan(facts, policy));
                facts.EndpointBreakerOpen = true;
                RecoveryDecision decision = RecoveryPolicyEngine.Decide(facts, policy);
                AssertEqual("TierUp, Resume, TierUp, Fail", Plan(facts, policy), "an open breaker tiers up first");
                AssertEqual("endpoint circuit breaker open", decision.First.Reason);
            }));

            cases.Add(Case("unclassified_gets_its_own_allowance", "An Unclassified exit resumes only within UnclassifiedResumes", TestTags.Positive, () =>
            {
                RecoveryPolicy policy = Policy();
                RecoveryFacts facts = Exit(RuntimeFailureKindEnum.Unclassified, 1);
                AssertEqual("Resume, TierUp, Fail", Plan(facts, policy));
                facts.Resumes = 1;
                AssertEqual("TierUp, Fail", Plan(facts, policy));
            }));

            cases.Add(Case("provider_conditions_fail_at_once", "Usage limits, auth failures and crashes are not resumed or tiered up", TestTags.Negative, () =>
            {
                foreach (RuntimeFailureKindEnum kind in new[] { RuntimeFailureKindEnum.UsageLimit, RuntimeFailureKindEnum.AuthFailure, RuntimeFailureKindEnum.Crash })
                    AssertEqual("Fail", Plan(Exit(kind, 1), Policy()), kind.ToString());
                RecoveryFacts none = Exit(RuntimeFailureKindEnum.TaskFailure, 1);
                none.HasMission = false;
                AssertEqual("Fail", Plan(none, Policy()), "no mission to recover");
            }));

            cases.Add(Case("malformed_tool_calls_tier up_first", "Repeated malformed tool calls tier up before resuming", TestTags.Positive, () =>
            {
                RecoveryFacts facts = Exit(RuntimeFailureKindEnum.TaskFailure, 1);
                facts.RepeatedMalformedToolCalls = true;
                RecoveryDecision decision = RecoveryPolicyEngine.Decide(facts, Policy());
                AssertEqual("TierUp, Resume, TierUp, Fail", Plan(facts, Policy()));
                AssertEqual("repeated malformed tool calls", decision.First.Reason);
            }));

            cases.Add(Case("repeated_iteration_limit_tiers up_first", "RS-5.12: a second iteration-limit exit in a row tiers up before resuming; a first one resumes", TestTags.Positive, () =>
            {
                RecoveryFacts facts = Exit(RuntimeFailureKindEnum.TaskFailure, 1);
                AssertEqual("Resume, TierUp, Fail", Plan(facts, Policy()), "a first iteration-limit exit resumes");
                facts.RepeatedIterationLimit = true;
                RecoveryDecision decision = RecoveryPolicyEngine.Decide(facts, Policy());
                AssertEqual("TierUp, Resume, TierUp, Fail", Plan(facts, Policy()));
                AssertEqual("repeated iteration limit", decision.First.Reason);
                AssertTrue(RuntimeFailureClassifier.IsIterationLimit(new RuntimeProviderError { ErrorType = "max_iterations_reached" }), "typed from the error type");
                AssertFalse(RuntimeFailureClassifier.IsIterationLimit(new RuntimeProviderError { ErrorType = "degenerate_output", Reason = "max_iterations_reached" }), "never from the message");
                AssertFalse(RuntimeFailureClassifier.IsIterationLimit(null));
            }));

            cases.Add(Case("noop_is_decided_by_unlanded_work_recovery", "A no-op completion is not decided here: UnlandedWorkRecovery owns it", TestTags.Negative, () =>
            {
                RecoveryFacts facts = new RecoveryFacts(RecoverySiteEnum.NoOpCompletion) { RedispatchLimit = 2, Redispatches = 1 };
                bool threw = false;
                try { RecoveryPolicyEngine.Decide(facts); }
                catch (ArgumentException) { threw = true; }
                AssertTrue(threw, "the engine refuses a no-op completion");
            }));

            cases.Add(Case("output_repair_within_budget", "Output repair runs within its budget and never on review-gated stages", TestTags.Positive, () =>
            {
                RecoveryFacts facts = new RecoveryFacts(RecoverySiteEnum.OutputContract);
                AssertEqual("Repair, Fail", Plan(facts, Policy()));
                facts.OutputRepairs = 1;
                AssertEqual("Fail", Plan(facts, Policy()));
                facts.OutputRepairs = 0;
                facts.ReviewGated = true;
                AssertEqual("Fail", Plan(facts, Policy()));
                AssertEqual("Fail", Plan(new RecoveryFacts(RecoverySiteEnum.OutputContract)), "no policy means no repair budget");
            }));

            cases.Add(Case("judge_rejection_reworks_then_tiers up", "Judge rejection reworks within budget, tiers up past it, and stops at MaxTierUps", TestTags.Positive, () =>
            {
                RecoveryPolicy policy = Policy();
                RecoveryFacts facts = new RecoveryFacts(RecoverySiteEnum.JudgeRejection) { MaxTierUps = 2, ReworkRounds = 1 };
                AssertEqual("Rework, Fail", Plan(facts, policy));
                facts.ReworkRounds = 2;
                RecoveryDecision decision = RecoveryPolicyEngine.Decide(facts, policy);
                AssertEqual(RecoveryActionEnum.TierUp, decision.First.Action);
                AssertEqual("Automatic Judge rework budget exhausted for this slice (2 of 2 rounds).", decision.First.Reason);
                facts.TierUps = 1;
                AssertContains("rejected too (1 of 2 tier-ups)", RecoveryPolicyEngine.Decide(facts, policy).First.Reason!);
                facts.TierUps = 2;
                decision = RecoveryPolicyEngine.Decide(facts, policy);
                AssertEqual("Fail", Plan(facts, policy));
                AssertContains("including 2 tier-up(s) (MaxTierUps 2)", decision.First.Reason!);
                facts.OperatorRestart = true;
                AssertEqual("Rework, Fail", Plan(facts, policy), "an operator restart spends a round outside the budget");
            }));

            cases.Add(Case("stagnant_rework_tiers up_early", "Unchanged rejected work tiers up before the budget, unless the Worker is read-only", TestTags.Positive, () =>
            {
                RecoveryFacts facts = new RecoveryFacts(RecoverySiteEnum.JudgeRejection) { MaxTierUps = 2, ReworkRounds = 1, ReworkSameCommit = true };
                AssertContains("same rejected commit", RecoveryPolicyEngine.Decide(facts, Policy()).First.Reason!);
                facts.ReworkSameCommit = false;
                facts.ReworkRepeatedCase = "case-7";
                AssertContains("same affected case (case-7)", RecoveryPolicyEngine.Decide(facts, Policy()).First.Reason!);
                facts.WorkerReadOnly = true;
                AssertEqual("Rework, Fail", Plan(facts, Policy()));
                facts.WorkerReadOnly = false;
                facts.MaxTierUps = 0;
                AssertContains("tier-up is off (MaxTierUps 0)", RecoveryPolicyEngine.Decide(facts, Policy()).First.Reason!);
            }));

            cases.Add(Case("incident_rescues_waits_and_exhausts", "An incident waits for a rescue in flight, rescues within budget, then fails", TestTags.Positive, () =>
            {
                RecoveryFacts facts = new RecoveryFacts(RecoverySiteEnum.Incident) { RescueBudget = 2 };
                AssertEqual("Rescue", Plan(facts));
                facts.RescueInFlight = true;
                AssertEqual("Wait", Plan(facts));
                facts.RescueInFlight = false;
                facts.Rescues = 2;
                AssertEqual("Fail", Plan(facts));
                facts.Rescues = 0;
                facts.RescueLinksFull = true;
                AssertEqual("Fail", Plan(facts), "the link list is full");
                AssertEqual("Fail", Plan(new RecoveryFacts(RecoverySiteEnum.Incident)), "a zero budget never rescues");
            }));

            cases.Add(Case("null_facts_refused", "Decide refuses null facts", TestTags.Negative, () =>
            {
                bool threw = false;
                try { RecoveryPolicyEngine.Decide(null!); }
                catch (ArgumentNullException) { threw = true; }
                AssertTrue(threw);
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.RecoveryPolicyEngine",
                displayName: "Recovery Policy Engine",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static RecoveryPolicy Policy()
        {
            return new RecoveryPolicy { MaxResumes = 3, UnclassifiedResumes = 1, TierUpAfterResumes = 3, JudgeReworkRounds = 2, OutputRepairAttempts = 1 };
        }

        private static RecoveryFacts Exit(RuntimeFailureKindEnum kind, int exitCode)
        {
            return new RecoveryFacts(RecoverySiteEnum.RuntimeExit) { RuntimeFailureKind = kind, ExitCode = exitCode };
        }

        private static string Plan(RecoveryFacts facts, RecoveryPolicy? policy = null)
        {
            return String.Join(", ", RecoveryPolicyEngine.Decide(facts, policy).Steps.Select(s => s.Action.ToString()));
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.RecoveryPolicyEngine",
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { tag });
        }

        #endregion
    }
}
