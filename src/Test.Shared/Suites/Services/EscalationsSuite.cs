namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Escalations (AG-7.7): up the tree, the service time, a repeated question, a level skipped, and nobody answering for a
    /// person.
    /// </summary>
    public sealed class EscalationsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Escalations";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Escalations (AG-7.7)", new List<TestCaseDescriptor>
            {
                Case("answered_by_manager", "A question goes to the manager, whose answer reaches the one who asked", TestTags.Positive, AnsweredAsync),
                Case("passed_up_to_a_person", "A manager that cannot answer passes it up, at last to a person, and its history says so", TestTags.Positive, PassedUpAsync),
                Case("service_time", "A manager that does not answer in time loses it to the next level; a person never does", TestTags.Positive, ServiceTimeAsync),
                Case("manager_gone", "A manager that takes no work any more loses it at once", TestTags.Negative, ManagerGoneAsync),
                Case("repeat_and_skip", "The same question while one is open is that one; after an answer it goes back, then skips a level", TestTags.Positive, RepeatAsync),
                Case("nobody_answers_for_a_person", "Only the holder answers: not the one who asked, not a run or a token for a person", TestTags.Negative, HolderOnlyAsync),
                Case("checks", "Options need a recommendation, a choice needs two, and an answer something in it", TestTags.Negative, ChecksAsync),
                Case("language", "A question for a person is written in the person's language", TestTags.Negative, LanguageAsync),
                Case("visibility", "A run sees what it raised or holds; a person what their organization raised", TestTags.Positive, VisibilityAsync),
                Case("blocking_mission", "A blocking question ends the run with its work kept, and the answer starts it again with a note", TestTags.Positive, BlockingAsync),
                Case("mission_gone", "The question of a cancelled mission is cancelled", TestTags.Negative, MissionGoneAsync),
                Case("frozen_manager", "A manager held by a freeze of itself, its team, a lineage or the tenant answers nothing and decides nothing; a person still does", TestTags.Negative, FrozenAsync),
                Case("no_turns", "Without a manager that runs turns the question goes to a person", TestTags.Positive, NoTurnsAsync)
            });
        }

        private static EscalateRequest Choice(string question = "Which port?", bool blocking = false)
        {
            return new EscalateRequest
            {
                Question = question, Context = "Both are free.", Recommendation = 2, Blocking = blocking,
                Options = new List<EscalationOption> { new EscalationOption { Label = "8080" }, new EscalationOption { Label = "9090", Detail = "leaves 8080 to the proxy" } }
            };
        }

        private static async Task AnsweredAsync(EscalationRig rig)
        {
            Escalation raised = await rig.Escalations.RaiseAsync(rig.Fx.RunOf(rig.Fx.Builder), Choice());
            AssertStartsWith("esc_", raised.Id);
            AssertEqual(rig.Fx.Director.Id, raised.HolderEmployeeId);
            AssertEqual(EscalationLevelEnum.Manager, raised.Level);
            AssertEqual(rig.Fx.Vp.Id, raised.ExecutiveId);
            EmployeeInboxItem note = rig.Turns.Filed.Single();
            AssertContains("A question in your reply reaches nobody", note.Body, "a manager that asks the owner in its reply would hold the question");
            AssertEqual(rig.Fx.Director.Id, note.EmployeeId);
            AssertContains("2. 9090: leaves 8080 to the proxy (recommended)", note.Body);
            AssertContains(raised.Id, note.Body);

            Escalation answered = await rig.Escalations.AnswerAsync(rig.Fx.RunOf(rig.Fx.Director), raised.Id, new EscalationAnswerRequest { Option = 2, Answer = "Tell the proxy team." });
            AssertEqual(EscalationStateEnum.Answered, answered.State);
            AssertEqual(rig.Fx.Director.Id, answered.AnsweredByEmployeeId);
            AssertNull(answered.AnsweredByUserId);
            EmployeeInboxItem back = rig.Turns.Filed.Last();
            AssertEqual(rig.Fx.Builder.Id, back.EmployeeId, "the answer goes down");
            AssertContains("Option 2, 9090. Tell the proxy team.", back.Body);
            EscalationDetail detail = await rig.Escalations.ReadAsync(rig.Fx.Admin, raised.Id);
            AssertEqual("Raised,Answered", String.Join(",", detail.Steps.Select(s => s.Step)));
            AssertEqual(2, rig.Changes.Count);
            AssertEqual(0, rig.Reached.Count, "no person was asked");
            await AssertThrowsAsync<InvalidOperationException>(() => rig.Escalations.AnswerAsync(rig.Fx.RunOf(rig.Fx.Director), raised.Id, new EscalationAnswerRequest { Option = 1 }));
        }

        private static async Task PassedUpAsync(EscalationRig rig)
        {
            Escalation raised = await rig.Escalations.RaiseAsync(rig.Fx.RunOf(rig.Fx.Builder), Choice());
            await AssertThrowsAsync<ArgumentException>(() => rig.Escalations.PassUpAsync(rig.Fx.RunOf(rig.Fx.Director), raised.Id, new EscalationPassUpRequest()));
            Escalation executive = await rig.Escalations.PassUpAsync(rig.Fx.RunOf(rig.Fx.Director), raised.Id, new EscalationPassUpRequest { Reason = "Not mine to decide", Question = "Which port for the gateway?" });
            AssertEqual(rig.Fx.Vp.Id, executive.HolderEmployeeId);
            AssertEqual(EscalationLevelEnum.Executive, executive.Level);
            AssertEqual("Which port for the gateway?", executive.Question);
            AssertContains("Not mine to decide", rig.Turns.Filed.Last().Body);
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Escalations.AnswerAsync(rig.Fx.RunOf(rig.Fx.Builder), raised.Id, new EscalationAnswerRequest { Option = 1 }));
            Escalation person = await rig.Escalations.PassUpAsync(rig.Fx.RunOf(rig.Fx.Vp), raised.Id, new EscalationPassUpRequest { Reason = "Costs money" });
            AssertNull(person.HolderEmployeeId);
            AssertEqual(EscalationLevelEnum.Person, person.Level);
            AssertEqual(raised.Id, rig.Reached.Single().Id, "the person is told once");
            await AssertThrowsAsync<InvalidOperationException>(() => rig.Escalations.PassUpAsync(rig.Fx.Admin, raised.Id, new EscalationPassUpRequest { Reason = "no" }));
            await rig.Escalations.AnswerAsync(rig.Fx.Admin, raised.Id, new EscalationAnswerRequest { Answer = "8080" });
            EscalationDetail detail = await rig.Escalations.ReadAsync(rig.Fx.Admin, raised.Id);
            AssertEqual("Raised,PassedUp,PassedUp,Answered", String.Join(",", detail.Steps.Select(s => s.Step)));
            AssertEqual(rig.Fx.Admin.UserId, detail.Escalation.AnsweredByUserId);
        }

        private static async Task ServiceTimeAsync(EscalationRig rig)
        {
            Escalation raised = await rig.Escalations.RaiseAsync(rig.Fx.RunOf(rig.Fx.Builder), Choice());
            rig.Now = rig.Now.AddMinutes(29);
            AssertEqual(0, await rig.Escalations.SweepAsync());
            rig.Now = rig.Now.AddMinutes(1);
            AssertEqual(1, await rig.Escalations.SweepAsync());
            AssertEqual(rig.Fx.Vp.Id, (await rig.Db.Escalations.ReadAsync(raised.Id))!.HolderEmployeeId);
            AssertEqual(0, await rig.Escalations.SweepAsync(), "the next level has its own 30 minutes");
            rig.Now = rig.Now.AddMinutes(30);
            AssertEqual(1, await rig.Escalations.SweepAsync());
            AssertNull((await rig.Db.Escalations.ReadAsync(raised.Id))!.HolderEmployeeId);
            rig.Now = rig.Now.AddDays(30);
            AssertEqual(0, await rig.Escalations.SweepAsync(), "a person is never timed out");
            Escalation waiting = (await rig.Db.Escalations.ReadAsync(raised.Id))!;
            AssertEqual(EscalationStateEnum.Open, waiting.State);
            AssertEqual(1, rig.Reached.Count);
            AssertEqual("Raised,TimedOut,TimedOut", String.Join(",", (await rig.Escalations.ReadAsync(rig.Fx.Admin, raised.Id)).Steps.Select(s => s.Step)));
        }

        private static async Task ManagerGoneAsync(EscalationRig rig)
        {
            Escalation raised = await rig.Escalations.RaiseAsync(rig.Fx.RunOf(rig.Fx.Builder), Choice());
            Employee director = (await rig.Db.Employees.ReadAsync(rig.Fx.Director.Id))!;
            director.Status = EmployeeStatusEnum.Frozen;
            await rig.Db.Employees.UpdateAsync(director, null, null);
            AssertEqual(1, await rig.Escalations.SweepAsync());
            AssertEqual(rig.Fx.Vp.Id, (await rig.Db.Escalations.ReadAsync(raised.Id))!.HolderEmployeeId);
        }

        private static async Task RepeatAsync(EscalationRig rig)
        {
            AuthContext builder = rig.Fx.RunOf(rig.Fx.Builder);
            Escalation first = await rig.Escalations.RaiseAsync(builder, Choice());
            AssertEqual(first.Id, (await rig.Escalations.RaiseAsync(builder, Choice("which  PORT"))).Id, "the same words");
            AssertEqual(1, rig.Turns.Filed.Count);
            await rig.Escalations.AnswerAsync(rig.Fx.RunOf(rig.Fx.Director), first.Id, new EscalationAnswerRequest { Option = 1 });
            rig.Now = rig.Now.AddMinutes(1);
            Escalation second = await rig.Escalations.RaiseAsync(builder, Choice());
            AssertNotEqual(first.Id, second.Id);
            AssertEqual(rig.Fx.Director.Id, second.HolderEmployeeId, "to the one who answered");
            await rig.Escalations.AnswerAsync(rig.Fx.RunOf(rig.Fx.Director), second.Id, new EscalationAnswerRequest { Option = 1 });
            rig.Now = rig.Now.AddMinutes(1);
            Escalation third = await rig.Escalations.RaiseAsync(builder, Choice());
            AssertEqual(rig.Fx.Vp.Id, third.HolderEmployeeId, "over the manager's head");
            AssertEqual(EscalationStepEnum.SkippedLevel, (await rig.Escalations.ReadAsync(rig.Fx.Admin, third.Id)).Steps.Single().Step);
        }

        private static async Task HolderOnlyAsync(EscalationRig rig)
        {
            Escalation raised = await rig.Escalations.RaiseAsync(rig.Fx.RunOf(rig.Fx.Vp), Choice());
            AssertNull(raised.HolderEmployeeId, "nobody is above the root");
            EscalationAnswerRequest answer = new EscalationAnswerRequest { Option = 1 };
            await AssertThrowsAsync<PersonOnlyException>(() => rig.Escalations.AnswerAsync(rig.Fx.RunOf(rig.Fx.Vp), raised.Id, answer));
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Escalations.AnswerAsync(rig.Fx.RunOf(rig.Fx.Builder), raised.Id, answer), "downward is not even visible");
            await AssertThrowsAsync<PersonOnlyException>(() => rig.Escalations.AnswerAsync(rig.Fx.AsToken(rig.Fx.Admin), raised.Id, answer));
            await AssertThrowsAsync<KeyNotFoundException>(() => rig.Escalations.AnswerAsync(AuthorityFixture.AsPerson(rig.Fx.Employees.OtherA), raised.Id, answer));
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Escalations.RaiseAsync(rig.Fx.Admin, Choice()));
            AssertEqual(EscalationStateEnum.Open, (await rig.Db.Escalations.ReadAsync(raised.Id))!.State);
            // Only these leave the check of who may to their service. Another one needs a test that a run that does not hold the record is refused.
            AssertEqual("answer_escalation,cancel_wake,decide_dispute,schedule_wake", String.Join(",", Armada.Core.Authorization.McpToolAuthorizationRegistry.GetDeclaredTools()
                .Where(t => Armada.Core.Authorization.McpToolAuthorizationRegistry.GetOrDefault(t).Audience == ToolAudienceEnum.Holder).OrderBy(t => t, StringComparer.Ordinal)));
            // The gate lets any run through to the service, whatever its duties: an office alone can hold a question.
            foreach (string tool in new[] { "escalate", "answer_escalation", "decide_dispute" })
                AssertTrue((await rig.Fx.Authority.EvaluateAsync(rig.Fx.RunOf(rig.Fx.Other), Armada.Core.Authorization.AuthorityAct.ForTool(tool, "{}"))).IsAllowed, tool + " reaches the service");
            Escalation held = await rig.Escalations.RaiseAsync(rig.Fx.RunOf(rig.Fx.Builder), Choice("Another question?"));
            await rig.Escalations.AnswerAsync(rig.Fx.Admin, held.Id, answer);
            AssertEqual(EscalationLevelEnum.Person, (await rig.Db.Escalations.ReadAsync(held.Id))!.Level, "a person may answer before the manager does");
        }

        private static async Task ChecksAsync(EscalationRig rig)
        {
            AuthContext builder = rig.Fx.RunOf(rig.Fx.Builder);
            EscalateRequest none = Choice();
            none.Recommendation = null;
            await AssertThrowsAsync<ArgumentException>(() => rig.Escalations.RaiseAsync(builder, none));
            EscalateRequest one = Choice();
            one.Options.RemoveAt(1);
            await AssertThrowsAsync<ArgumentException>(() => rig.Escalations.RaiseAsync(builder, one));
            EscalateRequest many = Choice();
            while (many.Options.Count < 7) many.Options.Add(new EscalationOption { Label = "x" });
            await AssertThrowsAsync<ArgumentException>(() => rig.Escalations.RaiseAsync(builder, many));
            await AssertThrowsAsync<ArgumentException>(() => rig.Escalations.RaiseAsync(builder, new EscalateRequest()));
            Escalation raised = await rig.Escalations.RaiseAsync(builder, Choice());
            AuthContext director = rig.Fx.RunOf(rig.Fx.Director);
            await AssertThrowsAsync<ArgumentException>(() => rig.Escalations.AnswerAsync(director, raised.Id, new EscalationAnswerRequest()));
            await AssertThrowsAsync<ArgumentException>(() => rig.Escalations.AnswerAsync(director, raised.Id, new EscalationAnswerRequest { Option = 3 }));
        }

        private static async Task LanguageAsync(EscalationRig rig)
        {
            UserMaster person = await rig.Db.Users.CreateAsync(new UserMaster { TenantId = EmployeeFixture.TenantA, Email = "leser@example.com", Locale = "de" });
            AuthContext vp = rig.Fx.RunOf(rig.Fx.Vp);
            vp.UserId = person.Id;
            string message = "";
            try { await rig.Escalations.RaiseAsync(vp, Choice()); }
            catch (ArgumentException ex) { message = ex.Message; }
            AssertContains("German", message);
            AssertContains("language de", message);
            EscalateRequest german = Choice("Welcher Port?");
            german.Language = "de-DE";
            AssertEqual("de", (await rig.Escalations.RaiseAsync(vp, german)).Language);
            AuthContext builder = rig.Fx.RunOf(rig.Fx.Builder);
            builder.UserId = person.Id;
            AssertNotNull((await rig.Escalations.RaiseAsync(builder, Choice())).HolderEmployeeId, "a manager reads English");
        }

        private static async Task VisibilityAsync(EscalationRig rig)
        {
            Escalation raised = await rig.Escalations.RaiseAsync(rig.Fx.RunOf(rig.Fx.Builder), Choice());
            AssertEqual(1L, (await rig.Escalations.EnumerateAsync(rig.Fx.Admin, new EnumerationQuery())).TotalRecords);
            AssertEqual(1L, (await rig.Escalations.EnumerateAsync(rig.Fx.RunOf(rig.Fx.Director), new EnumerationQuery())).TotalRecords);
            AssertEqual(0L, (await rig.Escalations.EnumerateAsync(rig.Fx.RunOf(rig.Fx.Other), new EnumerationQuery())).TotalRecords);
            AssertEqual(0L, (await rig.Escalations.EnumerateAsync(AuthorityFixture.AsPerson(rig.Fx.Employees.OtherA), new EnumerationQuery())).TotalRecords);
            EscalationEnumerateRequest query = new EscalationEnumerateRequest { Status = "Open", Level = EscalationLevelEnum.Person };
            AssertEqual(0L, (await rig.Escalations.EnumerateAsync(rig.Fx.Admin, query, query.ToCriteria())).TotalRecords);

            // The owner of the executive and an approver of its office see it without being administrators.
            AuthContext member = AuthorityFixture.AsPerson(rig.Fx.Employees.UserA);
            await rig.Db.OfficeMembers.SetAsync(new OfficeMember { TenantId = EmployeeFixture.TenantA, EmployeeId = rig.Fx.Vp.Id, UserId = member.UserId!, CanApprove = false });
            AssertEqual(1L, (await rig.Escalations.EnumerateAsync(member, new EnumerationQuery())).TotalRecords);
            AssertEqual(0L, (await rig.Escalations.EnumerateAsync(member, new EnumerationQuery(), new EscalationCriteria { AnswerableOnly = true })).TotalRecords);
            await AssertThrowsAsync<UnauthorizedAccessException>(() => rig.Escalations.AnswerAsync(member, raised.Id, new EscalationAnswerRequest { Option = 1 }));
            await rig.Db.OfficeMembers.SetAsync(new OfficeMember { TenantId = EmployeeFixture.TenantA, EmployeeId = rig.Fx.Vp.Id, UserId = member.UserId!, CanApprove = true });
            AssertEqual(1L, (await rig.Escalations.EnumerateAsync(member, new EnumerationQuery(), new EscalationCriteria { AnswerableOnly = true })).TotalRecords);
            await rig.Escalations.AnswerAsync(member, raised.Id, new EscalationAnswerRequest { Option = 1 });
        }

        private static async Task BlockingAsync(EscalationRig rig)
        {
            AuthContext run = await rig.MissionAsync();
            Escalation raised = await rig.Escalations.RaiseAsync(run, Choice("Which port?", true));
            AssertTrue(await rig.UntilAsync(MissionStatusEnum.AwaitingAnswer), "the run ends");
            Mission waiting = (await rig.Db.Missions.ReadAsync(rig.Run.Mission.Id))!;
            AssertNull(waiting.CaptainId, "no seat");
            AssertNotNull(waiting.DockId, "the dock is kept for a while");
            AssertEqual(raised.Id, (await rig.Db.MissionWaits.ReadAsync(waiting.Id))!.ReferenceId);

            // The answer was stored while no Admiral ran.
            Escalation stored = (await rig.Db.Escalations.ReadAsync(raised.Id))!;
            stored.State = EscalationStateEnum.Answered;
            stored.AnswerOption = 2;
            stored.AnsweredByEmployeeId = rig.Fx.Director.Id;
            stored.AnsweredUtc = rig.Now;
            AssertTrue(await rig.Db.Escalations.TryUpdateAsync(stored, stored.HolderEmployeeId, new EscalationStep { Step = EscalationStepEnum.Answered }));
            rig.Restart();
            await rig.Escalations.SweepAsync();

            // The parking itself looks for an answer once more when it ends, so either of the two starts the mission. Only one does.
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => await rig.StatusAsync() == MissionStatusEnum.Pending && await rig.Db.MissionWaits.ReadAsync(waiting.Id) == null, 20000), "starts again");
            AssertEqual(0, await rig.Escalations.SweepAsync());
            Mission again = (await rig.Db.Missions.ReadAsync(waiting.Id))!;
            AssertEqual(MissionStatusEnum.Pending, again.Status);
            AssertNull(again.DockId, "the next run builds its own dock from the branch");
            AssertContains("9090", MissionNotes.Get(again, MissionNoteKindEnum.Resume) ?? "");
            AssertNull(await rig.Db.MissionWaits.ReadAsync(waiting.Id));
            AssertEqual(0, again.ModelTimeoutRecoveries + again.ProcessExitRecoveries + again.AdmiralRestartRecoveries + again.HostLostRecoveries + again.StallRecoveryAttempts, "nothing is spent");

            // Whoever reviews the work reads the answer too, and not only whoever asked.
            again.VoyageId = "vyg_answers";
            AssertNull(await UpstreamAnswersSection.BuildAsync(rig.Db, again), "it has its own note");
            Voyage voyage = await rig.Db.Voyages.CreateAsync(new Voyage("Answers") { Id = again.VoyageId, TenantId = again.TenantId });
            await rig.Db.Missions.UpdateAsync(again);
            Mission review = await rig.Db.Missions.CreateAsync(new Mission("Review", "Review it") { TenantId = again.TenantId, VoyageId = voyage.Id, Duty = DutyEnum.Judge, DependsOnMissionId = again.Id });
            string told = await UpstreamAnswersSection.BuildAsync(rig.Db, review) ?? "";
            AssertContains("Which port?", told);
            AssertContains("A manager answered (" + raised.Id + "): Option 2, 9090.", told);
        }

        private static async Task MissionGoneAsync(EscalationRig rig)
        {
            AuthContext run = await rig.MissionAsync();
            Escalation raised = await rig.Escalations.RaiseAsync(run, Choice("Which port?", true));
            AssertTrue(await rig.UntilAsync(MissionStatusEnum.AwaitingAnswer));
            Mission mission = (await rig.Db.Missions.ReadAsync(rig.Run.Mission.Id))!;
            AssertTrue(await rig.Run.Admiral.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.AwaitingAnswer }, MissionStatusEnum.Cancelled, null));
            AssertEqual(1, await rig.Escalations.SweepAsync());
            AssertEqual(EscalationStateEnum.Cancelled, (await rig.Db.Escalations.ReadAsync(raised.Id))!.State);
        }

        private static async Task NoTurnsAsync(EscalationRig rig)
        {
            foreach (Employee employee in new[] { rig.Fx.Vp, rig.Fx.Director })
            {
                Employee stored = (await rig.Db.Employees.ReadAsync(employee.Id))!;
                stored.Duties.Remove(DutyEnum.Manage);
                await rig.Db.Employees.UpdateAsync(stored, null, null);
            }

            AssertNull((await rig.Escalations.RaiseAsync(rig.Fx.RunOf(rig.Fx.Builder), Choice())).HolderEmployeeId);
            AssertEqual(1, rig.Reached.Count);
        }

        private static async Task FrozenAsync(EscalationRig rig)
        {
            Lineage lineage = new Lineage { TenantId = EmployeeFixture.TenantA, RootKind = LineageRootKindEnum.Schedule, RootEmployeeId = rig.Fx.Vp.Id };
            lineage.RootLineageId = lineage.Id;
            await rig.Db.Lineages.CreateAsync(lineage);
            AuthContext builder = rig.Fx.RunOf(rig.Fx.Builder);
            builder.LineageId = lineage.Id;
            Escalation raised = await rig.Escalations.RaiseAsync(builder, Choice());
            AssertEqual(rig.Fx.Director.Id, raised.HolderEmployeeId);
            Dispute dispute = await rig.Disputes.OpenAsync(new DisputeOpening
            {
                FindingId = "fnd_frozen", TenantId = EmployeeFixture.TenantA, UserId = rig.Fx.Admin.UserId, LineageId = lineage.Id, Subject = "No test",
                Author = new DisputePosition { EmployeeId = rig.Fx.Builder.Id, Text = "There is none." }, Addressee = new DisputePosition { EmployeeId = rig.Fx.Builder.Id, Text = "It is covered." }
            });
            AssertEqual(rig.Fx.Director.Id, dispute.HolderEmployeeId);

            // The token of a mission of 1.x reaches the tool without the check on run tokens, so the authority table has to refuse it.
            Mission turn = await rig.Db.Missions.CreateAsync(new Mission("Lead") { TenantId = EmployeeFixture.TenantA, UserId = rig.Fx.Admin.UserId, EmployeeId = rig.Fx.Director.Id, LineageId = lineage.Id });
            AuthContext manager = rig.Fx.RunOf(rig.Fx.Director);
            manager.LineageId = lineage.Id;
            AuthContext elsewhere = rig.Fx.RunOf(rig.Fx.Director);
            AuthContext old = AuthContext.Authenticated(EmployeeFixture.TenantA, rig.Fx.Admin.UserId!, false, false, "Session");
            old.MissionId = turn.Id;

            foreach (FreezeScopeEnum scope in new[] { FreezeScopeEnum.Employee, FreezeScopeEnum.Subtree, FreezeScopeEnum.Lineage, FreezeScopeEnum.Tenant })
            {
                string? scopeId = scope == FreezeScopeEnum.Employee ? rig.Fx.Director.Id : scope == FreezeScopeEnum.Subtree ? rig.Fx.Vp.Id : scope == FreezeScopeEnum.Lineage ? lineage.Id : null;
                Freeze freeze = await rig.Db.Freezes.CreateAsync(new Freeze { TenantId = EmployeeFixture.TenantA, Scope = scope, ScopeId = scopeId, Reason = "Stop", PlacedByUserId = rig.Fx.Admin.UserId });
                foreach (string tool in new[] { "answer_escalation", "decide_dispute" })
                {
                    foreach (AuthContext caller in new[] { manager, old })
                    {
                        AuthorityDecision held = await rig.Fx.Authority.EvaluateAsync(caller, AuthorityAct.ForTool(tool, "{}"));
                        AssertEqual(AuthorityReasonEnum.Frozen, held.Reason, tool + " under " + scope);
                        AssertEqual("Frozen", held.Code);
                    }

                    AssertTrue((await rig.Fx.Authority.EvaluateAsync(rig.Fx.Admin, AuthorityAct.ForTool(tool, "{}"))).IsAllowed, "a person under " + scope);
                }

                foreach (AuthContext caller in new[] { manager, elsewhere })
                {
                    await AssertThrowsAsync<FrozenException>(() => rig.Escalations.AnswerAsync(caller, raised.Id, new EscalationAnswerRequest { Option = 1 }));
                    await AssertThrowsAsync<FrozenException>(() => rig.Escalations.PassUpAsync(caller, raised.Id, new EscalationPassUpRequest { Reason = "Not mine" }));
                    foreach (DisputeDecisionEnum decision in new[] { DisputeDecisionEnum.Uphold, DisputeDecisionEnum.Escalate })
                        await AssertThrowsAsync<FrozenException>(() => rig.Disputes.DecideAsync(caller, dispute.Id, new DisputeDecisionRequest { Decision = decision, Reason = "It stands" }));
                }

                AssertEqual(rig.Fx.Director.Id, (await rig.Db.Escalations.ReadAsync(raised.Id))!.HolderEmployeeId, "nothing moved under " + scope);
                AssertEqual(DisputeStateEnum.Open, (await rig.Db.Disputes.ReadAsync(dispute.Id))!.State);
                AssertTrue(await rig.Db.Freezes.ReleaseAsync(freeze.Id, rig.Fx.Admin.UserId, "test", "Go on", DateTime.UtcNow));
                AssertTrue((await rig.Fx.Authority.EvaluateAsync(manager, AuthorityAct.ForTool("answer_escalation", "{}"))).IsAllowed, "after the release of " + scope);
            }

            await rig.Db.Freezes.CreateAsync(new Freeze { TenantId = EmployeeFixture.TenantA, Scope = FreezeScopeEnum.Tenant, Reason = "Stop", PlacedByUserId = rig.Fx.Admin.UserId });
            AssertEqual(EscalationStateEnum.Answered, (await rig.Escalations.AnswerAsync(rig.Fx.Admin, raised.Id, new EscalationAnswerRequest { Option = 1 })).State, "a person answers under a freeze");
            AssertEqual(DisputeStateEnum.Decided, (await rig.Disputes.DecideAsync(rig.Fx.Admin, dispute.Id, new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Uphold, Reason = "It stands" })).State);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<EscalationRig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using EscalationRig rig = await EscalationRig.CreateAsync().ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
