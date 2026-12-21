namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Runtimes.Mcp;
    using Armada.Server.Mcp.Tools;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;
    using McpToolCallResult = Armada.Runtimes.Mcp.McpToolCallResult;

    /// <summary>
    /// The run token of a mission on a real server. The person the mission works for is a tenant admin, so anything the
    /// employee is refused here is refused because of the run. It is an MCP credential only, it beats every other
    /// credential on the request, and it stops with the mission or when it is revoked.
    /// </summary>
    public sealed class EmployeeTokensSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.EmployeeTokens";

        private SecurityTestServer? _Server;
        private E2ETenantUser? _Owner;
        private string _Token = "";
        private string _MissionId = "";
        private string _VoyageId = "";
        private string _VoyageMissionId = "";
        private string _ReportMissionId = "";
        private string _PeerMissionId = "";
        private string _ForeignMissionId = "";
        private string _VesselId = "";
        private string _OtherVesselId = "";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("setup", "A tenant admin's mission runs as an employee that has a report and a peer", SetupAsync));

            cases.Add(CaseAsync("sees_its_own_work", "It reads its mission, its voyage and the work of the employee below it, and nothing else", async () =>
            {
                using McpToolClient client = await ConnectAsync(_Token).ConfigureAwait(false);
                foreach (string id in new[] { _MissionId, _VoyageMissionId, _ReportMissionId })
                {
                    McpToolCallResult seen = await client.CallToolResultAsync("mission_status", JsonHelper.Serialize(new { missionId = id })).ConfigureAwait(false);
                    AssertFalse(seen.IsError, id + ": " + seen.Text);
                }

                McpToolCallResult voyage = await client.CallToolResultAsync("voyage_status", JsonHelper.Serialize(new { voyageId = _VoyageId })).ConfigureAwait(false);
                AssertFalse(voyage.IsError, "its voyage: " + voyage.Text);

                foreach (string id in new[] { _PeerMissionId, _ForeignMissionId })
                {
                    foreach (string tool in new[] { "mission_status", "get_mission_diff", "get_mission_log", "get_mission_submissions" })
                    {
                        McpToolResultProbe hidden = McpToolResultProbe.From(await client.CallToolResultAsync(tool, JsonHelper.Serialize(new { missionId = id })).ConfigureAwait(false));
                        AssertEqual(McpToolErrorCodeEnum.NotFound, hidden.ErrorCode, tool + " of a mission out of view");
                    }
                }

                EnumerationResult<McpLengthHints> page = JsonHelper.Deserialize<EnumerationResult<McpLengthHints>>(
                    (await client.CallToolResultAsync("enumerate", "{\"entityType\":\"missions\"}").ConfigureAwait(false)).Text);
                AssertEqual(String.Join(",", new[] { _MissionId, _VoyageMissionId }.OrderBy(i => i, StringComparer.Ordinal)), String.Join(",", page.Objects.Select(o => o.Id).OrderBy(i => i, StringComparer.Ordinal)), "the list holds its voyage's missions");

                foreach (string type in new[] { "captains", "vessels", "events", "model_endpoints", "runtime_logins", "harbors", "inbox", "cli_permission_rules" })
                    AssertEqual(McpToolErrorCodeEnum.Forbidden, McpToolResultProbe.From(await client.CallToolResultAsync("enumerate", JsonHelper.Serialize(new { entityType = type })).ConfigureAwait(false)).ErrorCode, "listing " + type);
                McpToolCallResult employees = await client.CallToolResultAsync("enumerate", "{\"entityType\":\"employees\"}").ConfigureAwait(false);
                AssertFalse(employees.IsError, "what is shared: " + employees.Text);
            }));

            cases.Add(CaseAsync("reads_only_its_own_files", "It reads the files of its own work with get_artifact, and not a file of a mission out of its view", async () =>
            {
                using McpToolClient client = await ConnectAsync(_Token).ConfigureAwait(false);
                string peer;
                using (DatabaseDriver db = await OpenDatabaseAsync().ConfigureAwait(false))
                    peer = await RunTokenFixture.ForMissionAsync(db, _ReportMissionId).ConfigureAwait(false);
                using McpToolClient other = await ConnectAsync(peer).ConfigureAwait(false);
                string mine = JsonHelper.Deserialize<Artifact>((await client.CallToolResultAsync("put_artifact", "{\"name\":\"mine.txt\",\"text\":\"mine\"}").ConfigureAwait(false)).Text).Id;
                string theirs = JsonHelper.Deserialize<Artifact>((await other.CallToolResultAsync("put_artifact", "{\"name\":\"theirs.txt\",\"text\":\"theirs\"}").ConfigureAwait(false)).Text).Id;
                AssertTrue((await client.ListToolsAsync().ConfigureAwait(false)).Any(t => t.Name == "get_artifact") || (await client.ListEveryToolAsync().ConfigureAwait(false)).Any(t => t.Name == "get_artifact"), "it is offered the tool");
                McpToolCallResult read = await client.CallToolResultAsync("get_artifact", JsonHelper.Serialize(new { artifactId = mine })).ConfigureAwait(false);
                AssertFalse(read.IsError, "its own file: " + read.Text);
                AssertContains("mine", read.Text);
                AssertEqual(McpToolErrorCodeEnum.NotFound, McpToolResultProbe.From(await client.CallToolResultAsync("get_artifact", JsonHelper.Serialize(new { artifactId = theirs })).ConfigureAwait(false)).ErrorCode, "a file of other work");
            }));

            cases.Add(CaseAsync("every_other_tool_is_refused", "Every tool that is not for reading its work, recording or submitting is refused, though the person is an admin", async () =>
            {
                // An employee that directs nobody: one that does may propose what it cannot do (AG-2.14), and a proposal parks its mission.
                string token;
                using (DatabaseDriver db = await OpenDatabaseAsync().ConfigureAwait(false))
                    token = await RunTokenFixture.ForMissionAsync(db, _ReportMissionId).ConfigureAwait(false);
                using McpToolClient client = await ConnectAsync(token).ConfigureAwait(false);
                HashSet<string> open = new HashSet<string>(McpRunScope.FinishTools.Concat(McpRunScope.ReadTools).Concat(McpRunScope.RecordTools), StringComparer.Ordinal);
                // A run may say why it proposed something; a mission run proposes when its employee directs others.
                open.Add("explain_proposal");
                // Every employee may ask another, tell it something and ask its manager (AG-7.4, AG-7.5, AG-7.7), and ask to be woken itself (AG-16.11).
                open.UnionWith(new[] { "consult_employee", "send_message", "escalate", "schedule_wake", "cancel_wake" });
                // A run stores the files of its own work (AG-6.9); the service holds it to its own mission.
                open.Add("put_artifact");
                List<string> shown = (await client.ListToolsAsync().ConfigureAwait(false)).Select(t => t.Name).ToList();
                AssertEqual("", String.Join(", ", shown.Where(name => !open.Contains(name))), "tools a mission is shown and cannot call");
                AssertTrue(shown.Contains("mission_status"), "it is shown what it may call");
                using McpToolClient person = new McpToolClient(_Server!.McpUrl + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + _Owner!.BearerToken }, null, 60);
                await person.InitializeAsync().ConfigureAwait(false);
                List<McpRemoteTool> tools = await person.ListEveryToolAsync().ConfigureAwait(false);
                AssertEqual("", String.Join(", ", open.Where(name => McpToolAuthorizationRegistry.GetOrDefault(name).ActionClass == null)), "tools McpRunScope names that the server does not have");
                AssertTrue(tools.Count > 100, "the full catalog, got " + tools.Count);
                List<string> failures = new List<string>();
                foreach (McpRemoteTool tool in tools.Where(t => !open.Contains(t.Name)))
                {
                    McpToolCallResult result = await client.CallToolResultAsync(tool.Name, RequiredArguments(tool)).ConfigureAwait(false);
                    // Only the manager a question or a dispute waits for answers it; to another employee there is none.
                    bool holders = McpToolAuthorizationRegistry.GetOrDefault(tool.Name).Audience == ToolAudienceEnum.Holder;
                    if (McpToolResultProbe.From(result).ErrorCode != (holders ? McpToolErrorCodeEnum.NotFound : McpToolErrorCodeEnum.Forbidden)) failures.Add(tool.Name + ": " + result.Text);
                }

                AssertEqual("", String.Join("\n", failures), "tools that were not refused");
            }));

            cases.Add(CaseAsync("updates_only_its_own_vessel", "It may update the context of its own vessel only", async () =>
            {
                string marker = "model context " + Guid.NewGuid().ToString("N");
                using McpToolClient client = await ConnectAsync(_Token).ConfigureAwait(false);
                McpToolCallResult own = await client.CallToolResultAsync("update_vessel_context", JsonHelper.Serialize(new { vesselId = _VesselId, modelContext = marker })).ConfigureAwait(false);
                AssertFalse(own.IsError, "own vessel: " + own.Text);
                McpToolCallResult other = await client.CallToolResultAsync("update_vessel_context", JsonHelper.Serialize(new { vesselId = _OtherVesselId, modelContext = marker })).ConfigureAwait(false);
                AssertTrue(other.IsError, "another vessel of the same person: " + other.Text);
                using DatabaseDriver db = await OpenDatabaseAsync().ConfigureAwait(false);
                AssertEqual(marker, (await db.Vessels.ReadAsync(_VesselId).ConfigureAwait(false))!.ModelContext);
                AssertFalse(String.Equals(marker, (await db.Vessels.ReadAsync(_OtherVesselId).ConfigureAwait(false))!.ModelContext, StringComparison.Ordinal), "the other vessel is unchanged");
            }));

            cases.Add(CaseAsync("wins_over_other_credentials", "The run token decides when the person's credential is on the same request", async () =>
            {
                string bearer = _Owner!.BearerToken;
                Dictionary<string, string> both = new Dictionary<string, string> { ["Authorization"] = "Bearer " + bearer };
                Dictionary<string, string> asBearer = new Dictionary<string, string> { ["Authorization"] = "Bearer " + _Token };
                using (McpToolClient control = new McpToolClient(_Server!.McpUrl + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + bearer }, null, 60))
                {
                    await control.InitializeAsync().ConfigureAwait(false);
                    AssertFalse((await control.CallToolResultAsync("enumerate", "{\"entityType\":\"captains\"}").ConfigureAwait(false)).IsError, "the person alone may");
                }

                // The run token beside the owner's token, alone, and as the bearer beside a global administrator's token.
                foreach (McpToolClient client in new[] { new McpToolClient(_Server.McpUrl + "/mcp", _Token, both, null, 60), new McpToolClient(_Server.McpUrl + "/mcp", null, asBearer, null, 60), new McpToolClient(_Server.McpUrl + "/mcp", _Server.AdminToken, asBearer, null, 60) })
                {
                    using (client)
                    {
                        await client.InitializeAsync().ConfigureAwait(false);
                        AssertEqual(McpToolErrorCodeEnum.Forbidden, McpToolResultProbe.From(await client.CallToolResultAsync("enumerate", "{\"entityType\":\"captains\"}").ConfigureAwait(false)).ErrorCode, "the run may not");
                    }
                }
            }));

            cases.Add(CaseAsync("refused_on_every_rest_route", "No REST route that asks for a credential takes a run token, alone or beside the API key, but the artifact routes of a run", async () =>
            {
                using HttpClient plain = _Server!.CreateRestClient(false);
                using HttpClient run = _Server.CreateRestClient(false);
                using HttpClient runWithKey = _Server.CreateRestClient(true);
                run.DefaultRequestHeaders.Add("X-Token", _Token);
                runWithKey.DefaultRequestHeaders.Add("X-Token", _Token);
                JsonObject paths = JsonNode.Parse(await plain.GetStringAsync("/openapi.json").ConfigureAwait(false))!["paths"]!.AsObject();
                List<string> failures = new List<string>();
                // A run uploads and reads the files of its work over HTTPS (AG-6.9). What it may touch there: artifacts_of_its_own_work.
                SortedSet<string> opened = new SortedSet<string>(StringComparer.Ordinal);
                HashSet<string> open = new HashSet<string>(StringComparer.Ordinal)
                {
                    "get /api/v1/artifacts", "post /api/v1/artifacts", "post /api/v1/artifacts/enumerate", "get /api/v1/artifacts/{id}", "get /api/v1/artifacts/{id}/content", "post /api/v1/artifacts/{id}/attachments"
                };
                int guarded = 0;
                foreach (KeyValuePair<string, JsonNode?> path in paths)
                {
                    foreach (string method in path.Value!.AsObject().Select(o => o.Key).Where(k => k is "get" or "post" or "put" or "delete" or "patch" or "head"))
                    {
                        string url = System.Text.RegularExpressions.Regex.Replace(path.Key, "\\{[^}]+\\}", "none");
                        if (await StatusAsync(plain, method, url).ConfigureAwait(false) != HttpStatusCode.Unauthorized) continue;
                        guarded++;
                        if (open.Contains(method + " " + path.Key))
                        {
                            if (await StatusAsync(run, method, url).ConfigureAwait(false) != HttpStatusCode.Unauthorized) opened.Add(method + " " + path.Key);
                            continue;
                        }

                        HttpStatusCode alone = await StatusAsync(run, method, url).ConfigureAwait(false);
                        if (alone != HttpStatusCode.Unauthorized) failures.Add(method + " " + path.Key + ": " + alone);
                        if (method != "get") continue;
                        HttpStatusCode beside = await StatusAsync(runWithKey, method, url).ConfigureAwait(false);
                        if (beside != HttpStatusCode.Unauthorized) failures.Add(method + " " + path.Key + " with the API key: " + beside);
                    }
                }

                AssertTrue(guarded > 200, "the whole surface, got " + guarded);
                AssertEqual("", String.Join("\n", failures), "routes that took the run token");
                AssertEqual(String.Join("\n", open.OrderBy(o => o, StringComparer.Ordinal)), String.Join("\n", opened), "the artifact routes take it");
            }));

            cases.Add(CaseAsync("artifacts_of_its_own_work", "On the artifact routes a run stores, reads and lists the files of its own work only, and deletes nothing", async () =>
            {
                string otherToken;
                using (DatabaseDriver db = await OpenDatabaseAsync().ConfigureAwait(false)) otherToken = await RunTokenFixture.ForMissionAsync(db, _ReportMissionId).ConfigureAwait(false);
                using HttpClient run = _Server!.CreateRestClient(false);
                using HttpClient other = _Server.CreateRestClient(false);
                run.DefaultRequestHeaders.Add("X-Token", _Token);
                other.DefaultRequestHeaders.Add("X-Token", otherToken);
                string mine = await StoreAsync(run, _MissionId).ConfigureAwait(false);
                string theirs = await StoreAsync(other, _ReportMissionId).ConfigureAwait(false);

                foreach (string part in new[] { "", "/content" })
                {
                    AssertEqual(HttpStatusCode.OK, await StatusAsync(run, "get", "/api/v1/artifacts/" + mine + part).ConfigureAwait(false), "its own" + part);
                    AssertEqual(HttpStatusCode.NotFound, await StatusAsync(run, "get", "/api/v1/artifacts/" + theirs + part).ConfigureAwait(false), "of another run" + part);
                }

                string listed = await run.GetStringAsync("/api/v1/artifacts").ConfigureAwait(false) + await run.GetStringAsync("/api/v1/artifacts?missionId=" + _ReportMissionId).ConfigureAwait(false);
                AssertContains(mine, listed);
                AssertFalse(listed.Contains(theirs, StringComparison.Ordinal), "a list never shows another run's");
                using (HttpResponseMessage foreign = await run.PostAsync("/api/v1/artifacts", Upload(_ReportMissionId)).ConfigureAwait(false))
                    AssertEqual(HttpStatusCode.BadRequest, foreign.StatusCode, "it stores nothing for another mission");
                using (HttpResponseMessage attached = await run.PostAsync("/api/v1/artifacts/" + mine + "/attachments", JsonHelper.ToJsonContent(new { Kind = "Mission", TargetId = _ReportMissionId })).ConfigureAwait(false))
                    AssertEqual(HttpStatusCode.NotFound, attached.StatusCode, "and attaches nothing to one");
                AssertEqual(HttpStatusCode.Unauthorized, await StatusAsync(run, "delete", "/api/v1/artifacts/" + mine).ConfigureAwait(false), "it deletes nothing");
            }));

            cases.Add(CaseAsync("stops_with_the_mission", "The token stops the moment the mission is over, also beside a good credential", async () =>
            {
                using McpToolClient open = await ConnectAsync(_Token).ConfigureAwait(false);
                AssertFalse((await open.CallToolResultAsync("mission_status", JsonHelper.Serialize(new { missionId = _MissionId })).ConfigureAwait(false)).IsError, "good while it runs");
                using (DatabaseDriver db = await OpenDatabaseAsync().ConfigureAwait(false))
                {
                    Mission mission = (await db.Missions.ReadAsync(_MissionId).ConfigureAwait(false))!;
                    mission.Status = MissionStatusEnum.Complete;
                    await db.Missions.UpdateAsync(mission).ConfigureAwait(false);
                }

                AssertContains(RunTokenResolution.RunEndedCode, await RefusalAsync(open).ConfigureAwait(false), "the connection that was open");
                Dictionary<string, string> both = new Dictionary<string, string> { ["Authorization"] = "Bearer " + _Owner!.BearerToken };
                using McpToolClient beside = new McpToolClient(_Server!.McpUrl + "/mcp", _Token, both, null, 60);
                await RefusalAsync(beside).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("revoked_is_refused", "A revoked token is refused at once, on an open connection and beside a good credential", async () =>
            {
                string token;
                using (DatabaseDriver db = await OpenDatabaseAsync().ConfigureAwait(false))
                    token = await RunTokenFixture.ForMissionAsync(db, _ReportMissionId).ConfigureAwait(false);
                using McpToolClient open = await ConnectAsync(token).ConfigureAwait(false);
                AssertFalse((await open.CallToolResultAsync("mission_status", JsonHelper.Serialize(new { missionId = _ReportMissionId })).ConfigureAwait(false)).IsError, "good before the revocation");
                using (DatabaseDriver db = await OpenDatabaseAsync().ConfigureAwait(false))
                {
                    LoggingModule quiet = new LoggingModule();
                    quiet.Settings.EnableConsole = false;
                    AssertEqual(1, await db.RunTokens.RevokeForMissionAsync(_ReportMissionId, null, "revoked by the test").ConfigureAwait(false), "one token revoked");
                    AssertEqual(MissionStatusEnum.InProgress, (await db.Missions.ReadAsync(_ReportMissionId).ConfigureAwait(false))!.Status, "the mission still runs");
                }

                AssertContains(RunTokenResolution.RunEndedCode, await RefusalAsync(open).ConfigureAwait(false), "the connection that was open");
                Dictionary<string, string> both = new Dictionary<string, string> { ["Authorization"] = "Bearer " + _Owner!.BearerToken };
                using McpToolClient beside = new McpToolClient(_Server!.McpUrl + "/mcp", token, both, null, 60);
                AssertContains(RunTokenResolution.RunEndedCode, await RefusalAsync(beside).ConfigureAwait(false), "beside the owner's token");
            }));

            cases.Add(CaseAsync("cleanup", "Stop the dedicated server", () =>
            {
                _Server?.Dispose();
                _Server = null;
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Employee run tokens", cases: cases);
        }

        #endregion

        #region Private-Methods

        private async Task SetupAsync()
        {
            _Server = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            _Server.Settings.Mcp.ToolCallsPerSecond = 0;
            await _Server.StartAsync().ConfigureAwait(false);
            E2ETenantUser colleague;
            using (HttpClient admin = _Server.CreateRestClient(true))
            {
                _Owner = await E2ETenantUser.CreateAsync(admin, "etok-owner", true).ConfigureAwait(false);
                colleague = await E2ETenantUser.CreateAsync(admin, "etok-other", false, _Owner.TenantId).ConfigureAwait(false);
            }

            using DatabaseDriver db = await OpenDatabaseAsync().ConfigureAwait(false);
            string tenant = _Owner.TenantId;
            _VesselId = (await db.Vessels.CreateAsync(new Vessel("etok-vessel", "https://example.invalid/etok.git") { TenantId = tenant, UserId = _Owner.UserId }).ConfigureAwait(false)).Id;
            _OtherVesselId = (await db.Vessels.CreateAsync(new Vessel("etok-vessel-2", "https://example.invalid/etok-2.git") { TenantId = tenant, UserId = _Owner.UserId }).ConfigureAwait(false)).Id;
            Captain captain = await db.Captains.CreateAsync(new Captain("etok-captain") { TenantId = tenant, UserId = _Owner.UserId, State = CaptainStateEnum.Working }).ConfigureAwait(false);
            Employee lead = await db.Employees.CreateAsync(new Employee("etok lead", "employee.worker") { TenantId = tenant }).ConfigureAwait(false);
            Employee report = await db.Employees.CreateAsync(new Employee("etok report", "employee.worker") { TenantId = tenant, ParentEmployeeId = lead.Id }).ConfigureAwait(false);
            Employee peer = await db.Employees.CreateAsync(new Employee("etok peer", "employee.worker") { TenantId = tenant }).ConfigureAwait(false);
            _VoyageId = (await db.Voyages.CreateAsync(new Voyage("etok voyage") { TenantId = tenant, UserId = _Owner.UserId }).ConfigureAwait(false)).Id;

            _MissionId = await MissionAsync(db, _Owner, lead, _VoyageId, captain).ConfigureAwait(false);
            _VoyageMissionId = await MissionAsync(db, _Owner, peer, _VoyageId, null).ConfigureAwait(false);
            Captain second = await db.Captains.CreateAsync(new Captain("etok-captain-2") { TenantId = tenant, UserId = _Owner.UserId, State = CaptainStateEnum.Working }).ConfigureAwait(false);
            _ReportMissionId = await MissionAsync(db, _Owner, report, null, second).ConfigureAwait(false);
            _PeerMissionId = await MissionAsync(db, _Owner, peer, null, null).ConfigureAwait(false);
            _ForeignMissionId = await MissionAsync(db, colleague, report, null, null).ConfigureAwait(false);
            _Token = await RunTokenFixture.ForMissionAsync(db, _MissionId).ConfigureAwait(false);
        }

        private async Task<string> MissionAsync(DatabaseDriver db, E2ETenantUser user, Employee employee, string? voyageId, Captain? captain)
        {
            Mission mission = new Mission("etok " + employee.Name, "x")
            {
                TenantId = user.TenantId,
                UserId = user.UserId,
                EmployeeId = employee.Id,
                EmployeeName = employee.Name,
                VesselId = _VesselId,
                VoyageId = voyageId,
                CaptainId = captain?.Id,
                Status = captain != null ? MissionStatusEnum.InProgress : MissionStatusEnum.Complete
            };
            return (await db.Missions.CreateAsync(mission).ConfigureAwait(false)).Id;
        }

        private async Task<McpToolClient> ConnectAsync(string token)
        {
            McpToolClient client = new McpToolClient((_Server ?? throw new InvalidOperationException("setup case did not run")).McpUrl + "/mcp", token, null, null, 60);
            await client.InitializeAsync().ConfigureAwait(false);
            return client;
        }

        // Call with a client whose credential must be refused, and return what the server said.
        private static async Task<string> RefusalAsync(McpToolClient client)
        {
            try
            {
                await client.InitializeAsync().ConfigureAwait(false);
                McpToolCallResult result = await client.CallToolResultAsync("enumerate", "{\"entityType\":\"missions\"}").ConfigureAwait(false);
                throw new InvalidOperationException("The call was answered: " + result.Text);
            }
            catch (McpClientException ex)
            {
                AssertEqual(401, ex.HttpStatusCode, "status");
                return ex.Message;
            }
        }

        // A value of the right type for every required argument, so the call reaches the tool.
        private static string RequiredArguments(McpRemoteTool tool)
        {
            return RequiredArguments(String.IsNullOrEmpty(tool.InputSchemaJson) ? null : JsonNode.Parse(tool.InputSchemaJson)!.AsObject()).ToJsonString();
        }

        private static JsonObject RequiredArguments(JsonObject? schema)
        {
            JsonObject arguments = new JsonObject();
            foreach (JsonNode? name in schema?["required"] as JsonArray ?? new JsonArray())
            {
                JsonNode? property = schema!["properties"]?[name!.GetValue<string>()];
                string type = property?["type"] is JsonValue value ? value.GetValue<string>() : "string";
                arguments[name!.GetValue<string>()] = type switch
                {
                    "array" => new JsonArray(),
                    "object" => RequiredArguments(property as JsonObject),
                    "boolean" => JsonValue.Create(false),
                    "integer" or "number" => JsonValue.Create(1),
                    _ => property?["enum"] is JsonArray choices && choices.Count > 0 ? choices[0]!.DeepClone() : JsonValue.Create("none")
                };
            }

            return arguments;
        }

        private static StringContent Upload(string missionId)
        {
            return JsonHelper.ToJsonContent(new { Name = "notes.txt", MediaType = "text/plain", Text = "Notes of " + missionId, MissionId = missionId });
        }

        private static async Task<string> StoreAsync(HttpClient run, string missionId)
        {
            using HttpResponseMessage stored = await run.PostAsync("/api/v1/artifacts", Upload(missionId)).ConfigureAwait(false);
            string answer = await stored.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertTrue(stored.IsSuccessStatusCode, "a run stores for its own mission: " + stored.StatusCode + " " + answer);
            return JsonHelper.Deserialize<Artifact>(answer).Id;
        }

        private static async Task<HttpStatusCode> StatusAsync(HttpClient client, string method, string url)
        {
            using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(method.ToUpperInvariant()), url);
            if (method is "post" or "put" or "patch") request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
            using HttpResponseMessage response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
            return response.StatusCode;
        }

        private async Task<DatabaseDriver> OpenDatabaseAsync()
        {
            LoggingModule quiet = new LoggingModule();
            quiet.Settings.EnableConsole = false;
            DatabaseDriver db = DatabaseDriverFactory.Create(_Server!.Settings.Database, quiet);
            await db.InitializeAsync().ConfigureAwait(false);
            return db;
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { TestTags.Negative });
        }

        #endregion
    }
}
