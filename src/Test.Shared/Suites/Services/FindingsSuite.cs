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
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Findings (AG-7.1): every change of state, who raises and who answers, what a review writes down, who may see one, and
    /// what holds a lineage open.
    /// </summary>
    public sealed class FindingsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Findings";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "every_transition", "Every act from every state to every state is allowed or refused as the rules say", ct => { EveryTransition(); return Task.CompletedTask; }, tags: new List<string> { TestTags.Positive }),
                Case("stored_transitions", "A finding goes through its whole life, its history says who did what, and each step is announced", TestTags.Positive, WholeLifeAsync),
                Case("stale_change_refused", "A change written from an old state is refused and leaves the finding alone", TestTags.Negative, StaleAsync),
                Case("review_becomes_findings", "The findings of a rejecting review become rows addressed to the builder, once for each attempt, and the artifact names them", TestTags.Positive, ReviewAsync),
                Case("recorded_review_is_announced", "The recorder of a finished attempt raises the findings of a review nobody else read, and tells the listeners once", TestTags.Positive, RecordedAsync),
                Case("passing_verifier_files_nothing", "A test stage that passed and only wrote headings files nothing", TestTags.Negative, PassingVerifierAsync),
                Case("spec_conflict_files_about_the_specification", "SPEC_CONFLICT files a finding about the specification, addressed to the specifier or to the person", TestTags.Positive, SpecConflictAsync),
                Case("file_finding_addresses", "A filed finding goes to whoever made its subject; instructions go to the manager that last revised the employee", TestTags.Positive, FileAsync),
                Case("file_finding_refusals", "Only an employee's run files one, about work of its own lineage", TestTags.Negative, FileRefusedAsync),
                Case("other_tenants_and_people", "Another tenant, and a person outside the work, cannot read, answer or check a finding", TestTags.Negative, VisibilityAsync),
                Case("filters_and_tally", "Findings are filtered by state, kind, severity, employee and voyage, and the tally counts what was upheld", TestTags.Positive, FiltersAsync),
                Case("attribution_stays", "Who the work ran for is filled when the finding is raised and does not change with it", TestTags.Positive, AttributionAsync),
                Case("lineage_waits_for_findings", "An open blocking finding holds the automatic closing of its lineage; a non-blocking one does not", TestTags.Positive, LineageAsync),
                Case("metrics_count_each_step", "The metrics count what was raised, answered and checked, and the rounds a review took, without an id in a label", TestTags.Positive, MetricsAsync),
                Case("old_artifacts_read", "An artifact of schema version 1 still reads, without finding ids", TestTags.Positive, OldArtifactAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Findings", cases);
        }

        private static void EveryTransition()
        {
            HashSet<string> allowed = new HashSet<string>
            {
                "Open Disposed Answered", "Open Disposed Closed", "Reopened Disposed Answered", "Reopened Disposed Closed", "Answered Verified Closed", "Answered Reopened Reopened",
                "Answered Reopened Disputed", "Disputed Decided Reopened", "Disputed Decided Closed", "Open AmendmentStarted Open", "Reopened AmendmentStarted Reopened", "Open AmendmentRefused Open", "Reopened AmendmentRefused Reopened",
                "Open Escalated Disputed", "Reopened Escalated Disputed"
            };
            foreach (FindingStateEnum from in Enum.GetValues<FindingStateEnum>())
                foreach (FindingActEnum act in Enum.GetValues<FindingActEnum>())
                    foreach (FindingStateEnum to in Enum.GetValues<FindingStateEnum>())
                    {
                        string step = from + " " + act + " " + to;
                        AssertEqual(allowed.Contains(step), FindingStates.IsValid(from, act, to), step);
                    }

            foreach (FindingDispositionEnum disposition in Enum.GetValues<FindingDispositionEnum>())
            {
                AssertEqual(FindingStateEnum.Answered, FindingStates.AfterAnswer(HandoffFindingSeverityEnum.Blocking, disposition), "a blocking finding always goes back to its author");
                bool alone = disposition == FindingDispositionEnum.Deferred || disposition == FindingDispositionEnum.Duplicate;
                AssertEqual(alone ? FindingStateEnum.Closed : FindingStateEnum.Answered, FindingStates.AfterAnswer(HandoffFindingSeverityEnum.NonBlocking, disposition), "non-blocking " + disposition);
                bool dispute = disposition == FindingDispositionEnum.Rejected || disposition == FindingDispositionEnum.Deferred;
                AssertEqual(dispute ? FindingStateEnum.Disputed : FindingStateEnum.Reopened, FindingStates.AfterObjection(disposition), "objection to " + disposition);
            }
        }

        private static async Task WholeLifeAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding finding = await rig.FindingAsync(chain[1], chain[0]);
            AssertStartsWith(Constants.FindingIdPrefix, finding.Id);
            AuthContext builder = rig.RunOf(rig.Fx.Builder, chain[2]);
            AuthContext reviewer = rig.RunOf(rig.Fx.Vp, chain[1]);
            finding = await rig.Findings.DisposeAsync(builder, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "2222222" });
            AssertEqual(FindingStateEnum.Answered, finding.State);
            AssertEqual(true, finding.Upheld, "a fix says the author was right");
            finding = await rig.Findings.ReopenAsync(reviewer, finding.Id, new FindingVerifyRequest { Evidence = "Whitespace still passes." });
            AssertEqual(FindingStateEnum.Reopened, finding.State);
            finding = await rig.Findings.DisposeAsync(builder, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected, Reason = "AC-2 allows whitespace." });
            AssertNull(finding.Upheld, "a rejection settles nothing yet");
            AssertNull(finding.CommitHash, "the old answer is replaced");
            finding = await rig.Findings.ReopenAsync(reviewer, finding.Id, new FindingVerifyRequest { Evidence = "AC-2 is about names." });
            AssertEqual(FindingStateEnum.Disputed, finding.State);
            AssertEqual(finding.Id, rig.Escalations.Disputed.Single());
            finding = await rig.Findings.DecideAsync(finding.Id, true, "The reviewer is right.", new FindingActor { EmployeeId = rig.Fx.Director.Id });
            AssertEqual(FindingStateEnum.Reopened, finding.State);
            ArgumentException again = await ThrowsAsync<ArgumentException>(() => rig.Findings.DisposeAsync(builder, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected, Reason = "no" }), "an upheld finding must be fixed");
            AssertContains("upheld", again.Message);
            await rig.Findings.DisposeAsync(builder, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "3333333" });
            await rig.Findings.VerifyAsync(reviewer, finding.Id, new FindingVerifyRequest { Evidence = "Both return 400." });

            FindingDetail detail = await rig.Findings.ReadAsync(rig.Fx.Admin, finding.Id);
            AssertEqual(FindingStateEnum.Closed, detail.Finding.State);
            AssertNotNull(detail.Finding.ClosedUtc);
            AssertEqual(true, detail.Finding.Upheld);
            AssertEqual(FindingVerificationEnum.Verified, detail.Finding.Verification);
            AssertEqual("Filed,Disposed,Reopened,Disposed,Reopened,Decided,Disposed,Verified", String.Join(",", detail.Events.Select(e => e.Act)));
            AssertEqual(rig.Fx.Builder.Id, detail.Events[1].ActorEmployeeId);
            AssertEqual(rig.Fx.Vp.Id, detail.Events[2].ActorEmployeeId);
            AssertEqual(7, rig.Changes.Count, "each step after the filing is announced");
            List<ArmadaEvent> events = (await rig.Db.Events.EnumerateAsync(new EnumerationQuery { EventType = FindingChange.EventType, MaxResults = 50 })).Objects;
            AssertEqual(7, events.Count(e => e.EntityId == finding.Id), "and recorded as an event");
            await ThrowsAsync<InvalidOperationException>(() => rig.Findings.DisposeAsync(builder, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "4444444" }), "closed");
            await ThrowsAsync<InvalidOperationException>(() => rig.Findings.DecideAsync(finding.Id, false, "late", new FindingActor()), "nothing in dispute");
        }

        private static async Task MetricsAsync(FindingRig rig)
        {
            using MeasurementLog log = new MeasurementLog("armada.findings.", "armada.review.");
            List<Mission> chain = await rig.ReviewedAsync();
            Finding finding = await rig.Findings.FileAsync(rig.RunOf(rig.Fx.Vp, chain[1]), new FindingFileRequest { SubjectKind = FindingSubjectKindEnum.Change, Severity = HandoffFindingSeverityEnum.Blocking, MissionId = chain[0].Id, Scenario = "Empty input is accepted." });
            await rig.Findings.DisposeAsync(rig.RunOf(rig.Fx.Builder, chain[2]), finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "2222222" });
            await rig.Findings.VerifyAsync(rig.RunOf(rig.Fx.Vp, chain[1]), finding.Id, new FindingVerifyRequest { Evidence = "Both return 400." });
            FindingTelemetry.Passed(2);
            AssertTrue(log.Sum("armada.findings.total", "severity=blocking", "target=change") >= 1, "raised");
            AssertTrue(log.Sum("armada.findings.dispositions.total", "disposition=fixed", "verification=pending") >= 1, "answered");
            AssertTrue(log.Sum("armada.findings.dispositions.total", "disposition=fixed", "verification=verified") >= 1, "checked");
            AssertTrue(log.Entries.Any(e => e.Name == "armada.findings.time_to_disposition"), "time to the answer");
            AssertTrue(log.Sum("armada.review.rounds") >= 2, "rounds");
            AssertFalse(log.Entries.Any(e => e.Tags.Any(t => t.Contains(finding.Id, StringComparison.Ordinal))), "no id in a label");
        }

        private static async Task StaleAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding finding = await rig.FindingAsync(chain[1], chain[0]);
            Finding copy = (await rig.Db.Findings.ReadAsync(finding.Id))!;
            await rig.Findings.DisposeAsync(rig.Fx.Admin, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "2222222" });
            InvalidOperationException stale = await ThrowsAsync<InvalidOperationException>(() => rig.Findings.AnswerAsync(copy, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected, Reason = "no" }, new FindingActor()), "answered meanwhile");
            AssertContains("changed meanwhile", stale.Message);
            FindingDetail detail = await rig.Findings.ReadAsync(rig.Fx.Admin, finding.Id);
            AssertEqual(FindingDispositionEnum.Fixed, detail.Finding.Disposition);
            AssertEqual(2, detail.Events.Count, "the refused answer left no trace");
        }

        private static async Task ReviewAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Mission review = chain[1];
            review.StartedUtc = DateTime.UtcNow;
            review.AgentOutput = "## Findings\n- [blocking] src/Parser.cs:42 - Empty input is accepted. Required fix: return 400.\n- [non-blocking] The message could name the field.\n\n[ARMADA:VERDICT] FAIL";
            HandoffArtifact artifact = new HandoffArtifact { MissionId = review.Id, AttemptId = HandoffArtifact.AttemptIdFor(review.Id, review.StartedUtc) };
            artifact.Findings.Add(new HandoffFinding { Number = 1, Severity = HandoffFindingSeverityEnum.Blocking, File = "src/Parser.cs", Line = 42, Summary = "Empty input is accepted.", RequiredFix = "Return 400." });
            artifact.Findings.Add(new HandoffFinding { Number = 2, Severity = HandoffFindingSeverityEnum.NonBlocking, Summary = "The message could name the field." });
            await rig.Findings.RecordReviewAsync(review, artifact);
            List<Finding> stored = await rig.Db.Findings.EnumerateByVoyageAsync(rig.Voyage.Id, true, 10);
            AssertEqual(2, stored.Count);
            Finding first = stored.Single(f => f.Severity == HandoffFindingSeverityEnum.Blocking);
            AssertEqual(artifact.Findings[0].FindingId, first.Id, "the artifact names the row");
            AssertEqual(rig.Fx.Vp.Id, first.AuthorEmployeeId);
            AssertEqual(rig.Fx.Builder.Id, first.AddresseeEmployeeId, "whoever produced the work");
            AssertEqual(chain[0].Id, first.SubjectMissionId);
            AssertEqual("src/Parser.cs", first.File);
            AssertEqual(42, first.Line);
            AssertEqual("Return 400.", first.RequiredFix);
            AssertEqual(FindingSubjectKindEnum.Change, first.SubjectKind);

            // The handoff is prepared more than once for one attempt.
            string id = first.Id;
            foreach (HandoffFinding entry in artifact.Findings) entry.FindingId = null;
            await rig.Findings.RecordReviewAsync(review, artifact);
            AssertEqual(id, artifact.Findings[0].FindingId, "the same attempt finds its rows again");
            AssertEqual(2, (await rig.Db.Findings.EnumerateByVoyageAsync(rig.Voyage.Id, true, 10)).Count);
        }

        private static async Task RecordedAsync(FindingRig rig)
        {
            Mission review = (await rig.ReviewedAsync())[1];
            review.StartedUtc = DateTime.UtcNow;
            review.Status = MissionStatusEnum.Failed;
            review.AgentOutput = "## Findings\n- [blocking] src/Parser.cs:42 - Empty input is accepted. Required fix: return 400.\n\n[ARMADA:VERDICT] FAIL";
            await rig.Db.Missions.UpdateAsync(review);
            rig.Changes.Clear();
            StageOutcomeService recorder = new StageOutcomeService(rig.Db, LocalLogging.Create(true), null, null, rig.Findings);
            AssertNotNull(await recorder.RecordAttemptAsync(new StageAttemptCapture { Claimed = true, MissionId = review.Id, Captain = new Captain("reviewer") { TenantId = review.TenantId }, StartedUtc = review.StartedUtc, ExitCode = 0 }), "the attempt is recorded");
            Finding finding = (await rig.Db.Findings.EnumerateByVoyageAsync(rig.Voyage.Id, true, 10)).Single();
            AssertEqual(finding.Id, rig.Changes.Single().Id, "a finding raised by the recorder is announced like any other");
        }

        private static async Task PassingVerifierAsync(FindingRig rig)
        {
            Mission work = await rig.MissionAsync(rig.Fx.Builder, DutyEnum.Build, m => m.Status = MissionStatusEnum.WorkProduced);
            Mission test = await rig.MissionAsync(rig.Fx.Vp, DutyEnum.Test, m => { m.Status = MissionStatusEnum.WorkProduced; m.DependsOnMissionId = work.Id; m.AgentOutput = "## Residual Risks\nNone known.\n[ARMADA:RESULT] COMPLETE"; });
            HandoffArtifact artifact = new HandoffArtifact { MissionId = test.Id };
            artifact.Findings.Add(new HandoffFinding { Number = 1, Severity = HandoffFindingSeverityEnum.NonBlocking, Summary = "None known." });
            await rig.Findings.RecordReviewAsync(test, artifact);
            AssertEqual(0, (await rig.Db.Findings.EnumerateByVoyageAsync(rig.Voyage.Id, false, 10)).Count);
            AssertNull(artifact.Findings[0].FindingId);
        }

        private static async Task SpecConflictAsync(FindingRig rig)
        {
            const string Output = "## Spec Conflict\n> AC-2: keep escapes\nThis contradicts AC-1, which rejects every backslash.\n\n[ARMADA:VERDICT] SPEC_CONFLICT";
            List<Mission> chain = await rig.ReviewedAsync();
            chain[1].AgentOutput = Output;
            await rig.Findings.RecordReviewAsync(chain[1], new HandoffArtifact { MissionId = chain[1].Id, AttemptId = "a1" });
            Finding toPerson = (await rig.Db.Findings.EnumerateByVoyageAsync(rig.Voyage.Id, true, 10)).Single();
            AssertEqual(FindingSubjectKindEnum.Specification, toPerson.SubjectKind);
            AssertEqual(HandoffFindingSeverityEnum.Blocking, toPerson.Severity);
            AssertContains("AC-2", toPerson.Scenario);
            AssertNull(toPerson.AddresseeEmployeeId);
            AssertEqual(rig.Fx.Admin.UserId, toPerson.AddresseeUserId, "without a specifier it goes to the person who asked for the work");

            Mission specifier = await rig.MissionAsync(rig.Fx.Other, DutyEnum.Specify, m => m.Status = MissionStatusEnum.Complete);
            await rig.Findings.RecordReviewAsync(chain[1], new HandoffArtifact { MissionId = chain[1].Id, AttemptId = "a2" });
            Finding toSpecifier = (await rig.Db.Findings.EnumerateByVoyageAsync(rig.Voyage.Id, true, 10)).Single(f => f.Id != toPerson.Id);
            AssertEqual(rig.Fx.Other.Id, toSpecifier.AddresseeEmployeeId);
            AssertEqual(specifier.Id, toSpecifier.SubjectMissionId);
        }

        private static async Task FileAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding report = await rig.Findings.FileAsync(rig.RunOf(rig.Fx.Vp, chain[1]), new FindingFileRequest { SubjectKind = FindingSubjectKindEnum.Report, MissionId = chain[0].Id, Severity = HandoffFindingSeverityEnum.NonBlocking, Scenario = "The report names no test." });
            AssertEqual(rig.Fx.Builder.Id, report.AddresseeEmployeeId);
            AssertEqual(chain[0].Id, report.SubjectMissionId);
            AssertEqual(rig.Lineage.Id, report.LineageId);

            Finding instructions = await rig.Findings.FileAsync(rig.RunOf(rig.Fx.Builder, chain[2]), new FindingFileRequest { SubjectKind = FindingSubjectKindEnum.Instructions, Scenario = "My instructions say never to write tests, and every review asks for them." });
            AssertEqual(rig.Fx.Builder.CurrentRevisionId, instructions.SubjectArtifactId, "the revision in force");
            AssertTrue(instructions.AddresseeEmployeeId != null || instructions.AddresseeUserId != null, "somebody must answer");
            EmployeeRevision? revision = await rig.Db.EmployeeRevisions.ReadAsync(EmployeeFixture.TenantA, rig.Fx.Builder.CurrentRevisionId!);
            if (revision!.AuthorEmployeeId != null) AssertEqual(revision.AuthorEmployeeId, instructions.AddresseeEmployeeId);
            else AssertEqual(revision.AuthorUserId, instructions.AddresseeUserId, "a person wrote the revision");
        }

        private static async Task FileRefusedAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            AuthContext run = rig.RunOf(rig.Fx.Vp, chain[1]);
            await ThrowsAsync<UnauthorizedAccessException>(() => rig.Findings.FileAsync(rig.Fx.Admin, new FindingFileRequest { SubjectKind = FindingSubjectKindEnum.Report, Scenario = "x" }), "a person");
            await ThrowsAsync<ArgumentException>(() => rig.Findings.FileAsync(run, new FindingFileRequest { Scenario = "x" }), "no subject");
            await ThrowsAsync<ArgumentException>(() => rig.Findings.FileAsync(run, new FindingFileRequest { SubjectKind = FindingSubjectKindEnum.Report, Scenario = " " }), "no scenario");
            ArgumentException noPlan = await ThrowsAsync<ArgumentException>(() => rig.Findings.FileAsync(run, new FindingFileRequest { SubjectKind = FindingSubjectKindEnum.Plan, Scenario = "x" }), "no plan");
            AssertContains("no plan", noPlan.Message);
            Mission elsewhere = await rig.MissionAsync(rig.Fx.Other, DutyEnum.Build, m => m.LineageId = null);
            await ThrowsAsync<ArgumentException>(() => rig.Findings.FileAsync(run, new FindingFileRequest { SubjectKind = FindingSubjectKindEnum.Report, MissionId = elsewhere.Id, Scenario = "x" }), "another lineage");
        }

        private static async Task VisibilityAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding finding = await rig.FindingAsync(chain[1], chain[0]);
            AuthContext foreign = AuthContext.Authenticated("ten_other", "usr_other", false, true, "Session");
            AuthContext stranger = AuthContext.Authenticated(EmployeeFixture.TenantA, "usr_stranger", false, false, "Session");
            AuthContext otherRun = rig.Fx.RunOf(rig.Fx.Other);
            foreach (AuthContext caller in new[] { foreign, stranger })
            {
                await ThrowsAsync<KeyNotFoundException>(() => rig.Findings.ReadAsync(caller, finding.Id), "read");
                await ThrowsAsync<KeyNotFoundException>(() => rig.Findings.DisposeAsync(caller, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "2222222" }), "dispose");
                await ThrowsAsync<KeyNotFoundException>(() => rig.Findings.VerifyAsync(caller, finding.Id, new FindingVerifyRequest { Evidence = "x" }), "verify");
            }

            AssertEqual(0L, (await rig.Findings.EnumerateAsync(foreign, new EnumerationQuery())).TotalRecords);
            AssertEqual(0L, (await rig.Findings.EnumerateAsync(stranger, new EnumerationQuery())).TotalRecords);
            // A run reads what its person reads, and answers only for its employee.
            await ThrowsAsync<UnauthorizedAccessException>(() => rig.Findings.DisposeAsync(otherRun, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "2222222" }), "another employee does not answer it");
            AuthContext reviewer = rig.RunOf(rig.Fx.Vp, chain[1]);
            await ThrowsAsync<UnauthorizedAccessException>(() => rig.Findings.DisposeAsync(reviewer, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "2222222" }), "the author does not answer its own finding");
            AuthContext builder = rig.RunOf(rig.Fx.Builder, chain[2]);
            await rig.Findings.DisposeAsync(builder, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed, CommitHash = "2222222" });
            await ThrowsAsync<UnauthorizedAccessException>(() => rig.Findings.VerifyAsync(builder, finding.Id, new FindingVerifyRequest { Evidence = "mine" }), "the addressee does not verify its own fix");
        }

        private static async Task FiltersAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding blocking = await rig.FindingAsync(chain[1], chain[0]);
            Finding small = await rig.FindingAsync(chain[1], chain[0], false);
            Finding report = await rig.FindingAsync(chain[1], chain[0], false, f => f.SubjectKind = FindingSubjectKindEnum.Report);
            await rig.Findings.DisposeAsync(rig.Fx.Admin, small.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Deferred, Reason = "later" });
            async Task<string> Ids(FindingCriteria criteria) => String.Join(",", (await rig.Findings.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery { MaxResults = 50 }, criteria)).Objects.Select(f => f.Id).OrderBy(i => i, StringComparer.Ordinal));
            string Join(params Finding[] findings) => String.Join(",", findings.Select(f => f.Id).OrderBy(i => i, StringComparer.Ordinal));
            AssertEqual(Join(blocking, small, report), await Ids(new FindingCriteria { VoyageId = rig.Voyage.Id }));
            AssertEqual(Join(blocking, report), await Ids(new FindingCriteria { UnsettledOnly = true }));
            AssertEqual(Join(small), await Ids(new FindingCriteria { State = FindingStateEnum.Closed }));
            AssertEqual(Join(report), await Ids(new FindingCriteria { SubjectKind = FindingSubjectKindEnum.Report }));
            AssertEqual(Join(blocking), await Ids(new FindingCriteria { Severity = HandoffFindingSeverityEnum.Blocking }));
            AssertEqual(Join(blocking, small, report), await Ids(new FindingCriteria { EmployeeId = rig.Fx.Builder.Id }));
            AssertEqual("", await Ids(new FindingCriteria { EmployeeId = rig.Fx.Other.Id }));
        }

        private static async Task AttributionAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            Finding finding = await rig.Findings.FileAsync(rig.RunOf(rig.Fx.Builder, chain[2]), new FindingFileRequest { SubjectKind = FindingSubjectKindEnum.Report, MissionId = chain[0].Id, Scenario = "x" });
            AssertEqual(rig.Fx.Vp.Id, finding.ExecutiveId, "the root of the author's tree");
            AssertEqual(DutyEnum.Build, finding.Duty);
            AssertEqual(rig.Fx.Builder.CurrentRevisionId, finding.RevisionId);
            await rig.Findings.DisposeAsync(rig.Fx.Admin, finding.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Fixed });
            Finding stored = (await rig.Db.Findings.ReadAsync(finding.Id))!;
            AssertEqual(FindingStateEnum.Answered, stored.State);
            AssertEqual(rig.Fx.Vp.Id, stored.ExecutiveId, "an answer leaves the attribution alone");
            AssertEqual(rig.Lineage.Id, stored.LineageId);
        }

        private static async Task LineageAsync(FindingRig rig)
        {
            List<Mission> chain = await rig.ReviewedAsync();
            foreach (Mission mission in chain)
            {
                mission.Status = MissionStatusEnum.Complete;
                mission.CompletedUtc = DateTime.UtcNow;
                await rig.Db.Missions.UpdateAsync(mission);
            }

            rig.Voyage.Status = VoyageStatusEnum.Complete;
            await rig.Db.Voyages.UpdateAsync(rig.Voyage);
            DateTime soon = DateTime.UtcNow.AddHours(1);
            async Task<bool> Finished() => (await rig.Db.Lineages.EnumerateFinishedAsync(soon, 50)).Any(l => l.Id == rig.Lineage.Id);
            await rig.FindingAsync(chain[1], chain[0], false);
            AssertTrue(await Finished(), "a non-blocking finding does not hold it");
            Finding blocking = await rig.FindingAsync(chain[1], chain[0]);
            AssertFalse(await Finished(), "an open blocking finding does");
            await rig.Findings.DisposeAsync(rig.Fx.Admin, blocking.Id, new FindingDisposeRequest { Disposition = FindingDispositionEnum.Rejected, Reason = "no" });
            await rig.Findings.ReopenAsync(rig.Fx.Admin, blocking.Id, new FindingVerifyRequest { Evidence = "yes" });
            AssertFalse(await Finished(), "a dispute does");
            await rig.Findings.DecideAsync(blocking.Id, false, "The builder is right.", new FindingActor());
            AssertTrue(await Finished(), "settled");
            AssertEqual(false, (await rig.Db.Findings.ReadAsync(blocking.Id))!.Upheld);
        }

        private static async Task OldArtifactAsync(FindingRig rig)
        {
            AssertEqual(2, HandoffArtifact.CurrentSchemaVersion);
            HandoffArtifact old = new HandoffArtifact { MissionId = "msn_old", TenantId = EmployeeFixture.TenantA, SchemaVersion = 1 };
            old.Findings.Add(new HandoffFinding { Number = 1, Summary = "From 1.8.0" });
            await rig.Db.HandoffArtifacts.CreateAsync(old);
            HandoffArtifact read = (await rig.Db.HandoffArtifacts.ReadAsync(old.Id))!;
            AssertEqual(1, read.SchemaVersion);
            AssertNull(read.Findings.Single().FindingId);
            HandoffFinding legacy = System.Text.Json.JsonSerializer.Deserialize<HandoffFinding>("{\"Number\":2,\"Summary\":\"x\",\"Resolved\":true}")!;
            AssertEqual("x", legacy.Summary, "the retired flag is skipped");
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
