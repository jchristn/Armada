namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Triggers;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Triggers end to end (AG-5.7, AG-5.8): the client, signed deliveries posted to the in-process Admiral with no
    /// credential, a GitHub issue that becomes one objective, an Event trigger the Admiral's own events fire, the socket
    /// commands and the MCP tools. Nothing calls an outside network.
    /// </summary>
    public sealed class TriggersApiSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Triggers";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Triggers over REST, webhooks, WebSocket and MCP", new List<TestCaseDescriptor>
            {
                Case("client_round_trip", "The client creates, reads by name, lists, changes, tests and deletes a trigger; another tenant sees none", TestTags.Positive, ClientAsync),
                Case("signed_webhook", "A signed delivery answers 202 and is listed as a fire; a replay 200 Replayed; a wrong signature 401 BadSignature", TestTags.Negative, WebhookAsync),
                Case("github_issue_is_one_objective", "Two deliveries about one issue make one objective; a ping is ignored", TestTags.Positive, GitHubAsync),
                Case("workflow_run_moves_a_release", "A signed word of GitHub about a workflow run makes the release read it at once; an unsigned one does nothing", TestTags.Negative, WorkflowRunAsync),
                Case("event_trigger_fires", "An event the Admiral writes fires an Event trigger of its tenant", TestTags.Positive, EventAsync),
                Case("body_limit_without_length", "A chunked body with no length, to a trigger or a Teams connection, is refused near 256 KiB and not read whole (O-28)", TestTags.Negative, BodyLimitAsync),
                Case("socket_and_mcp", "The socket commands list and read triggers; the MCP tools refuse a token, which is not a person", TestTags.Negative, SocketAndMcpAsync)
            });
        }

        private static async Task ClientAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "trg-c").ConfigureAwait(false);
            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "trg-c2").ConfigureAwait(false);
            using ArmadaClient client = await PersonAsync(fx, admin).ConfigureAwait(false);
            using ArmadaClient other = Client(fx, stranger);
            Employee employee = await HireAsync(client, "Pager").ConfigureAwait(false);

            TriggerWriteResult created = (await client.Triggers.CreateAsync(new TriggerWriteRequest { Name = "pager", Kind = TriggerKindEnum.Webhook, TargetKind = TriggerTargetKindEnum.Employee, Employee = employee.Name }).ConfigureAwait(false))!;
            AssertStartsWith("trg_", created.Trigger.Id);
            AssertStartsWith("whsec_", created.SigningSecret ?? "");
            AssertEqual(employee.Id, created.Trigger.EmployeeId, "named by name, stored by id");
            AssertEqual("/api/v1/triggers/" + created.Trigger.Id + "/webhook", created.Trigger.WebhookPath);
            Trigger read = (await client.Triggers.GetAsync("pager").ConfigureAwait(false))!;
            AssertEqual(created.Trigger.Id, read.Id);
            AssertEqual(1L, (await client.Triggers.EnumerateAsync(new TriggerEnumerateRequest { Kind = TriggerKindEnum.Webhook }).ConfigureAwait(false))!.TotalRecords);
            AssertEqual(0L, (await client.Triggers.EnumerateAsync(new TriggerEnumerateRequest { Kind = TriggerKindEnum.GitHub }).ConfigureAwait(false))!.TotalRecords);
            AssertEqual(0L, (await other.Triggers.ListAsync().ConfigureAwait(false))!.TotalRecords, "another tenant");
            await ExpectAsync(404, null, () => other.Triggers.GetAsync(created.Trigger.Id)).ConfigureAwait(false);

            TriggerWriteResult changed = (await client.Triggers.UpdateAsync("pager", new TriggerWriteRequest { RatePerMinute = 5, Enabled = false }).ConfigureAwait(false))!;
            AssertEqual(5, changed.Trigger.RatePerMinute);
            AssertFalse(changed.Trigger.Enabled);
            AssertNull(changed.SigningSecret);
            TriggerTestResult test = (await client.Triggers.TestAsync("pager", new TriggerTestRequest { Payload = "{\"x\":1}" }).ConfigureAwait(false))!;
            AssertEqual(TriggerStartKindEnum.Wake, test.WouldStart);
            AssertNull(test.Fire);
            AssertContains("{\"x\":1}", test.Delivered!, "the preview shows the payload the employee would read");
            await ExpectAsync(400, null, () => client.Triggers.CreateAsync(new TriggerWriteRequest { Name = "bad", Kind = TriggerKindEnum.Event, TargetKind = TriggerTargetKindEnum.Employee, Employee = employee.Id })).ConfigureAwait(false);
            await ExpectAsync(409, null, () => client.Triggers.CreateAsync(new TriggerWriteRequest { Name = "pager", Kind = TriggerKindEnum.Webhook, TargetKind = TriggerTargetKindEnum.Employee, Employee = employee.Id })).ConfigureAwait(false);
            await ExpectAsync(400, "AuthorityNotHeld", () => client.Triggers.CreateAsync(new TriggerWriteRequest { Name = "wide", Kind = TriggerKindEnum.Webhook, TargetKind = TriggerTargetKindEnum.Employee, Employee = employee.Id, AuthorityKinds = new List<AuthorityKindEnum> { AuthorityKindEnum.Hire } })).ConfigureAwait(false);

            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "trg-c3", false, admin.TenantId).ConfigureAwait(false);
            using ArmadaClient user = await PersonAsync(fx, member).ConfigureAwait(false);
            using ArmadaClient token = Client(fx, admin);
            await ExpectAsync(403, "PersonOnly", () => token.Triggers.DeleteAsync("pager")).ConfigureAwait(false);
            AssertEqual(1L, (await user.Triggers.ListAsync().ConfigureAwait(false))!.TotalRecords, "a member reads");
            await ExpectAsync(403, null, () => user.Triggers.DeleteAsync("pager")).ConfigureAwait(false);
            await client.Triggers.DeleteAsync("pager").ConfigureAwait(false);
            await ExpectAsync(404, null, () => client.Triggers.GetAsync("pager")).ConfigureAwait(false);
        }

        private static async Task WebhookAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "trg-w").ConfigureAwait(false);
            using ArmadaClient client = await PersonAsync(fx, admin).ConfigureAwait(false);
            Employee employee = await HireAsync(client, "Deployer").ConfigureAwait(false);
            TriggerWriteResult created = (await client.Triggers.CreateAsync(new TriggerWriteRequest { Name = "deploys", Kind = TriggerKindEnum.Webhook, TargetKind = TriggerTargetKindEnum.Employee, Employee = employee.Id }).ConfigureAwait(false))!;
            string body = "{\"service\":\"api\",\"status\":\"failed\"}";
            long t = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string signature = TriggerSignature.SignArmada(created.SigningSecret!, t, Encoding.UTF8.GetBytes(body));

            using HttpClient sender = new HttpClient { BaseAddress = new Uri(fx.BaseUrl), Timeout = TimeSpan.FromSeconds(30) };
            using HttpResponseMessage accepted = await PostAsync(sender, created.Trigger.WebhookPath!, body, TriggerSignature.ArmadaHeader, signature).ConfigureAwait(false);
            AssertEqual(202, (int)accepted.StatusCode, await accepted.Content.ReadAsStringAsync().ConfigureAwait(false));
            TriggerReceipt receipt = (await JsonHelper.DeserializeAsync<TriggerReceipt>(accepted).ConfigureAwait(false));
            AssertStartsWith("tfr_", receipt.FireId ?? "");

            using HttpResponseMessage replayed = await PostAsync(sender, created.Trigger.WebhookPath!, body, TriggerSignature.ArmadaHeader, signature).ConfigureAwait(false);
            AssertEqual(200, (int)replayed.StatusCode);
            AssertContains("Replayed", await replayed.Content.ReadAsStringAsync().ConfigureAwait(false));
            using HttpResponseMessage forged = await PostAsync(sender, created.Trigger.WebhookPath!, body, TriggerSignature.ArmadaHeader, "t=" + t + ",v1=" + new string('0', 64)).ConfigureAwait(false);
            AssertEqual(401, (int)forged.StatusCode);
            AssertContains("BadSignature", await forged.Content.ReadAsStringAsync().ConfigureAwait(false));
            using HttpResponseMessage unsigned = await PostAsync(sender, created.Trigger.WebhookPath!, body, null, null).ConfigureAwait(false);
            AssertEqual(401, (int)unsigned.StatusCode);
            using HttpResponseMessage missing = await PostAsync(sender, "/api/v1/triggers/trg_missing/webhook", body, TriggerSignature.ArmadaHeader, signature).ConfigureAwait(false);
            AssertEqual(404, (int)missing.StatusCode);

            EnumerationResult<TriggerFire> fires = (await client.Triggers.EnumerateFiresAsync("deploys").ConfigureAwait(false))!;
            AssertEqual(4L, fires.TotalRecords, "accepted, replayed and two refused");
            AssertEqual(2, fires.Objects.Count(f => f.Outcome == TriggerFireOutcomeEnum.BadSignature));
            TriggerFire fire = (await client.Triggers.GetFireAsync("deploys", receipt.FireId!).ConfigureAwait(false))!;
            AssertEqual(TriggerFireOutcomeEnum.Accepted, fire.Outcome);
            AssertContains("status", fire.Payload ?? "", "one fire holds its payload");
            AssertEqual(1L, (await client.Triggers.EnumerateFiresAsync("deploys", new TriggerEnumerateRequest { Outcome = TriggerFireOutcomeEnum.Replayed }).ConfigureAwait(false))!.TotalRecords);
        }

        private static async Task GitHubAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "trg-g").ConfigureAwait(false);
            using ArmadaClient client = await PersonAsync(fx, admin).ConfigureAwait(false);
            Employee employee = await HireAsync(client, "Triage").ConfigureAwait(false);
            TriggerWriteResult created = (await client.Triggers.CreateAsync(new TriggerWriteRequest
            {
                Name = "issues", Kind = TriggerKindEnum.GitHub, TargetKind = TriggerTargetKindEnum.IntakeRule, Employee = employee.Id, Filter = "acme/web",
                LabelMappings = new List<TriggerLabelMapping> { new TriggerLabelMapping { Label = "bug", Kind = ObjectiveKindEnum.Bug } }
            }).ConfigureAwait(false))!;
            using HttpClient sender = new HttpClient { BaseAddress = new Uri(fx.BaseUrl), Timeout = TimeSpan.FromSeconds(30) };
            string secret = created.SigningSecret!;
            foreach (string[] delivery in new[] { new[] { "issues", Issue("opened", "Checkout breaks"), "g-1" }, new[] { "issues", Issue("labeled", "Checkout breaks"), "g-2" }, new[] { "ping", "{\"zen\":\"keep it simple\"}", "g-3" } })
            {
                byte[] bytes = Encoding.UTF8.GetBytes(delivery[1]);
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, created.Trigger.WebhookPath) { Content = new ByteArrayContent(bytes) };
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                request.Headers.Add(TriggerSignature.GitHubHeader, TriggerSignature.SignGitHub(secret, bytes));
                request.Headers.Add(TriggerSignature.GitHubEventHeader, delivery[0]);
                request.Headers.Add(TriggerSignature.GitHubDeliveryHeader, delivery[2]);
                using HttpResponseMessage response = await sender.SendAsync(request).ConfigureAwait(false);
                AssertEqual(delivery[0] == "ping" ? 200 : 202, (int)response.StatusCode, delivery[2] + ": " + await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            }

            List<Objective> objectives = (await fx.Server.Database.Objectives.EnumerateAsync(admin.TenantId).ConfigureAwait(false)).Where(o => o.SourceId == "acme/web#7").ToList();
            AssertEqual(1, objectives.Count, "one objective per issue");
            AssertEqual(ObjectiveKindEnum.Bug, objectives[0].Kind);
            AssertEqual(Objective.GitHubSourceProvider, objectives[0].SourceProvider);
            AssertEqual(1L, (await client.Triggers.EnumerateFiresAsync("issues", new TriggerEnumerateRequest { Outcome = TriggerFireOutcomeEnum.Ignored }).ConfigureAwait(false))!.TotalRecords, "the ping");
        }

        private static async Task WorkflowRunAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "trg-r").ConfigureAwait(false);
            using ArmadaClient client = await PersonAsync(fx, admin).ConfigureAwait(false);
            Employee employee = await HireAsync(client, "Releaser").ConfigureAwait(false);
            string repository = "acme/rel-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            const string commit = "1111111111111111111111111111111111111111";
            Vessel vessel = (await client.Vessels.CreateAsync(new Vessel("followed", "https://github.com/" + repository + ".git")).ConfigureAwait(false))!;
            vessel = (await fx.Server.Database.Vessels.ReadAsync(vessel.Id).ConfigureAwait(false))!;
            vessel.GitHubTokenOverride = PublishingFixture.Canary;
            await fx.Server.Database.Vessels.UpdateAsync(vessel).ConfigureAwait(false);
            ReleaseWorkflow workflow = new ReleaseWorkflow { ReleaseId = "rel_followed_" + Guid.NewGuid().ToString("N").Substring(0, 8), TenantId = admin.TenantId, VesselId = vessel.Id, Workflow = "release.yml", Version = "2.0.0", Commit = commit, TagName = "v2.0.0", ApprovalId = "rla_followed", State = ReleaseWorkflowStateEnum.Started, RunId = 77 };
            AssertTrue(await fx.Server.Database.ReleaseWorkflows.TryClaimAsync(workflow).ConfigureAwait(false));
            string run = "/repos/" + repository + "/actions/runs/77";
            fx.GitHub.Json("GET", run, "{\"id\":77,\"html_url\":\"https://github.example/runs/77\",\"head_sha\":\"" + commit + "\",\"head_branch\":\"main\",\"event\":\"workflow_dispatch\",\"status\":\"completed\",\"conclusion\":\"failure\",\"created_at\":\"2026-12-18T09:00:00Z\"}");
            TriggerWriteResult created = (await client.Triggers.CreateAsync(new TriggerWriteRequest
            {
                Name = "runs", Kind = TriggerKindEnum.GitHub, TargetKind = TriggerTargetKindEnum.Employee, Employee = employee.Id, Filter = repository, EventTypes = new List<string> { "workflow_run" }
            }).ConfigureAwait(false))!;

            // The delivery claims success. GitHub says failure, and that is what counts.
            byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { action = "completed", repository = new { full_name = repository }, workflow_run = new { id = 77, name = "release", status = "completed", conclusion = "success" } }));
            using HttpClient sender = new HttpClient { BaseAddress = new Uri(fx.BaseUrl), Timeout = TimeSpan.FromSeconds(30) };
            foreach (bool signed in new[] { false, true })
            {
                int before = fx.GitHub.CountFor("GET", run);
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, created.Trigger.WebhookPath) { Content = new ByteArrayContent(bytes) };
                request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                request.Headers.Add(TriggerSignature.GitHubHeader, TriggerSignature.SignGitHub(signed ? created.SigningSecret! : "whsec_wrong", bytes));
                request.Headers.Add(TriggerSignature.GitHubEventHeader, "workflow_run");
                request.Headers.Add(TriggerSignature.GitHubDeliveryHeader, "r-" + signed);
                using HttpResponseMessage response = await sender.SendAsync(request).ConfigureAwait(false);
                AssertEqual(signed ? 202 : 401, (int)response.StatusCode, await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                if (signed) continue;
                await Task.Delay(1500).ConfigureAwait(false);
                AssertEqual(before, fx.GitHub.CountFor("GET", run), "an unsigned delivery asks nothing");
            }

            AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await fx.Server.Database.ReleaseWorkflows.ReadAsync(admin.TenantId, workflow.ReleaseId).ConfigureAwait(false))!.State == ReleaseWorkflowStateEnum.Failed, 15000).ConfigureAwait(false), "read long before the next pass");
        }

        private static async Task EventAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "trg-e").ConfigureAwait(false);
            using ArmadaClient client = await PersonAsync(fx, admin).ConfigureAwait(false);
            Employee employee = await HireAsync(client, "Watcher").ConfigureAwait(false);
            await client.Triggers.CreateAsync(new TriggerWriteRequest { Name = "failures", Kind = TriggerKindEnum.Event, TargetKind = TriggerTargetKindEnum.Employee, Employee = employee.Id, EventTypes = new List<string> { "mission.failed" } }).ConfigureAwait(false);
            await Task.Delay(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
            await fx.Server.Database.Events.CreateAsync(new ArmadaEvent("mission.failed", "Mission failed: e2e") { TenantId = admin.TenantId, MissionId = "msn_trigger_e2e" }).ConfigureAwait(false);

            Stopwatch waited = Stopwatch.StartNew();
            long found = 0;
            while (waited.Elapsed < TimeSpan.FromSeconds(30) && found == 0)
            {
                found = (await client.Triggers.EnumerateFiresAsync("failures").ConfigureAwait(false))!.TotalRecords;
                if (found == 0) await Task.Delay(500).ConfigureAwait(false);
            }

            AssertEqual(1L, found, "the event fired the trigger");
            TriggerFire fire = (await client.Triggers.EnumerateFiresAsync("failures").ConfigureAwait(false))!.Objects.Single();
            AssertEqual("mission.failed", fire.EventName);
            AssertEqual(TriggerFireOutcomeEnum.Accepted, fire.Outcome);
        }

        private static async Task SocketAndMcpAsync(E2EServerFixture fx)
        {
            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "trg-s").ConfigureAwait(false);
            using ArmadaClient client = await PersonAsync(fx, admin).ConfigureAwait(false);
            Employee employee = await HireAsync(client, "Socket Exec").ConfigureAwait(false);

            using HttpClient mcp = new HttpClient { BaseAddress = fx.McpClient.BaseAddress, Timeout = TimeSpan.FromSeconds(30) };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.BearerToken);
            string refused = await CallAsync(mcp, "create_trigger", new { name = "from-mcp", kind = "Webhook", targetKind = "Employee", employee = employee.Id }).ConfigureAwait(false);
            AssertContains("PersonOnly", refused, "a person's token is not a person");
            AssertFalse(refused.Contains("whsec_", StringComparison.Ordinal));
            await client.Triggers.CreateAsync(new TriggerWriteRequest { Name = "from-mcp", Kind = TriggerKindEnum.Webhook, TargetKind = TriggerTargetKindEnum.Employee, Employee = employee.Id }).ConfigureAwait(false);
            AssertContains("PersonOnly", await CallAsync(mcp, "test_trigger", new { triggerId = "from-mcp", payload = "{}" }).ConfigureAwait(false));
            AssertContains("from-mcp", await CallAsync(mcp, "enumerate", new { entityType = "triggers" }).ConfigureAwait(false), "a token reads");

            E2ETenantUser member = await E2ETenantUser.CreateAsync(fx.AuthClient, "trg-s2", false, admin.TenantId).ConfigureAwait(false);
            using HttpClient memberMcp = new HttpClient { BaseAddress = fx.McpClient.BaseAddress, Timeout = TimeSpan.FromSeconds(30) };
            memberMcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", member.BearerToken);
            AssertContains("PersonOnly", await CallAsync(memberMcp, "delete_trigger", new { triggerId = "from-mcp" }).ConfigureAwait(false));

            string session = (await TestAdmin.SignInAsync(fx.Server, admin.TenantId, admin.UserId).ConfigureAwait(false)).Session;
            using ArmadaSocket socket = new ArmadaSocket(new ArmadaSocketOptions(fx.BaseUrl, () => session));
            TaskCompletionSource snapshot = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            socket.MessageReceived += (sender, message) => { if (message.Type == ArmadaEventTypes.StatusSnapshot) snapshot.TrySetResult(); };
            socket.Start();
            AssertTrue(await Task.WhenAny(snapshot.Task, Task.Delay(15000)).ConfigureAwait(false) == snapshot.Task, "the socket is connected");
            EnumerationResult<Trigger> listed = (await socket.CommandAsync<EnumerationResult<Trigger>>("list_triggers", new ArmadaSocketCommand()).ConfigureAwait(false))!;
            Trigger trigger = listed.Objects.Single();
            AssertEqual("from-mcp", (await socket.CommandAsync<Trigger>("get_trigger", new ArmadaSocketCommand(trigger.Id)).ConfigureAwait(false))?.Name);
            AssertEqual(0L, (await socket.CommandAsync<EnumerationResult<TriggerFire>>("list_trigger_fires", new ArmadaSocketCommand(trigger.Id)).ConfigureAwait(false))!.TotalRecords);
            await socket.CommandAsync<object>("delete_trigger", new ArmadaSocketCommand(trigger.Id)).ConfigureAwait(false);
            AssertEqual(0L, (await client.Triggers.ListAsync().ConfigureAwait(false))!.TotalRecords);
        }

        private static async Task<Employee> HireAsync(ArmadaClient client, string name)
        {
            return (await client.Employees.CreateAsync(new EmployeeCreateRequest { Name = name + " " + Guid.NewGuid().ToString("N").Substring(0, 6) }).ConfigureAwait(false))!;
        }

        private static async Task BodyLimitAsync(E2EServerFixture fx)
        {
            const long total = 64L * 1024 * 1024;
            foreach (string path in new[] { "/api/v1/triggers/trg_missing/webhook", "/api/v1/chat/connections/chc_missing/teams" })
            {
                ChunkedFlood flood = await ChunkedFlood.PostAsync(fx.BaseUrl.TrimEnd('/') + path, total).ConfigureAwait(false);
                AssertTrue(flood.Supplied < 16L * 1024 * 1024, path + ": the server took " + flood.Supplied + " bytes of a 64 MiB body with no length");
                AssertTrue(flood.Status == 0 || flood.Status == 413, path + ": answered " + flood.Status);
            }

            E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "trg-l").ConfigureAwait(false);
            using ArmadaClient client = await PersonAsync(fx, admin).ConfigureAwait(false);
            Employee employee = await HireAsync(client, "Chunked").ConfigureAwait(false);
            TriggerWriteResult created = (await client.Triggers.CreateAsync(new TriggerWriteRequest { Name = "chunked", Kind = TriggerKindEnum.Webhook, TargetKind = TriggerTargetKindEnum.Employee, Employee = employee.Id }).ConfigureAwait(false))!;
            byte[] body = Encoding.UTF8.GetBytes("{\"service\":\"api\",\"status\":\"chunked\"}");
            string signature = TriggerSignature.SignArmada(created.SigningSecret!, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), body);
            using HttpClient sender = new HttpClient { BaseAddress = new Uri(fx.BaseUrl), Timeout = TimeSpan.FromSeconds(30) };
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, created.Trigger.WebhookPath!) { Content = new StreamContent(new System.IO.MemoryStream(body)) };
            request.Headers.TransferEncodingChunked = true;
            request.Headers.Add(TriggerSignature.ArmadaHeader, signature);
            using HttpResponseMessage accepted = await sender.SendAsync(request).ConfigureAwait(false);
            AssertEqual(202, (int)accepted.StatusCode, "a small chunked delivery is taken: " + await accepted.Content.ReadAsStringAsync().ConfigureAwait(false));
            TriggerReceipt receipt = await JsonHelper.DeserializeAsync<TriggerReceipt>(accepted).ConfigureAwait(false);
            TriggerFire fire = (await client.Triggers.GetFireAsync("chunked", receipt.FireId!).ConfigureAwait(false))!;
            AssertContains("chunked", fire.Payload ?? "", "its payload is the decoded body");
        }

        private static Task<HttpResponseMessage> PostAsync(HttpClient sender, string path, string body, string? header, string? value)
        {
            HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, path) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            if (header != null) request.Headers.Add(header, value);
            return sender.SendAsync(request);
        }

        private static string Issue(string action, string title)
        {
            return JsonSerializer.Serialize(new
            {
                action,
                repository = new { full_name = "acme/web" },
                issue = new { number = 7, title, body = "It breaks", html_url = "https://github.com/acme/web/issues/7", state = "open", labels = new[] { new { name = "bug" } } }
            });
        }

        private static async Task<string> CallAsync(HttpClient mcp, string tool, object arguments)
        {
            return (await McpTestCalls.CallToolAsync(mcp, tool, arguments).ConfigureAwait(false)).Replace("\\u0022", "\"").Replace("\\\"", "\"");
        }

        private static async Task<ArmadaClient> PersonAsync(E2EServerFixture fx, E2ETenantUser user)
        {
            TestAdmin signedIn = await TestAdmin.SignInAsync(fx.Server, user.TenantId, user.UserId).ConfigureAwait(false);
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = signedIn.Session });
        }

        private static ArmadaClient Client(E2EServerFixture fx, E2ETenantUser user)
        {
            return new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = user.BearerToken });
        }

        private static async Task ExpectAsync(int status, string? code, Func<Task> call)
        {
            try
            {
                await call().ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                AssertEqual(status, ex.StatusCode, ex.Method + " " + ex.Path + ": " + ex.Message);
                if (code != null) AssertEqual(code, ex.Code);
                return;
            }

            throw new AssertionException("expected HTTP " + status);
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false)).ConfigureAwait(false),
                tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
