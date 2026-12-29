namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Runtimes.Mcp;
    using Armada.Server.WebSocket;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-11.3: one record of every entity 2.0 added belongs to tenant A, and the signed-in admin of tenant B asks for it over
    /// REST, WebSocket and MCP. Each answer must be the one that a record which does not exist gets, word for word, and no
    /// answer may hold a word of tenant A. A route with an id that is neither mapped to a record nor listed with a reason fails
    /// the suite, so a new entity cannot ship without a case.
    /// </summary>
    public sealed class OrganizationIsolationSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.OrganizationIsolation";

        // First part of the route (up to its first parameter) to the seeded record.
        private static readonly Dictionary<string, string> _Records = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["/audit/agents/"] = "act", ["/agent-tasks/"] = "task", ["/message-threads/"] = "thread", ["/artifacts/"] = "artifact",
            ["/budgets/"] = "budget", ["/consults/"] = "consult", ["/conversations/"] = "conversation",
            ["/conversation-folders/"] = "conversationfolder", ["/disputes/"] = "dispute",
            ["/employees/"] = "employee", ["/employees/by-name/"] = "employeename", ["/executives/"] = "otheremployee", ["/organization/tree/"] = "employee",
            ["/organization/manifest/applies/"] = "apply", ["/employee-templates/"] = "template", ["/escalations/"] = "escalation",
            ["/findings/"] = "finding", ["/freezes/"] = "freeze", ["/inbox/"] = "escalation", ["/lineages/"] = "lineage", ["/memories/"] = "memory",
            ["/handoff-artifacts/"] = "handoff", ["/missions/"] = "mission", ["/voyages/"] = "voyage", ["/vessels/"] = "vessel",
            ["/notification-endpoints/"] = "endpoint", ["/objectives/"] = "objective", ["/outward-posts/"] = "post", ["/a2a/peers/"] = "peer",
            ["/plans/"] = "mission", ["/propagations/"] = "propagation", ["/hire-requests/"] = "hire", ["/push/devices/"] = "push",
            ["/registries/"] = "registry", ["/releases/"] = "release", ["/publish-intents/"] = "intent", ["/release-approvals/"] = "approval",
            ["/remote-employees/"] = "remote", ["/reports/"] = "report", ["/scratch-workspaces/"] = "scratch", ["/workspace/scratch/"] = "scratch",
            ["/workspace/vessels/"] = "vessel", ["/secrets/"] = "secret", ["/secret-grants/"] = "grant", ["/skills/"] = "skill",
            ["/standing-orders/"] = "order", ["/team-connections/"] = "connection", ["/tool-servers/"] = "toolserver", ["/trials/"] = "trial",
            ["/triggers/"] = "trigger", ["/wakes/"] = "wake", ["/standing-approvals/"] = "standingapproval",
            ["/chat/connections/"] = "chatconnection", ["/chat/links/"] = "chatlink", ["/chat/people/"] = "chatperson"
        };

        // Second parameters, by name.
        private static readonly Dictionary<string, string> _Nested = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["itemId"] = "authorityitem", ["memoryId"] = "memory", ["serverId"] = "toolserver", ["fireId"] = "fire", ["pid"] = "hire", ["workId"] = "voyage", ["criterion"] = "criterion"
        };

        // Routes with a parameter that are not about a record 2.0 added.
        private static readonly Dictionary<string, string> _Elsewhere = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["/battery/"] = "model evaluation, administrators of the whole server", ["/evaluation-sets/"] = "packs of the server, administrators of the whole server",
            ["/blackbox/"] = "E2E.McpTenantIsolation and the black box suites", ["/captains/"] = "E2E.CrossTenantApi", ["/check-runs/"] = "1.x",
            ["/chat/manifests/"] = "a chat service by name",
            ["/captain-selection-decisions/"] = "E2E.CaptainSelectionApi", ["/cli-permissions/"] = "E2E.CliPermissionsApi", ["/credentials/"] = "E2E.Credentials",
            ["/deployments/"] = "1.x", ["/docks/"] = "1.x", ["/employee-templates/library/"] = "the library that ships with the product", ["/environments/"] = "1.x",
            ["/events/"] = "1.x", ["/failure-cause-rules/"] = "1.x", ["/fleets/"] = "E2E.CrossTenantApi", ["/fleet-actions/"] = "1.x", ["/fleet-action-runs/"] = "1.x",
            ["/reliability/"] = "the server's own gate", ["/guards/"] = "a setting by name", ["/harbors/"] = "E2E.McpTenantIsolation", ["/incidents/"] = "1.x",
            ["/insights/"] = "a view by name; Services.InsightsRollup", ["/jobs/"] = "1.x", ["/merge-queue/"] = "E2E.CrossTenantApi", ["/model-alerts/"] = "1.x",
            ["/model-endpoints/"] = "1.x", ["/model-probe-runs/"] = "1.x", ["/model-profiles/"] = "1.x", ["/pipelines/"] = "by name; E2E.McpTenantIsolation",
            ["/playbooks/"] = "1.x", ["/project-profiles/"] = "1.x", ["/prompt-templates/"] = "by name; E2E.McpTenantIsolation", ["/request-history/"] = "1.x",
            ["/runbooks/"] = "1.x", ["/runbook-executions/"] = "1.x", ["/runtimes/"] = "endpoints of the host by name", ["/runtime-logins/"] = "E2E.McpTenantIsolation",
            ["/stage-outcomes/"] = "1.x", ["/tenants/"] = "E2E.TenantLifecycle", ["/users/"] = "1.x", ["/account-notices/"] = "administrators of the whole server",
            ["/vessels/import/"] = "1.x", ["/workflow-profiles/"] = "E2E.McpTenantIsolation"
        };

        // Ids in the arguments of MCP tools.
        private static readonly Dictionary<string, string> _ToolIds = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["taskId"] = "task", ["peerId"] = "peer", ["freezeId"] = "freeze", ["skillId"] = "skill", ["firstEmployeeId"] = "employee", ["secondEmployeeId"] = "otheremployee",
            ["trialId"] = "trial", ["applyId"] = "apply", ["teamConnectionId"] = "connection", ["lineageId"] = "lineage", ["consultId"] = "consult", ["escalationId"] = "escalation",
            ["disputeId"] = "dispute", ["employeeId"] = "employee", ["reportId"] = "report", ["standingOrderId"] = "order", ["triggerId"] = "trigger", ["findingId"] = "finding",
            ["itemId"] = "authorityitem", ["registryId"] = "registry", ["secretId"] = "secret", ["grantId"] = "grant", ["toolServerId"] = "toolserver", ["artifactId"] = "artifact",
            ["scratchWorkspaceId"] = "scratch", ["releaseId"] = "release", ["memoryId"] = "memory", ["wakeId"] = "wake", ["vesselId"] = "vessel", ["missionId"] = "mission",
            ["voyageId"] = "voyage", ["objectiveId"] = "objective", ["conversationId"] = "conversation", ["folderId"] = "conversationfolder", ["approvalId"] = "approval", ["intentId"] = "intent", ["planId"] = "mission"
        };

        // Bodies of the routes that check the request before they look for the record.
        private static readonly Dictionary<string, object> _Bodies = new Dictionary<string, object>(StringComparer.Ordinal)
        {
            ["POST /conversations/{id}/messages"] = new { Content = "isolation" }, ["POST /employees/{id}/memory"] = new { Content = "isolation" },
            ["PUT /conversation-folders/{id}"] = new { Name = "isolation" },
            ["POST /findings/{id}/reopen"] = new { Evidence = "isolation" }, ["PUT /employees/{id}/exposure"] = new { Exposure = "Public" },
            ["PUT /plans/{id}/slices/{n}/target"] = new { Employee = "isolation" }, ["POST /artifacts/{id}/attachments"] = new { Kind = "Mission", TargetId = "msn_nothing_here0000" },
            ["POST /conversations/{id}/tool-calls/enumerate"] = new { TurnId = "trn_nothing_here0000" },
            ["PUT /vessels/{id}/health/overrides/{criterion}"] = new { Status = "Pass", Reason = "isolation" },
            ["POST /conversations/{id}/captain-reassign"] = new { CaptainId = "cpt_nothing_here0000" },
            ["PUT /vessels/{id}/landing-mode"] = new { LandingMode = "None" }, ["PUT /voyages/{id}/landing-mode"] = new { LandingMode = "None" }
        };

        // Routes that have another answer than "not found" for a record that does not exist, the same for both.
        private static readonly HashSet<string> _OtherAnswer = new HashSet<string>(StringComparer.Ordinal)
        {
            "GET /missions/{id}/blackbox/entries", "POST /missions/{id}/blackbox/entries/enumerate", "POST /chat/connections/{id}/teams"
        };

        private E2ETenantUser? _A;
        private E2ETenantUser? _B;
        private OrganizationSeed? _Seed;
        private Dictionary<string, string> _Before = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor of the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Tenant isolation of the entities of 2.0 (AG-11.3)", new List<TestCaseDescriptor>
            {
                Case("every_route_is_mapped", "Every route with a parameter names a seeded record or a reason", TestTags.Negative, EveryRouteIsMappedAsync),
                Case("the_owner_reads", "The admin of tenant A reads every record, so the other cases prove something", TestTags.Positive, TheOwnerReadsAsync),
                Case("rest_by_id", "Over REST, a record of tenant A answers tenant B as one that does not exist", TestTags.Negative, RestByIdAsync),
                Case("rest_lists", "Over REST, no list shows tenant B a word of tenant A", TestTags.Negative, RestListsAsync),
                Case("socket", "Over WebSocket, the commands answer tenant B in the same way", TestTags.Negative, SocketAsync),
                Case("a2a", "Over A2A, tenant B's person reaches no employee, card, directory or task of tenant A, and cannot tell that there is one", TestTags.Negative, A2AAsync),
                Case("mcp", "Over MCP, a tool given an id of tenant A answers tenant B as for one that does not exist", TestTags.Negative, McpAsync),
                Case("nothing_changed", "Tenant A's records are what they were before tenant B's calls", TestTags.Negative, NothingChangedAsync)
            });
        }

        #endregion

        #region Private-Methods

        private TestCaseDescriptor Case(string id, string name, string tag, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async (CancellationToken token) =>
            {
                E2EServerFixture fixture = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                if (_Seed == null) await SeedAsync(fixture).ConfigureAwait(false);
                await body(fixture).ConfigureAwait(false);
            }, new List<string> { tag });
        }

        private async Task SeedAsync(E2EServerFixture fixture)
        {
            _A = await E2ETenantUser.CreateAsync(fixture.AuthClient, "org-a").ConfigureAwait(false);
            _B = await E2ETenantUser.CreateAsync(fixture.AuthClient, "org-b").ConfigureAwait(false);
            LoggingModule quiet = LocalLogging.Create();
            using DatabaseDriver db = DatabaseDriverFactory.Create(fixture.Settings.Database, quiet);
            OrganizationSeed seed = await OrganizationSeed.CreateAsync(db, _A.TenantId, _A.UserId).ConfigureAwait(false);
            Employee employee = (await db.Employees.ReadAsync(seed.Ids["employee"]).ConfigureAwait(false))!;
            // The Admiral works on the seed as on any other work: its health pass ends a voyage whose missions ended, and its black
            // box sweep gives a failed mission its entry. That is done here, so that later only a call can change a record.
            await fixture.Server.Admiral.HealthCheckAsync(CancellationToken.None).ConfigureAwait(false);
            BlackBoxRuntime box = fixture.Server.BlackBox!;
            while ((await box.Sweeper.SweepAsync().ConfigureAwait(false)).Captured > 0) { }
            AssertNotNull((await db.Missions.ReadAsync(seed.Ids["mission"]).ConfigureAwait(false))!.LastBlackBoxEntryId, "the failed mission has its entry");
            AssertNotNull((await db.Voyages.ReadAsync(seed.Ids["voyage"]).ConfigureAwait(false))!.LastBlackBoxEntryId, "the failed voyage has its entry");
            seed.Ids["employeename"] = employee.Name;
            seed.Ids["handle"] = employee.Handle!;
            _Seed = seed;
        }

        private Task EveryRouteIsMappedAsync(E2EServerFixture fixture)
        {
            List<string> unknown = IdRoutes().Where(r => r.Record == null && !_Elsewhere.Keys.Any(p => r.Path.StartsWith(p, StringComparison.Ordinal))).Select(r => r.Method + " " + r.Path).ToList();
            AssertEqual(String.Empty, String.Join("\n", unknown), "routes without a record or a reason");
            return Task.CompletedTask;
        }

        private async Task TheOwnerReadsAsync(E2EServerFixture fixture)
        {
            using HttpClient owner = _A!.CreateSessionClient(fixture);
            _Before = await SnapshotAsync(owner).ConfigureAwait(false);
            List<string> missing = _Before.Where(r => !r.Value.StartsWith("200 ", StringComparison.Ordinal) || !r.Value.Contains(_Seed!.Marker, StringComparison.Ordinal)).Select(r => r.Key + ": " + Short(r.Value)).ToList();
            AssertEqual(String.Empty, String.Join("\n", missing), "records the owner cannot read");
            AssertTrue(_Before.Count > 30, "records read: " + _Before.Count);
        }

        private async Task RestByIdAsync(E2EServerFixture fixture)
        {
            using HttpClient other = _B!.CreateSessionClient(fixture);
            List<string> problems = new List<string>();
            foreach (IsolationRoute route in IdRoutes().Where(r => r.Record != null))
            {
                string foreign = await AnswerAsync(other, route, true).ConfigureAwait(false);
                string missing = await AnswerAsync(other, route, false).ConfigureAwait(false);
                Compare(route.Method + " " + route.Path, foreign, missing, problems);
                if (!foreign.StartsWith("404 ", StringComparison.Ordinal) && !_OtherAnswer.Contains(route.Method + " " + route.Path)) problems.Add(route.Method + " " + route.Path + " did not look for the record: " + Short(foreign));
            }

            AssertEqual(String.Empty, String.Join("\n", problems), "answers that tell tenant B of tenant A");
        }

        private async Task RestListsAsync(E2EServerFixture fixture)
        {
            using HttpClient owner = _A!.CreateSessionClient(fixture);
            using HttpClient other = _B!.CreateSessionClient(fixture);
            List<string> problems = new List<string>();
            int shown = 0;
            foreach (string declared in RouteAuthorizationRegistry.GetDeclaredRoutes().Where(r => !r.Contains('{') && (r.StartsWith("GET ", StringComparison.Ordinal) || r.EndsWith("/enumerate", StringComparison.Ordinal))))
            {
                string[] parts = declared.Split(' ', 2);
                if (parts[1].Contains("/backup", StringComparison.Ordinal)) continue;
                string own = await SendAsync(owner, parts[0], parts[1]).ConfigureAwait(false);
                if (own.Contains(_Seed!.Marker, StringComparison.Ordinal)) shown++;
                string body = await SendAsync(other, parts[0], parts[1]).ConfigureAwait(false);
                if (body.Contains(_Seed.Marker, StringComparison.Ordinal) || body.Contains(_A.TenantId, StringComparison.Ordinal)) problems.Add(declared + ": " + Short(body));
            }

            AssertEqual(String.Empty, String.Join("\n", problems), "lists that show tenant B something of tenant A");
            AssertTrue(shown >= 45, "lists that show tenant A its own records: " + shown);
        }

        private async Task SocketAsync(E2EServerFixture fixture)
        {
            TestAdmin session = await TestAdmin.SignInAsync(fixture.Server, _B!.TenantId, _B.UserId).ConfigureAwait(false);
            using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(fixture.RestPort, null, new Dictionary<string, string> { ["X-Token"] = session.Session }).ConfigureAwait(false);
            List<string> problems = new List<string>();
            int called = 0;
            foreach (WebSocketCommandDescriptor command in WebSocketSurface.Commands.Where(c => c.Route != null && c.PathParameters.Count > 0))
            {
                IsolationRoute route = RouteOf(command.Method!, command.Route!);
                if (route.Record == null) continue;
                called++;
                string foreign = await CommandAsync(socket, command, route, session.Elevation, true).ConfigureAwait(false);
                string missing = await CommandAsync(socket, command, route, session.Elevation, false).ConfigureAwait(false);
                Compare(command.Name, foreign, missing, problems);
            }

            AssertEqual(String.Empty, String.Join("\n", problems), "replies that tell tenant B of tenant A");
            AssertTrue(called > 100, "commands called: " + called);
        }

        private async Task McpAsync(E2EServerFixture fixture)
        {
            List<string> problems = new List<string>();
            int called = 0;
            int lookedUp = 0;
            await _B!.UseHarnessTokenAsync(fixture).ConfigureAwait(false);
            using McpToolClient client = _B.CreateMcpClient(fixture);
            await client.InitializeAsync().ConfigureAwait(false);
            foreach (McpRemoteTool tool in await client.ListEveryToolAsync().ConfigureAwait(false))
            {
                if (String.IsNullOrEmpty(tool.InputSchemaJson)) continue;
                JsonObject schema = JsonNode.Parse(tool.InputSchemaJson)!.AsObject();
                if (schema["properties"] is not JsonObject properties || !properties.Select(p => p.Key).Any(_ToolIds.ContainsKey)) continue;
                called++;
                string foreign = await ToolAsync(client, tool.Name, schema, true).ConfigureAwait(false);
                string missing = await ToolAsync(client, tool.Name, schema, false).ConfigureAwait(false);
                Compare(tool.Name, foreign, missing, problems);
                if (foreign.Contains("NotFound", StringComparison.Ordinal) || foreign.Contains("not found: {id}", StringComparison.Ordinal)) lookedUp++;
            }

            AssertEqual(String.Empty, String.Join("\n", problems), "tools that tell tenant B of tenant A");
            AssertTrue(called > 60, "tools called: " + called);
            AssertTrue(lookedUp > 60, "tools that looked for the record: " + lookedUp + " of " + called);
        }

        private async Task A2AAsync(E2EServerFixture fixture)
        {
            using HttpClient owner = _A!.CreateSessionClient(fixture);
            string exposed = await SendAsync(owner, "PUT", "/api/v1/employees/" + _Seed!.Ids["employee"] + "/exposure", new { Exposure = "Tenant" }).ConfigureAwait(false);
            AssertTrue(exposed.StartsWith("200 ", StringComparison.Ordinal), "tenant A exposes the employee to its own tenant: " + Short(exposed));
            string handle = _Seed.Ids["handle"];
            string tenant = "/a2a/" + _A.TenantId;
            try
            {
                using HttpClient mine = _A.CreateClient(fixture.BaseUrl);
                string card = await SendAsync(mine, "GET", tenant + "/" + handle + "/.well-known/agent-card.json").ConfigureAwait(false);
                AssertTrue(card.StartsWith("200 ", StringComparison.Ordinal), "tenant A reads the card: " + Short(card));

                using HttpClient other = _B!.CreateClient(fixture.BaseUrl);
                List<string> problems = new List<string>();
                foreach (string path in new[] { "/.well-known/agent-card.json", "/tasks", "/tasks/" + _Seed.Ids["task"] })
                    Compare("GET " + path, await A2AAnswerAsync(other, "GET", tenant, handle, path, null).ConfigureAwait(false), await A2AAnswerAsync(other, "GET", tenant, "org-nobody", path, null).ConfigureAwait(false), problems);
                foreach (string method in new[] { "GetTask", "CancelTask", "ListTasks", "SubscribeToTask", "SendMessage" })
                {
                    object call = new { jsonrpc = "2.0", id = 1, method, @params = new { id = _Seed.Ids["task"], message = new { messageId = "m-" + method, role = "ROLE_USER", parts = new[] { new { text = "hello" } } } } };
                    Compare(method, await A2AAnswerAsync(other, "POST", tenant, handle, String.Empty, call).ConfigureAwait(false), await A2AAnswerAsync(other, "POST", tenant, "org-nobody", String.Empty, call).ConfigureAwait(false), problems);
                }

                string directory = await SendAsync(other, "GET", tenant).ConfigureAwait(false);
                if (directory.StartsWith("200 ", StringComparison.Ordinal) || directory.Contains(handle, StringComparison.Ordinal)) problems.Add("directory: " + Short(directory));
                AssertEqual(String.Empty, String.Join("\n", problems), "answers over A2A that tell tenant B of tenant A");
            }
            finally
            {
                await SendAsync(owner, "PUT", "/api/v1/employees/" + _Seed.Ids["employee"] + "/exposure", new { Exposure = "None" }).ConfigureAwait(false);
            }
        }

        // Tenant A's own id is in the address that the caller typed, so it may come back; nothing else may.
        private async Task<string> A2AAnswerAsync(HttpClient client, string method, string tenant, string handle, string path, object? body)
        {
            string answer = Plain(await SendAsync(client, method, tenant + "/" + handle + path, body).ConfigureAwait(false));
            AssertTrue(answer.StartsWith("404 ", StringComparison.Ordinal), method + " " + path + " is refused: " + Short(answer));
            return answer.Replace(handle, "{handle}", StringComparison.Ordinal).Replace(_A!.TenantId, "{tenant}", StringComparison.Ordinal);
        }

        private async Task NothingChangedAsync(E2EServerFixture fixture)
        {
            using HttpClient owner = _A!.CreateSessionClient(fixture);
            Dictionary<string, string> after = await SnapshotAsync(owner).ConfigureAwait(false);
            List<string> changed = _Before.Where(r => after[r.Key] != r.Value).Select(r => r.Key + "\n  " + Differences(r.Value, after[r.Key])).ToList();
            AssertEqual(String.Empty, String.Join("\n", changed), "records that tenant B's calls changed");
        }

        // The fields of two answers that differ, each with its value before and after.
        private static string Differences(string before, string after)
        {
            List<string> found = new List<string>();
            if (before.StartsWith("200 ", StringComparison.Ordinal) && after.StartsWith("200 ", StringComparison.Ordinal)) Differences(JsonNode.Parse(before.Substring(4)), JsonNode.Parse(after.Substring(4)), String.Empty, found);
            return found.Count == 0 ? "before " + Short(before) + "\n  after  " + Short(after) : String.Join("\n  ", found);
        }

        private static void Differences(JsonNode? before, JsonNode? after, string path, List<string> found)
        {
            if (JsonNode.DeepEquals(before, after)) return;
            if (before is JsonObject one && after is JsonObject two)
            {
                foreach (string name in one.Select(p => p.Key).Union(two.Select(p => p.Key))) Differences(one[name], two[name], path + "." + name, found);
            }
            else if (before is JsonArray first && after is JsonArray second && first.Count == second.Count)
            {
                for (int i = 0; i < first.Count; i++) Differences(first[i], second[i], path + "[" + i + "]", found);
            }
            else
            {
                found.Add(path.TrimStart('.') + ": before " + Short(before?.ToJsonString() ?? "null") + ", after " + Short(after?.ToJsonString() ?? "null"));
            }
        }

        // What tenant A reads of each of its records.
        private async Task<Dictionary<string, string>> SnapshotAsync(HttpClient owner)
        {
            Dictionary<string, string> read = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (IsolationRoute route in IdRoutes().Where(r => r.Record != null && r.Method == "GET" && Regex.IsMatch(r.Path, "^[^{]+/\\{[^}]+\\}$")))
                read[route.Path] = await AnswerAsync(owner, route, true).ConfigureAwait(false);
            return read;
        }

        private void Compare(string what, string foreign, string missing, List<string> problems)
        {
            if (foreign.Contains(_Seed!.Marker, StringComparison.Ordinal) || foreign.Contains(_A!.TenantId, StringComparison.Ordinal)) problems.Add(what + " shows: " + Short(foreign));
            else if (foreign != missing) problems.Add(what + "\n  tenant A's  " + Short(foreign) + "\n  missing one " + Short(missing));
        }

        private static List<IsolationRoute> IdRoutes()
        {
            return RouteAuthorizationRegistry.GetDeclaredRoutes().Where(r => r.Contains('{')).Select(r => r.Split(' ', 2)).Select(r => RouteOf(r[0], r[1])).ToList();
        }

        private static IsolationRoute RouteOf(string method, string template)
        {
            string path = template.StartsWith("/api/v1", StringComparison.Ordinal) ? template.Substring("/api/v1".Length) : template;
            string prefix = path.Substring(0, path.IndexOf('{'));
            return new IsolationRoute { Method = method, Path = path, Record = _Records.GetValueOrDefault(prefix) };
        }

        // The ids of the route's parameters: tenant A's, or ids of the same form that nothing has.
        private Dictionary<string, string> Values(IsolationRoute route, bool foreign)
        {
            Dictionary<string, string> values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string name in WebSocketCommandDescriptor.ParametersOf(route.Path))
            {
                string? record = values.Count == 0 ? route.Record : _Nested.GetValueOrDefault(name);
                values[name] = record == "criterion" ? "GitDivergence" : record == null ? "1" : foreign ? _Seed!.Ids[record] : Missing(_Seed!.Ids[record]);
            }

            return values;
        }

        private static string Missing(string id)
        {
            int cut = id.IndexOf('_');
            return cut < 0 ? "org-nobody" : id.Substring(0, cut + 1) + "nothing_here0000";
        }

        private async Task<string> AnswerAsync(HttpClient client, IsolationRoute route, bool foreign)
        {
            string path = route.Path;
            foreach (KeyValuePair<string, string> value in Values(route, foreign)) path = path.Replace("{" + value.Key + "}", Uri.EscapeDataString(value.Value), StringComparison.Ordinal);
            return Plain(await SendAsync(client, route.Method, "/api/v1" + path, _Bodies.GetValueOrDefault(route.Method + " " + route.Path)).ConfigureAwait(false));
        }

        private static async Task<string> SendAsync(HttpClient client, string method, string path, object? body = null)
        {
            using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(method), path);
            if (method != "GET" && method != "DELETE") request.Content = JsonHelper.ToJsonContent(body ?? (path.EndsWith("/enumerate", StringComparison.Ordinal) || path.EndsWith("/preview", StringComparison.Ordinal) ? new { } : new { Reason = "isolation test" }));
            using HttpResponseMessage response = await client.SendAsync(request).ConfigureAwait(false);
            return (int)response.StatusCode + " " + await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        }

        private async Task<string> CommandAsync(WebSocketTestClient socket, WebSocketCommandDescriptor command, IsolationRoute route, string elevation, bool foreign)
        {
            Dictionary<string, string> values = Values(route, foreign);
            CommandReplyFrame reply = await CommandReplyFrame.CallAsync(socket, command.Name, new Dictionary<string, object> { ["path"] = values, ["elevation"] = elevation }).ConfigureAwait(false);
            return Plain(reply.StatusCode + " " + reply.Code + " " + reply.Error + " " + reply.Data?.ToJsonString());
        }

        private async Task<string> ToolAsync(McpToolClient client, string tool, JsonObject schema, bool foreign)
        {
            Dictionary<string, object> arguments = new Dictionary<string, object>(StringComparer.Ordinal);
            // Read as a node: a property's type is one name or a list of names.
            List<string> required = (schema["required"] as JsonArray)?.Select(r => r!.GetValue<string>()).ToList() ?? new List<string>();
            foreach (KeyValuePair<string, JsonNode?> property in schema["properties"]!.AsObject())
            {
                string type = property.Value?["type"]?.ToJsonString() ?? String.Empty;
                if (_ToolIds.TryGetValue(property.Key, out string? record)) arguments[property.Key] = foreign ? _Seed!.Ids[record] : Missing(_Seed!.Ids[record]);
                else if (required.Contains(property.Key)) arguments[property.Key] = property.Value?["enum"] is JsonArray allowed ? allowed[0]!.GetValue<string>() : type switch { "\"integer\"" or "\"number\"" => 1, "\"boolean\"" => false, "\"array\"" => new List<string>(), "\"object\"" => new Dictionary<string, string>(), _ => "isolation" };
            }

            Armada.Runtimes.Mcp.McpToolCallResult result = await client.CallToolResultAsync(tool, JsonSerializer.Serialize(arguments)).ConfigureAwait(false);
            return Plain(result.IsError + " " + result.Text);
        }

        // An answer without the ids that were asked for and without what differs between any two calls.
        private string Plain(string answer)
        {
            foreach (string id in _Seed!.Ids.Values)
                answer = answer.Replace(id, "{id}", StringComparison.Ordinal).Replace(Missing(id), "{id}", StringComparison.Ordinal);
            answer = Regex.Replace(answer, "\\d{4}-\\d\\d-\\d\\dT[0-9:.]+Z?", "{time}");
            return Regex.Replace(answer, "\"(TotalMs|totalMs|RequestId|requestId|DurationMs|durationMs)\":\\s*(\"[^\"]*\"|[0-9.]+)", "\"$1\":0");
        }

        private static string Short(string text)
        {
            return text.Length <= 260 ? text : text.Substring(0, 260) + "...";
        }

        #endregion
    }
}
