namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Findings joined to disputes, escalations, guards, retrospectives and retention (AG-7.6, AG-7.7, AG-7.11, AG-7.13, AG-7.17).
    /// </summary>
    public sealed class FindingMediationSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.FindingMediation";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Findings, disputes and escalations together", new List<TestCaseDescriptor>
            {
                Case("upheld", "A rejected finding that is reopened goes to the common manager, whose decision binds both; the same finding is refused afterwards", TestTags.Positive, UpheldAsync),
                Case("upheld_rework", "Upheld over a failed review: the work goes back to its builder with the finding to fix", TestTags.Positive, ReworkAsync),
                Case("review_waits_upheld", "A review whose blocking finding is in dispute waits instead of failing, the voyage stays open, and an upheld finding sends the work back to its builder", TestTags.Positive, WaitsUpheldAsync),
                Case("review_waits_overruled", "A review that waits on a dispute runs again when the finding is overruled, and no longer blocks", TestTags.Positive, WaitsOverruledAsync),
                Case("review_waits_undecided", "A dispute nobody decides moves up the manager line to a person at each service time, while the review waits and the voyage stays open", TestTags.Negative, WaitsUndecidedAsync),
                Case("review_waits_through_sweeps", "The sweep of escalations leaves a review that waits on an undecided dispute alone, also when it reached a person, and the decision starts it", TestTags.Negative, WaitsThroughSweepsAsync),
                Case("review_waits_amend_plan", "A review that waits on a dispute decided as the plan's fault runs again, while the planner amends the plan", TestTags.Positive, WaitsAmendPlanAsync),
                Case("review_waits_cannot_go_on", "A waiting review whose work cannot go on after the decision fails then, with the reason", TestTags.Negative, WaitsStuckAsync),
                Case("held_not_failed", "Needs You says which manager decides a dispute that stopped a review, not that the review failed", TestTags.Negative, HeldAsync),
                Case("overruled_review", "Overruled over a failed review: the review runs again and reads the decision", TestTags.Positive, OverruledAsync),
                Case("decided_early", "A decision made while the review still completes is carried out when the completion ends", TestTags.Positive, EarlyAsync),
                Case("decided_early_cut_off_overruled", "Overruled while the review still completes, then the Admiral stops: after the restart the review runs again", TestTags.Negative, rig => EarlyCutOffAsync(rig, DisputeDecisionEnum.Overrule)),
                Case("decided_early_cut_off_upheld", "Upheld while the review still completes, then the Admiral stops: after the restart the work goes back to its builder", TestTags.Negative, rig => EarlyCutOffAsync(rig, DisputeDecisionEnum.Uphold)),
                Case("decided_early_cut_off_amended", "Decided as the plan's fault while the review still completes, then the Admiral stops: after the restart the review runs again", TestTags.Negative, rig => EarlyCutOffAsync(rig, DisputeDecisionEnum.AmendPlan)),
                Case("decided_early_in_handoff", "A decision made during the handoff of the review, whose end nobody reports, is carried out by the next sweep of the same Admiral", TestTags.Negative, EarlyInHandoffAsync),
                Case("decided_early_once", "Decisions made while the review still completes are carried out once: no sweep starts a later attempt again over them", TestTags.Negative, EarlyOnceAsync),
                Case("last_dispute_first", "Work goes on only when no other finding of the review is in dispute", TestTags.Negative, LastAsync),
                Case("amend_plan", "A decision that the plan is at fault files a blocking finding about the plan and starts its amendment", TestTags.Positive, AmendPlanAsync),
                Case("amend_without_plan", "Without a plan that decision is refused before it is stored", TestTags.Negative, AmendNothingAsync),
                Case("plan_escalates", "A plan amended twice becomes a question with two options, and the answer is carried out", TestTags.Positive, PlanEscalatesAsync),
                Case("rounds_spent", "Spent review rounds become disputes over the open findings, and a question when the review named none", TestTags.Positive, RoundsAsync),
                Case("only_disputes_left", "A review that objects only to a rejected finding gets a dispute in place of another round", TestTags.Positive, OnlyDisputesAsync),
                Case("stopped_halfway", "A dispute that was never opened and a decision that was not carried out are finished by the sweep", TestTags.Positive, SweepAsync),
                Case("review_cut_off", "A review whose finding was decided goes on after an interruption between the two", TestTags.Positive, CutOffAsync),
                Case("ping_pong", "Two employees that answer and reopen one finding are stopped at the limit; a person is not", TestTags.Negative, PingPongAsync),
                Case("retrospective", "The retrospective counts findings by what became of them, with disputes and escalations", TestTags.Positive, FeedbackAsync),
                Case("retention", "A plan's days delete closed findings, quiet threads and finished consults of that tenant only", TestTags.Positive, RetentionAsync)
            });
        }

        private static async Task WaitsUpheldAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync(running: true);
            Finding finding = await rig.RejectedAsync(chain);
            Mission review = await rig.CompleteReviewAsync(chain[3], finding);
            AssertEqual(MissionStatusEnum.AwaitingAnswer, review.Status, "the review waits for the decision: " + review.FailureReason);
            AssertNull(review.FailureKind, "it did not fail");
            AssertNull(review.CaptainId, "it holds no captain");
            AssertEqual(finding.Id, (await rig.Db.MissionWaits.ReadAsync(review.Id))!.ReferenceId, "it waits for this dispute");
            AssertEqual(VoyageStatusEnum.InProgress, (await rig.Db.Voyages.ReadAsync(rig.Base.Voyage.Id))!.Status, "the voyage is not failed");
            VoyageBlockerReport why = await new VoyageBlockerExplainer(rig.Db, null).ExplainAsync((await rig.Db.Voyages.ReadAsync(rig.Base.Voyage.Id))!);
            VoyageBlocker blocker = why.Blockers.Single(b => b.MissionId == review.Id);
            AssertEqual(VoyageBlockerReasonEnum.AwaitingAnswer, blocker.Reason);
            AssertEqual(VoyageBlockerExplainer.DisputeDetail, blocker.DetailCode);
            AssertContains("dispute over finding " + finding.Id, blocker.Summary ?? "");
            InboxService inbox = new InboxService(rig.Db, rig.Logging);
            AssertFalse((await inbox.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery())).Objects.Any(i => i.Kind == InboxItemKinds.Failed), "nothing failed");

            await rig.Disputes.DecideAsync(rig.Fx.RunOf(rig.Fx.Director), finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Uphold, Reason = "Empty is not a name." });
            List<Mission> missions = await rig.Db.Missions.EnumerateByVoyageAsync(rig.Base.Voyage.Id);
            AssertEqual(MissionStatusEnum.WorkProduced, missions.Single(m => m.Id == review.Id).Status, "the review has done its job");
            Mission rework = missions.Single(m => m.DependsOnMissionId == review.Id);
            AssertEqual(DutyEnum.Build, DutyResolver.Of(rework));
            AssertTrue(missions.Any(m => m.DependsOnMissionId == rework.Id && DutyResolver.Of(m) == DutyEnum.Judge), "and a new review follows");
            AssertNull(await rig.Db.MissionWaits.ReadAsync(review.Id), "it waits no more");
            AssertEqual(VoyageStatusEnum.InProgress, (await rig.Db.Voyages.ReadAsync(rig.Base.Voyage.Id))!.Status);
        }

        private static async Task WaitsOverruledAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync(running: true);
            Finding finding = await rig.RejectedAsync(chain);
            AssertEqual(MissionStatusEnum.AwaitingAnswer, (await rig.CompleteReviewAsync(chain[3], finding)).Status);
            await rig.Disputes.DecideAsync(rig.Fx.RunOf(rig.Fx.Director), finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "AC-2 allows it." });
            AssertEqual(FindingStateEnum.Closed, (await rig.Db.Findings.ReadAsync(finding.Id))!.State, "it no longer blocks");
            Mission review = (await rig.Db.Missions.ReadAsync(chain[3].Id))!;
            AssertEqual(MissionStatusEnum.Pending, review.Status, "the review runs again");
            AssertFalse((await rig.Db.Missions.EnumerateByVoyageAsync(rig.Base.Voyage.Id)).Any(m => m.DependsOnMissionId == review.Id), "without a rework");
            AssertContains("overruled", (await rig.Findings.Contract.PromptSectionAsync(review)) ?? "", "with the decision in front of it");
            AssertNull(await rig.Db.MissionWaits.ReadAsync(review.Id));
            AssertEqual(VoyageStatusEnum.InProgress, (await rig.Db.Voyages.ReadAsync(rig.Base.Voyage.Id))!.Status);
        }

        private static async Task WaitsUndecidedAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync(running: true);
            Finding finding = await rig.RejectedAsync(chain);
            AssertEqual(MissionStatusEnum.AwaitingAnswer, (await rig.CompleteReviewAsync(chain[3], finding)).Status);
            DateTime later = DateTime.UtcNow;
            DisputeService late = new DisputeService(rig.Db, rig.Base.Missions.Lineages.Guard, rig.Logging, () => later) { Turns = rig.Disputes.Turns, Outcomes = rig.Mediation };
            for (int step = 0; step < 10 && (await rig.Db.Disputes.ReadAsync(finding.Id))!.HolderEmployeeId != null; step++)
            {
                later = later.AddDays(1);
                await late.SweepAsync();
            }

            Dispute dispute = (await rig.Db.Disputes.ReadAsync(finding.Id))!;
            AssertEqual(DisputeStateEnum.Open, dispute.State, "nobody decided it");
            AssertEqual(EscalationLevelEnum.Person, dispute.Level, "it reached a person");
            InboxService inbox = new InboxService(rig.Db, rig.Logging);
            List<InboxItem> items = (await inbox.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery())).Objects;
            AssertTrue(items.Any(i => i.Kind == InboxItemKinds.Dispute && i.EntityId == finding.Id), "it waits in Needs You");
            AssertFalse(items.Any(i => i.Kind == InboxItemKinds.Failed), "the review did not fail");
            AssertEqual(MissionStatusEnum.AwaitingAnswer, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "the review still waits");
            AssertEqual(VoyageStatusEnum.InProgress, (await rig.Db.Voyages.ReadAsync(rig.Base.Voyage.Id))!.Status);
            await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "AC-2 allows it." });
            AssertEqual(MissionStatusEnum.Pending, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "the person's decision starts it again");
        }

        private static async Task WaitsThroughSweepsAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync(running: true);
            Finding finding = await rig.RejectedAsync(chain);
            AssertEqual(MissionStatusEnum.AwaitingAnswer, (await rig.CompleteReviewAsync(chain[3], finding)).Status);
            StubGitService git = new StubGitService();
            DockService docks = new DockService(rig.Logging, rig.Db, rig.Base.Settings, git);
            AdmiralService admiral = new AdmiralService(rig.Logging, rig.Db, rig.Base.Settings, new CaptainService(rig.Logging, rig.Db, rig.Base.Settings, git, docks), rig.Base.Missions, new VoyageService(rig.Logging, rig.Db), docks);
            ManagerEscalationService escalations = new ManagerEscalationService(rig.Db, admiral.Waiting, rig.Base.Missions.Lineages.Guard, rig.Logging) { Turns = rig.Disputes.Turns };

            async Task StillWaitsAsync(string when)
            {
                int missions = (await rig.Db.Missions.EnumerateByVoyageAsync(rig.Base.Voyage.Id)).Count;
                AssertEqual(0, await escalations.SweepAsync(), "the sweep changes nothing " + when);
                AssertEqual(MissionStatusEnum.AwaitingAnswer, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "the review waits " + when);
                AssertEqual(finding.Id, (await rig.Db.MissionWaits.ReadAsync(chain[3].Id))?.ReferenceId, "for that dispute " + when);
                AssertEqual(FindingStateEnum.Disputed, (await rig.Db.Findings.ReadAsync(finding.Id))!.State);
                AssertEqual(missions, (await rig.Db.Missions.EnumerateByVoyageAsync(rig.Base.Voyage.Id)).Count, "no work is added " + when);
            }

            await StillWaitsAsync("while a manager holds the dispute");
            for (int step = 0; step < 10 && (await rig.Db.Disputes.ReadAsync(finding.Id))!.HolderEmployeeId is string holder; step++)
            {
                AuthContext manager = rig.Fx.RunOf((await rig.Db.Employees.ReadAsync(holder))!);
                await rig.Disputes.DecideAsync(manager, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Escalate, Reason = "I cannot tell who is right." });
            }

            AssertEqual(EscalationLevelEnum.Person, (await rig.Db.Disputes.ReadAsync(finding.Id))!.Level, "it reached a person");
            await StillWaitsAsync("for a person");
            await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "AC-2 allows it." });
            AssertEqual(MissionStatusEnum.Pending, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "the decision starts it again");
            AssertNull(await rig.Db.MissionWaits.ReadAsync(chain[3].Id));
            AssertEqual(0, await escalations.SweepAsync(), "once");
        }

        private static async Task WaitsAmendPlanAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync(planned: true, running: true);
            Finding finding = await rig.RejectedAsync(chain);
            AssertEqual(MissionStatusEnum.AwaitingAnswer, (await rig.CompleteReviewAsync(chain[3], finding)).Status);
            await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.AmendPlan, Reason = "The slice leaves it open." });
            Finding closed = (await rig.Db.Findings.ReadAsync(finding.Id))!;
            AssertEqual(FindingSubjectKindEnum.Plan, (await rig.Db.Findings.ReadAsync(closed.DuplicateOfFindingId!))!.SubjectKind, "a finding about the plan takes its place");
            AssertEqual(MissionStatusEnum.Pending, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "the review does not wait for a dispute that is decided");
            AssertNull(await rig.Db.MissionWaits.ReadAsync(chain[3].Id));
            AssertEqual(VoyageStatusEnum.InProgress, (await rig.Db.Voyages.ReadAsync(rig.Base.Voyage.Id))!.Status);
        }

        private static async Task WaitsStuckAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync(running: true);
            Finding finding = await rig.RejectedAsync(chain);
            Mission review = await rig.CompleteReviewAsync(chain[3], finding);
            AssertEqual(MissionStatusEnum.AwaitingAnswer, review.Status);
            // No build is left in the chain it reviewed, so no rework round can be written.
            foreach (Mission built in new[] { chain[0], chain[2] })
            {
                Mission stored = (await rig.Db.Missions.ReadAsync(built.Id))!;
                stored.Duty = DutyEnum.Research;
                await rig.Db.Missions.UpdateAsync(stored);
            }

            try
            {
                await rig.Disputes.DecideAsync(rig.Fx.RunOf(rig.Fx.Director), finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Uphold, Reason = "Fix it." });
            }
            catch (InvalidOperationException)
            {
            }

            Mission failed = (await rig.Db.Missions.ReadAsync(review.Id))!;
            AssertEqual(MissionStatusEnum.Failed, failed.Status, "it does not wait forever");
            AssertEqual(MissionFailureKindEnum.JudgeRejected, failed.FailureKind);
            AssertContains("cannot go on", failed.FailureReason ?? "");
            AssertNull(await rig.Db.MissionWaits.ReadAsync(review.Id));
        }

        private static async Task HeldAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            InboxService inbox = new InboxService(rig.Db, rig.Logging);
            async Task<List<InboxItem>> ReadAsync() => (await inbox.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery())).Objects;
            AssertTrue((await ReadAsync()).Any(i => i.Kind == InboxItemKinds.Failed && i.EntityId == chain[3].Id), "without a dispute it failed");
            Finding finding = await rig.DisputedAsync(chain);
            List<InboxItem> items = await ReadAsync();
            AssertFalse(items.Any(i => i.Kind == InboxItemKinds.Failed), "nothing failed while a manager decides");
            InboxItem held = items.Single(i => i.Kind == InboxItemKinds.Dispute);
            AssertEqual(finding.Id, held.EntityId);
            AssertContains(rig.Fx.Director.Name, held.Title);
            AssertEqual(InboxSeverityEnum.Info, held.Severity);
            await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "AC-2 allows it." });
            AssertFalse((await ReadAsync()).Any(i => i.Kind == InboxItemKinds.Dispute || i.Kind == InboxItemKinds.Failed), "a person could decide it, and then nothing waits");
        }

        private static async Task UpheldAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            Finding finding = await rig.DisputedAsync(chain);
            Dispute dispute = (await rig.Db.Disputes.ReadAsync(finding.Id))!;
            AssertEqual(DisputeStateEnum.Open, dispute.State);
            AssertEqual(rig.Fx.Director.Id, dispute.HolderEmployeeId, "the manager of both");
            AssertContains("Empty input is accepted.", dispute.Author.Text);
            AssertContains("AC-2 is about names.", dispute.Author.Text);
            AssertContains("AC-2 allows it.", dispute.Addressee.Text);
            await rig.Disputes.DecideAsync(rig.Fx.RunOf(rig.Fx.Director), finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Uphold, Reason = "Empty is not a name." });
            Finding decided = (await rig.Db.Findings.ReadAsync(finding.Id))!;
            AssertEqual(FindingStateEnum.Reopened, decided.State);
            AssertEqual(true, decided.DisputeUpheld);
            AssertEqual(rig.Fx.Director.Id, (await rig.Findings.ReadAsync(rig.Fx.Admin, finding.Id)).Events.Last().ActorEmployeeId, "the decision names who made it");

            FindingFileRequest again = new FindingFileRequest { SubjectKind = FindingSubjectKindEnum.Change, Severity = HandoffFindingSeverityEnum.Blocking, MissionId = chain[0].Id, Scenario = "empty  input is ACCEPTED." };
            DisputeDecidedException refused = await ThrowsAsync<DisputeDecidedException>(() => rig.Findings.FileAsync(rig.Base.RunOf(rig.Reviewer, chain[1]), again));
            AssertContains(finding.Id, refused.Message);
            AssertContains(DisputeDecidedException.ErrorCode, (await rig.Findings.Contract.CheckRepeatedAsync(chain[1], new List<StageFinding> { new StageFinding { Scenario = "Empty input is accepted." }, new StageFinding { Scenario = "Another thing." } })).Single());
            chain[1].StartedUtc = DateTime.UtcNow;
            HandoffArtifact artifact = new HandoffArtifact { MissionId = chain[1].Id, AttemptId = "again" };
            artifact.Findings.Add(new HandoffFinding { Number = 1, Severity = HandoffFindingSeverityEnum.Blocking, Summary = "Empty input is accepted." });
            artifact.Findings.Add(new HandoffFinding { Number = 2, Severity = HandoffFindingSeverityEnum.Blocking, Summary = "The message is wrong." });
            chain[1].AgentOutput = "[ARMADA:VERDICT] FAIL";
            await rig.Findings.RecordReviewAsync(chain[1], artifact);
            AssertNull(artifact.Findings[0].FindingId, "a verdict does not raise it again either");
            AssertNotNull(artifact.Findings[1].FindingId);
        }

        private static async Task ReworkAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            chain[3].BranchName = "armada/work";
            await rig.Db.Missions.UpdateAsync(chain[3]);
            Finding finding = await rig.DisputedAsync(chain);
            await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Uphold, Reason = "It must be fixed." });
            List<Mission> missions = await rig.Db.Missions.EnumerateByVoyageAsync(rig.Base.Voyage.Id);
            AssertEqual(MissionStatusEnum.WorkProduced, missions.Single(m => m.Id == chain[3].Id).Status, "the failed review has done its job");
            Mission rework = missions.Single(m => m.DependsOnMissionId == chain[3].Id);
            AssertEqual(DutyEnum.Build, DutyResolver.Of(rework));
            AssertEqual("armada/work", rework.BranchName, "it has the branch; without it the round waits for a handoff that nobody prepares");
            AssertContains(finding.Id, (await rig.Findings.Contract.PromptSectionAsync(rework)) ?? "");
            AssertContains("A manager upheld it", (await rig.Findings.Contract.PromptSectionAsync(rework)) ?? "");
            AssertTrue(missions.Any(m => m.DependsOnMissionId == rework.Id && DutyResolver.Of(m) == DutyEnum.Judge), "and a new review follows");
        }

        private static async Task OverruledAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            Finding finding = await rig.DisputedAsync(chain);
            await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "AC-2 allows it." });
            Finding closed = (await rig.Db.Findings.ReadAsync(finding.Id))!;
            AssertEqual(FindingStateEnum.Closed, closed.State);
            AssertEqual(false, closed.Upheld);
            Mission review = (await rig.Db.Missions.ReadAsync(chain[3].Id))!;
            AssertEqual(MissionStatusEnum.Pending, review.Status, "the review runs again");
            AssertFalse((await rig.Db.Missions.EnumerateByVoyageAsync(rig.Base.Voyage.Id)).Any(m => m.DependsOnMissionId == chain[3].Id), "without another rework");
            string prompt = (await rig.Findings.Contract.PromptSectionAsync(review)) ?? "";
            AssertContains("Findings a manager decided", prompt);
            AssertContains("overruled", prompt);
        }

        private static async Task EarlyAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            Finding finding = await rig.DisputedAsync(chain);
            rig.Base.Missions.CompletionRuns.Enter(chain[3].Id);
            await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "AC-2 allows it." });
            AssertEqual(FindingStateEnum.Closed, (await rig.Db.Findings.ReadAsync(finding.Id))!.State, "the decision binds at once");
            AssertEqual(MissionStatusEnum.Failed, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "the rest of the completion would undo a restart");
            rig.Base.Missions.CompletionRuns.Exit(chain[3].Id);
            await rig.Base.Missions.HandleCompletionAsync(new Captain("reviewer"), chain[3].Id);
            AssertEqual(MissionStatusEnum.Pending, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "the review runs again");
        }

        private static async Task EarlyCutOffAsync(Rig rig, DisputeDecisionEnum decision)
        {
            List<Mission> chain = await rig.ChainAsync(planned: decision == DisputeDecisionEnum.AmendPlan, running: true);
            Finding finding = await rig.RejectedAsync(chain);
            AssertEqual(MissionStatusEnum.AwaitingAnswer, (await rig.CompleteReviewAsync(chain[3], finding)).Status);
            rig.Base.Missions.CompletionRuns.Enter(chain[3].Id);
            await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = decision, Reason = "AC-2 says so." });
            AssertEqual(0, await rig.Mediation.SweepAsync(), "a sweep during the completion finishes nothing");
            AssertEqual(MissionStatusEnum.AwaitingAnswer, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "the completion still runs");

            // The completion never ends: new services over the same database are the Admiral after its restart.
            StubGitService git = new StubGitService();
            DockService docks = new DockService(rig.Logging, rig.Db, rig.Base.Settings, git);
            CaptainService captains = new CaptainService(rig.Logging, rig.Db, rig.Base.Settings, git, docks);
            MissionService missions = new MissionService(rig.Logging, rig.Db, rig.Base.Settings, docks, captains);
            AdmiralService admiral = new AdmiralService(rig.Logging, rig.Db, rig.Base.Settings, captains, missions, new VoyageService(rig.Logging, rig.Db), docks);
            ManagerEscalationService escalations = new ManagerEscalationService(rig.Db, admiral.Waiting, missions.Lineages.Guard, rig.Logging) { Turns = rig.Disputes.Turns };
            DisputeService disputes = new DisputeService(rig.Db, missions.Lineages.Guard, rig.Logging) { Turns = rig.Disputes.Turns };
            FindingMediation mediation = new FindingMediation(rig.Db, missions.Findings, disputes, escalations, rig.Logging) { Reviews = missions.ReviewResumption };
            await escalations.SweepAsync();
            AssertEqual(1, await mediation.SweepAsync(), "the decision is carried out after the restart");

            List<Mission> all = await rig.Db.Missions.EnumerateByVoyageAsync(rig.Base.Voyage.Id);
            List<Mission> next = all.Where(m => m.DependsOnMissionId == chain[3].Id).ToList();
            bool upheld = decision == DisputeDecisionEnum.Uphold;
            AssertEqual(upheld ? MissionStatusEnum.WorkProduced : MissionStatusEnum.Pending, all.Single(m => m.Id == chain[3].Id).Status);
            AssertEqual(upheld ? 1 : 0, next.Count, "a rework only for a finding that stands");
            if (upheld) AssertEqual(DutyEnum.Build, DutyResolver.Of(next[0]));
            AssertNull(await rig.Db.MissionWaits.ReadAsync(chain[3].Id), "it waits no more");
            AssertEqual(0, await mediation.SweepAsync(), "once");
            AssertEqual(all.Count, (await rig.Db.Missions.EnumerateByVoyageAsync(rig.Base.Voyage.Id)).Count, "no work is added twice");
        }

        private static async Task EarlyInHandoffAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            Finding finding = await rig.DisputedAsync(chain);
            await rig.Base.Missions.RunHandoffAsync(chain[3].Id, async () =>
            {
                await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "AC-2 allows it." });
                AssertEqual(0, await rig.Mediation.SweepAsync(), "the handoff still runs");
            });
            AssertEqual(MissionStatusEnum.Failed, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "the end of a handoff starts nothing");
            AssertEqual(1, await rig.Mediation.SweepAsync(), "the sweep carries the decision out");
            AssertEqual(MissionStatusEnum.Pending, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "the review runs again");
            AssertEqual(0, (await rig.Db.RecoveryState.EnumerateAsync(RecoveryStateKinds.DecidedReview)).Count, "nothing is left to carry out");
            AssertEqual(0, await rig.Mediation.SweepAsync(), "once");
        }

        private static async Task EarlyOnceAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            Finding first = await rig.DisputedAsync(chain);
            Finding second = await rig.DisputedAsync(chain, "The message is wrong.");
            rig.Base.Missions.CompletionRuns.Enter(chain[3].Id);
            foreach (Finding finding in new[] { first, second })
                await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "AC-2 allows it." });
            AssertEqual(2, (await rig.Db.RecoveryState.EnumerateAsync(RecoveryStateKinds.DecidedReview)).Count, "both decisions survive a stop");
            rig.Base.Missions.CompletionRuns.Exit(chain[3].Id);
            await rig.Base.Missions.HandleCompletionAsync(new Captain("reviewer"), chain[3].Id);
            Mission review = (await rig.Db.Missions.ReadAsync(chain[3].Id))!;
            AssertEqual(MissionStatusEnum.Pending, review.Status, "the review runs again");
            AssertEqual(0, (await rig.Db.RecoveryState.EnumerateAsync(RecoveryStateKinds.DecidedReview)).Count, "nothing is left to carry out");

            review.Status = MissionStatusEnum.Failed;
            review.FailureKind = MissionFailureKindEnum.JudgeRejected;
            await rig.Db.Missions.UpdateAsync(review);
            AssertEqual(0, await rig.Mediation.SweepAsync());
            AssertEqual(MissionStatusEnum.Failed, (await rig.Db.Missions.ReadAsync(review.Id))!.Status, "its next rejection stands");
        }

        private static async Task LastAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            Finding first = await rig.DisputedAsync(chain);
            Finding second = await rig.DisputedAsync(chain, "The message is wrong.");
            await rig.Disputes.DecideAsync(rig.Fx.Admin, first.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Uphold, Reason = "Fix it." });
            AssertEqual(MissionStatusEnum.Failed, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "the second is still argued");
            await rig.Disputes.DecideAsync(rig.Fx.Admin, second.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "It is right." });
            AssertEqual(1, (await rig.Db.Missions.EnumerateByVoyageAsync(rig.Base.Voyage.Id)).Count(m => m.DependsOnMissionId == chain[3].Id), "one that stands is enough for a rework");
        }

        private static async Task AmendPlanAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync(true);
            Finding finding = await rig.DisputedAsync(chain);
            await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.AmendPlan, Reason = "The slice leaves it open." });
            Finding closed = (await rig.Db.Findings.ReadAsync(finding.Id))!;
            AssertEqual(FindingStateEnum.Closed, closed.State);
            AssertNull(closed.Upheld, "neither side was wrong");
            Finding plan = (await rig.Db.Findings.ReadAsync(closed.DuplicateOfFindingId!))!;
            AssertEqual(FindingSubjectKindEnum.Plan, plan.SubjectKind);
            AssertEqual(HandoffFindingSeverityEnum.Blocking, plan.Severity);
            AssertEqual(rig.Fx.Director.Id, plan.AddresseeEmployeeId, "the planner answers it");
            AssertContains("The slice leaves it open.", plan.Scenario);
            AssertNotNull(plan.AmendmentMissionId, "its run is there");
            AssertEqual(MissionStatusEnum.Failed, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "the review waits for the plan");
        }

        private static async Task AmendNothingAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            Finding finding = await rig.DisputedAsync(chain);
            ArgumentException refused = await ThrowsAsync<ArgumentException>(() => rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.AmendPlan, Reason = "The plan." }));
            AssertContains("no plan", refused.Message);
            AssertEqual(DisputeStateEnum.Open, (await rig.Db.Disputes.ReadAsync(finding.Id))!.State);
            await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.AmendSpecification, Reason = "AC-2 says two things." });
            Finding specification = (await rig.Db.Findings.ReadAsync((await rig.Db.Findings.ReadAsync(finding.Id))!.DuplicateOfFindingId!))!;
            AssertEqual(FindingSubjectKindEnum.Specification, specification.SubjectKind);
            AssertEqual(rig.Fx.Admin.UserId, specification.AddresseeUserId, "without a specifier it is the person's");
        }

        private static async Task PlanEscalatesAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync(true);
            Mission planner = (await rig.Db.Missions.ReadAsync(chain[0].ArchitectSourceMissionId!))!;
            async Task<Finding> File(string text) => await rig.Findings.FileAsync(rig.Base.RunOf(rig.Fx.Builder, chain[0]), new FindingFileRequest { SubjectKind = FindingSubjectKindEnum.Plan, Severity = HandoffFindingSeverityEnum.Blocking, Scenario = text });
            for (int i = 0; i < PlanAmendmentService.MaxAmendments; i++)
            {
                Finding answered = await File("Problem " + (char)('a' + i));
                Mission run = (await rig.Db.Missions.ReadAsync(answered.AmendmentMissionId!))!;
                await rig.Findings.DisposeAsync(rig.Base.RunOf(rig.Fx.Director, run), answered.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected, Reason = "It is there." });
                run.Status = MissionStatusEnum.Complete;
                await rig.Db.Missions.UpdateAsync(run);
            }

            Finding third = await File("Problem x");
            AssertNull(third.AmendmentMissionId);
            Escalation asked = (await rig.Escalations.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery())).Objects.Single();
            AssertEqual(2, asked.Options.Count);
            AssertContains(third.Id, asked.Context ?? "");
            await rig.Escalations.AnswerAsync(rig.Fx.Admin, asked.Id, new EscalationAnswerRequest { Option = 1 });
            third = (await rig.Db.Findings.ReadAsync(third.Id))!;
            AssertNotNull(third.AmendmentMissionId, "a person may grant one more");
            Mission extra = (await rig.Db.Missions.ReadAsync(third.AmendmentMissionId!))!;
            await rig.Findings.DisposeAsync(rig.Base.RunOf(rig.Fx.Director, extra), third.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected, Reason = "Still there." });
            extra.Status = MissionStatusEnum.Complete;
            await rig.Db.Missions.UpdateAsync(extra);

            Finding fourth = await File("Problem y");
            asked = (await rig.Escalations.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery())).Objects.Single(e => e.State == EscalationStateEnum.Open);
            await rig.Escalations.AnswerAsync(rig.Fx.Admin, asked.Id, new EscalationAnswerRequest { Option = 2, Answer = "Go on." });
            fourth = (await rig.Db.Findings.ReadAsync(fourth.Id))!;
            AssertEqual(FindingDispositionEnum.Rejected, fourth.Disposition);
            AssertContains("Go on.", fourth.DispositionReason ?? "");
            AssertEqual(planner.Id, fourth.SubjectMissionId);
        }

        private static async Task RoundsAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            GuardEvent trip = new GuardEvent { Guard = GuardEnum.ReviewRounds, TenantId = EmployeeFixture.TenantA, EmployeeId = rig.Fx.Builder.Id, OtherEmployeeId = rig.Reviewer.Id, LineageId = rig.Base.Lineage.Id, Subject = chain[2].Id, Detail = "The work was reworked 2 times." };
            AssertNotNull(await rig.Mediation.RaiseAsync(trip), "no finding to argue about: a question");
            Finding first = await rig.Base.FindingAsync(chain[1], chain[0]);
            Finding second = await rig.Base.FindingAsync(chain[3], chain[2], true, f => f.Scenario = "The message is wrong.");
            Finding small = await rig.Base.FindingAsync(chain[3], chain[2], false, f => f.Scenario = "A typo.");
            AssertNull(await rig.Mediation.RaiseAsync(trip), "the disputes take its place");
            foreach (Finding finding in new[] { first, second })
            {
                AssertEqual(FindingStateEnum.Disputed, (await rig.Db.Findings.ReadAsync(finding.Id))!.State);
                AssertEqual(rig.Fx.Director.Id, (await rig.Db.Disputes.ReadAsync(finding.Id))!.HolderEmployeeId);
            }

            AssertEqual(FindingActEnum.Escalated, (await rig.Findings.ReadAsync(rig.Fx.Admin, first.Id)).Events.Last().Act);
            AssertEqual(FindingStateEnum.Open, (await rig.Db.Findings.ReadAsync(small.Id))!.State, "a small one is not argued over");
        }

        private static async Task OnlyDisputesAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            Mission review = chain[3];
            review.Status = MissionStatusEnum.WorkProduced;
            review.StartedUtc = DateTime.UtcNow;
            Finding finding = await rig.Base.FindingAsync(chain[1], chain[0]);
            ReviewRoundGuard rounds = new ReviewRoundGuard(rig.Db, rig.Base.Missions.Lineages.Guard, new HandoffArtifactService(rig.Db, rig.Logging, rig.Findings));
            AssertFalse(await rounds.OnlyDisputesLeftAsync(review, default), "nothing is argued over yet");
            await rig.Findings.DisposeAsync(rig.Base.RunOf(rig.Fx.Builder, chain[2]), finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected, Reason = "AC-2 allows it." });
            review.AgentOutput = FindingAnswers.Marker + " " + finding.Id + " REOPENED AC-2 is about names.\n[ARMADA:VERDICT] NEEDS_REVISION";
            AssertTrue(await rounds.OnlyDisputesLeftAsync(review, default));
            AssertEqual(FindingStateEnum.Disputed, (await rig.Db.Findings.ReadAsync(finding.Id))!.State);
            await rig.Base.FindingAsync(review, chain[2], true, f => f.Scenario = "Something new.");
            AssertFalse(await rounds.OnlyDisputesLeftAsync(review, default), "a new blocking finding is worth a round");
        }

        private static async Task SweepAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            rig.Findings.Escalations = null;
            Finding finding = await rig.DisputedAsync(chain);
            AssertNull(await rig.Db.Disputes.ReadAsync(finding.Id), "the Admiral stopped before it was opened");
            AssertEqual(1, await rig.Mediation.SweepAsync());
            rig.Disputes.Outcomes = null;
            await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "No." });
            AssertEqual(FindingStateEnum.Disputed, (await rig.Db.Findings.ReadAsync(finding.Id))!.State, "and before it was carried out");
            AssertEqual(1, await rig.Mediation.SweepAsync());
            AssertEqual(FindingStateEnum.Closed, (await rig.Db.Findings.ReadAsync(finding.Id))!.State);
            AssertEqual(0, await rig.Mediation.SweepAsync());
        }

        private static async Task CutOffAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            Finding finding = await rig.DisputedAsync(chain);
            IReviewResumption? reviews = rig.Mediation.Reviews;
            rig.Mediation.Reviews = new InterruptedReviewResumption();
            try
            {
                await rig.Disputes.DecideAsync(rig.Fx.Admin, finding.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "AC-2 allows it." });
            }
            catch (System.IO.IOException)
            {
            }

            AssertEqual(FindingStateEnum.Closed, (await rig.Db.Findings.ReadAsync(finding.Id))!.State, "it is decided");
            AssertEqual(MissionStatusEnum.Failed, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "and the review did not go on");
            rig.Mediation.Reviews = reviews;
            AssertEqual(1, await rig.Mediation.SweepAsync());
            AssertEqual(MissionStatusEnum.Pending, (await rig.Db.Missions.ReadAsync(chain[3].Id))!.Status, "the sweep starts it again");
            AssertEqual(0, await rig.Mediation.SweepAsync());
        }

        private static async Task PingPongAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            Finding finding = await rig.Base.FindingAsync(chain[1], chain[0]);
            AuthContext builder = rig.Base.RunOf(rig.Fx.Builder, chain[2]);
            AuthContext reviewer = rig.Base.RunOf(rig.Reviewer, chain[3]);
            int steps = 0;
            GuardTrippedException? tripped = null;
            while (tripped == null && steps < 40)
            {
                try
                {
                    if (steps % 2 == 0) await rig.Findings.DisposeAsync(builder, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "2222222" });
                    else await rig.Findings.ReopenAsync(reviewer, finding.Id, new FindingVerifyRequest { Evidence = "Still." });
                    steps++;
                }
                catch (GuardTrippedException ex)
                {
                    tripped = ex;
                }
            }

            AssertNotNull(tripped, "they do not go on for ever");
            AssertTrue(steps <= 9, "a state it held before resets nothing, steps: " + steps);
            AssertEqual(1, (await rig.Escalations.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery())).Objects.Count, "somebody is asked once");
            FindingStateEnum state = (await rig.Db.Findings.ReadAsync(finding.Id))!.State;
            if (state == FindingStateEnum.Answered) await rig.Findings.VerifyAsync(rig.Fx.Admin, finding.Id, new FindingVerifyRequest { Evidence = "Done." });
            else await rig.Findings.DisposeAsync(rig.Fx.Admin, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "3333333" });
        }

        private static async Task FeedbackAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            Finding disputed = await rig.DisputedAsync(chain);
            Finding open = await rig.Base.FindingAsync(chain[1], chain[0], false, f => { f.Scenario = "A typo."; f.File = "src/a.cs"; f.Line = 4; });
            LineageFeedback feedback = await new LineageFeedbackReader(rig.Db).ReadAsync(EmployeeFixture.TenantA, new List<string> { rig.Base.Lineage.Id });
            AssertTrue(feedback.Findings.All(f => f.Outcome == FindingOutcomeKindEnum.Open), "nothing is settled");
            await rig.Disputes.DecideAsync(rig.Fx.Admin, disputed.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "No." });
            await rig.Findings.DisposeAsync(rig.Fx.Admin, open.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Deferred, Reason = "Later." });
            feedback = await new LineageFeedbackReader(rig.Db).ReadAsync(EmployeeFixture.TenantA, new List<string> { rig.Base.Lineage.Id, "lin_none" });
            AssertEqual(1L, feedback.Disputes);
            AssertEqual(0L, feedback.Escalations);
            AssertEqual(FindingOutcomeKindEnum.Rejected, feedback.Findings.Single(f => f.Id == disputed.Id).Outcome);
            FindingOutcome deferred = feedback.Findings.Single(f => f.Id == open.Id);
            AssertEqual(FindingOutcomeKindEnum.Deferred, deferred.Outcome);
            AssertTrue(deferred.Upheld);
            AssertEqual("a change at src/a.cs:4", deferred.Subject, "the place and no text of the finding");
            List<FindingLesson> lessons = LineageRetrospectiveService.Derive(feedback.Findings);
            AssertEqual(rig.Reviewer.Id, lessons.Single(l => l.FindingId == disputed.Id).EmployeeId, "the author learns from one that did not hold");
            AssertEqual(rig.Fx.Builder.Id, lessons.Single(l => l.FindingId == open.Id).EmployeeId);
            AssertEqual(0, (await new LineageFeedbackReader(rig.Db).ReadAsync("ten_other", new List<string> { rig.Base.Lineage.Id })).Findings.Count);
        }

        private static async Task RetentionAsync(Rig rig)
        {
            List<Mission> chain = await rig.ChainAsync();
            Finding settled = await rig.DisputedAsync(chain);
            await rig.Disputes.DecideAsync(rig.Fx.Admin, settled.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Overrule, Reason = "No." });
            Finding open = await rig.Base.FindingAsync(chain[1], chain[0], true, f => f.Scenario = "Open.");
            RetainedFindings findings = new RetainedFindings(rig.Db);
            AssertEqual(0, await findings.DeleteBeforeAsync(EmployeeFixture.TenantA, DateTime.UtcNow.AddDays(-1)), "not old enough");
            AssertEqual(0, await findings.DeleteBeforeAsync("ten_other", DateTime.UtcNow.AddDays(1)), "another tenant");
            AssertEqual(1, await findings.DeleteBeforeAsync(EmployeeFixture.TenantA, DateTime.UtcNow.AddDays(1)));
            AssertNull(await rig.Db.Findings.ReadAsync(settled.Id));
            AssertNull(await rig.Db.Disputes.ReadAsync(settled.Id), "its dispute went with it");
            AssertEqual(0, (await rig.Db.Findings.EnumerateEventsAsync(settled.Id, 10)).Count);
            AssertNotNull(await rig.Db.Findings.ReadAsync(open.Id));

            async Task<MessageThread> Thread(Employee? unread)
            {
                MessageThread thread = await rig.Db.AgentMessages.CreateThreadAsync(new MessageThread { TenantId = EmployeeFixture.TenantA, Subject = "Retention", CreatedByUserId = rig.Fx.Admin.UserId });
                AgentMessage message = new AgentMessage { TenantId = EmployeeFixture.TenantA, MessageThreadId = thread.Id, SenderUserId = rig.Fx.Admin.UserId, BodyText = "Hello" };
                message.Recipients.Add(unread == null ? new AgentMessageRecipient { UserId = rig.Fx.Admin.UserId } : new AgentMessageRecipient { EmployeeId = unread.Id });
                AssertTrue(await rig.Db.AgentMessages.AppendAsync(message));
                return thread;
            }

            MessageThread quiet = await Thread(null);
            MessageThread unread = await Thread(rig.Fx.Builder);
            MessageThread frozen = await Thread(null);
            await rig.Db.AgentMessages.FreezeThreadAsync(frozen.Id, "a guard");
            Consult finished = await rig.Db.Consults.CreateAsync(new Consult { TenantId = EmployeeFixture.TenantA, AskerEmployeeId = rig.Fx.Builder.Id, EmployeeId = rig.Fx.Director.Id, QuestionText = "Which?" });
            finished.State = ConsultStateEnum.Answered;
            finished.CompletedUtc = DateTime.UtcNow;
            AssertTrue(await rig.Db.Consults.UpdateAsync(finished));
            Consult running = await rig.Db.Consults.CreateAsync(new Consult { TenantId = EmployeeFixture.TenantA, AskerEmployeeId = rig.Fx.Builder.Id, EmployeeId = rig.Fx.Director.Id, QuestionText = "When?" });
            RetainedMessages messages = new RetainedMessages(rig.Db);
            AssertEqual(0, await messages.DeleteBeforeAsync(EmployeeFixture.TenantA, DateTime.UtcNow.AddDays(-1)));
            AssertEqual(2, await messages.DeleteBeforeAsync(EmployeeFixture.TenantA, DateTime.UtcNow.AddDays(1)), "one message and one consult");
            AssertNull(await rig.Db.AgentMessages.ReadThreadAsync(quiet.Id));
            AssertNotNull(await rig.Db.AgentMessages.ReadThreadAsync(unread.Id), "nobody read it yet");
            AssertNotNull(await rig.Db.AgentMessages.ReadThreadAsync(frozen.Id), "a person has to release it");
            AssertNull(await rig.Db.Consults.ReadAsync(finished.Id));
            AssertNotNull(await rig.Db.Consults.ReadAsync(running.Id));
        }

        private sealed class Rig : IDisposable
        {
            internal FindingRig Base { get; private set; } = null!;

            internal AuthorityFixture Fx => Base.Fx;

            internal Armada.Core.Database.DatabaseDriver Db => Base.Db;

            internal FindingService Findings => Base.Findings;

            internal LoggingModule Logging { get; } = LocalLogging.Create(true);

            internal DisputeService Disputes { get; private set; } = null!;

            internal ManagerEscalationService Escalations { get; private set; } = null!;

            internal FindingMediation Mediation { get; private set; } = null!;

            internal Employee Reviewer { get; private set; } = null!;

            internal static async Task<Rig> CreateAsync()
            {
                Rig rig = new Rig { Base = await FindingRig.CreateAsync().ConfigureAwait(false) };
                rig.Logging.Settings.EnableConsole = false;
                Employee director = (await rig.Db.Employees.ReadAsync(rig.Fx.Director.Id).ConfigureAwait(false))!;
                director.Duties.Add(DutyEnum.Manage);
                await rig.Db.Employees.UpdateAsync(director, null, null).ConfigureAwait(false);
                rig.Reviewer = await rig.Fx.Employees.HireAsync(rig.Fx.Employees.AdminA, "Reviewer", rig.Fx.Director).ConfigureAwait(false);
                await rig.Base.DutyAsync(rig.Reviewer, DutyEnum.Judge).ConfigureAwait(false);
                LoopGuard guard = rig.Base.Missions.Lineages.Guard;
                RecordingManagementTurns turns = new RecordingManagementTurns(rig.Db);
                rig.Disputes = new DisputeService(rig.Db, guard, rig.Logging) { Turns = turns };
                rig.Escalations = new ManagerEscalationService(rig.Db, null, guard, rig.Logging) { Turns = turns };
                rig.Mediation = new FindingMediation(rig.Db, rig.Findings, rig.Disputes, rig.Escalations, rig.Logging) { Reviews = rig.Base.Missions.ReviewResumption };
                rig.Findings.Escalations = rig.Mediation;
                rig.Disputes.Outcomes = rig.Mediation;
                rig.Escalations.Outcomes = rig.Mediation;
                guard.Escalations = rig.Mediation;
                return rig;
            }

            // A build, its review, the rework, and the review that failed over what is left (or, running, that still runs).
            internal async Task<List<Mission>> ChainAsync(bool planned = false, bool running = false)
            {
                Mission? planner = !planned ? null : await Base.MissionAsync(Fx.Director, DutyEnum.Plan, m => { m.Status = MissionStatusEnum.Complete; m.FanOutCompletedUtc = DateTime.UtcNow; });
                DateTime start = DateTime.UtcNow.AddHours(-1);
                Mission work = await Base.MissionAsync(Fx.Builder, DutyEnum.Build, m =>
                {
                    m.Status = MissionStatusEnum.WorkProduced; m.CommitHash = "1111111aaaa"; m.BranchName = "armada/work"; m.CreatedUtc = start;
                    if (planner == null) return;
                    m.ArchitectSourceMissionId = planner.Id; m.ArchitectPlanIndex = 0; m.DependsOnMissionId = planner.Id;
                });
                Mission review = await Base.MissionAsync(Reviewer, DutyEnum.Judge, m => { m.Status = MissionStatusEnum.WorkProduced; m.DependsOnMissionId = work.Id; m.CreatedUtc = start.AddMinutes(1); });
                Mission rework = await Base.MissionAsync(Fx.Builder, DutyEnum.Build, m => { m.Title = "[Worker] Rework 1: Do it"; m.Status = MissionStatusEnum.WorkProduced; m.DependsOnMissionId = review.Id; m.ReworkRound = 1; m.CommitHash = "2222222bbbb"; m.BranchName = "armada/work"; m.CreatedUtc = start.AddMinutes(2); });
                Mission second = await Base.MissionAsync(Reviewer, DutyEnum.Judge, m =>
                {
                    m.Status = running ? MissionStatusEnum.InProgress : MissionStatusEnum.Failed; m.FailureKind = running ? null : MissionFailureKindEnum.JudgeRejected;
                    m.DependsOnMissionId = rework.Id; m.CreatedUtc = start.AddMinutes(3); m.BranchName = running ? "armada/work" : null; m.StartedUtc = running ? DateTime.UtcNow : null;
                });
                return new List<Mission> { work, review, rework, second };
            }

            // A blocking finding of the first review that the rework rejected.
            internal async Task<Finding> RejectedAsync(List<Mission> chain)
            {
                // The affected case of the next review is about the same file, so it is the case behind this finding, not a new one.
                Finding finding = await Base.FindingAsync(chain[1], chain[0], true, f => f.File = "src/Parser.cs");
                await Findings.DisposeAsync(Base.RunOf(Fx.Builder, chain[2]), finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected, Reason = "AC-2 allows it." });
                return finding;
            }

            // Ends the run of a review that reopens what the builder rejected, and objects to nothing else.
            internal async Task<Mission> CompleteReviewAsync(Mission review, Finding rejected)
            {
                Captain captain = new Captain("reviewer-" + review.Id) { State = CaptainStateEnum.Working };
                captain = await CaptainAssignmentFixture.CreateAsync(Db, captain);
                Dock dock = new Dock(review.VesselId!) { CaptainId = captain.Id, BranchName = review.BranchName, Active = true, WorktreePath = TestTemp.NewDirectory("review_dock") };
                dock = await Db.Docks.CreateAsync(dock);
                review.CaptainId = captain.Id;
                review.DockId = dock.Id;
                await Db.Missions.UpdateAsync(review);
                captain.Assignment = review;
                await CaptainAssignmentFixture.UpdateAsync(Db, captain);
                Base.Missions.OnGetMissionOutput = _ => "## Affected Case\nFile: src/Parser.cs:42\nScenario: an empty text is accepted as a name by the parser.\n\n"
                    + FindingAnswers.Marker + " " + rejected.Id + " REOPENED AC-2 is about names.\n[ARMADA:VERDICT] NEEDS_REVISION";
                await Base.Missions.HandleCompletionAsync(captain, review.Id);
                return (await Db.Missions.ReadAsync(review.Id))!;
            }

            internal async Task<Finding> DisputedAsync(List<Mission> chain, string? scenario = null)
            {
                Finding finding = await Base.FindingAsync(chain[1], chain[0], true, f => f.Scenario = scenario ?? f.Scenario);
                await Findings.DisposeAsync(Base.RunOf(Fx.Builder, chain[2]), finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected, Reason = "AC-2 allows it." });
                return await Findings.ReopenAsync(Base.RunOf(Reviewer, chain[3]), finding.Id, new FindingVerifyRequest { Evidence = "AC-2 is about names." });
            }

            public void Dispose()
            {
                Base.Dispose();
            }
        }

        private static async Task<TException> ThrowsAsync<TException>(Func<Task> act) where TException : Exception
        {
            try
            {
                await act().ConfigureAwait(false);
            }
            catch (TException ex)
            {
                return ex;
            }

            throw new AssertionException("Expected " + typeof(TException).Name);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using Rig rig = await Rig.CreateAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
