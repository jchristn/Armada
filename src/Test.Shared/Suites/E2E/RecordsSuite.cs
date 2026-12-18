namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The records of AG-2.25 to AG-2.27 on a running Admiral: idempotency keys over REST and MCP, the attention ledger
    /// behind the decision routes, the attribution of events, and the agent audit over REST and the WebSocket.
    /// </summary>
    public sealed class RecordsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Records";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("rest_replay", "A repeated create gets the first answer and the replay header, and makes nothing", TestTags.Positive, RestReplayAsync),
                Case("rest_refusals", "Another body under the key is 409 IdempotencyConflict, a key that is too long is 400, and a refused create frees its key", TestTags.Negative, RestRefusalsAsync),
                Case("rest_concurrent", "Concurrent repeats make one fleet and all get it", TestTags.Positive, RestConcurrentAsync),
                Case("credential_not_replayed", "A repeated credential create returns the id, not the token, and the token is nowhere in the table", TestTags.Negative, CredentialAsync),
                Case("attention_from_routes", "A cancelled mission leaves one ledger row with what the client told, its event names the person, and a refused act leaves none", TestTags.Positive, AttentionAsync),
                Case("audit_routes", "The audit is listed, read, exported and commanded for its tenant only", TestTags.Negative, AuditAsync),
                new TestCaseDescriptor(SuiteId, "mcp_key", "An MCP tool lists idempotencyKey, runs once for it and refuses another request under it", ct => McpAsync(), tags: new List<string> { TestTags.EndToEnd, TestTags.Positive })
            };
            return new TestSuiteDescriptor(SuiteId, "Idempotency, attention and agent audit on a running Admiral", cases);
        }

        private static async Task RestReplayAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "rec-replay").ConfigureAwait(false);
            using HttpClient http = owner.CreateClient(fx.BaseUrl);
            using HttpResponseMessage first = await CreateFleetAsync(http, "once", "key-1").ConfigureAwait(false);
            using HttpResponseMessage second = await CreateFleetAsync(http, "once", "key-1").ConfigureAwait(false);
            AssertEqual(201, (int)first.StatusCode);
            AssertEqual(201, (int)second.StatusCode, "the status of the first answer");
            AssertFalse(first.Headers.Contains("Idempotency-Replayed"));
            AssertEqual("true", second.Headers.GetValues("Idempotency-Replayed").Single());
            AssertEqual(await first.Content.ReadAsStringAsync().ConfigureAwait(false), await second.Content.ReadAsStringAsync().ConfigureAwait(false));
            AssertEqual(1, await FleetsAsync(http, "once").ConfigureAwait(false));

            E2ETenantUser other = await E2ETenantUser.CreateAsync(fx.AuthClient, "rec-replay-b").ConfigureAwait(false);
            using HttpClient stranger = other.CreateClient(fx.BaseUrl);
            using HttpResponseMessage theirs = await CreateFleetAsync(stranger, "once too", "key-1").ConfigureAwait(false);
            AssertEqual(201, (int)theirs.StatusCode, "not a conflict");
            AssertFalse(theirs.Headers.Contains("Idempotency-Replayed"), "another tenant's key");
            AssertEqual(1, await FleetsAsync(stranger, "once too").ConfigureAwait(false));
        }

        private static async Task RestRefusalsAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "rec-refuse").ConfigureAwait(false);
            using HttpClient http = owner.CreateClient(fx.BaseUrl);
            using HttpResponseMessage first = await CreateFleetAsync(http, "one", "key").ConfigureAwait(false);
            using HttpResponseMessage conflict = await CreateFleetAsync(http, "two", "key").ConfigureAwait(false);
            AssertEqual(409, (int)conflict.StatusCode);
            AssertContains("IdempotencyConflict", await conflict.Content.ReadAsStringAsync().ConfigureAwait(false));
            AssertEqual(0, await FleetsAsync(http, "two").ConfigureAwait(false));
            using HttpResponseMessage tooLong = await CreateFleetAsync(http, "three", new string('k', 129)).ConfigureAwait(false);
            AssertEqual(400, (int)tooLong.StatusCode);

            using HttpResponseMessage refused = await PostAsync(http, "/api/v1/employees", new { Name = "" }, "corrected").ConfigureAwait(false);
            AssertEqual(400, (int)refused.StatusCode);
            using HttpResponseMessage corrected = await PostAsync(http, "/api/v1/employees", new { Name = "Corrected" }, "corrected").ConfigureAwait(false);
            AssertEqual(201, (int)corrected.StatusCode, await corrected.Content.ReadAsStringAsync().ConfigureAwait(false));
        }

        private static async Task RestConcurrentAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "rec-together").ConfigureAwait(false);
            using HttpClient http = owner.CreateClient(fx.BaseUrl);
            HttpResponseMessage[] answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => CreateFleetAsync(http, "together", "key"))).ConfigureAwait(false);
            HashSet<string> ids = new HashSet<string>();
            foreach (HttpResponseMessage answer in answers)
            {
                AssertEqual(201, (int)answer.StatusCode);
                ids.Add((await JsonHelper.DeserializeAsync<Fleet>(answer).ConfigureAwait(false)).Id);
            }

            AssertEqual(1, ids.Count);
            AssertEqual(7, answers.Count(a => a.Headers.Contains("Idempotency-Replayed")));
            AssertEqual(1, await FleetsAsync(http, "together").ConfigureAwait(false));
            foreach (HttpResponseMessage answer in answers) answer.Dispose();
        }

        private static async Task CredentialAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "rec-secret").ConfigureAwait(false);
            using HttpClient http = owner.CreateSessionClient(fx);
            object body = new { TenantId = owner.TenantId, UserId = owner.UserId, Name = "second" };
            using HttpResponseMessage first = await PostAsync(http, "/api/v1/credentials", body, "secret").ConfigureAwait(false);
            string answer = await first.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(201, (int)first.StatusCode, answer);
            Credential made = JsonHelper.Deserialize<Credential>(answer);
            AssertFalse(String.IsNullOrEmpty(made.BearerToken));
            using HttpResponseMessage second = await PostAsync(http, "/api/v1/credentials", body, "secret").ConfigureAwait(false);
            string replay = await second.Content.ReadAsStringAsync().ConfigureAwait(false);
            IdempotentReplayNotice notice = JsonHelper.Deserialize<IdempotentReplayNotice>(replay);
            AssertEqual(208, (int)second.StatusCode, "not the answer of the first call");
            AssertEqual("true", second.Headers.GetValues("Idempotency-Replayed").Single());
            AssertEqual(made.Id + "|True", notice.Id + "|" + notice.ValueShownOnce);
            AssertFalse(replay.Contains(made.BearerToken, StringComparison.Ordinal));
            using DatabaseDriver db = await OpenAsync(fx).ConfigureAwait(false);
            IdempotencyRecord stored = (await db.IdempotencyKeys.ReadAsync(owner.TenantId + "/" + owner.UserId, "secret").ConfigureAwait(false))!;
            AssertNull(stored.Answer);
            AssertEqual(made.Id, stored.SubjectId);
        }

        private static async Task AttentionAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "rec-attend").ConfigureAwait(false);
            using HttpClient http = owner.CreateClient(fx.BaseUrl);
            using DatabaseDriver db = await OpenAsync(fx).ConfigureAwait(false);
            Mission mission = await db.Missions.CreateAsync(new Mission("to cancel", "d") { TenantId = owner.TenantId, UserId = owner.UserId }).ConfigureAwait(false);
            using HttpResponseMessage refused = await http.PostAsync("/api/v1/missions/" + mission.Id + "/review/approve", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
            AssertTrue((int)refused.StatusCode >= 400, "nothing to review");
            using HttpResponseMessage cancelled = await http.DeleteAsync("/api/v1/missions/" + mission.Id + "?attentionClient=Mobile&attentionOpenMs=1500&attentionFollowedLink=true").ConfigureAwait(false);
            AssertTrue(cancelled.IsSuccessStatusCode, "cancel " + (int)cancelled.StatusCode);
            // The row is written just after the answer is sent.
            List<AttentionEvent> rows = new List<AttentionEvent>();
            for (int i = 0; i < 100 && rows.Count == 0; i++)
            {
                await Task.Delay(50).ConfigureAwait(false);
                rows = await db.AttentionEvents.EnumerateAsync(owner.TenantId, DateTime.UtcNow.AddHours(-1), DateTime.UtcNow.AddHours(1)).ConfigureAwait(false);
            }

            AttentionEvent row = rows.Single();
            AssertEqual("Cancelled|" + mission.Id + "|" + owner.UserId + "|Mobile|1500|True|True", String.Join("|", row.Act, row.MissionId, row.UserId, row.Client, row.OpenMs, row.FollowedLink, row.CountsAsAttention));

            using HttpResponseMessage made = await PostAsync(http, "/api/v1/employees", new { Name = "Attributed" }, "e").ConfigureAwait(false);
            AssertEqual(201, (int)made.StatusCode);
            List<ArmadaEvent> events = (await db.Events.EnumerateRecentAsync(500).ConfigureAwait(false)).Where(e => e.TenantId == owner.TenantId).ToList();
            AssertTrue(events.Count > 0, "an event of the tenant");
            AssertTrue(events.All(e => e.TriggerKind == WorkTriggerKindEnum.Person), String.Join(", ", events.Select(e => e.EventType + "=" + e.TriggerKind)));
        }

        private static async Task AuditAsync(E2EServerFixture fx)
        {
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(fx.AuthClient, "rec-audit").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "rec-audit-b").ConfigureAwait(false);
            using DatabaseDriver db = await OpenAsync(fx).ConfigureAwait(false);
            AgentAct act = new AgentAct { TenantId = owner.TenantId, UserId = owner.UserId, EmployeeId = "emp_auditor", Tool = "dispatch", Result = AgentActResultEnum.Succeeded, TurnId = "trn_e2e" };
            AgentAct read = new AgentAct { TenantId = owner.TenantId, UserId = owner.UserId, EmployeeId = "emp_auditor", Tool = "status", ReadOnly = true, Result = AgentActResultEnum.Succeeded };
            await db.AgentActs.CreateAsync(new[] { act, read }).ConfigureAwait(false);

            using ArmadaClient mine = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = owner.BearerToken });
            using ArmadaClient theirs = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = stranger.BearerToken });
            AssertEqual(act.Id, (await mine.AgentAudit.EnumerateAsync().ConfigureAwait(false))!.Objects.Single().Id, "reads are left out");
            AssertEqual(2L, (await mine.AgentAudit.EnumerateAsync(new AgentActQuery { IncludeReads = true, EmployeeId = "emp_auditor" }).ConfigureAwait(false))!.TotalRecords);
            AssertEqual("dispatch", (await mine.AgentAudit.GetAsync(act.Id).ConfigureAwait(false))!.Tool);
            string csv = (await mine.AgentAudit.ExportAsync(new AgentActQuery { TurnId = "trn_e2e" }).ConfigureAwait(false))!;
            AssertEqual(2, csv.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length, csv);
            AssertContains(act.Id, csv);

            AssertEqual(0L, (await theirs.AgentAudit.EnumerateAsync(new AgentActQuery { IncludeReads = true }).ConfigureAwait(false))!.TotalRecords);
            AssertFalse((await theirs.AgentAudit.ExportAsync(new AgentActQuery()).ConfigureAwait(false))!.Contains("aga_", StringComparison.Ordinal));
            try
            {
                await theirs.AgentAudit.GetAsync(act.Id).ConfigureAwait(false);
                AssertTrue(false, "another tenant read the act");
            }
            catch (ArmadaApiException ex)
            {
                AssertEqual(404, ex.StatusCode);
            }

            using HttpResponseMessage wrong = await fx.AuthClient.GetAsync("/api/v1/audit/agents/export?decision=Perhaps").ConfigureAwait(false);
            AssertEqual(400, (int)wrong.StatusCode);
            using HttpResponseMessage nobody = await fx.UnauthClient.GetAsync("/api/v1/audit/agents/" + act.Id).ConfigureAwait(false);
            AssertEqual(401, (int)nobody.StatusCode);

            using ArmadaSocket socket = new ArmadaSocket(new ArmadaSocketOptions(fx.BaseUrl, () => owner.BearerToken));
            TaskCompletionSource snapshot = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            socket.MessageReceived += (sender, message) => { if (message.Type == ArmadaEventTypes.StatusSnapshot) snapshot.TrySetResult(); };
            socket.Start();
            await snapshot.Task.WaitAsync(TimeSpan.FromSeconds(15)).ConfigureAwait(false);
            AssertEqual(act.Id, (await socket.CommandAsync<EnumerationResult<AgentAct>>("list_agent_acts").ConfigureAwait(false))!.Objects.Single().Id);
            AssertEqual(act.Id, (await socket.CommandAsync<AgentAct>("get_agent_act", new ArmadaSocketCommand(act.Id)).ConfigureAwait(false))!.Id);
        }

        private static async Task McpAsync()
        {
            using SecurityTestServer fx = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            await fx.StartAsync().ConfigureAwait(false);
            using HttpClient rest = fx.CreateRestClient(true);
            E2ETenantUser owner = await E2ETenantUser.CreateAsync(rest, "rec-mcp").ConfigureAwait(false);
            using HttpClient mcp = fx.CreateMcpClient(false);
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", owner.BearerToken);
            string first = await McpTestCalls.CallToolAsync(mcp, "create_employee", new { name = "Once", idempotencyKey = "mcp-1" }).ConfigureAwait(false);
            string second = await McpTestCalls.CallToolAsync(mcp, "create_employee", new { name = "Once", idempotencyKey = "mcp-1" }).ConfigureAwait(false);
            AssertContains("Once", first);
            AssertFalse(first.Contains("idempotencyReplayed", StringComparison.Ordinal));
            AssertContains("idempotencyReplayed", second);
            AssertContains("IdempotencyConflict", await McpTestCalls.CallToolAsync(mcp, "create_employee", new { name = "Twice", idempotencyKey = "mcp-1" }).ConfigureAwait(false));
            using HttpClient http = owner.CreateClient(rest.BaseAddress!.ToString().TrimEnd('/'));
            using HttpResponseMessage page = await http.PostAsync("/api/v1/employees/enumerate", JsonHelper.ToJsonContent(new { MaxResults = 1000 })).ConfigureAwait(false);
            List<Employee> employees = (await JsonHelper.DeserializeAsync<EnumerationResult<Employee>>(page).ConfigureAwait(false)).Objects;
            AssertEqual(1, employees.Count(e => e.Name == "Once"));
            AssertEqual(0, employees.Count(e => e.Name == "Twice"));
            string audit = await McpTestCalls.CallToolAsync(mcp, "enumerate", new { entityType = "agent_audit" }).ConfigureAwait(false);
            AssertContains("TotalRecords", audit, "a person reads an empty audit, not an unknown type");
        }

        private static Task<HttpResponseMessage> CreateFleetAsync(HttpClient http, string name, string key)
        {
            return PostAsync(http, "/api/v1/fleets", new { Name = name }, key);
        }

        private static async Task<HttpResponseMessage> PostAsync(HttpClient http, string path, object body, string key)
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonHelper.ToJsonContent(body) };
            request.Headers.Add("Idempotency-Key", key);
            return await http.SendAsync(request).ConfigureAwait(false);
        }

        private static async Task<int> FleetsAsync(HttpClient http, string name)
        {
            using HttpResponseMessage page = await http.PostAsync("/api/v1/fleets/enumerate", JsonHelper.ToJsonContent(new { MaxResults = 1000 })).ConfigureAwait(false);
            return (await JsonHelper.DeserializeAsync<EnumerationResult<Fleet>>(page).ConfigureAwait(false)).Objects.Count(f => f.Name == name);
        }

        private static async Task<DatabaseDriver> OpenAsync(E2EServerFixture fx)
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            DatabaseDriver db = DatabaseDriverFactory.Create(new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(fx.TempDir, "armada.db") }, logging);
            await db.InitializeAsync().ConfigureAwait(false);
            return db;
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false)).ConfigureAwait(false),
                tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
