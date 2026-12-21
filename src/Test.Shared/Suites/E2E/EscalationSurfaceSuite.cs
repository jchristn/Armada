namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes.Mcp;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Escalations and disputes on a running Admiral (AG-7.6, AG-7.7): a run asks over MCP, a person answers over REST and Needs
    /// You, and everyone else is refused with the right status.
    /// </summary>
    public sealed class EscalationSurfaceSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Escalations";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Escalations and disputes over MCP and REST", new List<TestCaseDescriptor>
            {
                Case("run_asks_person_answers", "A run escalates over MCP, its own token cannot answer, and a person answers once in Needs You", TestTags.Positive, EscalationAsync),
                Case("frozen_manager", "A frozen manager answers no question and decides no dispute, over MCP or REST, for every scope of a freeze", TestTags.Negative, FrozenAsync),
                Case("person_decides", "A person decides a dispute once over REST, with a reason", TestTags.Positive, DisputeAsync),
                Case("failed_task_dismissed", "A failed background task is dismissed over REST by its id, by the person who sees it", TestTags.Positive, DismissTaskAsync)
            });
        }

        private static async Task EscalationAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "escown");
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "escother");
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient bearer = owner.CreateClient(fx.BaseUrl);
            using HttpClient outside = stranger.CreateSessionClient(fx);
            string token;
            using (DatabaseDriver db = await OpenAsync(fx))
            {
                Employee employee = await db.Employees.CreateAsync(new Employee { TenantId = owner.TenantId, Name = "Esc lead", OwnerUserId = owner.UserId });
                Captain captain = await db.Captains.CreateAsync(new Captain("esc-" + Guid.NewGuid().ToString("N").Substring(0, 6)) { TenantId = owner.TenantId, UserId = owner.UserId, State = CaptainStateEnum.Working, Active = false });
                Mission mission = await db.Missions.CreateAsync(new Mission("Esc work") { TenantId = owner.TenantId, UserId = owner.UserId, EmployeeId = employee.Id, EmployeeName = employee.Name, CaptainId = captain.Id, Status = MissionStatusEnum.InProgress });
                token = await RunTokenFixture.ForMissionAsync(db, mission.Id);
            }

            using McpToolClient run = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", token);
            await run.InitializeAsync();
            Escalation raised = JsonHelper.Deserialize<Escalation>(await run.CallToolAsync("escalate", "{\"question\":\"Which port?\",\"options\":[{\"label\":\"8080\"},{\"label\":\"9090\"}],\"recommendation\":2}"));
            AssertEqual(EscalationLevelEnum.Person, raised.Level);
            Armada.Runtimes.Mcp.McpToolCallResult refused = await run.CallToolResultAsync("answer_escalation", "{\"escalationId\":\"" + raised.Id + "\",\"option\":1}");
            AssertContains("PersonOnly", JsonHelper.Serialize(refused), "a run never answers for a person");

            using McpToolClient harness = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", owner.BearerToken);
            await harness.InitializeAsync();
            AssertContains("Forbidden", JsonHelper.Serialize(await harness.CallToolResultAsync("answer_escalation", "{\"escalationId\":\"" + raised.Id + "\",\"option\":1}")), "nor does a harness token");

            string path = "/api/v1/escalations/" + raised.Id;
            AssertEqual(HttpStatusCode.NotFound, (await outside.GetAsync(path)).StatusCode, "another tenant");
            AssertEqual(HttpStatusCode.Forbidden, (await PostAsync(bearer, path + "/answer", new { Option = 1 })).StatusCode, "a token");
            AssertEqual(HttpStatusCode.BadRequest, (await PostAsync(person, path + "/answer", new { })).StatusCode, "an empty answer");
            EnumerationResult<InboxItem> inbox = await JsonHelper.DeserializeAsync<EnumerationResult<InboxItem>>(await PostAsync(person, "/api/v1/inbox/enumerate", new { MaxResults = 100 }));
            InboxItem item = inbox.Objects.Single(i => i.Id == raised.Id);
            AssertEqual("9090", item.Recommendation);
            AssertEqual("Esc lead", item.AskedBy);
            HttpResponseMessage answered = await PostAsync(person, "/api/v1/inbox/" + raised.Id + "/answer", new { Option = "choose", Choice = "2", Reason = "Tell the proxy team" });
            AssertEqual(HttpStatusCode.OK, answered.StatusCode, await answered.Content.ReadAsStringAsync());
            EscalationDetail detail = await JsonHelper.DeserializeAsync<EscalationDetail>(await person.GetAsync(path));
            AssertEqual(2, detail.Escalation.AnswerOption);
            AssertEqual(owner.UserId, detail.Escalation.AnsweredByUserId);
            AssertEqual(HttpStatusCode.Conflict, (await PostAsync(person, path + "/answer", new { Option = 1 })).StatusCode, "once");
            InboxDismissResult dismissed = await JsonHelper.DeserializeAsync<InboxDismissResult>(await PostAsync(person, "/api/v1/inbox/dismiss", new { Ids = new[] { raised.Id } }));
            AssertEqual(raised.Id, dismissed.Kept.Single());
        }

        private static async Task DismissTaskAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "dismissown");
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "dismissother");
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient outside = stranger.CreateSessionClient(fx);
            string id;
            using (DatabaseDriver db = await OpenAsync(fx))
            {
                Job job = await db.Jobs.CreateAsync(new Job("Dismiss me", JobKindEnum.Sync) { TenantId = owner.TenantId, UserId = owner.UserId, Status = JobStatusEnum.Failed, ErrorReason = "network down" });
                id = job.Id;
            }

            object named = new { Ids = new[] { id } };
            AssertEqual(id, (await JsonHelper.DeserializeAsync<InboxDismissResult>(await PostAsync(outside, "/api/v1/inbox/dismiss", named))).Kept.Single(), "another tenant");
            await PostAsync(person, "/api/v1/inbox/dismiss", new { Ids = Array.Empty<string>() });
            AssertEqual(1, await ListedAsync(person, id, null), "no ids takes notices only");
            AssertEqual(id, (await JsonHelper.DeserializeAsync<InboxDismissResult>(await PostAsync(person, "/api/v1/inbox/dismiss", named))).Dismissed.Single());
            AssertEqual(0, await ListedAsync(person, id, null), "gone from the list");
            AssertEqual(0, await ListedAsync(person, id, "Snoozed"), "and not put aside");
            AssertEqual(HttpStatusCode.OK, (await person.GetAsync("/api/v1/jobs/" + id)).StatusCode, "the task stays");
        }

        private static async Task<int> ListedAsync(HttpClient client, string id, string? status)
        {
            EnumerationResult<InboxItem> page = await JsonHelper.DeserializeAsync<EnumerationResult<InboxItem>>(await PostAsync(client, "/api/v1/inbox/enumerate", new { MaxResults = 100, Status = status }));
            return page.Objects.Count(i => i.Id == id);
        }

        private static async Task DisputeAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "dspown");
            using HttpClient person = owner.CreateSessionClient(fx);
            using HttpClient bearer = owner.CreateClient(fx.BaseUrl);
            string id = "fnd_" + Guid.NewGuid().ToString("N").Substring(0, 12);
            using (DatabaseDriver db = await OpenAsync(fx))
            {
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                await new DisputeService(db, new LineageContext(db, fx.Settings, logging).Guard, logging).OpenAsync(new DisputeOpening
                {
                    FindingId = id, TenantId = owner.TenantId, UserId = owner.UserId, Subject = "No test",
                    Author = new DisputePosition { Text = "There is none." }, Addressee = new DisputePosition { Text = "It is covered." }
                });
            }

            string path = "/api/v1/disputes/" + id;
            AssertEqual(HttpStatusCode.Forbidden, (await PostAsync(bearer, path + "/decide", new { Decision = "Uphold", Reason = "x" })).StatusCode, "a token");
            AssertEqual(HttpStatusCode.BadRequest, (await PostAsync(person, path + "/decide", new { Decision = "Uphold" })).StatusCode, "no reason");
            Dispute decided = await JsonHelper.DeserializeAsync<Dispute>(await PostAsync(person, path + "/decide", new { Decision = "Overrule", Reason = "The suite covers it" }));
            AssertEqual(DisputeDecisionEnum.Overrule, decided.Decision);
            HttpResponseMessage again = await PostAsync(person, path + "/decide", new { Decision = "Uphold", Reason = "x" });
            AssertEqual(HttpStatusCode.Conflict, again.StatusCode);
            AssertContains("DisputeDecided", await again.Content.ReadAsStringAsync());
        }

        private static async Task FrozenAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "escfrz");
            using DatabaseDriver db = await OpenAsync(fx);
            Employee lead = await db.Employees.CreateAsync(new Employee { TenantId = owner.TenantId, Name = "Frozen lead", OwnerUserId = owner.UserId });
            Employee manager = await db.Employees.CreateAsync(new Employee { TenantId = owner.TenantId, Name = "Frozen manager", ParentEmployeeId = lead.Id, Duties = new List<DutyEnum> { DutyEnum.Manage } });
            Lineage lineage = new Lineage { TenantId = owner.TenantId, RootKind = LineageRootKindEnum.Schedule, RootEmployeeId = lead.Id };
            lineage.RootLineageId = lineage.Id;
            await db.Lineages.CreateAsync(lineage);
            Captain captain = await db.Captains.CreateAsync(new Captain("frz-" + Guid.NewGuid().ToString("N").Substring(0, 6)) { TenantId = owner.TenantId, UserId = owner.UserId, State = CaptainStateEnum.Working, Active = false });
            Mission mission = await db.Missions.CreateAsync(new Mission("Manage") { TenantId = owner.TenantId, UserId = owner.UserId, EmployeeId = manager.Id, EmployeeName = manager.Name, LineageId = lineage.Id, CaptainId = captain.Id, Status = MissionStatusEnum.InProgress });
            Escalation escalation = new Escalation { TenantId = owner.TenantId, UserId = owner.UserId, Question = "Which port?", QuestionKey = "which port", EmployeeId = manager.Id, HolderEmployeeId = manager.Id, Level = EscalationLevelEnum.Manager, LineageId = lineage.Id };
            await db.Escalations.CreateAsync(escalation, new EscalationStep { Step = EscalationStepEnum.Raised, ToEmployeeId = manager.Id });
            Dispute dispute = new Dispute { Id = "fnd_" + Guid.NewGuid().ToString("N").Substring(0, 12), TenantId = owner.TenantId, UserId = owner.UserId, Subject = "No test", HolderEmployeeId = manager.Id, Level = EscalationLevelEnum.Manager, LineageId = lineage.Id };
            await db.Disputes.CreateAsync(dispute);
            string token = await RunTokenFixture.ForMissionAsync(db, mission.Id);
            using McpToolClient run = new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", token);
            await run.InitializeAsync();
            using HttpClient rest = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) };
            rest.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

            string answer = "{\"escalationId\":\"" + escalation.Id + "\",\"answer\":\"8080\"}";
            string decide = "{\"findingId\":\"" + dispute.Id + "\",\"decision\":\"Uphold\",\"reason\":\"It stands\"}";
            foreach (FreezeScopeEnum scope in new[] { FreezeScopeEnum.Employee, FreezeScopeEnum.Subtree, FreezeScopeEnum.Lineage, FreezeScopeEnum.Tenant })
            {
                string? scopeId = scope == FreezeScopeEnum.Employee ? manager.Id : scope == FreezeScopeEnum.Subtree ? lead.Id : scope == FreezeScopeEnum.Lineage ? lineage.Id : null;
                Freeze freeze = await db.Freezes.CreateAsync(new Freeze { TenantId = owner.TenantId, Scope = scope, ScopeId = scopeId, Reason = "Stop", PlacedByUserId = owner.UserId });
                AssertContains("Frozen", JsonHelper.Serialize(await run.CallToolResultAsync("answer_escalation", answer)), "answer under " + scope);
                AssertContains("Frozen", JsonHelper.Serialize(await run.CallToolResultAsync("decide_dispute", decide)), "decide under " + scope);

                // REST knows no run: its token is nobody's there, frozen or not.
                foreach (string path in new[] { "/api/v1/escalations/" + escalation.Id + "/answer", "/api/v1/escalations/" + escalation.Id + "/pass-up", "/api/v1/disputes/" + dispute.Id + "/decide" })
                    AssertEqual(HttpStatusCode.Unauthorized, (await PostAsync(rest, path, new { Answer = "8080", Decision = "Uphold", Reason = "It stands" })).StatusCode, path + " under " + scope);
                AssertEqual(EscalationStateEnum.Open, (await db.Escalations.ReadAsync(escalation.Id))!.State);
                AssertEqual(manager.Id, (await db.Escalations.ReadAsync(escalation.Id))!.HolderEmployeeId);
                AssertEqual(DisputeStateEnum.Open, (await db.Disputes.ReadAsync(dispute.Id))!.State);
                AssertTrue(await db.Freezes.ReleaseAsync(freeze.Id, owner.UserId, "test", "Go on", DateTime.UtcNow));
            }

            Escalation answered = JsonHelper.Deserialize<Escalation>(await run.CallToolAsync("answer_escalation", answer));
            AssertEqual(manager.Id, answered.AnsweredByEmployeeId, "after the release");
            AssertEqual(DisputeStateEnum.Decided, JsonHelper.Deserialize<Dispute>(await run.CallToolAsync("decide_dispute", decide)).State);
        }

        private static Task<HttpResponseMessage> PostAsync(HttpClient client, string path, object body)
        {
            return client.PostAsync(path, JsonHelper.ToJsonContent(body));
        }

        private static async Task<DatabaseDriver> OpenAsync(E2EServerFixture fx)
        {
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            DatabaseDriver db = DatabaseDriverFactory.Create(fx.Settings.Database, quiet);
            await db.InitializeAsync();
            return db;
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this)), tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
