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
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Retrospectives (AG-7.13): counted from records when a lineage closes, the lessons of settled findings, the notice to the
    /// executive, and use as evidence for a retune.
    /// </summary>
    public sealed class LineageRetrospectivesSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.LineageRetrospectives";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("counts_on_close", "Closing a root stores what it and the lineages under it took", TestTags.Positive, CountsAsync),
                Case("open_is_not_stored", "An open lineage is counted on request, says it is not final and is not stored", TestTags.Positive, OpenAsync),
                Case("reopened_counts_again", "A lineage that opens and closes again keeps its id and gets new counts", TestTags.Positive, ReopenAsync),
                Case("sweep_and_catch_up", "The sweep's close is counted, and one that the Admiral missed is counted at its start, once", TestTags.Positive, CatchUpAsync),
                Case("findings_and_lessons", "Findings are counted; an upheld one teaches its addressee and a rejected one its author", TestTags.Positive, FindingsAsync),
                Case("lesson_in_memory", "The lesson of a settled finding is written to the memory of the employee it teaches, and not when lessons are off", TestTags.Positive, LessonWrittenAsync),
                Case("notice", "The executive gets one notice about work, and none about a lineage that only talked", TestTags.Positive, NoticeAsync),
                Case("retune_evidence", "A retrospective is evidence about the employees who took part, and about nobody else", TestTags.Negative, EvidenceAsync),
                Case("failing_handler", "A close handler that fails does not stop the next one or the close", TestTags.Negative, FailingAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Lineage retrospectives", cases);
        }

        private static async Task CountsAsync(LineageFixture fx)
        {
            // The database stamps the close with the real time, so the opening has to be before it at any hour.
            fx.Now = DateTime.UtcNow.AddMinutes(-30);
            LineageRetrospectiveService service = Attach(fx);
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            Lineage caused = await fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Trigger, new LineagePosition { LineageId = root.Id, Hop = 1, Depth = 1 });
            await fx.MissionAsync(root, fx.Executive, MissionStatusEnum.Complete);
            Mission failed = await fx.MissionAsync(caused, fx.Report, MissionStatusEnum.Failed);
            failed.ReworkRound = 2;
            await fx.Db.Missions.UpdateAsync(failed);
            await fx.Lineages.CountAsync(new LineagePosition { LineageId = caused.Id, Hop = 1, Depth = 1 }, 0, 3);
            await fx.Db.TokenUsage.CreateAsync(new TokenUsageRecord { TenantId = Constants.DefaultTenantId, Model = "m", Source = "mission", TotalTokens = 70, LineageId = caused.Id });
            await fx.Db.GuardEvents.CreateAsync(new GuardEvent { TenantId = Constants.DefaultTenantId, Guard = GuardEnum.LineageWork, Action = GuardActionEnum.FreezeLineage, LineageId = caused.Id, RootLineageId = root.Id, Limit = 1, Used = 2, Detail = "x" });
            LineageService lineages = new LineageService(fx.Db, fx.Lineages) { Retrospectives = service };
            await lineages.CloseAsync(fx.Admin, caused.Id);
            await lineages.CloseAsync(fx.Admin, root.Id);

            LineageRetrospective whole = await lineages.ReadRetrospectiveAsync(fx.Admin, root.Id);
            AssertStartsWith("rtp_", whole.Id);
            AssertTrue(whole.Final);
            AssertEqual("2,2,1,3,2,1,70", String.Join(",", whole.Lineages, whole.Missions, whole.MissionsFailed, whole.Turns, whole.ReworkRounds, whole.GuardTrips, whole.Tokens));
            Lineage closed = (await fx.Db.Lineages.ReadAsync(root.Id))!;
            AssertEqual((long)(closed.ClosedUtc!.Value - closed.CreatedUtc).TotalMilliseconds, whole.ElapsedMs, "from the opening to the close");
            AssertFalse(whole.Findings.Recorded, "no source of findings here");
            AssertEqual(String.Join(",", new[] { fx.Executive.Id, fx.Report.Id }.OrderBy(id => id, StringComparer.Ordinal)), String.Join(",", whole.EmployeeIds));
            LineageRetrospective part = await lineages.ReadRetrospectiveAsync(fx.Admin, caused.Id);
            AssertEqual("1,1", String.Join(",", part.Lineages, part.Missions), "a lineage under it counts itself");
            AssertEqual(fx.Report.Id, part.EmployeeIds.Single());
            AssertEqual(whole.Id, (await fx.Db.LineageRetrospectives.ReadByLineageAsync(root.Id))!.Id);
        }

        private static async Task OpenAsync(LineageFixture fx)
        {
            LineageRetrospectiveService service = Attach(fx);
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            await fx.MissionAsync(root, fx.Report);
            LineageRetrospective now = await service.ReadAsync(root);
            AssertFalse(now.Final);
            AssertEqual(1L, now.Missions);
            AssertNull(await fx.Db.LineageRetrospectives.ReadByLineageAsync(root.Id));
        }

        private static async Task ReopenAsync(LineageFixture fx)
        {
            LineageRetrospectiveService service = Attach(fx);
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            await fx.MissionAsync(root, fx.Report, MissionStatusEnum.Complete);
            LineageService lineages = new LineageService(fx.Db, fx.Lineages) { Retrospectives = service };
            await lineages.CloseAsync(fx.Admin, root.Id);
            LineageRetrospective first = await lineages.ReadRetrospectiveAsync(fx.Admin, root.Id);
            fx.Now = fx.Now.AddHours(1);
            await fx.Lineages.CountAsync(new LineagePosition { LineageId = root.Id }, 1, 0);
            await fx.MissionAsync(root, fx.Report, MissionStatusEnum.Complete);
            AssertFalse((await lineages.ReadRetrospectiveAsync(fx.Admin, root.Id)).Final, "open again");
            await lineages.CloseAsync(fx.Admin, root.Id);
            LineageRetrospective second = await lineages.ReadRetrospectiveAsync(fx.Admin, root.Id);
            AssertEqual(first.Id, second.Id);
            AssertEqual(2L, second.Missions);
            AssertEqual(2, (await NoticesAsync(fx)).Count, "a notice for each close");
            AssertTrue((await NoticesAsync(fx)).All(n => n.Body!.Contains(first.Id, StringComparison.Ordinal)), "each names the stored record");
        }

        private static async Task CatchUpAsync(LineageFixture fx)
        {
            Lineage missed = await fx.OpenAsync(fx.Executive.Id);
            await fx.MissionAsync(missed, fx.Report, MissionStatusEnum.Complete);
            await new LineageService(fx.Db, fx.Lineages).CloseAsync(fx.Admin, missed.Id);
            LineageRetrospectiveService service = Attach(fx);
            AssertNull(await fx.Db.LineageRetrospectives.ReadByLineageAsync(missed.Id));
            AssertEqual(1, await service.CatchUpAsync());
            AssertEqual(0, await service.CatchUpAsync(), "once");
            AssertEqual(1L, (await fx.Db.LineageRetrospectives.ReadByLineageAsync(missed.Id))!.Missions);

            Lineage idle = await fx.OpenAsync(fx.Executive.Id);
            fx.Now = fx.Now.AddDays(2);
            await fx.Lineages.SweepAsync();
            AssertEqual(LineageStateEnum.Closed, (await fx.Db.Lineages.ReadAsync(idle.Id))!.State);
            AssertTrue((await fx.Db.LineageRetrospectives.ReadByLineageAsync(idle.Id))!.Final, "the sweep closed it");
        }

        private static async Task FindingsAsync(LineageFixture fx)
        {
            LineageRetrospectiveService service = Attach(fx);
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            FakeFeedback feedback = new FakeFeedback();
            feedback.Answer.Disputes = 1;
            feedback.Answer.Escalations = 2;
            feedback.Answer.Findings.Add(Finding("fnd_1", root.Id, FindingOutcomeKindEnum.Fixed, true, fx));
            feedback.Answer.Findings.Add(Finding("fnd_2", root.Id, FindingOutcomeKindEnum.Rejected, false, fx));
            feedback.Answer.Findings.Add(Finding("fnd_3", root.Id, FindingOutcomeKindEnum.Rejected, true, fx));
            feedback.Answer.Findings.Add(Finding("fnd_4", root.Id, FindingOutcomeKindEnum.Deferred, false, fx));
            feedback.Answer.Findings.Add(Finding("fnd_5", "lin_child", FindingOutcomeKindEnum.Fixed, true, fx));
            FakeLessons lessons = new FakeLessons();
            service.Feedback = feedback;
            service.Lessons = lessons;
            await new LineageService(fx.Db, fx.Lineages).CloseAsync(fx.Admin, root.Id);

            LineageRetrospective stored = (await fx.Db.LineageRetrospectives.ReadByLineageAsync(root.Id))!;
            AssertTrue(stored.Findings.Recorded);
            AssertEqual("5,2,2,1,3", String.Join(",", stored.Findings.Total, stored.Findings.Fixed, stored.Findings.Rejected, stored.Findings.Deferred, stored.Findings.Upheld));
            AssertEqual("1,2", stored.Disputes + "," + stored.Escalations);
            AssertEqual(2, stored.EmployeeIds.Count, "author and addressee took part");
            AssertEqual("fnd_1>" + fx.Report.Id + " fnd_2>" + fx.Other.Id + " fnd_3>" + fx.Report.Id, String.Join(" ", lessons.Written.Select(l => l.FindingId + ">" + l.EmployeeId)),
                "a rejection that was overruled is upheld, a deferred one teaches nothing, and a finding of another lineage is taught by its own close");
            AssertEqual("lesson/finding/fnd_1", lessons.Written[0].Key);
        }

        private static async Task LessonWrittenAsync(LineageFixture fx)
        {
            MemorySettings settings = new MemorySettings();
            LessonRecorder recorder = new LessonRecorder(fx.Db, settings, fx.Logging);
            LineageRetrospectiveService service = Attach(fx);
            service.Lessons = recorder;
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            FakeFeedback feedback = new FakeFeedback();
            feedback.Answer.Findings.Add(Finding("fnd_1", root.Id, FindingOutcomeKindEnum.Fixed, true, fx));
            service.Feedback = feedback;
            await new LineageService(fx.Db, fx.Lineages).CloseAsync(fx.Admin, root.Id);
            EmployeeMemoryService memory = new EmployeeMemoryService(fx.Db, settings, fx.Logging);
            AssertEqual("lesson/finding/fnd_1", (await memory.EnumerateAsync(fx.Admin, fx.Report.Id, null, false)).Objects.Single().Key, "the lesson is in the memory of who it teaches");

            settings.LessonsAtLineageClose = false;
            await recorder.WriteAsync(root, new FindingLesson { EmployeeId = fx.Report.Id, Key = "lesson/finding/fnd_2", Summary = "s", Content = "c", FindingId = "fnd_2" });
            AssertEqual(1L, (await memory.EnumerateAsync(fx.Admin, fx.Report.Id, null, false)).TotalRecords, "nothing when lessons are off");
        }

        private static async Task NoticeAsync(LineageFixture fx)
        {
            Attach(fx);
            LineageService lineages = new LineageService(fx.Db, fx.Lineages);
            Lineage talk = await fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Person);
            await fx.Lineages.CountAsync(new LineagePosition { LineageId = talk.Id }, 0, 4);
            await lineages.CloseAsync(fx.Admin, talk.Id);
            AssertEqual(0, (await NoticesAsync(fx)).Count, "only talked");
            Lineage direct = await fx.OpenAsync(null, LineageRootKindEnum.Person);
            await fx.MissionAsync(direct, null, MissionStatusEnum.Complete);
            await lineages.CloseAsync(fx.Admin, direct.Id);
            AssertEqual(0, (await NoticesAsync(fx)).Count, "no executive");

            Lineage work = await fx.OpenAsync(fx.Executive.Id);
            await fx.MissionAsync(work, fx.Report, MissionStatusEnum.Failed);
            await lineages.CloseAsync(fx.Admin, work.Id);
            EmployeeInboxItem notice = (await NoticesAsync(fx)).Single();
            AssertContains("1 mission (1 failed)", notice.Body ?? "");
            AssertNull(notice.ConversationId, "it wakes no conversation");
        }

        private static async Task EvidenceAsync(LineageFixture fx)
        {
            Attach(fx);
            Lineage work = await fx.OpenAsync(fx.Executive.Id);
            await fx.MissionAsync(work, fx.Report, MissionStatusEnum.Failed);
            await new LineageService(fx.Db, fx.Lineages).CloseAsync(fx.Admin, work.Id);
            LineageRetrospective stored = (await fx.Db.LineageRetrospectives.ReadByLineageAsync(work.Id))!;
            RetuneService retunes = new RetuneService(fx.Db, new EmployeeService(fx.Db, new OrganizationTreeService(fx.Db)), fx.Settings);
            RetuneRequest request = new RetuneRequest { Instructions = "Read the brief twice.", Evidence = new List<string> { stored.Id, "rtp_missing" } };
            RetunePreview about = await retunes.PreviewAsync(Run(fx.Executive), fx.Report.Id, request);
            RetuneEvidenceCheck cited = about.Evidence.Single(e => e.Id == stored.Id);
            AssertTrue(cited.Found && cited.ConcernsEmployee);
            AssertEqual("retrospective", cited.Kind);
            AssertFalse(about.Evidence.Single(e => e.Id == "rtp_missing").Found);
            RetunePreview other = await retunes.PreviewAsync(Run(fx.Executive), fx.Other.Id, request);
            RetuneEvidenceCheck elsewhere = other.Evidence.Single(e => e.Id == stored.Id);
            AssertTrue(elsewhere.Found && !elsewhere.ConcernsEmployee, "it took no part");
        }

        private static async Task FailingAsync(LineageFixture fx)
        {
            LineageRetrospectiveService service = new LineageRetrospectiveService(fx.Db, fx.Logging, () => fx.Now);
            fx.Lineages.CloseHandler = new LineageCloseHandlers(fx.Logging, new FailingHandler(), service);
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            AssertEqual(LineageStateEnum.Closed, (await new LineageService(fx.Db, fx.Lineages).CloseAsync(fx.Admin, root.Id)).State);
            AssertNotNull(await fx.Db.LineageRetrospectives.ReadByLineageAsync(root.Id));
        }

        private static LineageRetrospectiveService Attach(LineageFixture fx)
        {
            LineageRetrospectiveService service = new LineageRetrospectiveService(fx.Db, fx.Logging, () => fx.Now);
            fx.Lineages.CloseHandler = new LineageCloseHandlers(fx.Logging, service);
            return service;
        }

        private static FindingOutcome Finding(string id, string lineageId, FindingOutcomeKindEnum outcome, bool upheld, LineageFixture fx)
        {
            return new FindingOutcome { Id = id, LineageId = lineageId, Subject = "a missing check", AuthorEmployeeId = fx.Other.Id, AddresseeEmployeeId = fx.Report.Id, Outcome = outcome, Upheld = upheld };
        }

        private static AuthContext Run(Employee employee)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, IsTenantAdmin = true, AuthMethod = "Run", RunTokenId = "rtk_x", EmployeeId = employee.Id };
        }

        private static async Task<List<EmployeeInboxItem>> NoticesAsync(LineageFixture fx)
        {
            return (await fx.Db.EmployeeInbox.EnumerateOpenByEmployeeAsync(Constants.DefaultTenantId, fx.Executive.Id, 50)).Where(i => i.Kind == InboxItemKindEnum.CompletionNotice).ToList();
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<LineageFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using LineageFixture fx = await LineageFixture.CreateAsync().ConfigureAwait(false);
                await body(fx).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }

        private sealed class FakeFeedback : ILineageFeedback
        {
            public LineageFeedback Answer { get; } = new LineageFeedback { Recorded = true };

            public Task<LineageFeedback> ReadAsync(string? tenantId, IReadOnlyList<string> lineageIds, CancellationToken token = default)
            {
                return Task.FromResult(Answer);
            }
        }

        private sealed class FakeLessons : IFindingLessons
        {
            public List<FindingLesson> Written { get; } = new List<FindingLesson>();

            public Task WriteAsync(Lineage lineage, FindingLesson lesson, CancellationToken token = default)
            {
                Written.Add(lesson);
                return Task.CompletedTask;
            }
        }

        private sealed class FailingHandler : ILineageCloseHandler
        {
            public Task LineageClosedAsync(Lineage lineage, CancellationToken token = default)
            {
                throw new InvalidOperationException("broken");
            }
        }
    }
}
