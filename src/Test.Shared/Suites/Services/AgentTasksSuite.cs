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
    using Armada.Core.Services.Authority;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Assigning work and the task record (AG-3.4), and what reaches management turns (AG-3.5): each kind, the refusals, the
    /// delegation depth, Dispatch for work that is dispatched, a turn that answers, a voyage that ends, and a team request.
    /// </summary>
    public sealed class AgentTasksSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.AgentTasks";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("question_answered_by_turn", "A question is filed for the report's turns, the turn's reply completes it, and the manager hears of it", TestTags.Positive, QuestionAsync),
                Case("only_direct_reports", "Work goes only to a direct report, from an employee's run", TestTags.Negative, DirectReportAsync),
                Case("turn_kinds_need_turns", "A question or an objective needs an employee that runs turns, and the fields of its kind", TestTags.Negative, TurnKindsAsync),
                Case("input_schema_is_checked", "Instructions for an employee with an input schema must be JSON that matches it", TestTags.Negative, InputSchemaAsync),
                Case("delegation_depth_refused", "An assignment deeper than the limit is refused and recorded as a guard trip", TestTags.Negative, DepthAsync),
                Case("dispatch_needs_authority", "A mission is dispatched only under the manager's Dispatch, and ends with its voyage", TestTags.Positive, DispatchAsync),
                Case("writer_is_given_documentation", "A mission a manager gives the Technical Writer is Document work, not a recording", TestTags.Positive, WriterAsync),
                Case("failed_turn_fails_task", "A turn that fails fails the task it read, once", TestTags.Negative, FailedTurnAsync),
                Case("question_waits_for_decision", "A question without an A2A binding goes on when its turn's proposal is decided, also by the sweep", TestTags.Positive, DecidedQuestionAsync),
                Case("question_of_stopped_turn", "A question whose turn is stopped ends; one stopped by a permission prompt is answered by the turn that reads the answer", TestTags.Negative, StoppedQuestionAsync),
                Case("visibility", "A person sees the tasks they asked for or run for them; an administrator sees all", TestTags.Positive, VisibilityAsync),
                Case("team_request_reaches_manager", "A report's request for authority reaches a manager with the Manage duty, once", TestTags.Positive, TeamRequestAsync),
                Case("management_thread_upsert", "An employee has one management thread, which can be replaced", TestTags.Positive, ThreadAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Agent tasks", cases);
        }

        private static async Task QuestionAsync(Rig rig)
        {
            await rig.GiveAsync(rig.Fx.Vp, DutyEnum.Manage);
            await rig.GiveAsync(rig.Fx.Director, DutyEnum.Manage);
            List<AgentTaskChange> changes = new List<AgentTaskChange>();
            rig.Tasks.OnChanged = changes.Add;
            AssignWorkResult result = await rig.Tasks.AssignAsync(rig.Fx.RunOf(rig.Fx.Vp), new AssignWorkRequest { Employee = "Director", Kind = AgentTaskKindEnum.Question, Instructions = "How far along is the release?" });
            AgentTask task = result.Task ?? throw new AssertionException("no task: " + result.Message);
            AssertStartsWith("tsk_", task.Id);
            AssertEqual(AgentTaskStateEnum.Submitted, task.State);
            AssertEqual(rig.Fx.Director.Id, task.EmployeeId);
            AssertEqual(rig.Fx.Vp.Id, task.CallerEmployeeId);
            AssertEqual(DutyEnum.Manage, task.Duty);
            AssertEqual(WorkTriggerKindEnum.Employee, task.TriggerKind);
            AssertEqual(1, task.Depth);
            AssertEqual(rig.Fx.Vp.Id, task.ExecutiveId, "the root of the tree");
            EmployeeInboxItem note = rig.Turns.Filed.Single();
            AssertEqual("task:" + task.Id, note.DedupeKey);
            AssertEqual(rig.Fx.Director.Id, note.EmployeeId);
            AssertEqual(rig.Fx.Vp.Id, note.SenderEmployeeId);
            AssertContains("How far along", note.Body);
            AgentTask stored = (await rig.Db.AgentTasks.ReadAsync(task.Id))!;
            AssertEqual(note.Id, stored.InboxItemId);
            AssertEqual(note.ConversationId, stored.ConversationId);

            Turn turn = new Turn { TenantId = task.TenantId!, EmployeeId = rig.Fx.Director.Id, ConversationId = note.ConversationId! };
            AssertTrue(await rig.Db.EmployeeInbox.TryBindAsync(note.Id, turn.Id), "bind");
            AssertEqual(1, await rig.Tasks.OnTurnEndedAsync(turn, true, "Two slices are left."));
            AssertEqual(0, await rig.Tasks.OnTurnEndedAsync(turn, true, "again"), "once");
            AgentTaskDetail detail = await rig.Tasks.ReadAsync(rig.Fx.Admin, task.Id);
            AssertEqual(AgentTaskStateEnum.Completed, detail.Task.State);
            AssertEqual("Two slices are left.", detail.Task.ResultText);
            AssertNotNull(detail.Task.CompletedUtc);
            AssertEqual(2, detail.Events.Count);
            AssertEqual(turn.Id, detail.Task.TurnId);
            EmployeeInboxItem notice = rig.Turns.Filed.Last();
            AssertEqual("task-done:" + task.Id, notice.DedupeKey);
            AssertEqual(rig.Fx.Vp.Id, notice.EmployeeId, "the completion notice reaches the manager's turns");
            AssertContains("Two slices are left.", notice.Body);
            AssertEqual(2, changes.Count);
            AssertEqual(AgentTaskStateEnum.Completed, changes.Last().State);
        }

        private static async Task DirectReportAsync(Rig rig)
        {
            await rig.GiveAsync(rig.Fx.Builder, DutyEnum.Manage);
            AssignWorkResult skip = await rig.Tasks.AssignAsync(rig.Fx.RunOf(rig.Fx.Vp), new AssignWorkRequest { Employee = rig.Fx.Builder.Id, Kind = AgentTaskKindEnum.Question, Instructions = "q" });
            AssertNull(skip.Task);
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, skip.Status);
            AssertEqual("NotDirectReport", skip.Code);
            AssertContains("Director", skip.Message ?? "", "names the direct reports");
            AssignWorkResult missing = await rig.Tasks.AssignAsync(rig.Fx.RunOf(rig.Fx.Vp), new AssignWorkRequest { Employee = "Nobody", Kind = AgentTaskKindEnum.Question, Instructions = "q" });
            AssertEqual("NotDirectReport", missing.Code);
            AssignWorkResult person = await rig.Tasks.AssignAsync(rig.Fx.Admin, new AssignWorkRequest { Employee = "Director", Kind = AgentTaskKindEnum.Question, Instructions = "q" });
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, person.Status);
            AssertEqual("PersonOnly", person.Code);
            AssertEqual(0L, (await rig.Tasks.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery())).TotalRecords);
            AssertNotNull(Armada.Core.Errors.ErrorCodeRegistry.Find("NotDirectReport"), "a registered code");
        }

        private static async Task TurnKindsAsync(Rig rig)
        {
            AuthContext run = rig.Fx.RunOf(rig.Fx.Vp);
            AssignWorkResult noTurns = await rig.Tasks.AssignAsync(run, new AssignWorkRequest { Employee = "Director", Kind = AgentTaskKindEnum.Question, Instructions = "q" });
            AssertEqual(EmployeeWriteStatusEnum.Invalid, noTurns.Status);
            AssertContains("Manage", noTurns.Message ?? "");
            await rig.GiveAsync(rig.Fx.Director, DutyEnum.Manage);
            AssertContains("objectiveId", (await rig.Tasks.AssignAsync(run, new AssignWorkRequest { Employee = "Director", Kind = AgentTaskKindEnum.Objective })).Message ?? "");
            AssertContains("vesselId", (await rig.Tasks.AssignAsync(run, new AssignWorkRequest { Employee = "Director", Kind = AgentTaskKindEnum.Voyage })).Message ?? "");
            AssertContains("instructions", (await rig.Tasks.AssignAsync(run, new AssignWorkRequest { Employee = "Director", Kind = AgentTaskKindEnum.Question })).Message ?? "");
            AssertContains("Objective not found", (await rig.Tasks.AssignAsync(run, new AssignWorkRequest { Employee = "Director", Kind = AgentTaskKindEnum.Objective, ObjectiveId = "obj_missing" })).Message ?? "");
        }

        private static async Task DepthAsync(Rig rig)
        {
            rig.Settings.Guards.DelegationDepth.Limit = 2;
            await rig.Db.AgentTasks.CreateAsync(new AgentTask
            {
                TenantId = EmployeeFixture.TenantA, Kind = AgentTaskKindEnum.Objective, State = AgentTaskStateEnum.Working, CallerEmployeeId = rig.Fx.Vp.Id,
                EmployeeId = rig.Fx.Director.Id, LineageId = "lin_depth", Depth = 2, Title = "parent"
            }, "made");
            AuthContext run = rig.Fx.RunOf(rig.Fx.Director);
            run.LineageId = "lin_depth";
            GuardTrippedException? refused = null;
            try { await rig.Tasks.AssignAsync(run, new AssignWorkRequest { Employee = "Builder", Kind = AgentTaskKindEnum.Mission, VesselId = rig.Fx.Vessel1.Id, Instructions = "build it" }); }
            catch (GuardTrippedException ex) { refused = ex; }
            AssertNotNull(refused, "refused");
            AssertEqual(GuardEnum.DelegationDepth, refused!.Guard);
            AssertEqual(2L, refused.Limit);
            AssertEqual(3L, refused.Used);
            AssertEqual(1L, (await rig.Db.GuardEvents.EnumeratePageAsync(new EnumerationQuery(), new ScopedEnumerationFilter(), new GuardEventCriteria { Guard = GuardEnum.DelegationDepth })).TotalRecords);
            AssertEqual(GuardActionEnum.Refuse, GuardDecisionTable.For(GuardEnum.DelegationDepth).Action);
            AssertEqual(4, new GuardSettings().DelegationDepth.Limit, "the plan's default");
        }

        private static async Task InputSchemaAsync(Rig rig)
        {
            await rig.GiveAsync(rig.Fx.Vp, DutyEnum.Manage);
            await rig.GiveAsync(rig.Fx.Director, DutyEnum.Manage);
            Employee director = (await rig.Db.Employees.ReadAsync(rig.Fx.Director.Id))!;
            director.InputSchema = "{\"type\":\"object\",\"required\":[\"topic\"]}";
            await rig.Db.Employees.UpdateAsync(director);
            AssignWorkRequest request = new AssignWorkRequest { Employee = "Director", Kind = AgentTaskKindEnum.Question, Instructions = "{\"subject\":\"release\"}" };
            AssignWorkResult refused = await rig.Tasks.AssignAsync(rig.Fx.RunOf(rig.Fx.Vp), request);
            AssertNull(refused.Task);
            AssertContains("topic", refused.Message ?? "");
            request.Instructions = "How is the release?";
            AssertNull((await rig.Tasks.AssignAsync(rig.Fx.RunOf(rig.Fx.Vp), request)).Task, "prose is no JSON");
            request.Instructions = "{\"topic\":\"release\"}";
            AssertNotNull((await rig.Tasks.AssignAsync(rig.Fx.RunOf(rig.Fx.Vp), request)).Task);
        }

        private static async Task DispatchAsync(Rig rig)
        {
            await rig.GiveAsync(rig.Fx.Director, DutyEnum.Manage);
            await rig.GiveAsync(rig.Fx.Builder, DutyEnum.Build);
            AuthContext run = rig.Fx.RunOf(rig.Fx.Director);
            Vessel vessel = rig.Fx.Vessel1;
            vessel.UserId = run.UserId;
            await rig.Db.Vessels.UpdateAsync(vessel);
            AssignWorkRequest request = new AssignWorkRequest { Employee = "Builder", Kind = AgentTaskKindEnum.Mission, VesselId = vessel.Id, Title = "Fix the build", Instructions = "Fix the failing build." };
            AssignWorkResult refused = await rig.Tasks.AssignAsync(run, request);
            AssertNull(refused.Task);
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, refused.Status);
            AssertEqual("AuthorityRequired", refused.Code);
            AssertNotNull(refused.Decision);
            AssertEqual(0, (await rig.Db.Voyages.EnumerateAsync()).Count, "nothing dispatched");

            await rig.Fx.GrantAsync(rig.Fx.Director, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any));
            AssignWorkResult result = await rig.Tasks.AssignAsync(run, request);
            AgentTask task = result.Task ?? throw new AssertionException("no task: " + result.Message);
            AssertNotNull(task.VoyageId);
            AssertNotNull(task.MissionId);
            AssertEqual(DutyEnum.Build, task.Duty);
            Mission mission = (await rig.Db.Missions.ReadAsync(task.MissionId!))!;
            AssertEqual(rig.Fx.Builder.Id, mission.EmployeeId, "the report runs the mission");
            AssertEqual(0, rig.Turns.Filed.Count, "dispatched work files no note");

            Voyage voyage = (await rig.Db.Voyages.ReadAsync(task.VoyageId!))!;
            voyage.Status = VoyageStatusEnum.Complete;
            await rig.Db.Voyages.UpdateAsync(voyage);
            AssertEqual(1, await rig.Tasks.SettleWorkAsync(voyage.Id, null));
            AgentTask done = (await rig.Db.AgentTasks.ReadAsync(task.Id))!;
            AssertEqual(AgentTaskStateEnum.Completed, done.State);
            AssertContains(voyage.Id, done.ResultText ?? "");
            EmployeeInboxItem notice = rig.Turns.Filed.Single();
            AssertEqual(rig.Fx.Director.Id, notice.EmployeeId);
            AssertEqual("task-done:" + task.Id, notice.DedupeKey);
            AssertEqual(0, await rig.Tasks.SweepAsync(), "a finished task does not change again");
        }

        private static async Task WriterAsync(Rig rig)
        {
            await rig.GiveAsync(rig.Fx.Director, DutyEnum.Manage);
            Employee writer = (await rig.Db.Employees.ReadAsync(rig.Fx.Builder.Id))!;
            writer.Name = "Technical Writer";
            writer.IsBuiltIn = true;
            writer.Duties = new List<DutyEnum> { DutyEnum.Record, DutyEnum.Document };
            await EmployeeStore.UpdateAsync(rig.Db.Employees, writer);
            AuthContext run = rig.Fx.RunOf(rig.Fx.Director);
            Vessel vessel = rig.Fx.Vessel1;
            vessel.UserId = run.UserId;
            await rig.Db.Vessels.UpdateAsync(vessel);
            await rig.Fx.GrantAsync(rig.Fx.Director, AuthorityKindEnum.Dispatch, null, new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any));
            AssignWorkResult result = await rig.Tasks.AssignAsync(run, new AssignWorkRequest { Employee = "Technical Writer", Kind = AgentTaskKindEnum.Mission, VesselId = vessel.Id, Title = "Guide", Instructions = "Correct the guide." });
            AgentTask task = result.Task ?? throw new AssertionException("no task: " + result.Message);
            AssertEqual(DutyEnum.Document, task.Duty);
            AssertEqual(DutyEnum.Document, (await rig.Db.Missions.ReadAsync(task.MissionId!))!.Duty, "the mission has the same duty");
        }

        private static async Task FailedTurnAsync(Rig rig)
        {
            await rig.GiveAsync(rig.Fx.Director, DutyEnum.Manage);
            AgentTask task = (await rig.Tasks.AssignAsync(rig.Fx.RunOf(rig.Fx.Vp), new AssignWorkRequest { Employee = "Director", Kind = AgentTaskKindEnum.Question, Instructions = "q" })).Task!;
            EmployeeInboxItem note = rig.Turns.Filed.Single();
            Turn turn = new Turn { TenantId = task.TenantId!, EmployeeId = rig.Fx.Director.Id, ConversationId = note.ConversationId!, State = TurnStateEnum.Failed };
            await rig.Db.EmployeeInbox.TryBindAsync(note.Id, turn.Id);
            AssertEqual(1, await rig.Tasks.OnTurnEndedAsync(turn, false, "the model timed out"));
            AgentTask failed = (await rig.Db.AgentTasks.ReadAsync(task.Id))!;
            AssertEqual(AgentTaskStateEnum.Failed, failed.State);
            AssertEqual("the model timed out", failed.ErrorText);
            AssertEqual(1, rig.Turns.Filed.Count, "the Vp runs no turns, so no notice is filed");
        }

        private static async Task DecidedQuestionAsync(Rig rig)
        {
            AgentTask task = await rig.AskAsync();
            Turn turn = rig.TurnIn(task, TurnStateEnum.Finished);
            AssertTrue(await rig.Db.EmployeeInbox.TryBindAsync(task.InboxItemId!, turn.Id), "bind");
            Proposal proposal = new Proposal { TenantId = task.TenantId!, EmployeeId = rig.Fx.Director.Id, ConversationId = task.ConversationId!, TurnId = turn.Id, ToolName = "dispatch", SummaryText = "Dispatch", UserId = rig.Fx.Admin.UserId };
            await rig.Db.Proposals.CreateAsync(proposal);
            AssertEqual(1, await rig.Tasks.OnTurnEndedAsync(turn, true, "I need an approval."));
            AssertEqual(AgentTaskStateEnum.AuthRequired, (await rig.Db.AgentTasks.ReadAsync(task.Id))!.State);
            AssertEqual(0, await rig.Tasks.SweepAsync(), "still pending");
            proposal.Status = ProposalStatusEnum.Rejected;
            AssertTrue(await rig.Db.Proposals.TryTransitionAsync(proposal.TenantId, proposal.Id, ProposalStatusEnum.Pending, proposal.Status, rig.Fx.Admin.UserId), "decided");
            AssertEqual(1, await rig.Tasks.SweepAsync());
            AgentTask resumed = (await rig.Db.AgentTasks.ReadAsync(task.Id))!;
            AssertEqual(AgentTaskStateEnum.Working, resumed.State);
            AssertNotEqual(task.InboxItemId, resumed.InboxItemId, "the decision is what the next turn reads");
            AssertEqual(0, await rig.Tasks.OnProposalDecidedAsync(proposal), "once");
        }

        private static async Task StoppedQuestionAsync(Rig rig)
        {
            AgentTask stopped = await rig.AskAsync();
            Turn turn = rig.TurnIn(stopped, TurnStateEnum.Cancelled);
            await rig.Db.EmployeeInbox.TryBindAsync(stopped.InboxItemId!, turn.Id);
            AssertEqual(1, await rig.Tasks.OnTurnEndedAsync(turn, false, null));
            AssertEqual(AgentTaskStateEnum.Canceled, (await rig.Db.AgentTasks.ReadAsync(stopped.Id))!.State);

            AgentTask parked = await rig.AskAsync();
            Turn first = rig.TurnIn(parked, TurnStateEnum.Cancelled);
            await rig.Db.EmployeeInbox.TryBindAsync(parked.InboxItemId!, first.Id);
            CliPermissionRequest prompt = new CliPermissionRequest { TenantId = parked.TenantId, UserId = rig.Fx.Admin.UserId, ConversationId = parked.ConversationId, ToolName = "Bash", InputKey = "k", SummaryText = "ls" };
            await rig.Db.CliPermissionRequests.CreateAsync(prompt);
            AssertTrue(await rig.Db.CliPermissionRequests.TryParkAsync(prompt.Id), "parked");
            AssertEqual(1, await rig.Tasks.OnTurnEndedAsync(first, false, null));
            AssertEqual(AgentTaskStateEnum.AuthRequired, (await rig.Db.AgentTasks.ReadAsync(parked.Id))!.State);
            rig.Tasks.LostAfter = TimeSpan.Zero;
            AssertEqual(0, await rig.Tasks.SweepAsync(), "a person can still answer");

            EmployeeInboxItem answer = new EmployeeInboxItem { TenantId = parked.TenantId!, EmployeeId = parked.EmployeeId, ConversationId = parked.ConversationId, Kind = InboxItemKindEnum.Note, Body = "Allowed.", DedupeKey = CliPermissionService.AnswerNoteKey + prompt.Id };
            AssertTrue(await rig.Db.EmployeeInbox.TryCreateAsync(answer), "answer");
            Turn second = rig.TurnIn(parked, TurnStateEnum.Finished);
            await rig.Db.EmployeeInbox.TryBindAsync(answer.Id, second.Id);
            AssertEqual(1, await rig.Tasks.OnTurnEndedAsync(second, true, "Two slices."));
            AgentTask done = (await rig.Db.AgentTasks.ReadAsync(parked.Id))!;
            AssertEqual(AgentTaskStateEnum.Completed, done.State);
            AssertEqual("Two slices.", done.ResultText);
        }

        private static async Task VisibilityAsync(Rig rig)
        {
            await rig.GiveAsync(rig.Fx.Director, DutyEnum.Manage);
            AgentTask task = (await rig.Tasks.AssignAsync(rig.Fx.RunOf(rig.Fx.Vp), new AssignWorkRequest { Employee = "Director", Kind = AgentTaskKindEnum.Question, Instructions = "q" })).Task!;
            AssertEqual(1L, (await rig.Tasks.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery())).TotalRecords);
            AssertEqual(1L, (await rig.Tasks.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery(), new AgentTaskCriteria { EmployeeId = rig.Fx.Vp.Id })).TotalRecords, "either side");
            AssertEqual(0L, (await rig.Tasks.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery(), new AgentTaskCriteria { EmployeeId = rig.Fx.Other.Id })).TotalRecords);
            AssertEqual(0L, (await rig.Tasks.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery(), new AgentTaskCriteria { State = AgentTaskStateEnum.Completed })).TotalRecords);
            AuthContext stranger = AuthorityFixture.AsPerson(rig.Fx.Employees.OtherA);
            AssertEqual(0L, (await rig.Tasks.EnumerateAsync(stranger, new EnumerationQuery())).TotalRecords);
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Tasks.ReadAsync(stranger, task.Id));
            AssertEqual(task.Id, (await rig.Tasks.ReadAsync(rig.Fx.RunOf(rig.Fx.Director), task.Id)).Task.Id, "the employee it runs for");
            AgentTaskEnumerateRequest query = new AgentTaskEnumerateRequest { Status = "Submitted", Kind = AgentTaskKindEnum.Question };
            AssertEqual(1L, (await rig.Tasks.EnumerateAsync(rig.Fx.Admin, query, query.ToCriteria())).TotalRecords);
        }

        private static async Task TeamRequestAsync(Rig rig)
        {
            Proposal proposal = new Proposal { TenantId = EmployeeFixture.TenantA, EmployeeId = rig.Fx.Builder.Id, ConversationId = "cnv_x", ToolName = "dispatch", SummaryText = "Dispatch a fix to vessel one", UserId = rig.Fx.Admin.UserId };
            AssertFalse(await rig.Tasks.OnProposalCreatedAsync(proposal), "the Director does not manage");
            await rig.GiveAsync(rig.Fx.Director, DutyEnum.Manage);
            AssertTrue(await rig.Tasks.OnProposalCreatedAsync(proposal));
            AssertFalse(await rig.Tasks.OnProposalCreatedAsync(proposal), "once");
            EmployeeInboxItem note = rig.Turns.Filed.Single();
            AssertEqual(rig.Fx.Director.Id, note.EmployeeId);
            AssertEqual("team-request:" + proposal.Id, note.DedupeKey);
            AssertContains("act_for_team", note.Body);
            proposal.Status = ProposalStatusEnum.Approved;
            Proposal other = new Proposal { TenantId = EmployeeFixture.TenantA, EmployeeId = rig.Fx.Builder.Id, ConversationId = "cnv_x", ToolName = "dispatch", Status = ProposalStatusEnum.Approved };
            AssertFalse(await rig.Tasks.OnProposalCreatedAsync(other), "only a pending request");
        }

        private static async Task ThreadAsync(Rig rig)
        {
            AssertNull(await rig.Db.AgentTasks.ReadThreadAsync(rig.Fx.Director.Id));
            await rig.Db.AgentTasks.SetThreadAsync(rig.Fx.Director.Id, EmployeeFixture.TenantA, "cnv_one");
            await rig.Db.AgentTasks.SetThreadAsync(rig.Fx.Director.Id, EmployeeFixture.TenantA, "cnv_two");
            AssertEqual("cnv_two", await rig.Db.AgentTasks.ReadThreadAsync(rig.Fx.Director.Id));
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                await body(new Rig(fx)).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }

        private sealed class Rig
        {
            internal AuthorityFixture Fx { get; }

            internal Armada.Core.Database.DatabaseDriver Db => Fx.Db;

            internal ArmadaSettings Settings { get; } = new ArmadaSettings();

            internal AgentTaskService Tasks { get; }

            internal RecordingManagementTurns Turns { get; }

            internal Rig(AuthorityFixture fx)
            {
                Fx = fx;
                LoggingModule logging = LocalLogging.Create();
                StubGitService git = new StubGitService();
                DockService docks = new DockService(logging, fx.Db, Settings, git);
                CaptainService captains = new CaptainService(logging, fx.Db, Settings, git, docks);
                MissionService missions = new MissionService(logging, fx.Db, Settings, docks, captains);
                AdmiralService admiral = new AdmiralService(logging, fx.Db, Settings, captains, missions, new VoyageService(logging, fx.Db), docks);
                Turns = new RecordingManagementTurns(fx.Db);
                Tasks = new AgentTaskService(fx.Db, fx.Authority, new LineageContext(fx.Db, Settings, logging), admiral, logging) { Turns = Turns };
            }

            // A question a person asked in Armada, so without an A2A binding.
            internal async Task<AgentTask> AskAsync()
            {
                await GiveAsync(Fx.Director, DutyEnum.Manage);
                AssignWorkResult asked = await Tasks.AskAsync(Fx.Admin, new AgentTaskCreateRequest { Employee = "Director", Text = "How far along?" });
                string id = (asked.Task ?? throw new AssertionException("no task: " + asked.Message)).Id;
                return (await Db.AgentTasks.ReadAsync(id))!;
            }

            internal Turn TurnIn(AgentTask task, TurnStateEnum state)
            {
                return new Turn { TenantId = task.TenantId!, EmployeeId = task.EmployeeId, ConversationId = task.ConversationId, State = state };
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
    }
}
