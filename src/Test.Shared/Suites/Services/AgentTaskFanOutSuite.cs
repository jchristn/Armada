namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Fan-out and join (AG-6.14): several direct reports in one act, the join policies, the time limit, the one completion
    /// notice, the cancellation of what is still running, and the fan-out width guard.
    /// </summary>
    public sealed class AgentTaskFanOutSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.AgentTaskFanOut";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "join_rules", "How many must complete, and when a join is met, failed or open", ct =>
                {
                    JoinRules();
                    return Task.CompletedTask;
                }, tags: new List<string> { TestTags.Positive }),
                Case("all_one_notice", "All: every report answers, and one notice brings every answer back", TestTags.Positive, AllAsync),
                Case("any_cancels_rest", "Any: the first answer meets the join, and the others are cancelled", TestTags.Positive, AnyAsync),
                Case("quorum_unmeetable", "Quorum: when too few can still complete, the fan-out fails and the rest are cancelled", TestTags.Negative, QuorumAsync),
                Case("time_limit", "Past its time limit a fan-out closes as timed out, with the answers it has", TestTags.Negative, TimeLimitAsync),
                Case("width_refused", "An act that names more reports than the fan-out width is refused and recorded as a guard trip", TestTags.Negative, WidthAsync),
                Case("hop_limit_refused", "A fan-out past the hop limit is refused as a single assignment is, and nothing is made", TestTags.Negative, HopAsync),
                Case("refusal_makes_nothing", "One branch that cannot take the work refuses the whole act, and nothing is made", TestTags.Negative, RefusalAsync),
                Case("dispatch_branches", "A mission for each report is dispatched, and the first voyage that completes cancels the others", TestTags.Positive, DispatchAsync),
                Case("dispatch_all_or_nothing", "Without Dispatch no branch is dispatched", TestTags.Negative, NoAuthorityAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Fan-out and join", cases);
        }

        private static void JoinRules()
        {
            AssertEqual(3, FanOutJoinRules.Required(JoinPolicyEnum.All, null, 3));
            AssertEqual(1, FanOutJoinRules.Required(JoinPolicyEnum.Any, null, 3));
            AssertEqual(2, FanOutJoinRules.Required(JoinPolicyEnum.Quorum, 2, 3));
            AssertThrows<ArgumentOutOfRangeException>(() => FanOutJoinRules.Required(JoinPolicyEnum.Quorum, 4, 3));
            AssertThrows<ArgumentOutOfRangeException>(() => FanOutJoinRules.Required(JoinPolicyEnum.Quorum, null, 3));
            AssertEqual(FanOutStateEnum.Met, FanOutJoinRules.Decide(2, 2, 1));
            AssertEqual(FanOutStateEnum.Open, FanOutJoinRules.Decide(2, 1, 1));
            AssertEqual(FanOutStateEnum.Failed, FanOutJoinRules.Decide(2, 0, 1));
            AssertEqual(FanOutStateEnum.Failed, FanOutJoinRules.Decide(3, 2, 0));
        }

        private static async Task AllAsync(Rig rig)
        {
            AssignWorkResult result = await rig.AskAsync(JoinPolicyEnum.All, null);
            AgentTaskFanOut fanOut = result.FanOut ?? throw new AssertionException("no fan-out: " + result.Message);
            AssertStartsWith("tfo_", fanOut.Id);
            AssertEqual(FanOutStateEnum.Open, fanOut.State);
            AssertEqual(3, fanOut.Required);
            AssertEqual(3, result.Tasks.Count);
            AssertTrue(result.Tasks.All(t => t.FanOutId == fanOut.Id), "every task names its fan-out");
            AssertEqual(3, rig.Turns.Filed.Count, "one note for each report");
            AssertTrue(rig.Turns.Filed.All(n => n.Kind == InboxItemKindEnum.ConsultTicket), "a question is filed as a consult ticket");
            for (int i = 0; i < 3; i++)
            {
                AssertEqual(0, rig.Notices().Count, "no notice before the join");
                await rig.AnswerAsync(result.Tasks[i], "Review " + i + " is fine.");
            }

            AgentTaskFanOut closed = (await rig.Db.AgentTaskFanOuts.ReadAsync(fanOut.Id))!;
            AssertEqual(FanOutStateEnum.Met, closed.State);
            AssertNotNull(closed.CompletedUtc);
            EmployeeInboxItem notice = rig.Notices().Single();
            AssertEqual(rig.Fx.Vp.Id, notice.EmployeeId);
            for (int i = 0; i < 3; i++) AssertContains("Review " + i + " is fine.", notice.Body);
            AgentTaskDetail detail = await rig.Tasks.ReadAsync(rig.Fx.Admin, result.Tasks[0].Id);
            AssertEqual(fanOut.Id, detail.FanOut!.Id, "a task's detail shows its fan-out");
            AssertEqual(0, await rig.Tasks.SweepAsync(), "a closed fan-out stays closed");
        }

        private static async Task AnyAsync(Rig rig)
        {
            AssignWorkResult result = await rig.AskAsync(JoinPolicyEnum.Any, null);
            await rig.AnswerAsync(result.Tasks[1], "Ship it.");
            AssertEqual(FanOutStateEnum.Met, (await rig.Db.AgentTaskFanOuts.ReadAsync(result.FanOut!.Id))!.State);
            List<AgentTask> branches = await rig.Db.AgentTasks.EnumerateByFanOutAsync(result.FanOut.Id);
            AssertEqual(AgentTaskStateEnum.Completed, branches.Single(b => b.Id == result.Tasks[1].Id).State);
            AssertEqual(2, branches.Count(b => b.State == AgentTaskStateEnum.Canceled));
            foreach (AgentTask other in branches.Where(b => b.State == AgentTaskStateEnum.Canceled))
            {
                AssertContains("Any", other.ErrorText ?? "");
                EmployeeInboxItem note = (await rig.Db.EmployeeInbox.ReadAsync(other.InboxItemId!))!;
                AssertEqual(InboxItemOutcomeEnum.Cancelled, note.Outcome, "the unread question is withdrawn");
            }

            EmployeeInboxItem notice = rig.Notices().Single();
            AssertContains("Ship it.", notice.Body);
            AssertContains("1 of 3 completed", notice.Body);
            Turn late = await rig.TurnAsync(branches.First(b => b.State == AgentTaskStateEnum.Canceled), false);
            AssertEqual(0, await rig.Tasks.OnTurnEndedAsync(late, true, "late"), "a cancelled branch does not come back");
        }

        private static async Task QuorumAsync(Rig rig)
        {
            AssignWorkResult bad = await rig.AskAsync(JoinPolicyEnum.Quorum, 4);
            AssertNull(bad.FanOut);
            AssertContains("quorum", bad.Message);
            AssignWorkResult result = await rig.AskAsync(JoinPolicyEnum.Quorum, 2);
            AssertEqual(2, result.FanOut!.Required);
            await rig.FailAsync(result.Tasks[0]);
            AssertEqual(FanOutStateEnum.Open, (await rig.Db.AgentTaskFanOuts.ReadAsync(result.FanOut.Id))!.State);
            await rig.FailAsync(result.Tasks[1]);
            AssertEqual(FanOutStateEnum.Failed, (await rig.Db.AgentTaskFanOuts.ReadAsync(result.FanOut.Id))!.State);
            AssertEqual(AgentTaskStateEnum.Canceled, (await rig.Db.AgentTasks.ReadAsync(result.Tasks[2].Id))!.State);
            AssertContains("Quorum of 2", rig.Notices().Single().Body);
        }

        private static async Task TimeLimitAsync(Rig rig)
        {
            AssertContains("timeLimitMinutes", (await rig.AskAsync(JoinPolicyEnum.All, null, 0)).Message);
            AssignWorkResult result = await rig.AskAsync(JoinPolicyEnum.All, null, 30);
            await rig.AnswerAsync(result.Tasks[0], "Done.");
            AssertEqual(0, await rig.Tasks.SweepAsync());
            rig.Clock.Now = rig.Clock.Now.AddMinutes(31);
            AssertEqual(1, await rig.Tasks.SweepAsync());
            AgentTaskFanOut closed = (await rig.Db.AgentTaskFanOuts.ReadAsync(result.FanOut!.Id))!;
            AssertEqual(FanOutStateEnum.TimedOut, closed.State);
            AssertContains("Done.", closed.ResultText ?? "");
            AssertEqual(2, (await rig.Db.AgentTasks.EnumerateByFanOutAsync(closed.Id)).Count(b => b.State == AgentTaskStateEnum.Canceled));
            AssertEqual(1, rig.Notices().Count);
            AssertEqual(0, await rig.Tasks.SweepAsync());
        }

        private static async Task WidthAsync(Rig rig)
        {
            AssertEqual(8, new GuardSettings().FanOutWidth.Limit, "the plan's default");
            rig.Settings.Guards.FanOutWidth.Limit = 2;
            GuardTrippedException? tripped = null;
            try { await rig.AskAsync(JoinPolicyEnum.All, null); }
            catch (GuardTrippedException ex) { tripped = ex; }
            AssertNotNull(tripped, "refused");
            AssertEqual(GuardEnum.FanOutWidth, tripped!.Guard);
            AssertEqual(3L, tripped.Used);
            AssertEqual(2L, tripped.Limit);
            AssertEqual(1L, (await rig.Db.GuardEvents.EnumeratePageAsync(new EnumerationQuery(), new ScopedEnumerationFilter(), new GuardEventCriteria { Guard = GuardEnum.FanOutWidth })).TotalRecords);
            AssertEqual(0L, (await rig.Tasks.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery())).TotalRecords);
            AssertEqual(GuardActionEnum.Refuse, GuardDecisionTable.For(GuardEnum.FanOutWidth).Action);
        }

        private static async Task HopAsync(Rig rig)
        {
            Lineage lineage = new Lineage { TenantId = EmployeeFixture.TenantA };
            await rig.Db.Lineages.CreateAsync(lineage);
            Turn last = await rig.Db.Turns.CreateAsync(new Turn { TenantId = EmployeeFixture.TenantA, EmployeeId = rig.Fx.Vp.Id, ConversationId = "cnv_hops", LineageId = lineage.Id, Hop = rig.Settings.Guards.HopLimit.Limit });
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            run.TurnId = last.Id;
            GuardTrippedException? tripped = null;
            try
            {
                await rig.Tasks.AssignAsync(run, new AssignWorkRequest { Employees = new List<string> { "Director", "Reviewer One" }, Kind = AgentTaskKindEnum.Question, Instructions = "q" });
            }
            catch (GuardTrippedException ex) { tripped = ex; }

            AssertEqual(GuardEnum.HopLimit, tripped?.Guard);
            AssertEqual(0, rig.Turns.Filed.Count, "nobody was asked");
            AssertEqual(0L, (await rig.Tasks.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery())).TotalRecords);
        }

        private static async Task RefusalAsync(Rig rig)
        {
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            AssignWorkResult outside = await rig.Tasks.AssignAsync(run, new AssignWorkRequest { Employees = new List<string> { "Director", rig.Fx.Builder.Id }, Kind = AgentTaskKindEnum.Question, Instructions = "q" });
            AssertEqual("NotDirectReport", outside.Code);
            AssignWorkResult twice = await rig.Tasks.AssignAsync(run, new AssignWorkRequest { Employees = new List<string> { "Director", rig.Fx.Director.Id }, Kind = AgentTaskKindEnum.Question, Instructions = "q" });
            AssertContains("twice", twice.Message);
            AssignWorkResult both = await rig.Tasks.AssignAsync(run, new AssignWorkRequest { Employee = "Director", Employees = new List<string> { "Director" }, Kind = AgentTaskKindEnum.Question, Instructions = "q" });
            AssertContains("not in both", both.Message);
            AssignWorkResult single = await rig.Tasks.AssignAsync(run, new AssignWorkRequest { Employee = "Director", Join = JoinPolicyEnum.Any, Kind = AgentTaskKindEnum.Question, Instructions = "q" });
            AssertContains("fan-out", single.Message);
            AssertEqual(0L, (await rig.Tasks.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery())).TotalRecords);
            AssertEqual(0, rig.Turns.Filed.Count);
        }

        private static async Task DispatchAsync(Rig rig)
        {
            await rig.GiveAsync(rig.Fx.Director, DutyEnum.Manage);
            Employee second = await rig.Fx.Employees.HireAsync(rig.Fx.Admin, "Builder Two", rig.Fx.Director);
            await rig.GiveAsync(rig.Fx.Builder, DutyEnum.Build);
            await rig.GiveAsync(second, DutyEnum.Build);
            AuthContext run = rig.Fx.RunOf(rig.Fx.Director);
            Vessel vessel = rig.Fx.Vessel1;
            vessel.UserId = run.UserId;
            await rig.Db.Vessels.UpdateAsync(vessel);
            await rig.Fx.GrantAsync(rig.Fx.Director, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any));
            AssignWorkResult result = await rig.Tasks.AssignAsync(run, new AssignWorkRequest { Employees = new List<string> { "Builder", "Builder Two" }, Join = JoinPolicyEnum.Any, Kind = AgentTaskKindEnum.Mission, VesselId = vessel.Id, Title = "Fix it", Instructions = "Fix the failing build." });
            AssertEqual(2, result.Tasks.Count, result.Message);
            AssertTrue(result.Tasks.All(t => t.VoyageId != null), "each branch has its voyage");
            Voyage first = (await rig.Db.Voyages.ReadAsync(result.Tasks[0].VoyageId!))!;
            first.Status = VoyageStatusEnum.Complete;
            await rig.Db.Voyages.UpdateAsync(first);
            AssertEqual(1, await rig.Tasks.SettleWorkAsync(first.Id, null));
            AssertEqual(FanOutStateEnum.Met, (await rig.Db.AgentTaskFanOuts.ReadAsync(result.FanOut!.Id))!.State);
            AssertEqual(AgentTaskStateEnum.Canceled, (await rig.Db.AgentTasks.ReadAsync(result.Tasks[1].Id))!.State);
            List<Mission> cancelled = await rig.Db.Missions.EnumerateByVoyageAsync(result.Tasks[1].VoyageId!);
            AssertTrue(cancelled.Count > 0 && cancelled.All(m => m.Status == MissionStatusEnum.Cancelled), "the other voyage's missions are cancelled: " + String.Join(", ", cancelled.Select(m => m.Status)));
            AssertEqual(rig.Fx.Director.Id, rig.Notices().Single().EmployeeId);
        }

        private static async Task NoAuthorityAsync(Rig rig)
        {
            await rig.GiveAsync(rig.Fx.Director, DutyEnum.Manage);
            await rig.GiveAsync(rig.Fx.Builder, DutyEnum.Build);
            Employee second = await rig.Fx.Employees.HireAsync(rig.Fx.Admin, "Builder Two", rig.Fx.Director);
            await rig.GiveAsync(second, DutyEnum.Build);
            AssignWorkResult refused = await rig.Tasks.AssignAsync(rig.Fx.RunOf(rig.Fx.Director), new AssignWorkRequest { Employees = new List<string> { "Builder", "Builder Two" }, Kind = AgentTaskKindEnum.Mission, VesselId = rig.Fx.Vessel1.Id, Instructions = "x" });
            AssertNull(refused.FanOut);
            AssertEqual("AuthorityRequired", refused.Code);
            AssertContains("Nothing was assigned", refused.Message);
            AssertEqual(0, (await rig.Db.Voyages.EnumerateAsync()).Count);
            AssertEqual(0L, (await rig.Tasks.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery())).TotalRecords);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                Rig rig = new Rig(fx);
                await rig.SetUpAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }

        private sealed class Rig
        {
            internal AuthorityFixture Fx { get; }

            internal Armada.Core.Database.DatabaseDriver Db => Fx.Db;

            internal ArmadaSettings Settings { get; } = new ArmadaSettings();

            internal AgentTaskService Tasks { get; }

            internal RecordingManagementTurns Turns { get; }

            internal ManualClock Clock { get; } = new ManualClock();

            internal Rig(AuthorityFixture fx)
            {
                Fx = fx;
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                StubGitService git = new StubGitService();
                DockService docks = new DockService(logging, fx.Db, Settings, git);
                CaptainService captains = new CaptainService(logging, fx.Db, Settings, git, docks);
                MissionService missions = new MissionService(logging, fx.Db, Settings, docks, captains);
                AdmiralService admiral = new AdmiralService(logging, fx.Db, Settings, captains, missions, new VoyageService(logging, fx.Db), docks);
                Turns = new RecordingManagementTurns(fx.Db);
                Tasks = new AgentTaskService(fx.Db, fx.Authority, new LineageContext(fx.Db, Settings, logging), admiral, logging) { Turns = Turns, Time = Clock };
            }

            // The Vp manages three reports that run turns: the Director, and two reviewers.
            internal async Task SetUpAsync()
            {
                await GiveAsync(Fx.Vp, DutyEnum.Manage).ConfigureAwait(false);
                await GiveAsync(Fx.Director, DutyEnum.Manage).ConfigureAwait(false);
                await GiveAsync(await Fx.Employees.HireAsync(Fx.Admin, "Reviewer One", Fx.Vp).ConfigureAwait(false), DutyEnum.Manage).ConfigureAwait(false);
                await GiveAsync(await Fx.Employees.HireAsync(Fx.Admin, "Reviewer Two", Fx.Vp).ConfigureAwait(false), DutyEnum.Manage).ConfigureAwait(false);
            }

            internal Task<AssignWorkResult> AskAsync(JoinPolicyEnum join, int? quorum, int? minutes = null)
            {
                return Tasks.AssignAsync(Fx.RunOf(Fx.Vp), new AssignWorkRequest
                {
                    Employees = new List<string> { "Director", "Reviewer One", "Reviewer Two" }, Kind = AgentTaskKindEnum.Question, Instructions = "Is the release ready?", Join = join, Quorum = quorum, TimeLimitMinutes = minutes
                });
            }

            internal async Task<Turn> TurnAsync(AgentTask task, bool bind = true)
            {
                Turn turn = new Turn { TenantId = task.TenantId!, EmployeeId = task.EmployeeId!, ConversationId = task.ConversationId! };
                if (bind) AssertTrue(await Db.EmployeeInbox.TryBindAsync(task.InboxItemId!, turn.Id), "bind");
                return turn;
            }

            internal async Task AnswerAsync(AgentTask task, string reply)
            {
                AssertEqual(1, await Tasks.OnTurnEndedAsync(await TurnAsync(task), true, reply));
            }

            internal async Task FailAsync(AgentTask task)
            {
                Turn turn = await TurnAsync(task);
                turn.State = TurnStateEnum.Failed;
                AssertEqual(1, await Tasks.OnTurnEndedAsync(turn, false, "the model stopped"));
            }

            internal List<EmployeeInboxItem> Notices()
            {
                return Turns.Filed.Where(n => n.DedupeKey?.StartsWith("fan-out-done:", StringComparison.Ordinal) == true || n.DedupeKey?.StartsWith("task-done:", StringComparison.Ordinal) == true).ToList();
            }

            internal async Task GiveAsync(Employee employee, DutyEnum duty)
            {
                Employee stored = (await Db.Employees.ReadAsync(employee.Id))!;
                if (stored.Duties.Count == 1 && stored.Duties[0] == DutyEnum.General && duty != DutyEnum.Manage) stored.Duties.Clear();
                if (!stored.Duties.Contains(duty)) stored.Duties.Add(duty);
                await Db.Employees.UpdateAsync(stored, null, null);
                employee.Duties = stored.Duties;
            }
        }

        private sealed class ManualClock : TimeProvider
        {
            internal DateTime Now { get; set; } = DateTime.UtcNow;

            public override DateTimeOffset GetUtcNow()
            {
                return new DateTimeOffset(Now, TimeSpan.Zero);
            }
        }
    }
}
