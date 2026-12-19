namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Runtimes.Mcp;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;
    using McpToolCallResult = Armada.Runtimes.Mcp.McpToolCallResult;

    /// <summary>
    /// What an employee does with authority itself over MCP (AG-2.35): it reads its own, passes a delegable item down, takes a
    /// request of its team on, asks a person for more, and freezes those below it.
    /// </summary>
    public sealed class TeamAuthoritySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.TeamAuthority";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Authority inside an organization (AG-2.35)", new List<TestCaseDescriptor>
            {
                Case("whoami", "A run reads its own definition, authority and limits, and a person's token does not", TestTags.Positive, WhoAmIAsync),
                Case("pass_down", "A manager passes down what a person marked as delegable, no wider than its own, and it ends with the source", TestTags.Positive, PassDownAsync),
                Case("pass_down_refused", "Nothing is passed to an employee that is not below, without a delegable item, or for a person who could not do it", TestTags.Negative, PassDownRefusedAsync),
                Case("take_on", "A manager with ActForTeam takes a request on, and the proposal names both employees", TestTags.Positive, TakeOnAsync),
                Case("take_on_refused", "A request is not taken on without ActForTeam, without a delegable item, from outside the team or twice", TestTags.Negative, TakeOnRefusedAsync),
                Case("named", "Authority over a vessel reaches a dispatch that names it instead of giving its id", TestTags.Positive, NamedAsync),
                Case("request", "A request for authority grants nothing until an elevated person allows it, and cannot be approved once", TestTags.Positive, RequestAsync),
                Case("freeze_below", "An employee freezes one below it, and not itself or another team", TestTags.Positive, FreezeBelowAsync)
            });
        }

        private static async Task WhoAmIAsync(E2EServerFixture fx)
        {
            using Team team = await Team.StartAsync(fx, "whoami").ConfigureAwait(false);
            await team.GrantAsync(team.Manager, AuthorityKindEnum.Dispatch, true, new AuthorityScope(AuthorityScopeKindEnum.Vessel, team.Vessel.Id), 2).ConfigureAwait(false);
            EmployeeSelf self = await team.CallAsync<EmployeeSelf>("whoami", new { }).ConfigureAwait(false);
            AssertEqual(team.Manager.Id, self.Employee.Id);
            AssertEqual(team.ThreadId, self.ConversationId);
            AuthorityPreviewLine dispatch = self.Authority.Lines.Single(l => l.Kind == AuthorityKindEnum.Dispatch);
            AssertTrue(dispatch.WithoutAsking, dispatch.Text);
            AssertContains(team.Vessel.Name, dispatch.Text, "where");
            AssertContains("at most 2", dispatch.Text, "how much");
            List<string> tools = (await team.Run.ListToolsAsync().ConfigureAwait(false)).Select(t => t.Name).ToList();
            foreach (string tool in new[] { "whoami", "grant_authority", "act_for_team", "request_authority", "freeze" }) AssertTrue(tools.Contains(tool), tool + " is offered to an executive");

            using McpToolClient person = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", team.Owner.BearerToken);
            await person.InitializeAsync().ConfigureAwait(false);
            AssertForbidden(await person.CallToolResultAsync("whoami", "{}").ConfigureAwait(false), "a person's token is no employee");
            AssertFalse((await person.ListToolsAsync().ConfigureAwait(false)).Any(t => t.Name == "act_for_team"), "and is not offered the tools");
        }

        private static async Task PassDownAsync(E2EServerFixture fx)
        {
            using Team team = await Team.StartAsync(fx, "passdown").ConfigureAwait(false);
            AuthorityItem source = await team.GrantAsync(team.Manager, AuthorityKindEnum.Dispatch, true, new AuthorityScope(AuthorityScopeKindEnum.Vessel, team.Vessel.Id), 2).ConfigureAwait(false);
            object scope = new { kind = "Vessel", value = team.Vessel.Id };
            AssertContains("parallelLimit", await team.RefusedAsync("grant_authority", new { employeeId = team.Report.Id, kind = "Dispatch", scopes = new[] { scope } }).ConfigureAwait(false), "no limit is wider than two");
            AssertContains("reaches only", await team.RefusedAsync("grant_authority", new { employeeId = team.Report.Id, kind = "Dispatch", scopes = new[] { new { kind = "Vessel", value = "*" } }, parallelLimit = 1 }).ConfigureAwait(false), "any vessel is wider than one");
            AuthorityItem passed = await team.CallAsync<AuthorityItem>("grant_authority", new { employeeId = team.Report.Id, kind = "Dispatch", scopes = new[] { scope }, parallelLimit = 1, reason = "Busy week" }).ConfigureAwait(false);
            AssertEqual(source.Id, passed.SourceItemId);
            AssertEqual(team.Manager.Id, passed.GrantedByEmployeeId);
            AssertEqual(team.Owner.UserId, passed.GrantedByUserId, "the person behind it");
            EnumerationResult<ArmadaEvent> events = await team.Db.Events.EnumerateAsync(new EnumerationQuery(50) { EventType = AuthorityGrantService.GrantedEvent }).ConfigureAwait(false);
            AssertTrue(events.Objects.Any(e => e.EntityId == team.Report.Id && e.Message.Contains("passed it down", StringComparison.Ordinal)), "recorded");

            AuthContext report = AuthContext.Authenticated(team.Owner.TenantId, team.Owner.UserId, false, false, "Test");
            report.EmployeeId = team.Report.Id;
            AuthorityAct act = AuthorityAct.ForTool("dispatch", team.DispatchArguments);
            AuthorityService authority = new AuthorityService(team.Db) { Usage = new RecordedAuthorityUsage(team.Db) };
            AssertEqual(AuthorityOutcomeEnum.Allowed, (await authority.EvaluateAsync(report, act).ConfigureAwait(false)).Outcome, "the report may now");
            await team.Db.AuthorityItems.RevokeAsync(team.Owner.TenantId, source.Id, team.Owner.UserId, DateTime.UtcNow).ConfigureAwait(false);
            AssertEqual(AuthorityOutcomeEnum.NeedsApproval, (await authority.EvaluateAsync(report, act).ConfigureAwait(false)).Outcome, "and no longer once the source is taken away");
        }

        private static async Task PassDownRefusedAsync(E2EServerFixture fx)
        {
            using Team team = await Team.StartAsync(fx, "passno").ConfigureAwait(false);
            AuthorityScope place = new AuthorityScope(AuthorityScopeKindEnum.Vessel, team.Vessel.Id);
            object[] scopes = { new { kind = "Vessel", value = team.Vessel.Id } };
            AssertContains("request_authority", await team.RefusedAsync("grant_authority", new { employeeId = team.Report.Id, kind = "Dispatch", scopes }).ConfigureAwait(false), "it holds none");
            await team.GrantAsync(team.Manager, AuthorityKindEnum.Dispatch, false, place).ConfigureAwait(false);
            AssertContains("did not let you pass it down", await team.RefusedAsync("grant_authority", new { employeeId = team.Report.Id, kind = "Dispatch", scopes }).ConfigureAwait(false), "not delegable");
            await team.GrantAsync(team.Manager, AuthorityKindEnum.Dispatch, true, place).ConfigureAwait(false);
            foreach (string id in new[] { team.Manager.Id, team.Stranger.Id })
                AssertContains("below you only", await team.RefusedAsync("grant_authority", new { employeeId = id, kind = "Dispatch", scopes }).ConfigureAwait(false), id);
            AssertEqual(0, (await team.Db.AuthorityItems.EnumerateHeldAsync(team.Owner.TenantId, team.Report.Id).ConfigureAwait(false)).Count, "nothing was stored");

            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "passmember", false, team.Owner.TenantId).ConfigureAwait(false);
            using McpToolClient turn = await team.TurnForAsync(member).ConfigureAwait(false);
            McpToolCallResult refused = await turn.CallToolResultAsync("grant_authority", JsonHelper.Serialize(new { employeeId = team.Report.Id, kind = "Dispatch", scopes })).ConfigureAwait(false);
            AssertContains("could not", refused.Text, "a member cannot start work, so the manager gives nothing away for one");
        }

        private static async Task TakeOnAsync(E2EServerFixture fx)
        {
            using Team team = await Team.StartAsync(fx, "takeon").ConfigureAwait(false);
            await team.GrantAsync(team.Manager, AuthorityKindEnum.ActForTeam, false, new AuthorityScope(AuthorityScopeKindEnum.Subtree, team.Report.Id)).ConfigureAwait(false);
            await team.GrantAsync(team.Manager, AuthorityKindEnum.Dispatch, true, new AuthorityScope(AuthorityScopeKindEnum.Vessel, team.Vessel.Id)).ConfigureAwait(false);
            Proposal asked = await team.AskAsync(team.Report).ConfigureAwait(false);
            await team.AskAsync(team.Stranger).ConfigureAwait(false);
            EnumerationResult<TeamRequest> open = await team.CallAsync<EnumerationResult<TeamRequest>>("act_for_team", new { }).ConfigureAwait(false);
            AssertEqual(asked.Id, open.Objects.Single().ProposalId, "the request of its own team only");
            AssertTrue(open.Objects[0].CanTakeOn, open.Objects[0].WhyNot);

            Proposal done = await team.CallAsync<Proposal>("act_for_team", new { proposalId = asked.Id, reason = "Go ahead" }).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Executed, done.Status, done.ErrorText);
            Proposal stored = (await team.Db.Proposals.ReadAsync(team.Owner.TenantId, asked.Id).ConfigureAwait(false))!;
            AssertEqual(team.Report.Id, stored.EmployeeId, "who asked");
            AssertEqual(team.Manager.Id, stored.DecidedByEmployeeId, "who took it on");
            AssertNull(stored.DecidedByUserId, "no person answered");
            AssertEqual("Go ahead", stored.DecisionReason);
            AssertEqual(1, (await team.Db.Voyages.EnumerateAsync(team.Owner.TenantId, new EnumerationQuery(10)).ConfigureAwait(false)).Objects.Count, "the work started once");
            AssertEqual(0, (await team.CallAsync<EnumerationResult<TeamRequest>>("act_for_team", new { }).ConfigureAwait(false)).Objects.Count, "nothing is left");
            AssertEqual(McpToolErrorCodeEnum.Conflict, McpToolResultProbe.From(await team.SendAsync("act_for_team", new { proposalId = asked.Id }).ConfigureAwait(false)).ErrorCode, "once");
        }

        private static async Task TakeOnRefusedAsync(E2EServerFixture fx)
        {
            using Team team = await Team.StartAsync(fx, "takeno").ConfigureAwait(false);
            AuthorityScope place = new AuthorityScope(AuthorityScopeKindEnum.Vessel, team.Vessel.Id);
            Proposal asked = await team.AskAsync(team.Report).ConfigureAwait(false);
            Proposal foreign = await team.AskAsync(team.Stranger).ConfigureAwait(false);
            await team.GrantAsync(team.Manager, AuthorityKindEnum.Dispatch, true, place).ConfigureAwait(false);
            AssertContains("ActForTeam", await team.RefusedAsync("act_for_team", new { proposalId = asked.Id }).ConfigureAwait(false), "the authority to take requests on");
            AssertFalse((await team.CallAsync<EnumerationResult<TeamRequest>>("act_for_team", new { }).ConfigureAwait(false)).Objects.Single().CanTakeOn, "and the list says so");
            await team.GrantAsync(team.Manager, AuthorityKindEnum.ActForTeam, false, null).ConfigureAwait(false);
            AssertEqual(McpToolErrorCodeEnum.NotFound, McpToolResultProbe.From(await team.SendAsync("act_for_team", new { proposalId = foreign.Id }).ConfigureAwait(false)).ErrorCode, "another team");
            Proposal wants = await team.AskAsync(team.Report, AuthorityDelegation.RequestTool, "{\"kind\":\"Dispatch\",\"scopes\":[{\"kind\":\"Vessel\",\"value\":\"*\"}]}").ConfigureAwait(false);
            AssertContains("Only a person", await team.RefusedAsync("act_for_team", new { proposalId = wants.Id }).ConfigureAwait(false), "authority itself is a person's to give");

            Vessel other = await team.VesselAsync().ConfigureAwait(false);
            Proposal outside = await team.AskAsync(team.Report, "dispatch", Team.DispatchOn(other.Id)).ConfigureAwait(false);
            AssertContains("authority you may pass down", await team.RefusedAsync("act_for_team", new { proposalId = outside.Id }).ConfigureAwait(false), "its own authority does not reach there");
            foreach (string id in new[] { asked.Id, foreign.Id, wants.Id, outside.Id })
                AssertEqual(ProposalStatusEnum.Pending, (await team.Db.Proposals.ReadAsync(team.Owner.TenantId, id).ConfigureAwait(false))!.Status, id + " still waits");
        }

        private static async Task NamedAsync(E2EServerFixture fx)
        {
            using Team team = await Team.StartAsync(fx, "named").ConfigureAwait(false);
            await team.GrantAsync(team.Manager, AuthorityKindEnum.Dispatch, false, new AuthorityScope(AuthorityScopeKindEnum.Vessel, team.Vessel.Id)).ConfigureAwait(false);
            McpToolCallResult result = await team.Run.CallToolResultAsync("dispatch", Team.DispatchOn(team.Vessel.Name)).ConfigureAwait(false);
            AssertFalse(result.IsError, result.Text);
            AssertFalse(result.Text.Contains("waiting for the user's approval", StringComparison.Ordinal), "the authority reaches the vessel by its name too: " + result.Text);
        }

        private static async Task RequestAsync(E2EServerFixture fx)
        {
            using Team team = await Team.StartAsync(fx, "request").ConfigureAwait(false);
            object[] scopes = { new { kind = "Vessel", value = team.Vessel.Id } };
            AssertTrue((await team.SendAsync("request_authority", new { kind = "Dispatch", scopes }).ConfigureAwait(false)).IsError, "it says why");
            Proposal asked = await team.CallAsync<Proposal>("request_authority", new { kind = "Dispatch", scopes, reason = "Nightly fixes" }).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Pending, asked.Status);
            AssertEqual(asked.Id, (await team.CallAsync<Proposal>("request_authority", new { kind = "Dispatch", scopes, reason = "Again" }).ConfigureAwait(false)).Id, "one question, not two");
            AssertEqual(0, (await team.Db.AuthorityItems.EnumerateHeldAsync(team.Owner.TenantId, team.Manager.Id).ConfigureAwait(false)).Count, "nothing is granted");

            InboxItemDetail item = await JsonHelper.DeserializeAsync<InboxItemDetail>(await team.Person.GetAsync("/api/v1/inbox/" + asked.Id).ConfigureAwait(false)).ConfigureAwait(false);
            AssertEqual("approve_and_allow,deny", String.Join(",", item.Options.Select(o => o.Name)));
            AssertEqual(team.Vessel.Id, item.Proposal!.StandingAllow!.Scopes.Single().Value);
            AssertEqual("Nightly fixes", item.Proposal.ReasonText);
            HttpResponseMessage once = await AnswerAsync(team.Person, asked.Id, new { Option = "approve" }).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.BadRequest, once.StatusCode, await once.Content.ReadAsStringAsync().ConfigureAwait(false));
            HttpResponseMessage response = await AnswerAsync(team.Person, asked.Id, new { Option = "approve_and_allow", Confirm = true }).ConfigureAwait(false);
            InboxAnswer allowed = await JsonHelper.DeserializeAsync<InboxAnswer>(response).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Executed, allowed.Proposal!.Status, allowed.Proposal.ErrorText);
            AuthorityItem held = (await team.Db.AuthorityItems.EnumerateHeldAsync(team.Owner.TenantId, team.Manager.Id).ConfigureAwait(false)).Single();
            AssertEqual(allowed.Proposal.GrantedItemId, held.Id);
            AssertFalse(held.Delegable, "nobody asked to pass it down");
        }

        private static async Task FreezeBelowAsync(E2EServerFixture fx)
        {
            using Team team = await Team.StartAsync(fx, "freezebelow").ConfigureAwait(false);
            FreezeDetail placed = await team.CallAsync<FreezeDetail>("freeze", new { scope = "Subtree", scopeId = team.Report.Id, reason = "It loops" }).ConfigureAwait(false);
            AssertEqual(FreezePlacerEnum.Manager, placed.Freeze.PlacedBy);
            AssertEqual(team.Manager.Id, placed.Freeze.PlacedByEmployeeId);
            foreach (string id in new[] { team.Manager.Id, team.Stranger.Id }) await team.RefusedAsync("freeze", new { scope = "Employee", scopeId = id, reason = "No" }).ConfigureAwait(false);
            AssertContains("Proposed as", (await team.SendAsync("freeze", new { scope = "Tenant", reason = "All of it" }).ConfigureAwait(false)).Text, "a whole tenant is a person's decision");
            AssertForbidden(await team.SendAsync("unfreeze", new { freezeId = placed.Freeze.Id }).ConfigureAwait(false), "a person releases it", true);
        }

        private static Task<HttpResponseMessage> AnswerAsync(HttpClient client, string itemId, object answer)
        {
            return client.PostAsync("/api/v1/inbox/" + itemId + "/answer", JsonHelper.ToJsonContent(answer));
        }

        private static void AssertForbidden(McpToolCallResult result, string context, bool orProposed = false)
        {
            if (orProposed && result.Text.Contains("Proposed as", StringComparison.Ordinal)) return;
            AssertEqual(McpToolErrorCodeEnum.Forbidden, McpToolResultProbe.From(result).ErrorCode, context + ": " + result.Text);
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false)).ConfigureAwait(false), tags: new List<string> { TestTags.EndToEnd, tag });
        }

        // An executive in a conversation with its owner, one report below it, and one employee of another team.
        private sealed class Team : IDisposable
        {
            internal E2ETenantUser Owner { get; private set; } = null!;

            internal HttpClient Person { get; private set; } = null!;

            internal DatabaseDriver Db { get; private set; } = null!;

            internal McpToolClient Run { get; private set; } = null!;

            internal Vessel Vessel { get; private set; } = null!;

            internal Employee Manager { get; private set; } = null!;

            internal Employee Report { get; private set; } = null!;

            internal Employee Stranger { get; private set; } = null!;

            internal string ThreadId { get; private set; } = "";

            internal string DispatchArguments
            {
                get { return DispatchOn(Vessel.Id); }
            }

            private E2EServerFixture _Fx = null!;

            internal static string DispatchOn(string vesselId)
            {
                return JsonHelper.Serialize(new { title = "team", vesselId, missions = new[] { new { title = "one", description = "do one thing" } } });
            }

            internal static async Task<Team> StartAsync(E2EServerFixture fx, string name)
            {
                Team team = new Team { _Fx = fx, Owner = await E2ETenantUser.CreateAsync(fx.AuthClient, name).ConfigureAwait(false) };
                team.Person = team.Owner.CreateSessionClient(fx);
                LoggingModule quiet = new LoggingModule();
                quiet.Settings.EnableConsole = false;
                team.Db = DatabaseDriverFactory.Create(fx.Settings.Database, quiet);
                await team.Db.InitializeAsync().ConfigureAwait(false);
                team.Vessel = await team.VesselAsync().ConfigureAwait(false);
                Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await team.Person.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false)).ConfigureAwait(false);
                team.ThreadId = thread.Id;
                team.Manager = (await team.Db.Employees.ReadAsync(thread.EmployeeId!).ConfigureAwait(false))!;
                team.Report = await team.HireAsync(name + " report", team.Manager.Id).ConfigureAwait(false);
                team.Stranger = await team.HireAsync(name + " stranger", null).ConfigureAwait(false);
                team.Run = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", await RunTokenFixture.ForThreadAsync(fx, team.Owner, thread.Id).ConfigureAwait(false));
                await team.Run.InitializeAsync().ConfigureAwait(false);
                return team;
            }

            internal async Task<McpToolClient> TurnForAsync(E2ETenantUser member)
            {
                using HttpClient person = member.CreateSessionClient(_Fx);
                Conversation thread = await JsonHelper.DeserializeAsync<Conversation>(await person.PostAsync("/api/v1/conversations", JsonHelper.ToJsonContent(new { EmployeeId = Manager.Id })).ConfigureAwait(false)).ConfigureAwait(false);
                AssertEqual(Manager.Id, thread.EmployeeId, "the same executive");
                McpToolClient client = new McpToolClient("http://127.0.0.1:" + _Fx.McpPort + "/mcp", await RunTokenFixture.ForThreadAsync(_Fx, member, thread.Id).ConfigureAwait(false));
                await client.InitializeAsync().ConfigureAwait(false);
                return client;
            }

            internal async Task<Vessel> VesselAsync()
            {
                return await JsonHelper.DeserializeAsync<Vessel>(await Person.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(new { Name = "team-" + Guid.NewGuid().ToString("N").Substring(0, 8), RepoUrl = "https://example.invalid/team.git" })).ConfigureAwait(false)).ConfigureAwait(false);
            }

            internal async Task<AuthorityItem> GrantAsync(Employee employee, AuthorityKindEnum kind, bool delegable, AuthorityScope? scope, int? parallel = null)
            {
                AuthorityItem item = new AuthorityItem { TenantId = Owner.TenantId, EmployeeId = employee.Id, Kind = kind, Delegable = delegable, ParallelLimit = parallel, GrantedByUserId = Owner.UserId };
                if (scope != null) item.Scopes.Add(scope);
                await Db.AuthorityItems.CreateAsync(item).ConfigureAwait(false);
                return item;
            }

            internal async Task<Proposal> AskAsync(Employee employee, string tool = "dispatch", string? arguments = null)
            {
                return await Db.Proposals.CreateAsync(new Proposal
                {
                    TenantId = Owner.TenantId, UserId = Owner.UserId, EmployeeId = employee.Id, ExecutiveId = Manager.Id, ToolName = tool, ArgumentsText = arguments ?? DispatchArguments,
                    SummaryText = "Do it", Source = ProposalSourceEnum.Captain, MissingKind = AuthorityKindEnum.Dispatch, Reason = AuthorityReasonEnum.NotGranted
                }).ConfigureAwait(false);
            }

            internal Task<McpToolCallResult> SendAsync(string tool, object arguments)
            {
                return Run.CallToolResultAsync(tool, JsonHelper.Serialize(arguments));
            }

            internal async Task<T> CallAsync<T>(string tool, object arguments)
            {
                McpToolCallResult result = await SendAsync(tool, arguments).ConfigureAwait(false);
                AssertFalse(result.IsError, tool + ": " + result.Text);
                return JsonHelper.Deserialize<T>(result.Text);
            }

            internal async Task<string> RefusedAsync(string tool, object arguments)
            {
                McpToolCallResult result = await SendAsync(tool, arguments).ConfigureAwait(false);
                AssertForbidden(result, tool);
                return result.Text;
            }

            private async Task<Employee> HireAsync(string name, string? parentId)
            {
                return await Db.Employees.CreateAsync(new Employee(name, "employee.worker") { TenantId = Owner.TenantId, ParentEmployeeId = parentId }).ConfigureAwait(false);
            }

            public void Dispose()
            {
                Run.Dispose();
                Person.Dispose();
                Db.Dispose();
            }
        }
    }
}
