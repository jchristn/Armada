namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Net.WebSockets;
    using System.Text;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Server;
    using Armada.Server.WebSocket;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The API contract test. Builds the live public surface (REST routes with OpenAPI metadata and
    /// declared authorization, MCP tools and input schemas, the WebSocket contract, the Helm CLI command model, and the
    /// settings keys) and compares it to docs/api-surface-2.0.json: removals and incompatible changes of non-experimental
    /// items fail with a readable diff; additions are allowed. Compares that file with the frozen 1.0 surface too: every
    /// name that left is on the removal list (RetiredSurface), and nothing in effect on the list still exists. Also proves the experimental markers
    /// reach OpenAPI and MCP, every declared WebSocket command is dispatched, every event literal in the server source is
    /// declared, the Markdown view matches the JSON baseline, and the comparer catches each kind of break.
    /// </summary>
    public sealed class ApiContractSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.ApiContract";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("live_surface_is_compatible_with_baseline", "The live API surface keeps every item of the 2.0 surface file", TestTags.Positive, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                ApiSurfaceDocument baseline = ApiSurfaceFiles.LoadBaseline();
                ApiSurfaceDocument live = ApiSurfaceBuilder.Build(fx.Server);
                AssertTrue(live.Rest.Count > 300, "expected the full REST surface, found " + live.Rest.Count);
                AssertTrue(live.Mcp.Count > 100, "expected the full MCP surface, found " + live.Mcp.Count);
                AssertTrue(live.Cli.Count > 40, "expected the full CLI surface, found " + live.Cli.Count);
                AssertTrue(live.Settings.Count > 100, "expected the full settings surface, found " + live.Settings.Count);

                ApiSurfaceDiff diff = ApiSurfaceComparer.Compare(baseline, live);
                if (diff.Breaking.Count > 0)
                {
                    throw new AssertionException("The public API changed incompatibly against docs/" + ApiSurfaceFiles.JsonFileName
                        + " (see docs/COMPATIBILITY.md).\n" + ApiSurfaceComparer.Format(diff));
                }

                if (diff.Additions.Count > 0)
                    Console.WriteLine("[ApiContract] " + diff.Additions.Count + " addition(s) not yet frozen; run scripts/common/generate-api-surface.sh:\n" + ApiSurfaceComparer.Format(diff, 25));
            }));

            cases.Add(Case("markdown_matches_baseline", "Each API_SURFACE Markdown file is the rendering of its JSON file", TestTags.Positive, () =>
            {
                string docs = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "docs");
                string current = File.ReadAllText(Path.Combine(docs, ApiSurfaceFiles.MarkdownFileName)).Replace("\r\n", "\n");
                AssertTrue(String.Equals(ApiSurfaceMarkdown.Render(ApiSurfaceFiles.LoadBaseline()), current, StringComparison.Ordinal),
                    "docs/" + ApiSurfaceFiles.MarkdownFileName + " was edited by hand or is stale; run scripts/common/generate-api-surface.sh");
                string frozen = File.ReadAllText(Path.Combine(docs, ApiSurfaceFiles.FrozenMarkdownFileName)).Replace("\r\n", "\n");
                AssertTrue(String.Equals(ApiSurfaceMarkdown.Render(ApiSurfaceFiles.LoadFrozen()), frozen, StringComparison.Ordinal),
                    "docs/" + ApiSurfaceFiles.FrozenMarkdownFileName + " is frozen and no longer matches docs/" + ApiSurfaceFiles.FrozenJsonFileName);
            }));

            cases.Add(Case("removals_from_1_0_are_listed", "Every name of the frozen 1.0 surface is in the 2.0 surface file or on the removal list", TestTags.Positive, () =>
            {
                ApiSurfaceDiff diff = ApiSurfaceComparer.Compare(ApiSurfaceFiles.LoadFrozen(), ApiSurfaceFiles.LoadBaseline());
                List<string> unlisted = diff.Removals.Where(r => RetiredSurface.FindCovering(r.Kind, r.Name) == null).Select(r => r.Kind + " " + r.Name).ToList();
                AssertTrue(unlisted.Count == 0, "removed since 1.0 with no entry in effect in RetiredSurface.cs:\n" + String.Join("\n", unlisted));
                List<string> removed = diff.Removals.Select(r => r.Kind + " " + r.Name).ToList();
                AssertFalse(removed.Contains("Route GET /api/v1/fleets"), "a kept route is not reported");
            }));

            cases.Add(Case("every_removal_is_in_the_upgrade_guide", "docs/UPGRADING.md has the line of every removed name, with its replacement, as RetiredSurface.cs has it", TestTags.Positive, () =>
            {
                string guide = File.ReadAllText(Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "docs", RetiredSurfaceMarkdown.FileName)).Replace("\r\n", "\n");
                HashSet<string> lines = new HashSet<string>(guide.Split('\n'), StringComparer.Ordinal);
                List<string> missing = RetiredSurface.Entries.Where(e => !lines.Contains(RetiredSurfaceMarkdown.Row(e))).Select(e => e.Kind + " " + e.Name).ToList();
                AssertTrue(missing.Count == 0, missing.Count + " of " + RetiredSurface.Entries.Count + " removed names have no line; run scripts/common/generate-api-surface.sh:\n" + String.Join("\n", missing));
                AssertTrue(guide == RetiredSurfaceMarkdown.Apply(guide), "run scripts/common/generate-api-surface.sh");
            }));

            cases.Add(Case("successors_of_removed_tools", "Every tool 1.x had and 2.0 has not is known with its successors, or is known to have none", TestTags.Positive, () =>
            {
                List<ApiMcpTool> old = ApiSurfaceFiles.LoadFrozen().Mcp;
                List<ApiMcpTool> now = ApiSurfaceFiles.LoadBaseline().Mcp;
                string[] none = new[] { "restore", "list_ask_quick_actions" };
                List<string> problems = old.Select(t => t.Name).Where(n => !now.Any(t => t.Name == n) && ToolSuccessor.Find(n) == null && !none.Contains(n)).Select(n => n + " has no entry in ToolSuccessor").ToList();
                foreach (ToolSuccessor entry in ToolSuccessor.All)
                {
                    if (RetiredSurface.Find(RetiredSurfaceKindEnum.Tool, entry.Removed) == null) problems.Add(entry.Removed + " is not removed");
                    foreach (string tool in entry.Tools)
                    {
                        ApiMcpTool? successor = now.FirstOrDefault(t => t.Name == tool);
                        if (successor == null) problems.Add(entry.Removed + " names " + tool + ", which does not exist");
                        else if (entry.KeepsArguments && old.Single(t => t.Name == entry.Removed).Arguments.Any(a => !successor.Arguments.Any(b => b.Name == a.Name))) problems.Add(entry.Removed + " lost an argument name in " + tool);
                    }
                }

                AssertEqual("", String.Join("\n", problems), "successors");
            }));

            cases.Add(Case("unlisted_removal_is_reported", "A name that leaves 1.0 is reported in the form the removal list uses", TestTags.Negative, () =>
            {
                ApiSurfaceDocument frozen = ApiSurfaceFiles.LoadFrozen();
                ApiSurfaceDocument live = Clone(frozen);
                live.Rest.RemoveAll(r => r.Method == "GET" && r.Route == "/api/v1/fleets");
                live.Mcp.RemoveAll(t => t.Name == "create_fleet");
                live.Mcp.Single(t => t.Name == "update_fleet").Arguments.RemoveAll(a => a.Name == "name");
                live.WebSocket.Commands.Remove("get_mission");
                live.WebSocket.Events.RemoveAll(e => e.Type == "fleet.changed");
                live.WebSocket.Events.Single(e => e.Type == "mission.changed").Fields.Remove("status");
                live.Cli.RemoveAll(c => c.Command == "mission cancel");
                live.Cli.Single(c => c.Command == "mission list").Parameters.RemoveAll(p => p.Name == "status");
                live.Settings.RemoveAll(s => s.Key == "admiralPort");
                List<string> removed = ApiSurfaceComparer.Compare(frozen, live).Removals.Select(r => r.Kind + " " + r.Name).ToList();
                List<string> expected = new List<string>
                {
                    "Route GET /api/v1/fleets", "Tool create_fleet", "Field update_fleet.name", "WebSocketCommand get_mission",
                    "Field mission.changed:status", "CliCommand mission cancel", "CliCommand mission list --status", "Setting admiralPort"
                };
                if (frozen.WebSocket.Events.Any(e => e.Type == "fleet.changed")) expected.Add("Event fleet.changed");
                AssertEqual(String.Join("\n", expected.OrderBy(e => e, StringComparer.Ordinal)), String.Join("\n", removed.OrderBy(e => e, StringComparer.Ordinal)), "removals");
            }));

            cases.Add(CaseAsync("removal_list_matches_the_live_surface", "Nothing in effect on the removal list exists, and everything still to be removed does", TestTags.Positive, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                ApiSurfaceDocument live = ApiSurfaceBuilder.Build(fx.Server);
                List<string> problems = new List<string>();
                foreach (RetiredSurfaceEntry entry in RetiredSurface.Entries)
                {
                    bool? exists = ExistsIn(live, entry);
                    if (exists == null) continue;
                    if (entry.InEffect && exists.Value) problems.Add(entry.Kind + " " + entry.Name + " is listed as removed and still exists");
                    if (!entry.InEffect && !exists.Value) problems.Add(entry.Kind + " " + entry.Name + " is gone; mark its entry in effect (" + entry.Item + ")");
                }

                AssertTrue(MemberExists("PipelinesClient.CreateAsync") == true && MemberExists("Mission.EmployeeName") == true && MemberExists("PipelinesClient") == true, "a member that exists is found");
                List<RetiredSurfaceEntry> notNames = RetiredSurface.Entries.Where(e => ExistsIn(live, e) == null).ToList();
                Console.WriteLine("    " + RetiredSurface.Entries.Count + " removed names: " + (RetiredSurface.Entries.Count - notNames.Count) + " looked up, not a name that can be looked up: " + String.Join("; ", notNames.Select(e => e.Name)));

                // Tools and WebSocket commands share most names. A name removed from one may stay in the other as it was in
                // 1.0 (restore is still a command), but it must not be new there.
                ApiSurfaceDocument frozen = ApiSurfaceFiles.LoadFrozen();
                foreach (string name in RetiredSurface.Names(RetiredSurfaceKindEnum.Tool).Where(n => live.WebSocket.Commands.Contains(n) && !frozen.WebSocket.Commands.Contains(n))) problems.Add("removed tool " + name + " is a new WebSocket command");
                foreach (string name in RetiredSurface.Names(RetiredSurfaceKindEnum.WebSocketCommand).Where(n => live.Mcp.Any(t => t.Name == n) && !frozen.Mcp.Any(t => t.Name == n))) problems.Add("removed WebSocket command " + name + " is a new tool");

                List<string> duplicates = RetiredSurface.Entries.GroupBy(e => e.Kind + " " + e.Name, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
                problems.AddRange(duplicates.Select(d => d + " is listed twice"));
                AssertTrue(problems.Count == 0, "RetiredSurface.cs and the product disagree:\n" + String.Join("\n", problems));
            }));

            cases.Add(CaseAsync("removed_routes_answer_with_a_notice", "Every removed route answers 410 with code Removed, its replacement, the release and a link", TestTags.Positive, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                foreach (string route in RetiredSurface.Routes())
                {
                    string[] parts = route.Split(' ');
                    string path = String.Join("/", parts[1].Split('/').Select(s => s.StartsWith("{", StringComparison.Ordinal) ? "x_removed1" : s));
                    using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(parts[0]), path);
                    using HttpResponseMessage response = await fx.AuthClient.SendAsync(request).ConfigureAwait(false);
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    AssertEqual(410, (int)response.StatusCode, route + ": " + body);
                    Armada.Client.Models.ApiErrorBody removed = JsonHelper.Deserialize<Armada.Client.Models.ApiErrorBody>(body);
                    RetiredSurfaceEntry entry = RetiredSurface.Find(RetiredSurfaceKindEnum.Route, route)!;
                    AssertEqual("Removed", removed.Error, route + " Error");
                    AssertEqual("Removed", removed.Data!.Code, route + " Data.Code");
                    AssertEqual(entry.Replacement, removed.Data!.Replacement, route + " Data.Replacement");
                    AssertEqual(entry.RetiredIn, removed.Data!.RemovedIn, route + " Data.RemovedIn");
                    AssertEqual(RetiredSurface.UpgradeGuideUrl, removed.Data!.Link, route + " Data.Link");
                    // A replacement that starts with "nothing: " is told as "Nothing replaces it: ".
                    AssertContains(entry.Replacement.Replace("nothing: ", "Nothing replaces it: ", StringComparison.Ordinal), removed.Message ?? "", route + " Message");
                }
            }));

            cases.Add(CaseAsync("removed_websocket_commands_answer_with_a_notice", "Every removed WebSocket command answers command.error with code Removed", TestTags.Positive, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                using (ClientWebSocket ws = await E2EServerFixture.ConnectAuthenticatedWebSocketAsync(fx.RestPort).ConfigureAwait(false))
                {
                    foreach (string action in RetiredSurface.Names(RetiredSurfaceKindEnum.WebSocketCommand))
                    {
                        E2eWebSocketFrame reply = await SendCommandAsync(ws, action).ConfigureAwait(false);
                        AssertEqual(WebSocketCommandErrorCodeEnum.Removed, reply.Code, action);
                    }
                }
            }));

            cases.Add(CaseAsync("experimental_items_are_marked", "Experimental routes and tools are marked in OpenAPI, MCP, and the surface file", TestTags.Positive, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                HttpResponseMessage response = await fx.AuthClient.GetAsync("/openapi.json").ConfigureAwait(false);
                AssertEqual(200, (int)response.StatusCode, "openapi.json");
                string openApi = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                using (JsonDocument document = JsonDocument.Parse(openApi))
                {
                    JsonElement harbors = document.RootElement.GetProperty("paths").GetProperty("/api/v1/harbors/enumerate").GetProperty("post");
                    AssertStartsWith(ExperimentalSurface.Marker, harbors.GetProperty("summary").GetString() ?? "", "harbor route summary");
                    AssertTrue(harbors.GetProperty("tags").EnumerateArray().Any(t => t.GetString() == ExperimentalSurface.Tag), "harbor route carries the Experimental tag");
                    JsonElement fleets = document.RootElement.GetProperty("paths").GetProperty("/api/v1/fleets").GetProperty("get");
                    AssertFalse((fleets.GetProperty("summary").GetString() ?? "").StartsWith(ExperimentalSurface.Marker, StringComparison.Ordinal), "stable route is not marked");
                }

                CaptainToolSummary? harborTool = fx.Server.RegisteredMcpToolDescriptors.FirstOrDefault(t => t.Name == "create_harbor");
                AssertNotNull(harborTool, "create_harbor registered");
                AssertStartsWith(ExperimentalSurface.Marker, harborTool!.Description ?? "", "create_harbor description");
                CaptainToolSummary? fleetTool = fx.Server.RegisteredMcpToolDescriptors.FirstOrDefault(t => t.Name == "create_fleet");
                AssertFalse((fleetTool?.Description ?? "").StartsWith(ExperimentalSurface.Marker, StringComparison.Ordinal), "stable tool is not marked");

                ApiSurfaceDocument baseline = ApiSurfaceFiles.LoadBaseline();
                AssertTrue(baseline.Rest.Where(r => r.Route.StartsWith("/api/v1/harbors", StringComparison.Ordinal)).All(r => r.Experimental), "harbor routes are experimental in the baseline");
                AssertTrue(baseline.Mcp.Where(t => t.Name.Contains("harbor")).All(t => t.Experimental), "harbor tools are experimental in the baseline");
                AssertTrue(baseline.WebSocket.Endpoints.Single(e => e.Name == "harbor-link").Experimental, "Harbor link endpoint is experimental");
            }));

            cases.Add(CaseAsync("mcp_schemas_declare_handler_arguments", "update_vessel and create_mission schemas declare every argument their handlers accept", TestTags.Positive, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                AssertSchemaCovers(fx, "update_vessel", typeof(Armada.Server.Mcp.VesselUpdateArgs));
                AssertSchemaCovers(fx, "create_mission", typeof(Armada.Server.Mcp.MissionCreateArgs));
            }));

            cases.Add(CaseAsync("declared_websocket_commands_dispatch", "Every declared WebSocket command reaches a handler; undeclared ones are rejected", TestTags.Positive, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                using (ClientWebSocket ws = await E2EServerFixture.ConnectAuthenticatedWebSocketAsync(fx.RestPort).ConfigureAwait(false))
                {
                    List<string> unhandled = new List<string>();
                    // Only the commands that need an id are sent, without one, so none of them runs. E2E.WebSocketParity
                    // checks the route of every command.
                    foreach (WebSocketCommandDescriptor command in WebSocketSurface.Commands)
                    {
                        if (command.PathParameters.Count == 0) continue;
                        E2eWebSocketFrame reply = await SendCommandAsync(ws, command.Name).ConfigureAwait(false);
                        if (reply.Type != "command.error" || reply.Code != WebSocketCommandErrorCodeEnum.InvalidArgument) unhandled.Add(command.Name);
                    }

                    AssertTrue(unhandled.Count == 0, "declared WebSocket commands without a handler: " + String.Join(", ", unhandled));
                    E2eWebSocketFrame unknown = await SendCommandAsync(ws, "not_a_real_action").ConfigureAwait(false);
                    AssertEqual("command.error", unknown.Type, "undeclared action is rejected");
                    AssertEqual(WebSocketCommandErrorCodeEnum.UnknownAction, unknown.Code, "undeclared action is rejected with code UnknownAction");
                    AssertEqual("not_a_real_action", unknown.Action, "the reply names the rejected action");

                    // A declared command that fails carries its reason as a code too: NotFound for a missing entity, and
                    // the exception-mapped code (InvalidArgument) when the handler throws on a missing id.
                    E2eWebSocketFrame missing = await SendCommandAsync(ws, "get_fleet", "flt_does_not_exist").ConfigureAwait(false);
                    AssertEqual("command.error", missing.Type, "get_fleet for an unknown id fails");
                    AssertEqual(WebSocketCommandErrorCodeEnum.NotFound, missing.Code, "missing fleet is NotFound");
                    E2eWebSocketFrame noId = await SendCommandAsync(ws, "get_fleet").ConfigureAwait(false);
                    AssertEqual("command.error", noId.Type, "get_fleet without an id fails");
                    AssertEqual(WebSocketCommandErrorCodeEnum.InvalidArgument, noId.Code, "missing id is InvalidArgument");
                }
            }));

            cases.Add(Case("websocket_event_literals_are_declared", "Every event type the server source broadcasts is declared in WebSocketSurface", TestTags.Positive, () =>
            {
                string serverSource = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Armada.Server");
                Regex call = new Regex("(BroadcastToTenant|BroadcastToRecordReaders|SendToUser|_emitEvent|EmitEventAsync|_EmitEventAsync)\\s*\\((?<args>[^;]{0,400})", RegexOptions.Singleline);
                Regex literal = new Regex("\"(?<type>[a-z][a-z0-9_\\-]*(\\.[a-z0-9_\\-]+)+|approval-needed)\"");
                Regex assigned = new Regex("eventType\\s*=\\s*\"(?<type>[a-z][a-z0-9_\\-]*(\\.[a-z0-9_\\-]+)+)\"");
                SortedSet<string> undeclared = new SortedSet<string>(StringComparer.Ordinal);
                int found = 0;
                foreach (string file in Directory.GetFiles(serverSource, "*.cs", SearchOption.AllDirectories))
                {
                    if (file.EndsWith("RemoteDashboardRelayService.cs", StringComparison.Ordinal)) continue; // proxy relay frames, not hub events
                    string text = File.ReadAllText(file);
                    List<string> types = new List<string>();
                    foreach (Match m in call.Matches(text))
                    {
                        Match first = literal.Match(m.Groups["args"].Value);
                        if (first.Success) types.Add(first.Groups["type"].Value);
                    }

                    foreach (Match m in assigned.Matches(text)) types.Add(m.Groups["type"].Value);
                    foreach (string type in types)
                    {
                        found++;
                        if (!WebSocketSurface.IsEvent(type)) undeclared.Add(type + " (" + Path.GetFileName(file) + ")");
                    }
                }

                AssertTrue(found > 30, "expected to find the server's event literals, found " + found);
                AssertTrue(undeclared.Count == 0, "event types broadcast but not declared in WebSocketSurface (declare them, then regenerate the surface): " + String.Join(", ", undeclared));
            }));

            cases.Add(CaseAsync("openapi_route_parameters_are_consistent", "Every route declares each parameter once and exactly the path parameters in its template", TestTags.Negative, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                List<RestRouteDescriptor> routes = fx.Server.GetRestRouteDescriptors();
                AssertTrue(routes.Count > 300, "expected the full route table, got " + routes.Count);
                List<string> failures = new List<string>();
                foreach (RestRouteDescriptor route in routes)
                {
                    string label = route.Method + " " + route.Template;
                    foreach (IGrouping<string, string> group in route.Parameters.GroupBy(p => p, StringComparer.Ordinal))
                    {
                        if (group.Count() > 1) failures.Add(label + ": parameter " + group.Key + " declared " + group.Count() + " times");
                    }

                    HashSet<string> templateParams = new HashSet<string>(
                        route.Template.Split('/').Where(s => s.Length > 2 && s[0] == '{' && s[s.Length - 1] == '}').Select(s => "path:" + s.Substring(1, s.Length - 2)),
                        StringComparer.Ordinal);
                    HashSet<string> declaredPath = new HashSet<string>(route.Parameters.Where(p => p.StartsWith("path:", StringComparison.Ordinal)), StringComparer.Ordinal);
                    foreach (string missing in templateParams.Except(declaredPath))
                        failures.Add(label + ": template parameter " + missing + " is not declared");
                    foreach (string extra in declaredPath.Except(templateParams))
                        failures.Add(label + ": declared " + extra + " is not in the template");
                    if (route.Responses.Count > 0 && !route.Responses.Keys.Any(k => k.Length == 3 && (k[0] == '2' || k[0] == '3')))
                        failures.Add(label + ": declares only error responses (no 2xx or 3xx)");
                }

                RestRouteDescriptor history = routes.Single(r => r.Method == "GET" && r.Template == "/api/v1/history");
                AssertTrue(history.Parameters.Contains("query:excludeReadRequests"), "GET /api/v1/history declares the excludeReadRequests filter it reads");
                RestRouteDescriptor deleteMemory = routes.Single(r => r.Method == "DELETE" && r.Template == "/api/v1/memories/{id}");
                AssertTrue(deleteMemory.Responses.ContainsKey("204") && !deleteMemory.Responses.ContainsKey("200"), "DELETE /api/v1/memories/{id} declares 204, which it returns");
                AssertTrue(failures.Count == 0, "OpenAPI parameter metadata problems:\n" + String.Join("\n", failures));
            }));

            cases.Add(CaseAsync("status_specific_errors_use_matching_code", "422, 501, 503, and 504 responses carry an Error code that names their status", TestTags.Negative, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                List<string> failures = new List<string>();
                int checkedResponses = 0;
                foreach (RestRouteDescriptor route in fx.Server.GetRestRouteDescriptors())
                {
                    foreach (KeyValuePair<string, string> response in route.Responses)
                    {
                        if (response.Key != "422" && response.Key != "501" && response.Key != "503" && response.Key != "504") continue;
                        checkedResponses++;
                        if (response.Value != nameof(ApiStatusErrorResponse))
                            failures.Add(route.Method + " " + route.Template + " " + response.Key + ": " + response.Value);
                    }
                }

                AssertTrue(checkedResponses >= 20, "expected the planning, refinement, and vessel routes to declare these statuses, got " + checkedResponses);
                AssertTrue(failures.Count == 0, "responses whose body type cannot carry a matching Error code:\n" + String.Join("\n", failures));

                foreach (ApiStatusErrorCodeEnum code in Enum.GetValues<ApiStatusErrorCodeEnum>())
                {
                    ApiStatusErrorResponse body = new ApiStatusErrorResponse(code, "x");
                    E2eStatusErrorBody parsed = JsonHelper.Deserialize<E2eStatusErrorBody>(JsonSerializer.Serialize(body));
                    AssertEqual(code.ToString(), parsed.Error, "Error serializes as the code name");
                    AssertEqual(ApiStatusErrorResponse.StatusCodeFor(code), parsed.StatusCode, "StatusCode for " + code);
                }

                AssertEqual(501, ApiStatusErrorResponse.StatusCodeFor(ApiStatusErrorCodeEnum.NotImplemented));
                AssertEqual(503, ApiStatusErrorResponse.StatusCodeFor(ApiStatusErrorCodeEnum.ServiceUnavailable));
                AssertEqual(422, ApiStatusErrorResponse.StatusCodeFor(ApiStatusErrorCodeEnum.UnprocessableEntity));
                AssertEqual(504, ApiStatusErrorResponse.StatusCodeFor(ApiStatusErrorCodeEnum.GatewayTimeout));
            }));

            cases.Add(Case("enums_serialize_as_strings", "Every Armada enum declares JsonStringEnumConverter, so MCP, REST, and WebSocket output names instead of numbers", TestTags.Positive, () =>
            {
                System.Reflection.Assembly[] assemblies = new System.Reflection.Assembly[]
                {
                    typeof(MissionStatusEnum).Assembly,
                    typeof(Armada.Server.ArmadaServer).Assembly,
                    typeof(Armada.Runtimes.AgentRuntimeFactory).Assembly,
                    typeof(Armada.Helm.Commands.McpStdioCommand).Assembly,
                    typeof(Armada.Client.ArmadaApiException).Assembly,
                    typeof(Armada.Tui.Widgets.TriStateEnum).Assembly
                };
                List<string> missing = new List<string>();
                int checkedEnums = 0;
                foreach (System.Reflection.Assembly assembly in assemblies)
                {
                    foreach (Type type in assembly.GetTypes().Where(t => t.IsEnum && t.Namespace != null && t.Namespace.StartsWith("Armada", StringComparison.Ordinal)))
                    {
                        if (type.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)) continue;
                        checkedEnums++;
                        System.Text.Json.Serialization.JsonConverterAttribute? converter = (System.Text.Json.Serialization.JsonConverterAttribute?)Attribute.GetCustomAttribute(type, typeof(System.Text.Json.Serialization.JsonConverterAttribute));
                        if (converter == null || converter.ConverterType != typeof(System.Text.Json.Serialization.JsonStringEnumConverter))
                            missing.Add(type.FullName!);
                    }
                }

                AssertTrue(checkedEnums > 100, "expected the Armada enums, found " + checkedEnums);
                AssertTrue(missing.Count == 0, "enums without [JsonConverter(typeof(JsonStringEnumConverter))]:\n" + String.Join("\n", missing.OrderBy(m => m, StringComparer.Ordinal)));

                // Values persisted or sent as numbers before the attribute still read back.
                AssertEqual(CheckRunStatusEnum.Passed, JsonSerializer.Deserialize<CheckRunStatusEnum>(((int)CheckRunStatusEnum.Passed).ToString()));
                AssertEqual("\"Passed\"", JsonSerializer.Serialize(CheckRunStatusEnum.Passed));
            }));

            cases.Add(CaseAsync("error_codes_match_status", "REST errors are ApiErrorResponse bodies whose Error code matches the status", TestTags.Negative, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);

                HttpResponseMessage unauth = await fx.UnauthClient.GetAsync("/api/v1/fleets").ConfigureAwait(false);
                await AssertErrorAsync(unauth, 401, "NotAuthorized").ConfigureAwait(false);

                HttpResponseMessage missing = await fx.AuthClient.GetAsync("/api/v1/zz-not-a-route/value").ConfigureAwait(false);
                await AssertErrorAsync(missing, 404, "NotFound").ConfigureAwait(false);

                using (StringContent empty = new StringContent("{}", Encoding.UTF8, "application/json"))
                {
                    HttpResponseMessage noIds = await fx.AuthClient.PostAsync("/api/v1/fleets/delete/multiple", empty).ConfigureAwait(false);
                    await AssertErrorAsync(noIds, 400, "BadRequest").ConfigureAwait(false);
                }

                HttpResponseMessage noFleet = await fx.AuthClient.GetAsync("/api/v1/fleets/flt_does_not_exist").ConfigureAwait(false);
                await AssertErrorAsync(noFleet, 404, "NotFound").ConfigureAwait(false);
            }));

            cases.Add(Case("comparer_flags_removals", "Removing a route, tool, argument, event, CLI option, or setting is breaking", TestTags.Negative, () =>
            {
                ApiSurfaceDocument baseline = ApiSurfaceFiles.LoadBaseline();

                ApiSurfaceDocument live = Clone(baseline);
                live.Rest.RemoveAll(r => r.Method == "GET" && r.Route == "/api/v1/fleets");
                AssertBreaking(baseline, live, "REST GET /api/v1/fleets: route removed");

                live = Clone(baseline);
                live.Mcp.RemoveAll(t => t.Name == "create_fleet");
                AssertBreaking(baseline, live, "MCP create_fleet: tool removed");

                live = Clone(baseline);
                live.Mcp.Single(t => t.Name == "update_fleet").Arguments.RemoveAll(a => a.Name == "name");
                AssertBreaking(baseline, live, "MCP update_fleet: argument 'name' removed");

                live = Clone(baseline);
                live.WebSocket.Events.Single(e => e.Type == "mission.changed").Fields.Remove("status");
                AssertBreaking(baseline, live, "WebSocket event mission.changed: payload field 'status' removed");

                live = Clone(baseline);
                live.WebSocket.Commands.Remove("get_mission");
                AssertBreaking(baseline, live, "WebSocket command 'get_mission' removed");

                live = Clone(baseline);
                live.Cli.Single(c => c.Command == "mission list").Parameters.RemoveAll(p => p.Name == "status");
                AssertBreaking(baseline, live, "CLI 'armada mission list': option --status removed");

                live = Clone(baseline);
                live.Settings.RemoveAll(s => s.Key == "admiralPort");
                AssertBreaking(baseline, live, "Setting admiralPort: key removed");
            }));

            cases.Add(Case("comparer_flags_incompatible_changes", "Required-ness, type, and authorization changes are breaking", TestTags.Negative, () =>
            {
                ApiSurfaceDocument baseline = ApiSurfaceFiles.LoadBaseline();

                ApiSurfaceDocument live = Clone(baseline);
                live.Mcp.Single(t => t.Name == "update_fleet").Arguments.Single(a => a.Name == "name").Required = true;
                AssertBreaking(baseline, live, "MCP update_fleet: argument 'name' became required");

                live = Clone(baseline);
                live.Mcp.Single(t => t.Name == "create_fleet").Arguments.Add(new ApiMcpArgument { Name = "zzMandatory", Type = "string", Required = true });
                AssertBreaking(baseline, live, "MCP create_fleet: new required argument 'zzMandatory'");

                live = Clone(baseline);
                live.Mcp.Single(t => t.Name == "update_fleet").Arguments.Single(a => a.Name == "name").Type = "integer";
                AssertBreaking(baseline, live, "MCP update_fleet: argument 'name' type string -> integer");

                live = Clone(baseline);
                live.Rest.Single(r => r.Method == "GET" && r.Route == "/api/v1/fleets").Auth = "AdminOnly";
                AssertBreaking(baseline, live, "REST GET /api/v1/fleets: authorization tightened Authenticated -> AdminOnly");

                live = Clone(baseline);
                live.Settings.Single(s => s.Key == "admiralPort").Type = "string";
                AssertBreaking(baseline, live, "Setting admiralPort: type int -> string");
            }));

            cases.Add(Case("comparer_allows_additions_and_experimental_changes", "Additions and experimental removals are not breaking", TestTags.Positive, () =>
            {
                ApiSurfaceDocument baseline = ApiSurfaceFiles.LoadBaseline();
                ApiSurfaceDocument live = Clone(baseline);
                live.Rest.Add(new ApiRestRoute { Method = "GET", Route = "/api/v1/zz-new", Auth = "Authenticated" });
                live.Mcp.Add(new ApiMcpTool { Name = "zz_new_tool", Auth = "Authenticated" });
                live.Mcp.Single(t => t.Name == "create_fleet").Arguments.Add(new ApiMcpArgument { Name = "zzOptional", Type = "string", Required = false });
                live.Settings.Add(new ApiSettingKey { Key = "zzNewSetting", Type = "bool", Default = "false" });
                live.Rest.RemoveAll(r => r.Experimental);
                live.Mcp.RemoveAll(t => t.Experimental);
                live.Settings.RemoveAll(s => s.Experimental);
                ApiSurfaceDiff diff = ApiSurfaceComparer.Compare(baseline, live);
                AssertTrue(diff.Breaking.Count == 0, "unexpected breaking changes:\n" + ApiSurfaceComparer.Format(diff));
                AssertTrue(diff.Additions.Count >= 4, "additions are reported");
            }));

            cases.Add(Case("contract_version_is_frozen", "The baseline records the client contract version the Admiral reports", TestTags.Positive, () =>
            {
                ApiSurfaceDocument baseline = ApiSurfaceFiles.LoadBaseline();
                AssertEqual(Armada.Core.Constants.ContractVersion, baseline.ContractVersion, "contractVersion in docs/" + ApiSurfaceFiles.JsonFileName);
                AssertTrue(Regex.IsMatch(baseline.ContractVersion, @"^\d+\.\d+$"), "contractVersion is major.minor: " + baseline.ContractVersion);
            }));

            cases.Add(Case("comparer_flags_contract_major_change", "A new contract major is breaking; a new minor is an addition", TestTags.Negative, () =>
            {
                ApiSurfaceDocument baseline = ApiSurfaceFiles.LoadBaseline();
                ApiSurfaceDocument live = Clone(baseline);
                live.ContractVersion = "99.0";
                AssertBreaking(baseline, live, "contractVersion: major changed");
                live.ContractVersion = baseline.ContractVersion.Split('.')[0] + ".99";
                ApiSurfaceDiff diff = ApiSurfaceComparer.Compare(baseline, live);
                AssertTrue(diff.Breaking.Count == 0, "a minor bump is not breaking:\n" + ApiSurfaceComparer.Format(diff));
                AssertTrue(diff.Additions.Any(a => a.StartsWith("contractVersion:", StringComparison.Ordinal)), "a minor bump is reported as an addition");
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "API Contract",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static void AssertSchemaCovers(E2EServerFixture fx, string toolName, Type argsType)
        {
            CaptainToolSummary? tool = fx.Server.RegisteredMcpToolDescriptors.FirstOrDefault(t => t.Name == toolName);
            AssertNotNull(tool, toolName + " registered");
            E2eMcpInputSchema schema = JsonHelper.Deserialize<E2eMcpInputSchema>(tool!.InputSchemaJson ?? "{}");
            List<string> missing = new List<string>();
            foreach (System.Reflection.PropertyInfo property in argsType.GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance))
            {
                string name = JsonNamingPolicy.CamelCase.ConvertName(property.Name);
                if (!schema.Properties.ContainsKey(name)) missing.Add(name);
            }

            AssertTrue(missing.Count == 0, toolName + " schema omits handler arguments: " + String.Join(", ", missing));
        }

        /// <summary>
        /// Whether a removal list entry's name is in the surface; null for kinds the surface file does not record.
        /// </summary>
        private static bool? ExistsIn(ApiSurfaceDocument surface, RetiredSurfaceEntry entry)
        {
            switch (entry.Kind)
            {
                case RetiredSurfaceKindEnum.Route:
                    return surface.Rest.Any(r => String.Equals(r.Method + " " + r.Route, entry.Name, StringComparison.OrdinalIgnoreCase));
                case RetiredSurfaceKindEnum.Tool:
                    return surface.Mcp.Any(t => t.Name == entry.Name);
                case RetiredSurfaceKindEnum.WebSocketCommand:
                    return surface.WebSocket.Commands.Contains(entry.Name);
                case RetiredSurfaceKindEnum.Event:
                    return surface.WebSocket.Events.Any(e => e.Type == entry.Name);
                case RetiredSurfaceKindEnum.Setting:
                    return surface.Settings.Any(s => s.Key == entry.Name);
                case RetiredSurfaceKindEnum.CliCommand:
                    if (entry.Name.StartsWith("--", StringComparison.Ordinal)) return surface.Cli.Any(c => c.Parameters.Any(p => p.Kind == "option" && p.Name == entry.Name.Substring(2)));
                    int option = entry.Name.IndexOf(" --", StringComparison.Ordinal);
                    if (option < 0) return surface.Cli.Any(c => c.Command == entry.Name || c.Command.StartsWith(entry.Name + " ", StringComparison.Ordinal));
                    return surface.Cli.Any(c => c.Command == entry.Name.Substring(0, option) && c.Parameters.Any(p => p.Kind == "option" && p.Name == entry.Name.Substring(option + 3)));
                case RetiredSurfaceKindEnum.Field:
                    int colon = entry.Name.IndexOf(':');
                    if (colon > 0) return surface.WebSocket.Events.Any(e => e.Type == entry.Name.Substring(0, colon) && e.Fields.Contains(entry.Name.Substring(colon + 1)));
                    int dot = entry.Name.IndexOf('.');
                    // A name without a tool is removed from every tool. pageNumber of the GitHub sync is GitHub's own page.
                    if (dot < 0 && RetiredSurface.FindArgument(entry.Name) == entry && !entry.Name.Contains(' ')) return surface.Mcp.Any(t => t.Arguments.Any(a => a.Name == entry.Name));
                    ApiMcpTool? tool = dot < 0 ? null : surface.Mcp.FirstOrDefault(t => t.Name == entry.Name.Substring(0, dot));
                    return tool == null ? MemberExists(entry.Name) : tool.Arguments.Any(a => a.Name == entry.Name.Substring(dot + 1));
                case RetiredSurfaceKindEnum.SdkMember:
                    return MemberExists(entry.Name);
                default:
                    return null;
            }
        }

        // "Type" or "Type.Member" of the .NET SDK and of the models it carries; null when the name is not of that form.
        private static bool? MemberExists(string name)
        {
            string[] parts = name.Split('.');
            if (parts.Length > 2 || !Char.IsAsciiLetterUpper(name[0]) || name.Any(c => c != '.' && !Char.IsAsciiLetterOrDigit(c))) return null;
            List<Type> types = new[] { typeof(Armada.Client.ArmadaClient).Assembly, typeof(Armada.Core.Models.Mission).Assembly }
                .SelectMany(a => a.GetExportedTypes())
                .Where(t => String.Equals(t.Name.Split('`')[0], parts[0], StringComparison.OrdinalIgnoreCase))
                .ToList();
            return parts.Length == 1
                ? types.Count > 0
                : types.Any(t => t.GetMembers().Any(m => String.Equals(m.Name, parts[1], StringComparison.OrdinalIgnoreCase)));
        }

        private static ApiSurfaceDocument Clone(ApiSurfaceDocument document)
        {
            return ApiSurfaceFiles.FromJson(ApiSurfaceFiles.ToJson(document));
        }

        private static void AssertBreaking(ApiSurfaceDocument baseline, ApiSurfaceDocument live, string expected)
        {
            ApiSurfaceDiff diff = ApiSurfaceComparer.Compare(baseline, live);
            AssertTrue(diff.Breaking.Any(b => b.StartsWith(expected, StringComparison.Ordinal)),
                "expected a breaking change starting with '" + expected + "', got:\n" + ApiSurfaceComparer.Format(diff));
        }

        private static async Task AssertErrorAsync(HttpResponseMessage response, int status, string error)
        {
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(status, (int)response.StatusCode, "status for " + response.RequestMessage?.RequestUri + ": " + body);
            ApiErrorProbe probe = ApiErrorProbe.From(body);
            AssertEqual(error, probe.Error?.ToString(), "Error code in " + body);
            AssertEqual(status, probe.StatusCode, "StatusCode in " + body);
            AssertNotNull(JsonShape.TopLevelProperty(body, "Message"), "Message in " + body);
        }

        private static async Task<E2eWebSocketFrame> SendCommandAsync(ClientWebSocket ws, string action, string? id = null)
        {
            string payload = id == null
                ? "{\"Route\":\"command\",\"action\":\"" + action + "\"}"
                : "{\"Route\":\"command\",\"action\":\"" + action + "\",\"id\":\"" + id + "\"}";
            byte[] bytes = Encoding.UTF8.GetBytes(payload);
            await ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None).ConfigureAwait(false);

            byte[] buffer = new byte[1048576];
            using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(20)))
            {
                while (true)
                {
                    StringBuilder message = new StringBuilder();
                    WebSocketReceiveResult result;
                    do
                    {
                        result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), cts.Token).ConfigureAwait(false);
                        message.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                    }
                    while (!result.EndOfMessage);

                    E2eWebSocketFrame? frame = E2eWebSocketFrame.Parse(message.ToString());
                    // Replies echo the action; the hub's exception reply carries none and belongs to the one command in flight.
                    if (frame != null && (frame.Type == "command.result" || frame.Type == "command.error") && (frame.Action == action || frame.Action == null))
                        return frame;
                }
            }
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => { body(); return Task.CompletedTask; },
                tags: new List<string> { tag });
        }

        #endregion
    }
}
