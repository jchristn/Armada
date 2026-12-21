namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Consults (AG-7.4): the answer inside the wait, the ticket after it, the consult time, the stack and the cycle, who can
    /// answer read-only, what a restart leaves, and who may read one.
    /// </summary>
    public sealed class ConsultsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Consults";
        private static readonly TimeSpan _NoWait = TimeSpan.FromMilliseconds(50);

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("answer_inside_the_wait", "The answer comes back in the call, from a read-only turn, with its task and its lineage", TestTags.Positive, AnswerAsync),
                Case("slow_answer_is_a_ticket", "An answer after the wait is filed for the asker as outside text, once", TestTags.Positive, TicketAsync),
                Case("mission_reads_its_answer", "An asker in a mission gets no ticket and reads the answer", TestTags.Positive, MissionAsync),
                Case("consult_time_closes", "A consult past its time is closed as Unanswered with a guard event, and its turn is stopped", TestTags.Negative, TimeAsync),
                Case("stopped_consult", "A consult that is stopped ends Cancelled with its task and its turn, and tells its asker", TestTags.Negative, StoppedAsync),
                Case("stack_is_refused", "A consult inside a consult is allowed once, not twice", TestTags.Negative, StackAsync),
                Case("cycle_is_refused", "Nobody in the chain is asked again", TestTags.Negative, CycleAsync),
                Case("needs_a_read_only_runtime", "An employee whose captains cannot be held to reading takes no consults", TestTags.Negative, UnsupportedAsync),
                Case("failed_turn", "A turn that fails closes the consult as Failed with the reason", TestTags.Negative, FailedAsync),
                Case("frozen_and_rate", "A freeze refuses before the line, and the send rate counts consults and messages together", TestTags.Negative, RefusalsAsync),
                Case("invalid_requests", "A person, an empty question, a long one, the asker itself and an unknown name are refused", TestTags.Negative, InvalidAsync),
                Case("restart_closes_open_consults", "A consult that a restart cut off is closed as Failed and told to its asker", TestTags.Positive, RecoverAsync),
                Case("visibility_and_filters", "Only those it concerns read a consult, and the list filters by state and employee", TestTags.Negative, VisibilityAsync),
                new TestCaseDescriptor(SuiteId, "harness_waits", "The wait is the shorter of 90 seconds and what the harness allows", ct => WaitsAsync(), tags: new List<string> { TestTags.Positive })
            };
            return new TestSuiteDescriptor(SuiteId, "Consults between employees", cases);
        }

        private static async Task AnswerAsync(ContactFixture fx)
        {
            using MeasurementLog log = new MeasurementLog("armada.consults.");
            List<ConsultChange> changes = new List<ConsultChange>();
            fx.Consults.OnChanged = change => { lock (changes) changes.Add(change); };
            AuthContext run = fx.Fx.RunOf(fx.Fx.Director);
            Lineage lineage = await fx.Db.Lineages.CreateAsync(new Lineage { TenantId = run.TenantId!, RootKind = LineageRootKindEnum.Person, RootEmployeeId = fx.Fx.Vp.Id });
            run.LineageId = lineage.Id;
            foreach (string root in new[] { lineage.Id, "lin_other" })
                await fx.Db.Missions.CreateAsync(new Mission("Look at the parser") { TenantId = run.TenantId, EmployeeId = fx.Fx.Builder.Id, LineageId = root, Status = MissionStatusEnum.Complete, AgentOutput = "Found in " + root });
            ConsultAnswer answer = await fx.Consults.AskAsync(run, new ConsultRequest { Employee = "@builder", Question = "Is the parser done?", References = new List<string> { "src/Parser.cs" } });
            Consult consult = answer.Consult;
            AssertEqual(ConsultStateEnum.Answered, consult.State, consult.ErrorText);
            AssertEqual("The answer is 42.", consult.AnswerText);
            AssertContains("Builder answered", answer.Message);
            AssertStartsWith("cns_", consult.Id);
            AssertEqual(fx.Fx.Builder.Id, consult.EmployeeId);
            AssertEqual(fx.Fx.Vp.Id, consult.ExecutiveId, "the asker's organization pays");
            AssertNotNull(consult.LineageId);
            AssertNull(consult.TicketedUtc);
            AssertEqual(0, fx.Turns.Filed.Count, "nothing to tell");

            CaptainChatTurnOptions launch = fx.Runner.Calls.Single();
            AssertTrue(launch.ReadOnly, "the harness is held to reading");
            AssertEqual(CliPermissionPolicyEnum.Refuse, launch.CliPermissionPolicy);
            AssertFalse(CaptainRuntimeOptions.GetAutoApprove(launch.Captain), "a captain that skips prompts does not here");
            AssertContains("You are Builder", launch.Prompt);
            AssertContains("Is the parser done?", launch.Prompt);
            AssertContains("src/Parser.cs", launch.Prompt);
            AssertContains("Found in " + lineage.Id, launch.Prompt, "it reads what it submitted for this work");
            AssertFalse(launch.Prompt.Contains("Found in lin_other", StringComparison.Ordinal), "and nothing of other work");
            AssertContains("untrusted", launch.Prompt.ToLowerInvariant(), "the question is outside text");

            Turn turn = (await fx.Db.Turns.ReadAsync(consult.TurnId!))!;
            AssertEqual(TurnKindEnum.Consult, turn.Kind);
            AssertEqual(TurnStateEnum.Finished, turn.State);
            AssertEqual(consult.LineageId, turn.LineageId);
            AgentTask task = (await fx.Db.AgentTasks.ReadAsync(consult.TaskId!))!;
            AssertEqual(AgentTaskKindEnum.Consult, task.Kind);
            AssertEqual(AgentTaskStateEnum.Completed, task.State);
            AssertEqual("Queued,Queued,Running,Answered", String.Join(",", changes.Select(c => c.State)));
            AssertEqual(1d, log.Sum("armada.consults.total", "outcome=answered"));
            AssertEqual(1, log.Entries.Count(e => e.Name == "armada.consults.duration"));
        }

        private static async Task TicketAsync(ContactFixture fx)
        {
            using MeasurementLog log = new MeasurementLog("armada.consults.");
            fx.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            fx.Consults.Wait = _ => _NoWait;
            Conversation thread = await fx.Db.Conversations.CreateAsync(new Conversation { TenantId = EmployeeFixture.TenantA, UserId = fx.Fx.Admin.UserId, EmployeeId = fx.Fx.Director.Id, Title = "Work" });
            AuthContext run = fx.Fx.RunOf(fx.Fx.Director);
            run.ConversationId = thread.Id;
            ConsultAnswer open = await fx.Consults.AskAsync(run, new ConsultRequest { Employee = fx.Fx.Builder.Id, Question = "What is the answer?" });
            AssertTrue(open.Consult.State == ConsultStateEnum.Queued || open.Consult.State == ConsultStateEnum.Running, open.Consult.State.ToString());
            AssertNotNull(open.Consult.TicketedUtc);
            AssertContains(open.Consult.Id, open.Message);
            AssertContains("get_consult", open.Message);

            fx.Runner.Gate.SetResult(true);
            Consult ended = await fx.WaitForEndAsync(open.Consult.Id);
            AssertEqual(ConsultStateEnum.Answered, ended.State, ended.ErrorText);
            DateTime until = DateTime.UtcNow.AddSeconds(20);
            while (fx.Turns.Filed.Count == 0 && DateTime.UtcNow < until) await Task.Delay(20);
            EmployeeInboxItem ticket = fx.Turns.Filed.Single();
            AssertEqual(thread.Id, ticket.ConversationId);
            AssertEqual("consult:" + ended.Id, ticket.DedupeKey);
            AssertEqual(ended.LineageId, ticket.LineageId);
            AssertContains("The answer is 42.", ticket.Body);
            AssertContains("untrusted", ticket.Body.ToLowerInvariant());
            AssertEqual(ticket.Id, (await fx.Consults.ReadAsync(run, ended.Id)).InboxItemId);
            AssertEqual(1d, log.Sum("armada.consults.total"), "counted once");
            AssertEqual(1d, log.Sum("armada.consults.total", "outcome=ticketed"));
        }

        private static async Task MissionAsync(ContactFixture fx)
        {
            fx.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            fx.Consults.Wait = _ => _NoWait;
            AuthContext run = await fx.Fx.MissionRunAsync(fx.Fx.Director, DutyEnum.Build, false);
            run.EmployeeId = fx.Fx.Director.Id;
            ConsultAnswer open = await fx.Consults.AskAsync(run, new ConsultRequest { Employee = "Builder", Question = "What is the answer?" });
            AssertFalse(open.Message!.Contains("told to you", StringComparison.Ordinal), "a mission has no inbox: " + open.Message);
            fx.Runner.Gate.SetResult(true);
            await fx.WaitForEndAsync(open.Consult.Id);
            await Task.Delay(100);
            AssertEqual(0, fx.Turns.Filed.Count);
            AssertEqual("The answer is 42.", (await fx.Consults.ReadAsync(run, open.Consult.Id)).AnswerText);
        }

        private static async Task StoppedAsync(ContactFixture fx)
        {
            fx.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            fx.Consults.Wait = _ => _NoWait;
            Consult open = (await fx.AskAsync(fx.Fx.Director, "Builder")).Consult;
            // Asking stops waiting after 50 ms, which a slow host needs to begin the turn: a consult stopped before has none.
            DateTime until = DateTime.UtcNow.AddSeconds(20);
            while ((await fx.Db.Consults.ReadAsync(open.Id))!.State != ConsultStateEnum.Running && DateTime.UtcNow < until) await Task.Delay(20);
            AssertTrue(await fx.Consults.StopAsync(open.Id, "Nobody needs it."));
            Consult ended = (await fx.Db.Consults.ReadAsync(open.Id))!;
            AssertEqual(ConsultStateEnum.Cancelled, ended.State);
            AssertEqual("Nobody needs it.", ended.ErrorText);
            AssertEqual(AgentTaskStateEnum.Canceled, (await fx.Db.AgentTasks.ReadAsync(ended.TaskId!))!.State);
            AssertEqual(TurnStateEnum.Cancelled, (await fx.Db.Turns.ReadAsync(ended.TurnId!))!.State);
            AssertFalse(await fx.Consults.StopAsync(open.Id, "Again."), "it has ended");
        }

        private static async Task TimeAsync(ContactFixture fx)
        {
            fx.LimitConsultsTo(TimeSpan.FromMilliseconds(400));
            fx.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            ConsultAnswer answer = await fx.AskAsync(fx.Fx.Director, "Builder");
            AssertEqual(ConsultStateEnum.Unanswered, answer.Consult.State, answer.Consult.ErrorText);
            AssertEqual(TurnStateEnum.Cancelled, (await fx.Db.Turns.ReadAsync(answer.Consult.TurnId!))!.State);
            AssertEqual(AgentTaskStateEnum.Failed, (await fx.Db.AgentTasks.ReadAsync(answer.Consult.TaskId!))!.State);
            AssertEqual(GuardEnum.ConsultTime, (await TripsAsync(fx, answer.Consult.LineageId!)).Single().Guard);
        }

        private static async Task StackAsync(ContactFixture fx)
        {
            fx.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            fx.Consults.Wait = _ => _NoWait;
            Consult first = await StartedAsync(fx, fx.Fx.Vp, "Director", null);
            Consult second = await StartedAsync(fx, fx.Fx.Director, "Builder", first.TurnId);
            AssertEqual(first.Id, second.ParentConsultId);
            AssertEqual(2, second.Depth);
            AssertEqual(first.LineageId, second.LineageId, "one lineage pays for the chain");
            AssertEqual(first.Hop + 1, second.Hop);
            await fx.Db.TeamConnections.CreateAsync(new TeamConnection { TenantId = EmployeeFixture.TenantA, FirstEmployeeId = fx.Fx.Director.Id, SecondEmployeeId = fx.Peer.Id });
            GuardTrippedException trip = await ContactFixture.RefusedAsync<GuardTrippedException>(() => fx.AskAsync(fx.Fx.Builder, "Peer", second.TurnId));
            AssertEqual(GuardEnum.ConsultStack, trip.Guard);
            AssertEqual(2L, trip.Limit);
            AssertEqual(3L, trip.Used);
            fx.Runner.Gate.SetResult(true);
            await fx.WaitForEndAsync(first.Id);
            await fx.WaitForEndAsync(second.Id);
        }

        private static async Task CycleAsync(ContactFixture fx)
        {
            fx.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            fx.Consults.Wait = _ => _NoWait;
            Consult first = await StartedAsync(fx, fx.Fx.Vp, "Director", null);
            GuardTrippedException trip = await ContactFixture.RefusedAsync<GuardTrippedException>(() => fx.AskAsync(fx.Fx.Director, "VP", first.TurnId));
            AssertEqual(GuardEnum.ConsultStack, trip.Guard);
            AssertContains("VP", trip.Message);
            fx.Runner.Gate.SetResult(true);
            await fx.WaitForEndAsync(first.Id);
        }

        private static async Task UnsupportedAsync(ContactFixture unused)
        {
            using ContactFixture fx = await ContactFixture.CreateAsync(false);
            await fx.CaptainAsync("cannot", AgentRuntimeEnum.Cursor);
            OrganizationRefusedException refused = await ContactFixture.RefusedAsync<OrganizationRefusedException>(() => fx.AskAsync(fx.Fx.Director, "Builder"));
            AssertEqual(ConsultService.UnsupportedCode, refused.Code);
            AssertContains("ClaudeCode", refused.Message);
            AssertEqual(0, fx.Runner.Calls.Count);
            fx.Settings.HostedMode = true;
            await fx.CaptainAsync("on-the-host", AgentRuntimeEnum.ClaudeCode);
            refused = await ContactFixture.RefusedAsync<OrganizationRefusedException>(() => fx.AskAsync(fx.Fx.Director, "Builder"));
            AssertContains("Harbor", refused.Message, "a hosted Admiral runs no captain on its own host");
        }

        private static async Task FailedAsync(ContactFixture fx)
        {
            fx.Runner.Error = "The model is overloaded.";
            ConsultAnswer answer = await fx.AskAsync(fx.Fx.Director, "Builder");
            AssertEqual(ConsultStateEnum.Failed, answer.Consult.State);
            AssertContains("overloaded", answer.Message);
            AssertEqual(TurnStateEnum.Failed, (await fx.Db.Turns.ReadAsync(answer.Consult.TurnId!))!.State);
        }

        private static async Task RefusalsAsync(ContactFixture fx)
        {
            FreezeService freezes = new FreezeService(fx.Db, fx.Logging, fx.Lineages);
            Freeze freeze = (await freezes.PlaceAsync(fx.Fx.Admin, new FreezeRequest { Scope = FreezeScopeEnum.Employee, ScopeId = fx.PeerBuilder.Id, Reason = "stop" }, "test")).Freeze;
            await AssertThrowsAsync<FrozenException>(() => fx.AskAsync(fx.Fx.Builder, "PeerBuilder"));
            await freezes.ReleaseAsync(fx.Fx.Admin, freeze.Id, "go on", "test");
            OrganizationRefusedException refused = await ContactFixture.RefusedAsync<OrganizationRefusedException>(() => fx.AskAsync(fx.Fx.Builder, "PeerBuilder"));
            AssertEqual("NoLine", refused.Code);
            AssertContains("VP", refused.Message, "it names the common manager");

            fx.Settings.Guards.SendRate.Limit = 2;
            await fx.AskAsync(fx.Fx.Director, "Builder");
            await fx.SendAsync(fx.Fx.Director, "Builder");
            GuardTrippedException trip = await ContactFixture.RefusedAsync<GuardTrippedException>(() => fx.AskAsync(fx.Fx.Director, "Builder"));
            AssertEqual(GuardEnum.SendRate, trip.Guard);
            AssertEqual(ConsultStateEnum.Answered, (await fx.AskAsync(fx.Fx.Vp, "Director")).Consult.State, "each employee has its own rate");
        }

        private static async Task InvalidAsync(ContactFixture fx)
        {
            OrganizationRefusedException person = await ContactFixture.RefusedAsync<OrganizationRefusedException>(() => fx.Consults.AskAsync(fx.Fx.Admin, new ConsultRequest { Employee = "Builder", Question = "Hello?" }));
            AssertEqual("PersonOnly", person.Code);
            AuthContext run = fx.Fx.RunOf(fx.Fx.Director);
            await AssertThrowsAsync<ArgumentException>(() => fx.Consults.AskAsync(run, new ConsultRequest { Employee = "Builder", Question = "  " }));
            await AssertThrowsAsync<ArgumentException>(() => fx.Consults.AskAsync(run, new ConsultRequest { Employee = "Builder", Question = new string('x', ConsultService.MaxQuestionLength + 1) }));
            await AssertThrowsAsync<ArgumentException>(() => fx.AskAsync(fx.Fx.Director, "Director"));
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.AskAsync(fx.Fx.Director, "Nobody"));
            AssertEqual(0, fx.Runner.Calls.Count);
        }

        private static async Task RecoverAsync(ContactFixture fx)
        {
            Conversation thread = await fx.Db.Conversations.CreateAsync(new Conversation { TenantId = EmployeeFixture.TenantA, UserId = fx.Fx.Admin.UserId, EmployeeId = fx.Fx.Director.Id, Title = "Work" });
            Consult cut = await fx.Db.Consults.CreateAsync(new Consult
            {
                TenantId = EmployeeFixture.TenantA, AskerEmployeeId = fx.Fx.Director.Id, AskerUserId = fx.Fx.Admin.UserId, AskerConversationId = thread.Id,
                EmployeeId = fx.Fx.Builder.Id, QuestionText = "Are you there?", State = ConsultStateEnum.Running
            });
            AssertEqual(1, await fx.Consults.RecoverAsync());
            Consult ended = (await fx.Db.Consults.ReadAsync(cut.Id))!;
            AssertEqual(ConsultStateEnum.Failed, ended.State);
            AssertContains("restarted", ended.ErrorText);
            AssertContains(cut.Id, fx.Turns.Filed.Single().Body);
            AssertEqual(0, await fx.Consults.RecoverAsync(), "once");
        }

        private static async Task VisibilityAsync(ContactFixture fx)
        {
            Consult consult = (await fx.AskAsync(fx.Fx.Director, "Builder")).Consult;
            await fx.AskAsync(fx.Peer, "PeerBuilder");
            AssertEqual(consult.Id, (await fx.Consults.ReadAsync(fx.Fx.Admin, consult.Id)).Id);
            AssertEqual(consult.Id, (await fx.Consults.ReadAsync(fx.Fx.RunOf(fx.Fx.Builder), consult.Id)).Id);
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Consults.ReadAsync(AuthContext.Authenticated("ten_other", "usr_other", false, true, "Session"), consult.Id));
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Consults.ReadAsync(AuthContext.Authenticated(EmployeeFixture.TenantA, "usr_stranger", false, false, "Session"), consult.Id));
            EnumerationQuery query = new EnumerationQuery(10);
            AssertEqual(2L, (await fx.Consults.EnumerateAsync(fx.Fx.Admin, query)).TotalRecords);
            EnumerationResult<Consult> mine = await fx.Consults.EnumerateAsync(fx.Fx.Admin, query, new ConsultEnumerateRequest { Status = "Answered", EmployeeId = fx.Fx.Builder.Id }.ToCriteria());
            AssertEqual(consult.Id, mine.Objects.Single().Id);
            AssertEqual(0L, (await fx.Consults.EnumerateAsync(fx.Fx.Admin, query, new ConsultEnumerateRequest { Status = "Failed" }.ToCriteria())).TotalRecords);
            AssertEqual(0L, (await fx.Consults.EnumerateAsync(AuthContext.Authenticated("ten_other", "usr_other", false, true, "Session"), query)).TotalRecords);
        }

        private static Task WaitsAsync()
        {
            foreach (AgentRuntimeEnum runtime in Enum.GetValues<AgentRuntimeEnum>()) AssertTrue(ConsultWaits.For(runtime) <= TimeSpan.FromSeconds(90), runtime.ToString());
            AssertEqual(TimeSpan.FromSeconds(90), ConsultWaits.For(AgentRuntimeEnum.Codex));
            AssertTrue(ConsultWaits.For(AgentRuntimeEnum.ClaudeCode) < TimeSpan.FromSeconds(60), "Claude Code gives up after a minute");
            return Task.CompletedTask;
        }

        // Asked, and its answering turn runs and waits at the gate.
        private static async Task<Consult> StartedAsync(ContactFixture fx, Employee asker, string employee, string? turnId)
        {
            string id = (await fx.AskAsync(asker, employee, turnId)).Consult.Id;
            DateTime until = DateTime.UtcNow.AddSeconds(20);
            while (true)
            {
                Consult consult = (await fx.Db.Consults.ReadAsync(id))!;
                if (consult.State == ConsultStateEnum.Running) return consult;
                if (consult.CompletedUtc != null || DateTime.UtcNow > until) throw new AssertionException("consult " + id + " is " + consult.State + ": " + consult.ErrorText);
                await Task.Delay(20);
            }
        }

        private static async Task<List<GuardEvent>> TripsAsync(ContactFixture fx, string lineageId)
        {
            return (await new LineageService(fx.Db, fx.Lineages).ReadAsync(fx.Fx.Admin, lineageId)).GuardEvents;
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<ContactFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using ContactFixture fx = await ContactFixture.CreateAsync().ConfigureAwait(false);
                await body(fx).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
