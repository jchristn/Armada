namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Hiring;
    using Armada.Core.Settings;
    using Armada.Server.Ask;
    using Armada.Server.Mcp;
    using Armada.Server.Mcp.Tools;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Hiring (AG-3.1): authority cut down to what the hirer may pass on, the four hire guards, the derived origin, and hire
    /// requests.
    /// </summary>
    public sealed class HiringSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Hiring";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("person_hires_from_a_template", "A person hires from a template: its duties and title, origin Person and no hirer", TestTags.Positive, PersonHiresAsync),
                Case("authority_is_the_intersection", "A hire's authority is what was asked cut down to what the hirer may pass on, and no more", TestTags.Negative, IntersectionAsync),
                Case("unknown_authority_field_is_refused", "A hire tool call with a field an authority item does not have is refused, so a misspelled limit never widens the grant", TestTags.Negative, UnknownAuthorityFieldAsync),
                Case("hirer_records_and_origin", "An employee's hire records the hirer, the passed-down source and a SelfInitiated or PersonDirected revision 1", TestTags.Positive, HirerAndOriginAsync),
                Case("approved_hire_reports_to_the_one_that_asked", "A hire that an employee proposed and a person approved reports to the employee, not to nobody", TestTags.Positive, ApprovedHireAsync),
                Case("manager_is_the_hirer_or_below", "An employee hires under itself or below it, never above or beside", TestTags.Negative, ManagerBelowAsync),
                Case("tree_depth_refuses", "The tree depth guard refuses a hire too deep and records the trip", TestTags.Negative, TreeDepthAsync),
                Case("span_refuses", "The span guard refuses a hire under a manager with too many direct reports", TestTags.Negative, SpanAsync),
                Case("headcount_becomes_a_request", "Past the headcount the hire becomes a pending hire request that a person can edit", TestTags.Negative, HeadcountAsync),
                Case("hire_rate_becomes_a_request", "Past the day's hire limit the hire becomes a hire request", TestTags.Negative, HireRateAsync),
                Case("hires_at_once_stay_in_the_limit", "Hires that arrive at once count one after the other, so no more are made than the limit", TestTags.Negative, HiresAtOnceAsync),
                Case("preview_writes_nothing", "The preview shows the guards, the cut and the outcome and creates nothing", TestTags.Positive, PreviewAsync),
                Case("instructions_become_a_template", "Instructions written out become the hire's own prompt template after its duty's", TestTags.Positive, InstructionsAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Hiring (AG-3.1)", cases);
        }

        private static async Task PersonHiresAsync(HiringTestContext cx)
        {
            AuthorityResult<HireResult> hired = await cx.Hiring.HireAsync(cx.Fx.Admin, new HireRequest { Name = "Tester", TemplateId = "etp_builtin_test" });
            AssertEqual(EmployeeWriteStatusEnum.Ok, hired.Status, hired.Message);
            Employee employee = hired.Value!.Employee!;
            AssertEqual(HireOutcomeEnum.Hired, hired.Value.Outcome);
            AssertTrue(employee.Duties.SequenceEqual(new[] { DutyEnum.Test }), "duties from the template");
            AssertEqual(null, employee.CreatedByEmployeeId);
            AssertEqual(EmployeeRevisionOriginEnum.Person, hired.Value.Revision!.Origin);
            AssertFalse(employee.HasOffice, "no authority, no office");
        }

        private static async Task IntersectionAsync(HiringTestContext cx)
        {
            await cx.Fx.GrantAsync(cx.Fx.Director, AuthorityKindEnum.Hire, null, new AuthorityScope(AuthorityScopeKindEnum.Duty, AuthorityScope.Any));
            AuthorityItem dispatch = await cx.Fx.GrantAsync(cx.Fx.Director, AuthorityKindEnum.Dispatch, r => { r.Delegable = true; r.ParallelLimit = 2; }, new AuthorityScope(AuthorityScopeKindEnum.Vessel, cx.Fx.Vessel1.Id));
            await cx.Fx.GrantAsync(cx.Fx.Director, AuthorityKindEnum.ChooseCaptain, null, new AuthorityScope(AuthorityScopeKindEnum.Runtime, AuthorityScope.Any));
            HireRequest request = new HireRequest
            {
                Name = "Cut",
                Duties = new List<DutyEnum> { DutyEnum.Build },
                Authority = new List<AuthorityGrantRequest>
                {
                    new AuthorityGrantRequest { Kind = AuthorityKindEnum.Dispatch, ParallelLimit = 5, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Vessel, AuthorityScope.Any) } },
                    new AuthorityGrantRequest { Kind = AuthorityKindEnum.ChooseCaptain, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Runtime, AuthorityScope.Any) } },
                    new AuthorityGrantRequest { Kind = AuthorityKindEnum.ChoosePipeline, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Pipeline, AuthorityScope.Any) } }
                }
            };
            AuthorityResult<HireResult> hired = await cx.Hiring.HireAsync(cx.Fx.RunOf(cx.Fx.Director), request);
            AssertEqual(EmployeeWriteStatusEnum.Ok, hired.Status, hired.Message);
            List<AuthorityItem> items = hired.Value!.Authority;
            AssertEqual(1, items.Count, "only the delegable item reaches the hire");
            AuthorityItem given = items[0];
            AssertEqual(AuthorityKindEnum.Dispatch, given.Kind);
            AssertEqual(cx.Fx.Vessel1.Id, given.Scopes.Single().Value, "narrowed to the hirer's vessel");
            AssertEqual(2, given.ParallelLimit, "narrowed to the hirer's limit");
            AssertEqual(dispatch.Id, given.SourceItemId);
            AssertEqual(cx.Fx.Director.Id, given.GrantedByEmployeeId);
            List<AuthorityItem> stored = await cx.Fx.Db.AuthorityItems.EnumerateHeldAsync(EmployeeFixture.TenantA, hired.Value.Employee!.Id);
            AssertEqual(1, stored.Count, "stored with the employee");
            AssertFalse(hired.Value.Employee.HasOffice, "a hire has no office");
        }

        private static async Task UnknownAuthorityFieldAsync(HiringTestContext cx)
        {
            await cx.Fx.GrantAsync(cx.Fx.Director, AuthorityKindEnum.Hire, r => { r.HeadcountLimit = 8; r.Delegable = true; }, new AuthorityScope(AuthorityScopeKindEnum.Duty, AuthorityScope.Any));
            Dictionary<string, Func<JsonElement?, Task<object>>> tools = new Dictionary<string, Func<JsonElement?, Task<object>>>(StringComparer.Ordinal);
            McpHiringTools.Register(McpToolRegistrar.MapToolExceptions((name, description, schema, handler) => tools[name] = handler), cx.Hiring);
            const string hire = "{\"name\":\"Lead\",\"duties\":[\"Manage\"],\"authority\":[{\"kind\":\"Hire\",\"scopes\":[{\"kind\":\"Duty\",\"value\":\"*\"}],LIMIT}]}";
            AuthContext run = cx.Fx.RunOf(cx.Fx.Director);
            using (RpcCallContext.Push(McpCaller.Context(run)))
            {
                object refused = await tools["hire_employee"](JsonHelper.Deserialize<JsonElement>(hire.Replace("LIMIT", "\"limits\":{\"headcount\":4}", StringComparison.Ordinal)));
                AssertTrue(refused is McpToolError, "an unknown field is refused");
                AssertNull(await cx.Fx.Db.Employees.ReadByNameAsync(EmployeeFixture.TenantA, "Lead"), "and hires nobody");
                object preview = await tools["preview_hire"](JsonHelper.Deserialize<JsonElement>(hire.Replace("LIMIT", "\"headcountLimit\":4", StringComparison.Ordinal)));
                AssertFalse(preview is McpToolError, (preview as McpToolError)?.Error ?? "the named limit is taken");
                AssertEqual(4, ((HirePreview)preview).Authority.Single().Granted!.HeadcountLimit, "as asked");
            }
        }

        private static async Task ApprovedHireAsync(HiringTestContext cx)
        {
            ArmadaSettings settings = new ArmadaSettings();
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            AskActionService actions = new AskActionService(cx.Fx.Db, new ConversationService(cx.Fx.Db, settings, quiet), settings, quiet);
            McpHiringTools.Register((name, description, schema, handler) => actions.WrapTool(name, handler), cx.Hiring);
            Proposal asked = await cx.Fx.Db.Proposals.CreateAsync(new Proposal { TenantId = EmployeeFixture.TenantA, UserId = cx.Fx.Admin.UserId!, EmployeeId = cx.Fx.Director.Id, ToolName = HiringService.Tool, ArgumentsText = "{\"name\":\"Writer\",\"title\":\"Support writer\",\"duties\":[\"Specify\"]}", Status = ProposalStatusEnum.Approved });
            Proposal done = await actions.ExecuteProposalAsync(null, asked, cx.Fx.Admin, default);
            AssertEqual(ProposalStatusEnum.Executed, done.Status, done.ErrorText);
            Employee? writer = await cx.Fx.Db.Employees.ReadByNameAsync(EmployeeFixture.TenantA, "Writer");
            AssertEqual(cx.Fx.Director.Id, writer?.ParentEmployeeId, "the manager");
            AssertEqual("Hire Writer as Support writer", AskActionService.Describe(HiringService.Tool, asked.ArgumentsText), "in words");
        }

        private static async Task HirerAndOriginAsync(HiringTestContext cx)
        {
            AuthorityResult<HireResult> self = await cx.Hiring.HireAsync(cx.Fx.RunOf(cx.Fx.Director), new HireRequest { Name = "Own idea", Duties = new List<DutyEnum> { DutyEnum.Build }, Reason = "more hands" });
            AssertEqual(EmployeeWriteStatusEnum.Ok, self.Status, self.Message);
            AssertEqual(cx.Fx.Director.Id, self.Value!.Employee!.CreatedByEmployeeId);
            AssertEqual(cx.Fx.Director.Id, self.Value.Employee.ParentEmployeeId, "under the hirer by default");
            AssertEqual(EmployeeRevisionOriginEnum.SelfInitiated, self.Value.Revision!.Origin);
            AssertEqual(cx.Fx.Director.Id, self.Value.Revision.AuthorEmployeeId);

            Turn turn = await cx.Fx.Db.Turns.CreateAsync(new Turn { TenantId = EmployeeFixture.TenantA, UserId = cx.Fx.Admin.UserId!, EmployeeId = cx.Fx.Director.Id, Kind = TurnKindEnum.Message, ConversationId = "ath_hiring_test" });
            AuthContext directed = cx.Fx.RunOf(cx.Fx.Director);
            directed.TurnId = turn.Id;
            AuthorityResult<HireResult> told = await cx.Hiring.HireAsync(directed, new HireRequest { Name = "Asked for", Duties = new List<DutyEnum> { DutyEnum.Build } });
            AssertEqual(EmployeeWriteStatusEnum.Ok, told.Status, told.Message);
            AssertEqual(EmployeeRevisionOriginEnum.PersonDirected, told.Value!.Revision!.Origin);
            AssertEqual(cx.Fx.Admin.UserId, told.Value.Revision.DirectedByUserId);
            List<ArmadaEvent> events = await cx.Fx.Db.Events.EnumerateByEntityAsync("employee", told.Value.Employee!.Id);
            AssertTrue(events.Any(e => e.EventType == HiringService.HiredEvent && e.EmployeeId == cx.Fx.Director.Id), "employee.hired names the hirer");
        }

        private static async Task ManagerBelowAsync(HiringTestContext cx)
        {
            AuthorityResult<HireResult> above = await cx.Hiring.HireAsync(cx.Fx.RunOf(cx.Fx.Director), new HireRequest { Name = "Up", ParentEmployeeId = cx.Fx.Vp.Id });
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, above.Status);
            AuthorityResult<HireResult> beside = await cx.Hiring.HireAsync(cx.Fx.RunOf(cx.Fx.Director), new HireRequest { Name = "Side", ParentEmployeeId = cx.Fx.Other.Id });
            AssertEqual(EmployeeWriteStatusEnum.Forbidden, beside.Status);
            AuthorityResult<HireResult> below = await cx.Hiring.HireAsync(cx.Fx.RunOf(cx.Fx.Director), new HireRequest { Name = "Down", ParentEmployeeId = cx.Fx.Builder.Id });
            AssertEqual(EmployeeWriteStatusEnum.Ok, below.Status, below.Message);
        }

        private static async Task TreeDepthAsync(HiringTestContext cx)
        {
            cx.Settings.Guards.TreeDepth.Limit = 2;
            GuardTrippedException? tripped = await ThrowsAsync(() => cx.Hiring.HireAsync(cx.Fx.RunOf(cx.Fx.Director), new HireRequest { Name = "Deep", ParentEmployeeId = cx.Fx.Builder.Id }));
            AssertEqual(GuardEnum.TreeDepth, tripped!.Guard);
            AssertTrue(await cx.Fx.Db.GuardEvents.ExistsSinceAsync(GuardEnum.TreeDepth, cx.Fx.Director.Id, DateTime.UtcNow.AddMinutes(-5)), "the trip is recorded");
            AssertEqual(null, await cx.Fx.Db.Employees.ReadByNameAsync(EmployeeFixture.TenantA, "Deep"));
        }

        private static async Task SpanAsync(HiringTestContext cx)
        {
            cx.Settings.Guards.Span.Limit = 1;
            GuardTrippedException? tripped = await ThrowsAsync(() => cx.Hiring.HireAsync(cx.Fx.RunOf(cx.Fx.Director), new HireRequest { Name = "Wide" }));
            AssertEqual(GuardEnum.Span, tripped!.Guard);
        }

        private static async Task HeadcountAsync(HiringTestContext cx)
        {
            cx.Settings.Guards.Headcount.Limit = 3;
            AuthorityResult<HireResult> asked = await cx.Hiring.HireAsync(cx.Fx.RunOf(cx.Fx.Director), new HireRequest { Name = "Fourth", Title = "Engineer", Duties = new List<DutyEnum> { DutyEnum.Build } });
            AssertEqual(EmployeeWriteStatusEnum.Ok, asked.Status, asked.Message);
            AssertEqual(HireOutcomeEnum.Requested, asked.Value!.Outcome);
            AssertEqual(GuardEnum.Headcount, asked.Value.Guard);
            AssertEqual(null, await cx.Fx.Db.Employees.ReadByNameAsync(EmployeeFixture.TenantA, "Fourth"), "nobody is hired yet");

            HireRequestRecord? request = await cx.Hiring.ReadRequestAsync(cx.Fx.Admin, asked.Value.HireRequestId);
            AssertNotNull(request, "the admin sees the request");
            AssertEqual(ProposalStatusEnum.Pending, request!.Status);
            AssertEqual("Fourth", request.Hire.Name);
            AssertEqual(cx.Fx.Director.Id, request.Hire.ParentEmployeeId);
            EnumerationResult<HireRequestRecord> page = await cx.Hiring.EnumerateRequestsAsync(cx.Fx.Admin, new HireRequestEnumerateRequest());
            AssertTrue(page.Objects.Any(r => r.Id == request.Id), "listed");

            string read = request.ArgumentsBasis!;
            request.Hire.Name = "Fourth, edited";
            AuthorityResult<Proposal> edited = await cx.Hiring.PrepareDecisionAsync(cx.Fx.Admin, request.Id, request.Hire, read);
            AssertEqual(EmployeeWriteStatusEnum.Ok, edited.Status, edited.Message);
            AssertEqual("Fourth, edited", (await cx.Hiring.ReadRequestAsync(cx.Fx.Admin, request.Id))!.Hire.Name, "approve with edits stores the change");
            AssertEqual((await cx.Hiring.ReadRequestAsync(cx.Fx.Admin, request.Id))!.ArgumentsBasis, edited.Value!.ArgumentsBasis, "the approval checks the stored edit");

            // A second device read the request before the edit: its edit or approval is refused, and nothing is stored.
            request.Hire.Name = "Fourth, from the other device";
            AuthorityResult<Proposal> late = await cx.Hiring.PrepareDecisionAsync(cx.Fx.Admin, request.Id, request.Hire, read);
            AssertEqual(EmployeeWriteStatusEnum.Conflict, late.Status, late.Message);
            AssertEqual("ProposalChanged", late.Code);
            AssertEqual("Fourth, edited", (await cx.Hiring.ReadRequestAsync(cx.Fx.Admin, request.Id))!.Hire.Name, "the late edit is not stored");
            AssertEqual("ProposalChanged", (await cx.Hiring.PrepareDecisionAsync(cx.Fx.Admin, request.Id, null, read)).Code, "nor a plain approval of the old hire");

            AuthorityResult<HireResult> person = await cx.Hiring.HireAsync(cx.Fx.Admin, request.Hire);
            AssertEqual(HireOutcomeEnum.Hired, person.Value!.Outcome, "a person's hire knows no guard");
        }

        private static async Task HireRateAsync(HiringTestContext cx)
        {
            cx.Settings.Guards.HireRate.Limit = 1;
            AuthorityResult<HireResult> first = await cx.Hiring.HireAsync(cx.Fx.RunOf(cx.Fx.Director), new HireRequest { Name = "First today" });
            AssertEqual(HireOutcomeEnum.Hired, first.Value!.Outcome, first.Message);
            AuthorityResult<HireResult> second = await cx.Hiring.HireAsync(cx.Fx.RunOf(cx.Fx.Director), new HireRequest { Name = "Second today" });
            AssertEqual(HireOutcomeEnum.Requested, second.Value!.Outcome);
            AssertEqual(GuardEnum.HireRate, second.Value.Guard);
        }

        private static async Task HiresAtOnceAsync(HiringTestContext cx)
        {
            cx.Settings.Guards.HireRate.Limit = 2;
            AuthorityResult<HireResult>[] hires = await Task.WhenAll(Enumerable.Range(1, 8).Select(i => Task.Run(() => cx.Hiring.HireAsync(cx.Fx.RunOf(cx.Fx.Director), new HireRequest { Name = "At once " + i }))));
            AssertEqual(2, hires.Count(h => h.Value?.Outcome == HireOutcomeEnum.Hired), String.Join("; ", hires.Select(h => h.Value?.Message ?? h.Message)));
            AssertEqual(6, hires.Count(h => h.Value?.Outcome == HireOutcomeEnum.Requested));
        }

        private static async Task PreviewAsync(HiringTestContext cx)
        {
            cx.Settings.Guards.Span.Limit = 1;
            long before = (await cx.Fx.Db.Employees.EnumerateSubtreeAsync(EmployeeFixture.TenantA, cx.Fx.Vp.Id)).Count;
            AuthorityResult<HirePreview> preview = await cx.Hiring.PreviewAsync(cx.Fx.RunOf(cx.Fx.Director), new HireRequest
            {
                Name = "Maybe",
                Authority = new List<AuthorityGrantRequest> { new AuthorityGrantRequest { Kind = AuthorityKindEnum.ChoosePipeline, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Pipeline, AuthorityScope.Any) } } }
            });
            AssertEqual(EmployeeWriteStatusEnum.Ok, preview.Status, preview.Message);
            AssertEqual(HireOutcomeEnum.Refused, preview.Value!.Outcome);
            AssertEqual(GuardEnum.Span, preview.Value.Guard);
            AssertEqual(4, preview.Value.Guards.Count, "four guards");
            AssertTrue(preview.Value.Authority.Single().Cut && preview.Value.Authority.Single().Granted == null, "what the hirer does not hold is cut");
            AssertEqual(before, (long)(await cx.Fx.Db.Employees.EnumerateSubtreeAsync(EmployeeFixture.TenantA, cx.Fx.Vp.Id)).Count, "nothing created");
        }

        private static async Task InstructionsAsync(HiringTestContext cx)
        {
            AuthorityResult<HireResult> hired = await cx.Hiring.HireAsync(cx.Fx.Admin, new HireRequest { Name = "Scribe", Duties = new List<DutyEnum> { DutyEnum.Record }, Instructions = "Write the release notes in plain words." });
            AssertEqual(EmployeeWriteStatusEnum.Ok, hired.Status, hired.Message);
            Employee employee = hired.Value!.Employee!;
            AssertEqual(HiringService.InstructionsTemplatePrefix + employee.Id, employee.PromptTemplateName);
            PromptTemplate? template = await cx.Fx.Db.PromptTemplates.ReadByNameAsync(employee.PromptTemplateName);
            AssertNotNull(template, "stored");
            AssertContains("Write the release notes in plain words.", template!.Content, "the role");
            AssertTrue(template.Content.Length > "Write the release notes in plain words.".Length, "after the duty's instructions");
        }

        private static async Task<GuardTrippedException?> ThrowsAsync(Func<Task> act)
        {
            try
            {
                await act();
            }
            catch (GuardTrippedException ex)
            {
                return ex;
            }

            AssertTrue(false, "a guard should have refused the hire");
            return null;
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
