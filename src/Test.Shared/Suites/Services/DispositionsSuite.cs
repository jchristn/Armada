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
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Answers to findings (AG-7.2): what a rework owes, in the submit tools and in marker lines, what the next review checks,
    /// and which answers stand on the addressee's word alone.
    /// </summary>
    public sealed class DispositionsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Dispositions";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("rework_owes_every_answer", "A rework result that leaves a finding without an answer is refused, and the refusal names it", TestTags.Negative, OwesAsync),
                Case("submitted_answers_are_settled", "Each submitted answer is written to its finding; a fix without a commit takes the commit of the mission", TestTags.Positive, SettledAsync),
                Case("marker_lines_answer_too", "A captain without the tool answers with marker lines", TestTags.Positive, MarkersAsync),
                Case("answers_need_their_fields", "A rejection needs a reason, a duplicate needs the other finding, a deferral may only name a real objective", TestTags.Negative, FieldsAsync),
                Case("deferral_creates_objective", "A deferral creates a backlog objective; a blocking one waits for its author, a non-blocking one is closed", TestTags.Positive, DeferAsync),
                Case("next_round_verifies", "The next review of the same author must verify or reopen each answer with evidence", TestTags.Positive, VerifyAsync),
                Case("silent_pass_verifies", "A text review that passes agrees with the answers; one that does not pass leaves them for the next round", TestTags.Positive, SilentAsync),
                Case("objection_is_a_dispute", "Objecting to a rejection or a deferral makes a dispute; objecting to a fix sends it back", TestTags.Positive, ObjectionAsync),
                Case("person_answers", "A person answers a finding addressed to the work they asked for", TestTags.Positive, PersonAsync),
                Case("prompt_lists_findings", "The instructions of a rework and of the next review list the findings and how to answer", TestTags.Positive, PromptAsync),
                Case("answered_without_fix", "A rework that rejects or defers everything changes no code and is not treated as a run that did nothing", TestTags.Positive, WithoutFixAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Dispositions", cases);
        }

        private static StageSubmissionService Submissions(FindingRig rig)
        {
            SyslogLogging.LoggingModule logging = new SyslogLogging.LoggingModule();
            logging.Settings.EnableConsole = false;
            return new StageSubmissionService(rig.Db, logging);
        }

        private static string Result(string dispositions)
        {
            return "{\"status\":\"complete\",\"summary\":\"Reworked.\",\"dispositions\":[" + dispositions + "]}";
        }

        private static async Task OwesAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding first = await rig.FindingAsync(chain[1], chain[0]);
            Finding second = await rig.FindingAsync(chain[1], chain[0], false);
            AssertEqual(0, (await rig.Findings.Contract.OwedAsync(chain[0])).Count, "the first build owes nothing");
            AssertEqual(2, (await rig.Findings.Contract.OwedAsync(chain[2])).Count);
            StageSubmitResult none = await Submissions(rig).SubmitAsync(chain[2], StageSubmissionKindEnum.Result, "{\"status\":\"complete\",\"summary\":\"Reworked.\"}", StageSubmissionSourceEnum.Mcp);
            AssertFalse(none.Accepted);
            AssertContains(first.Id, String.Join(" ", none.Errors));
            AssertContains(second.Id, String.Join(" ", none.Errors));
            StageSubmitResult one = await Submissions(rig).SubmitAsync(chain[2], StageSubmissionKindEnum.Result, Result("{\"findingId\":\"" + first.Id + "\",\"disposition\":\"Fixed\"}"), StageSubmissionSourceEnum.Mcp);
            AssertFalse(one.Accepted, "one answer of two");
            AssertFalse(String.Join(" ", one.Errors).Contains(first.Id, StringComparison.Ordinal), "only the missing one is named");
            StageSubmitResult unknown = await Submissions(rig).SubmitAsync(chain[2], StageSubmissionKindEnum.Result, Result("{\"findingId\":\"fnd_unknown\",\"disposition\":\"Fixed\"}"), StageSubmissionSourceEnum.Mcp);
            AssertContains("fnd_unknown", String.Join(" ", unknown.Errors));
            chain[2].AgentOutput = "Done.\n[ARMADA:RESULT] COMPLETE";
            AssertContains(first.Id, (await rig.Findings.SettleOwedAsync(chain[2])) ?? "", "text output owes the same");
            AssertEqual(FindingStateEnum.Open, (await rig.Db.Findings.ReadAsync(first.Id))!.State, "nothing is written while one is missing");
        }

        private static async Task SettledAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding first = await rig.FindingAsync(chain[1], chain[0]);
            Finding second = await rig.FindingAsync(chain[1], chain[0], false);
            StageSubmitResult accepted = await Submissions(rig).SubmitAsync(chain[2], StageSubmissionKindEnum.Result,
                Result("{\"findingId\":\"" + first.Id + "\",\"disposition\":\"Fixed\"},{\"findingId\":\"" + second.Id + "\",\"disposition\":\"Rejected\",\"reason\":\"The message names it already.\"}"), StageSubmissionSourceEnum.Mcp);
            AssertTrue(accepted.Accepted, String.Join("; ", accepted.Errors));
            chain[2].AgentOutput = "Done.";
            await Submissions(rig).ApplyToOutputAsync(chain[2]);
            AssertNull(await rig.Findings.SettleOwedAsync(chain[2]));
            Finding fixedOne = (await rig.Db.Findings.ReadAsync(first.Id))!;
            AssertEqual(FindingStateEnum.Answered, fixedOne.State);
            AssertEqual("2222222bbbb", fixedOne.CommitHash, "the commit of the mission");
            AssertEqual(chain[2].Id, fixedOne.DisposedMissionId);
            Finding rejected = (await rig.Db.Findings.ReadAsync(second.Id))!;
            AssertEqual(FindingDispositionEnum.Rejected, rejected.Disposition);
            AssertEqual("The message names it already.", rejected.DispositionReason);
            AssertNull(await rig.Findings.SettleOwedAsync(chain[2]), "settling twice changes nothing");
        }

        private static async Task MarkersAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding a = await rig.FindingAsync(chain[1], chain[0]);
            Finding b = await rig.FindingAsync(chain[1], chain[0]);
            Finding c = await rig.FindingAsync(chain[1], chain[0], false);
            chain[2].AgentOutput = "Reworked.\n[ARMADA:FINDING] " + a.Id + " FIXED in abcdef1\n**[ARMADA:FINDING] " + b.Id + " rejected: AC-2 allows it.**\n[ARMADA:FINDING] " + c.Id + " DUPLICATE of " + a.Id + "\n[ARMADA:RESULT] COMPLETE";
            AssertNull(await rig.Findings.SettleOwedAsync(chain[2]));
            AssertEqual("abcdef1", (await rig.Db.Findings.ReadAsync(a.Id))!.CommitHash);
            Finding rejected = (await rig.Db.Findings.ReadAsync(b.Id))!;
            AssertEqual(FindingDispositionEnum.Rejected, rejected.Disposition);
            AssertContains("AC-2 allows it.", rejected.DispositionReason ?? "");
            Finding duplicate = (await rig.Db.Findings.ReadAsync(c.Id))!;
            AssertEqual(a.Id, duplicate.DuplicateOfFindingId);
            AssertEqual(FindingStateEnum.Closed, duplicate.State);
        }

        private static async Task FieldsAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding finding = await rig.FindingAsync(chain[1], chain[0]);
            AuthContext run = rig.RunOf(rig.Fx.Builder, chain[2]);
            async Task Refused(FindingDisposeRequest request, string says) => AssertContains(says, (await ThrowsAsync<ArgumentException>(() => rig.Findings.DisposeAsync(run, finding.Id, request), says)).Message);
            await Refused(new FindingDisposeRequest(), "disposition is required");
            await Refused(new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed }, "commitHash");
            await Refused(new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected }, "reason");
            await Refused(new FindingDisposeRequest { Disposition = FindingDispositionEnum.Duplicate, Reason = "same" }, "duplicates");
            await Refused(new FindingDisposeRequest { Disposition = FindingDispositionEnum.Duplicate, Reason = "same", DuplicateOfFindingId = finding.Id }, "itself");
            await Refused(new FindingDisposeRequest { Disposition = FindingDispositionEnum.Duplicate, Reason = "same", DuplicateOfFindingId = "fnd_none" }, "does not exist");
            await Refused(new FindingDisposeRequest { Disposition = FindingDispositionEnum.Deferred, Reason = "later", ObjectiveId = "obj_none" }, "obj_none");
            AssertEqual(FindingStateEnum.Open, (await rig.Db.Findings.ReadAsync(finding.Id))!.State);
        }

        private static async Task DeferAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding blocking = await rig.FindingAsync(chain[1], chain[0]);
            Finding small = await rig.FindingAsync(chain[1], chain[0], false);
            AuthContext run = rig.RunOf(rig.Fx.Builder, chain[2]);
            blocking = await rig.Findings.DisposeAsync(run, blocking.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Deferred, Reason = "Belongs to the next release." });
            small = await rig.Findings.DisposeAsync(run, small.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Deferred, Reason = "Later." });
            AssertEqual(FindingStateEnum.Answered, blocking.State, "its author has to agree");
            AssertEqual(FindingStateEnum.Closed, small.State);
            Objective objective = (await rig.Db.Objectives.ReadAsync(blocking.DeferredObjectiveId!))!;
            AssertContains(blocking.Id, objective.Description ?? "");
            AssertContains("Belongs to the next release.", objective.Description ?? "");
            AssertEqual(EmployeeFixture.TenantA, objective.TenantId);
            AssertNotEqual(blocking.DeferredObjectiveId, small.DeferredObjectiveId);
            AssertEqual(FindingStateEnum.Closed, (await rig.Findings.VerifyAsync(rig.RunOf(rig.Fx.Vp, chain[1]), blocking.Id, new FindingVerifyRequest())).State);
        }

        private static async Task VerifyAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding finding = await rig.FindingAsync(chain[1], chain[0], change: f => f.File = "src/Parser.cs");
            await rig.Findings.DisposeAsync(rig.RunOf(rig.Fx.Builder, chain[2]), finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "2222222" });
            Mission next = await rig.MissionAsync(rig.Fx.Vp, DutyEnum.Judge, m => { m.Status = MissionStatusEnum.InProgress; m.DependsOnMissionId = chain[2].Id; m.StartedUtc = DateTime.UtcNow; });
            AssertEqual(finding.Id, (await rig.Findings.Contract.ToVerifyAsync(next)).Single().Id);
            AssertContains("no verification", String.Join(" ", await rig.Findings.Contract.CheckAsync(next, new FindingAnswers(), "PASS")));
            FindingAnswers answers = new FindingAnswers();
            answers.Verifications.Add(new StageVerification { FindingId = finding.Id, Result = "Reopened", Evidence = "" });
            AssertContains("evidence", String.Join(" ", await rig.Findings.Contract.CheckAsync(next, answers, "FAIL")));
            answers.Verifications[0].Evidence = "Whitespace still passes.";
            AssertContains("cannot reopen blocking", String.Join(" ", await rig.Findings.Contract.CheckAsync(next, answers, "PASS")));
            AssertEqual(0, (await rig.Findings.Contract.CheckAsync(next, answers, "FAIL")).Count);
            Mission stranger = await rig.MissionAsync(rig.Fx.Other, DutyEnum.Judge, m => m.DependsOnMissionId = chain[2].Id);
            AssertEqual(0, (await rig.Findings.Contract.ToVerifyAsync(stranger)).Count, "only the author checks");

            next.Status = MissionStatusEnum.Failed;
            next.AgentOutput = "[ARMADA:FINDING] " + finding.Id + " REOPENED Whitespace still passes.\n[ARMADA:VERDICT] FAIL";
            next.AgentOutput = "## Affected Case\nFile: src/Parser.cs:42\nScenario: a text of three blanks is accepted.\n\n## Findings\n1. File: src/Other.cs:7 Severity: blocking - a new one.\n\n" + next.AgentOutput;
            HandoffArtifact artifact = new HandoffArtifact { MissionId = next.Id, Findings = HandoffArtifactBuilder.ExtractFindings(next.AgentOutput, true) };
            AssertEqual(2, artifact.Findings.Count);
            await rig.Findings.RecordReviewAsync(next, artifact);
            AssertEqual("src/Other.cs", artifact.Findings.Single(f => f.FindingId != null).File, "the case behind a reopened finding is not a finding of its own");
            Finding reopened = (await rig.Db.Findings.ReadAsync(finding.Id))!;
            AssertEqual(FindingStateEnum.Reopened, reopened.State);
            AssertContains("Whitespace", reopened.VerificationEvidence ?? "");
            Mission second = await rig.MissionAsync(rig.Fx.Builder, DutyEnum.Build, m => { m.DependsOnMissionId = next.Id; m.ReworkRound = 2; });
            AssertTrue((await rig.Findings.Contract.OwedAsync(second)).Any(f => f.Id == finding.Id), "the next rework owes it again");
        }

        private static async Task SilentAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding finding = await rig.FindingAsync(chain[1], chain[0]);
            await rig.Findings.DisposeAsync(rig.RunOf(rig.Fx.Builder, chain[2]), finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected, Reason = "AC-2 allows it." });
            Mission next = await rig.MissionAsync(rig.Fx.Vp, DutyEnum.Judge, m => { m.Status = MissionStatusEnum.Failed; m.DependsOnMissionId = chain[2].Id; m.AgentOutput = "[ARMADA:VERDICT] FAIL"; });
            await rig.Findings.RecordReviewAsync(next, new HandoffArtifact { MissionId = next.Id });
            AssertEqual(FindingStateEnum.Answered, (await rig.Db.Findings.ReadAsync(finding.Id))!.State, "left for the next round");
            next.Status = MissionStatusEnum.WorkProduced;
            next.AgentOutput = "[ARMADA:VERDICT] PASS";
            await rig.Findings.RecordReviewAsync(next, new HandoffArtifact { MissionId = next.Id });
            Finding closed = (await rig.Db.Findings.ReadAsync(finding.Id))!;
            AssertEqual(FindingStateEnum.Closed, closed.State);
            AssertEqual(false, closed.Upheld, "the author gave in to the rejection");
        }

        private static async Task ObjectionAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            AuthContext builder = rig.RunOf(rig.Fx.Builder, chain[2]);
            AuthContext reviewer = rig.RunOf(rig.Fx.Vp, chain[1]);
            foreach (FindingDispositionEnum disposition in Enum.GetValues<FindingDispositionEnum>())
            {
                Finding other = await rig.FindingAsync(chain[1], chain[0]);
                Finding finding = await rig.FindingAsync(chain[1], chain[0]);
                await rig.Findings.DisposeAsync(builder, finding.Id, new FindingDisposeRequest { Disposition = disposition, Reason = "because", CommitHash = "2222222", DuplicateOfFindingId = other.Id });
                await ThrowsAsync<ArgumentException>(() => rig.Findings.ReopenAsync(reviewer, finding.Id, new FindingVerifyRequest()), "an objection needs evidence");
                finding = await rig.Findings.ReopenAsync(reviewer, finding.Id, new FindingVerifyRequest { Evidence = "It does not hold." });
                bool dispute = disposition == FindingDispositionEnum.Rejected || disposition == FindingDispositionEnum.Deferred;
                AssertEqual(dispute ? FindingStateEnum.Disputed : FindingStateEnum.Reopened, finding.State, disposition.ToString());
                AssertEqual(dispute, rig.Escalations.Disputed.Contains(finding.Id));
            }
        }

        private static async Task PersonAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding finding = await rig.FindingAsync(chain[1], chain[0], true, f => { f.SubjectKind = FindingSubjectKindEnum.Specification; f.AddresseeEmployeeId = null; f.AddresseeEmployeeName = null; f.AddresseeUserId = rig.Fx.Admin.UserId; });
            AuthContext person = AuthContext.Authenticated(EmployeeFixture.TenantA, rig.Fx.Admin.UserId!, false, false, "Session");
            finding = await rig.Findings.DisposeAsync(person, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, Reason = "AC-2 is gone." });
            AssertEqual(FindingStateEnum.Answered, finding.State, "a specification has no commit");
            AssertEqual(person.UserId, (await rig.Findings.ReadAsync(person, finding.Id)).Events.Last().ActorUserId);
        }

        private static async Task PromptAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            AssertNull(await rig.Findings.Contract.PromptSectionAsync(chain[2]), "nothing to say without findings");
            Finding finding = await rig.FindingAsync(chain[1], chain[0], true, f => { f.File = "src/Parser.cs"; f.Line = 42; f.RequiredFix = "Return 400."; });
            string owed = (await rig.Findings.Contract.PromptSectionAsync(chain[2]))!;
            AssertContains(finding.Id + " (blocking) src/Parser.cs:42: Empty input is accepted. Required fix: Return 400.", owed);
            AssertContains(StageSubmissionTools.SubmitResult, owed);
            AssertContains("[ARMADA:FINDING] " + finding.Id + " FIXED", owed);
            await rig.Findings.DisposeAsync(rig.RunOf(rig.Fx.Builder, chain[2]), finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "2222222" });
            AssertNull(await rig.Findings.Contract.PromptSectionAsync(chain[2]));
            Mission next = await rig.MissionAsync(rig.Fx.Vp, DutyEnum.Judge, m => m.DependsOnMissionId = chain[2].Id);
            string check = (await rig.Findings.Contract.PromptSectionAsync(next))!;
            AssertContains("Answer: Fixed in 2222222", check);
            AssertContains(StageSubmissionTools.SubmitVerdict, check);
        }

        private static async Task WithoutFixAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding finding = await rig.FindingAsync(chain[1], chain[0]);
            chain[2].AgentOutput = "[ARMADA:RESULT] COMPLETE";
            AssertFalse(await rig.Findings.AnsweredWithoutFixAsync(chain[2]), "no answer");
            chain[2].AgentOutput = "[ARMADA:FINDING] " + finding.Id + " FIXED\n[ARMADA:RESULT] COMPLETE";
            AssertFalse(await rig.Findings.AnsweredWithoutFixAsync(chain[2]), "a fix needs a change");
            chain[2].AgentOutput = "[ARMADA:FINDING] " + finding.Id + " REJECTED AC-2 allows it\n[ARMADA:RESULT] COMPLETE";
            AssertTrue(await rig.Findings.AnsweredWithoutFixAsync(chain[2]));
        }

        private static async Task<T> ThrowsAsync<T>(Func<Task> act, string because) where T : Exception
        {
            try { await act(); }
            catch (T ex) { return ex; }
            throw new AssertionException("expected " + typeof(T).Name + ": " + because);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<FindingRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using FindingRig rig = await FindingRig.CreateAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
