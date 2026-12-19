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
    using Armada.Core.Services.Hiring;
    using Armada.Core.Services.Organization;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The limits of an employee that hires and retunes, where one way in could have been wider than another: the captains a
    /// hire and a retune may name, what counts as a person's acceptance, the retune limits an authority carries with it, and the
    /// update, rollback and manifest that change a definition (AG-3.30).
    /// </summary>
    public sealed class OrganizationLimitsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.OrganizationLimits";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("retune_classes", "A retune of the routing and of the skills names its class, and an agent never retunes its manager", TestTags.Positive, RetuneClassesAsync),
                Case("named_successor", "Retiring with a named successor moves the reports to it and not to the manager", TestTags.Positive, NamedSuccessorAsync),
                Case("routing_needs_choose_captain", "A hire and a retune that name a captain need authority to choose that captain", TestTags.Negative, RoutingNeedsChooseCaptainAsync),
                Case("acceptance_follows_an_answer", "Only a person's message in the run's own conversation, after the agent answered there, is an acceptance, and the revision links it", TestTags.Negative, AcceptanceAsync),
                Case("retune_limits_travel", "Retune limits survive a starting point, a hire that passes them down, and a manifest", TestTags.Negative, RetuneLimitsTravelAsync),
                Case("update_is_no_way_round_retune", "A run changes a title with update_employee and a definition only with retune_employee", TestTags.Negative, UpdateAsync),
                Case("a_hire_is_no_retune", "An employee an agent hired today is retuned today: its hire counts against neither the interval nor the limit, and a message that started the turn makes a hire PersonDirected", TestTags.Positive, HireIsNoRetuneAsync),
                Case("rollback_by_a_run", "A run rolls back once, as itself; a lock and going back and forth stop it", TestTags.Negative, RollbackAsync),
                Case("manifest_by_a_run", "A run's manifest hires through the guards and records the hirer; a definition change and an uncovered hire become a request", TestTags.Negative, ManifestAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Limits of employees that hire and retune (AG-3.30)", cases);
        }

        private static async Task RetuneClassesAsync(HiringTestContext cx)
        {
            AuthorityFixture fx = cx.Fx;
            RetuneService retunes = new RetuneService(fx.Db, fx.Employees.Employees, cx.Settings) { Skills = new EmployeeSkillService(fx.Db) };
            Captain captain = await CaptainAsync(fx, "limits-captain");
            RetuneResult routed = await retunes.RetuneAsync(fx.Admin, fx.Builder.Id, new RetuneRequest { Routing = new RetuneRouting { DefaultCaptainId = captain.Id, StageBudgetMinutes = 45 } });
            AssertTrue(routed.Preview.Classes.SequenceEqual(new[] { RetuneClassEnum.Routing }), "routing: " + String.Join(",", routed.Preview.Classes));
            AssertEqual(captain.Id, routed.Revision!.Definition.DefaultCaptainId);
            AssertEqual(45, (await fx.Db.Employees.ReadAsync(fx.Builder.Id))!.StageBudgetMinutes);

            Skill skill = await new SkillService(fx.Db).CreateAsync(fx.Admin, new Skill { Name = "read-the-logs", Description = "How to read the logs.", Content = "Start at the end." });
            RetuneResult skilled = await retunes.RetuneAsync(fx.Admin, fx.Builder.Id, new RetuneRequest { SkillIds = new List<string> { skill.Id } });
            AssertTrue(skilled.Preview.Classes.SequenceEqual(new[] { RetuneClassEnum.Skills }), "skills: " + String.Join(",", skilled.Preview.Classes));
            AssertEqual(skill.Id, (await fx.Db.EmployeeSkills.ReadSkillIdsAsync(fx.Builder.Id)).Single());

            RetunePreview above = await retunes.PreviewAsync(RunOf(fx, fx.Director), fx.Vp.Id, new RetuneRequest { Instructions = "Do as I say.", Evidence = new List<string> { "msn_x" } });
            AssertEqual(RetuneEffectEnum.Refused, above.Effect);
            AssertTrue(above.Refusals.Any(r => r.Code == "Forbidden"), "never its manager: " + String.Join(" | ", above.Refusals.Select(r => r.Code)));
        }

        private static async Task NamedSuccessorAsync(HiringTestContext cx)
        {
            AuthorityFixture fx = cx.Fx;
            Employee deputy = await fx.Employees.HireAsync(fx.Admin, "Deputy", fx.Vp);
            TreeOperationService tree = new TreeOperationService(fx.Db, fx.Employees.Employees);
            TreeOperationResult result = await tree.RetireAsync(fx.Admin, fx.Director.Id, new RetireRequest { SuccessorId = deputy.Id, Reason = "Deputy takes over." });
            AssertEqual(fx.Builder.Id, result.ReportsMoved.Single());
            AssertEqual(deputy.Id, (await fx.Db.Employees.ReadAsync(fx.Builder.Id))!.ParentEmployeeId, "the named successor, not the VP");
        }

        private static async Task RoutingNeedsChooseCaptainAsync(HiringTestContext cx)
        {
            AuthorityFixture fx = cx.Fx;
            Captain allowed = await CaptainAsync(fx, "limits-allowed");
            Captain other = await CaptainAsync(fx, "limits-other");
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.Hire, null, new AuthorityScope(AuthorityScopeKindEnum.Duty, AuthorityScope.Any));
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.Retune, null, new AuthorityScope(AuthorityScopeKindEnum.Subtree, AuthorityScope.Any));
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.ChooseCaptain, null, new AuthorityScope(AuthorityScopeKindEnum.Captain, allowed.Id));

            AssertTrue((await HireOnAsync(fx, null)).IsAllowed, "naming no captain needs no more than Hire");
            AuthorityDecision hired = await HireOnAsync(fx, allowed.Id);
            AssertTrue(hired.IsAllowed, hired.Message);
            AuthorityDecision refused = await HireOnAsync(fx, other.Id);
            AssertFalse(refused.IsAllowed, "a captain outside its choice");
            AssertEqual(AuthorityKindEnum.ChooseCaptain, refused.MissingKind);
            AuthorityDecision matcher = await fx.EvaluateAsync(fx.Director, "hire_employee", JsonHelper.Serialize(new { name = "M", duties = new[] { "Build" }, captainPriorities = new[] { new { captainId = other.Id } } }));
            AssertEqual(AuthorityKindEnum.ChooseCaptain, matcher.MissingKind, "through a matcher");

            AuthorityDecision retuned = await fx.EvaluateAsync(fx.Director, "retune_employee", JsonHelper.Serialize(new { employeeId = fx.Builder.Id, routing = new { defaultCaptainId = allowed.Id } }));
            AssertTrue(retuned.IsAllowed, retuned.Message);
            foreach (object routing in new object[] { new { defaultCaptainId = other.Id }, new { captainPriorities = new[] { new { captainId = other.Id } } }, new { ladder = new[] { new { captainId = other.Id } } } })
            {
                AuthorityDecision decision = await fx.EvaluateAsync(fx.Director, "retune_employee", JsonHelper.Serialize(new { employeeId = fx.Builder.Id, routing }));
                AssertFalse(decision.IsAllowed, "a retune to another captain");
                AssertEqual(AuthorityKindEnum.ChooseCaptain, decision.MissingKind, JsonHelper.Serialize(routing));
            }
        }

        private static async Task AcceptanceAsync(HiringTestContext cx)
        {
            AuthorityFixture fx = cx.Fx;
            RetuneService retunes = new RetuneService(fx.Db, fx.Employees.Employees, cx.Settings);
            Conversation conversation = await fx.Db.Conversations.CreateAsync(new Conversation { TenantId = EmployeeFixture.TenantA, UserId = fx.Admin.UserId, EmployeeId = fx.Director.Id, Title = "Tune" });
            ConversationMessage asked = await MessageAsync(fx, conversation, ConversationMessageRoleEnum.User, "The builder skips tests.");
            AuthContext run = RunOf(fx, fx.Director);
            run.ConversationId = conversation.Id;
            AssertTrue(await NeedsEvidenceAsync(retunes, run, fx.Builder, asked.Id), "the opening message accepts no diff");
            await MessageAsync(fx, conversation, ConversationMessageRoleEnum.Assistant, "Here is the diff.");
            ConversationMessage accepted = await MessageAsync(fx, conversation, ConversationMessageRoleEnum.User, "Yes, do it.");
            AssertTrue(await NeedsEvidenceAsync(retunes, run, fx.Builder, asked.Id), "nor does it once the agent answered");
            AssertTrue(await NeedsEvidenceAsync(retunes, RunOf(fx, fx.Director), fx.Builder, accepted.Id), "a run outside the conversation cites nothing from it");
            RetuneResult result = await retunes.RetuneAsync(run, fx.Builder.Id, new RetuneRequest { Instructions = "Run the tests.", ConfirmationMessageId = accepted.Id });
            AssertEqual(EmployeeRevisionOriginEnum.PersonDirected, result.Revision!.Origin);
            AssertTrue(result.Revision.Evidence.Contains(accepted.Id), "the revision links the acceptance");
        }

        private static async Task RetuneLimitsTravelAsync(HiringTestContext cx)
        {
            AuthorityFixture fx = cx.Fx;
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Hire, null, new AuthorityScope(AuthorityScopeKindEnum.Duty, AuthorityScope.Any));
            await fx.GrantAsync(fx.Vp, AuthorityKindEnum.Retune, r => { r.Delegable = true; r.RetuneLimit = 3; r.RetunePeriodHours = 48; r.TrialRequired = true; }, new AuthorityScope(AuthorityScopeKindEnum.Subtree, AuthorityScope.Any));

            AuthorityResult<HireResult> hired = await cx.Hiring.HireAsync(RunOf(fx, fx.Vp), new HireRequest
            {
                Name = "Second director", Duties = new List<DutyEnum> { DutyEnum.Manage },
                Authority = new List<AuthorityGrantRequest> { new AuthorityGrantRequest { Kind = AuthorityKindEnum.Retune, RetuneLimit = 50, RetunePeriodHours = 1, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Subtree, AuthorityScope.Any) } } }
            });
            AssertEqual(EmployeeWriteStatusEnum.Ok, hired.Status, hired.Message);
            AuthorityItem passed = hired.Value!.Authority.Single();
            AssertLimits(passed.RetuneLimit, passed.RetunePeriodHours, passed.TrialRequired, "cut down to the hirer's");

            OrganizationManifestService manifests = Manifests(cx);
            string text = (await manifests.ExportAsync(fx.Admin, new ManifestExportRequest())).Text;
            OrganizationManifest read = ManifestYamlReader.Read(text).Manifest!;
            ManifestAuthorityRequest asked = read.Employees.Single(e => e.Name == fx.Vp.Name).Authority.Single(a => a.Kind == AuthorityKindEnum.Retune);
            AssertLimits(asked.RetuneLimit, asked.RetunePeriodHours, asked.TrialRequired, "through a manifest");
        }

        private static async Task UpdateAsync(HiringTestContext cx)
        {
            AuthorityFixture fx = cx.Fx;
            AuthContext run = RunOf(fx, fx.Director);
            EmployeeService employees = fx.Employees.Employees;
            EmployeeWriteResult title = await employees.UpdateAsync(run, fx.Builder.Id, new EmployeeUpdateRequest { Title = "Senior builder" });
            AssertEqual(EmployeeWriteStatusEnum.Ok, title.Status, title.Message);
            EmployeeWriteResult duties = await employees.UpdateAsync(run, fx.Builder.Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { DutyEnum.Judge } });
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, duties.Status, duties.Message);
            AssertContains("retune_employee", duties.Message);
            AssertFalse((await fx.Db.Employees.ReadAsync(fx.Builder.Id))!.Duties.Contains(DutyEnum.Judge), "nothing changed");
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await employees.UpdateAsync(fx.Admin, fx.Builder.Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { DutyEnum.Judge } })).Status, "a person still may");
        }

        private static async Task HireIsNoRetuneAsync(HiringTestContext cx)
        {
            AuthorityFixture fx = cx.Fx;
            cx.Settings.Guards.RetuneEvidence.Enabled = false;
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.Hire, null, new AuthorityScope(AuthorityScopeKindEnum.Duty, AuthorityScope.Any));
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.Retune, r => r.RetuneLimit = 1, new AuthorityScope(AuthorityScopeKindEnum.Subtree, AuthorityScope.Any));
            AuthContext run = RunOf(fx, fx.Director);
            Employee own = (await cx.Hiring.HireAsync(run, new HireRequest { Name = "Own idea", Duties = new List<DutyEnum> { DutyEnum.Build } })).Value!.Employee!;
            Mission failed = await fx.Db.Missions.CreateAsync(new Mission("Work", "Do it.") { TenantId = EmployeeFixture.TenantA, UserId = fx.Admin.UserId, EmployeeId = own.Id, Status = MissionStatusEnum.Failed });
            RetuneService retunes = new RetuneService(fx.Db, fx.Employees.Employees, cx.Settings);
            RetuneResult result = await retunes.RetuneAsync(run, own.Id, new RetuneRequest { Duties = new List<DutyEnum> { DutyEnum.Test }, Evidence = new List<string> { failed.Id } });
            AssertEqual(EmployeeRevisionOriginEnum.SelfInitiated, result.Revision!.Origin);

            // As an office turn is stored: it answers the inbox item of the person's message. An assignment is an item without one.
            Conversation conversation = await fx.Db.Conversations.CreateAsync(new Conversation { TenantId = EmployeeFixture.TenantA, UserId = fx.Admin.UserId, EmployeeId = fx.Director.Id, Title = "Hire" });
            ConversationMessage message = await MessageAsync(fx, conversation, ConversationMessageRoleEnum.User, "Hire a tester.");
            EmployeeRevision asked = await HireFromItemAsync(cx, run, conversation, "Asked for", message.Id);
            AssertEqual(EmployeeRevisionOriginEnum.PersonDirected, asked.Origin, "a person's message started the turn");
            AssertEqual(message.Id, asked.Evidence.Single());
            AssertEqual(fx.Admin.UserId, asked.DirectedByUserId);
            EmployeeRevision assigned = await HireFromItemAsync(cx, run, conversation, "Assigned", null);
            AssertEqual(EmployeeRevisionOriginEnum.SelfInitiated, assigned.Origin, "an assignment is no person's word");
        }

        private static async Task<EmployeeRevision> HireFromItemAsync(HiringTestContext cx, AuthContext run, Conversation conversation, string name, string? messageId)
        {
            AuthorityFixture fx = cx.Fx;
            EmployeeInboxItem item = new EmployeeInboxItem { TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Director.Id, ConversationId = conversation.Id, MessageId = messageId, SenderUserId = fx.Admin.UserId };
            AssertTrue(await fx.Db.EmployeeInbox.TryCreateAsync(item), "stored");
            Turn turn = await fx.Db.Turns.CreateAsync(new Turn { TenantId = EmployeeFixture.TenantA, UserId = fx.Admin.UserId!, EmployeeId = fx.Director.Id, ConversationId = conversation.Id, InboxItemId = item.Id });
            run.TurnId = turn.Id;
            AuthorityResult<HireResult> hired = await cx.Hiring.HireAsync(run, new HireRequest { Name = name, Duties = new List<DutyEnum> { DutyEnum.Build } });
            AssertEqual(EmployeeWriteStatusEnum.Ok, hired.Status, hired.Message);
            return hired.Value!.Revision!;
        }

        private static async Task RollbackAsync(HiringTestContext cx)
        {
            AuthorityFixture fx = cx.Fx;
            AuthContext run = RunOf(fx, fx.Director);
            EmployeeService employees = fx.Employees.Employees;
            await employees.UpdateAsync(fx.Admin, fx.Builder.Id, new EmployeeUpdateRequest { Duties = new List<DutyEnum> { DutyEnum.Judge } });
            await fx.Db.EmployeeLocks.ReplaceAsync(EmployeeFixture.TenantA, fx.Builder.Id, new List<EmployeeLock> { new EmployeeLock { TenantId = EmployeeFixture.TenantA, EmployeeId = fx.Builder.Id, Field = "Duties" } });
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await employees.RollbackAsync(run, fx.Builder.Id, 1)).Status, "a lock holds");
            await fx.Db.EmployeeLocks.ReplaceAsync(EmployeeFixture.TenantA, fx.Builder.Id, new List<EmployeeLock>());

            EmployeeWriteResult back = await employees.RollbackAsync(run, fx.Builder.Id, 1);
            AssertEqual(EmployeeWriteStatusEnum.Ok, back.Status, back.Message);
            AssertEqual(EmployeeRevisionOriginEnum.SelfInitiated, back.Revision!.Origin, "nobody directed it");
            AssertEqual(fx.Director.Id, back.Revision.AuthorEmployeeId);
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, (await employees.RollbackAsync(run, fx.Builder.Id, 2)).Status, "forth again needs a person");
            AssertEqual(EmployeeWriteStatusEnum.Ok, (await employees.RollbackAsync(fx.Admin, fx.Builder.Id, 2)).Status, "a person may");
        }

        private static async Task ManifestAsync(HiringTestContext cx)
        {
            AuthorityFixture fx = cx.Fx;
            OrganizationManifestService manifests = Manifests(cx);
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.Hire, null, new AuthorityScope(AuthorityScopeKindEnum.Duty, DutyEnum.Test.ToString()));
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.Retune, null, new AuthorityScope(AuthorityScopeKindEnum.Subtree, AuthorityScope.Any));
            string text = "apiVersion: armada.organization/v1\nkind: Organization\nemployees:\n"
                + "  - name: Covered\n    manager: Director\n    duties: [Test]\n"
                + "  - name: Uncovered\n    manager: Director\n    duties: [Judge]\n"
                + "  - name: Builder\n    duties: [Build, Test]\n";
            ManifestApply apply = await manifests.ApplyAsync(RunOf(fx, fx.Director), new ManifestApplyRequest { Manifest = text });
            string seen = String.Join(" | ", apply.Steps.Select(s => s.Kind + " " + s.EmployeeName + " " + s.Outcome + " " + s.Message));
            AssertEqual(ManifestStepOutcomeEnum.Applied, Step(apply, "Covered").Outcome, seen);
            AssertEqual(ManifestStepOutcomeEnum.Requested, Step(apply, "Uncovered").Outcome, seen);
            AssertEqual(ManifestStepOutcomeEnum.Requested, Step(apply, "Builder").Outcome, seen);
            AssertContains("retune_employee", Step(apply, "Builder").Message ?? "");
            Employee covered = (await fx.Db.Employees.ReadByNameAsync(EmployeeFixture.TenantA, "Covered"))!;
            AssertEqual(fx.Director.Id, covered.CreatedByEmployeeId, "the hirer is recorded");
            EmployeeRevision first = (await fx.Db.EmployeeRevisions.ReadAsync(EmployeeFixture.TenantA, covered.CurrentRevisionId!))!;
            AssertEqual(EmployeeRevisionOriginEnum.Manifest, first.Origin);
            AssertTrue(first.Evidence.Contains(apply.Id), "revision 1 names the apply");

            cx.Settings.Guards.Span.Limit = 1;
            ManifestApply wide = await manifests.ApplyAsync(RunOf(fx, fx.Director), new ManifestApplyRequest { Manifest = text.Replace("Covered", "One too many", StringComparison.Ordinal) });
            AssertEqual(ManifestStepOutcomeEnum.Failed, Step(wide, "One too many").Outcome, "the span guard counts a manifest too");
            AssertNull(await fx.Db.Employees.ReadByNameAsync(EmployeeFixture.TenantA, "One too many"), "nobody was hired");
        }

        // A run of an employee that works for an admin of the tenant.
        private static AuthContext RunOf(AuthorityFixture fx, Employee employee)
        {
            AuthContext run = fx.RunOf(employee);
            run.IsTenantAdmin = true;
            return run;
        }

        private static OrganizationManifestService Manifests(HiringTestContext cx)
        {
            return new OrganizationManifestService(cx.Fx.Db, cx.Fx.Employees.Employees, cx.Fx.Grants, cx.Fx.Authority) { Hiring = cx.Hiring };
        }

        private static ManifestStep Step(ManifestApply apply, string name)
        {
            return apply.Steps.Single(s => s.EmployeeName == name);
        }

        private static void AssertLimits(int? limit, int? hours, bool trial, string where)
        {
            AssertEqual(3, limit, where + ": retuneLimit");
            AssertEqual(48, hours, where + ": retunePeriodHours");
            AssertTrue(trial, where + ": trialRequired");
        }

        private static Task<AuthorityDecision> HireOnAsync(AuthorityFixture fx, string? captainId)
        {
            return fx.EvaluateAsync(fx.Director, "hire_employee", JsonHelper.Serialize(new { name = "New", duties = new[] { "Build" }, defaultCaptainId = captainId }));
        }

        private static async Task<bool> NeedsEvidenceAsync(RetuneService retunes, AuthContext run, Employee target, string messageId)
        {
            RetunePreview preview = await retunes.PreviewAsync(run, target.Id, new RetuneRequest { Instructions = "Run the tests.", ConfirmationMessageId = messageId });
            return preview.Origin == EmployeeRevisionOriginEnum.SelfInitiated && preview.Refusals.Any(r => r.Code == "EvidenceRequired");
        }

        private static Task<ConversationMessage> MessageAsync(AuthorityFixture fx, Conversation conversation, ConversationMessageRoleEnum role, string text)
        {
            return fx.Db.ConversationMessages.CreateAsync(new ConversationMessage { TenantId = EmployeeFixture.TenantA, ConversationId = conversation.Id, Role = role, ContentText = text }, false);
        }

        private static Task<Captain> CaptainAsync(AuthorityFixture fx, string name)
        {
            return fx.Db.Captains.CreateAsync(new Captain(name) { TenantId = EmployeeFixture.TenantA });
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<HiringTestContext, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fixture = await AuthorityFixture.CreateAsync();
                ArmadaSettings settings = new ArmadaSettings();
                LineageContext lineages = new LineageContext(fixture.Db, settings, new SyslogLogging.LoggingModule());
                HiringService hiring = new HiringService(fixture.Db, fixture.Employees.Employees, fixture.Grants, lineages.Guard);
                await body(new HiringTestContext(fixture, settings, hiring));
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
