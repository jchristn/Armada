namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Server.Mcp;
    using Armada.Server.Routes;
    using Armada.Server.WebSocket;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Every list declares its filters in <see cref="ListFilterCatalog"/>, the API document and the MCP enumerate tool take
    /// them from there, and a filter a list does not declare is refused with UnknownFilter on REST, the WebSocket and MCP
    /// (AG-2.33).
    /// </summary>
    public sealed class ListFiltersSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.ListFilters";
        private const string _Code = "UnknownFilter";
        private const string _Bogus = "notAFilter";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("every_list_is_declared", "Every route that answers a page or ends in /enumerate is in the catalog, and every route of the catalog is served", async token =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                List<ApiRestRoute> routes = ApiSurfaceBuilder.Build(fx.Server).Rest;
                HashSet<string> live = new HashSet<string>(routes.Select(r => r.Method.ToUpperInvariant() + " " + r.Route), StringComparer.OrdinalIgnoreCase);
                List<string> problems = new List<string>();
                foreach (ApiRestRoute route in routes)
                {
                    string key = route.Method.ToUpperInvariant() + " " + route.Route;
                    string answer = route.Responses.TryGetValue("200", out string? ok) ? ok ?? "" : "";
                    bool list = (key.StartsWith("GET ", StringComparison.Ordinal) && answer.StartsWith("EnumerationResult<", StringComparison.Ordinal))
                        || (key.StartsWith("POST ", StringComparison.Ordinal) && (route.Route.EndsWith("/enumerate", StringComparison.Ordinal) || route.Route == "/api/v1/blackbox/search"));
                    if (list && ListFilterCatalog.Find(route.Method, route.Route) == null) problems.Add("not declared: " + key);
                }

                foreach (string route in ListFilterCatalog.Routes())
                {
                    if (!live.Contains(route)) problems.Add("declared but not served: " + route);
                }

                // A route that pages by another answer type is a list too.
                JsonObject paths = JsonNode.Parse(fx.Server.OpenApiEndpoint.Document)!["paths"]!.AsObject();
                foreach (KeyValuePair<string, JsonNode?> path in paths)
                {
                    foreach (KeyValuePair<string, JsonNode?> operation in path.Value!.AsObject())
                    {
                        bool paged = (operation.Value?["parameters"] as JsonArray ?? new JsonArray()).OfType<JsonObject>()
                            .Any(p => p["in"]?.GetValue<string>() == "query" && p["name"]?.GetValue<string>() == "maxResults");
                        if (paged && ListFilterCatalog.Find(operation.Key, path.Key) == null) problems.Add("pages but is not declared: " + operation.Key.ToUpperInvariant() + " " + path.Key);
                    }
                }

                AssertEqual("", String.Join("\n", problems), "lists and the catalog");
                AssertTrue(ListFilterCatalog.Lists.Count > 90, "lists: " + ListFilterCatalog.Lists.Count);
            }));

            cases.Add(Case("declarations_name_members", "A body filter is a member of the list's query type, and an alias names a filter or a paging field of its list", async token =>
            {
                await Task.CompletedTask.ConfigureAwait(false);
                List<string> problems = new List<string>();
                foreach (ListDeclaration list in ListFilterCatalog.Lists)
                {
                    string label = list.GetRoute ?? list.PostRoute!;
                    foreach (ListFilter filter in list.Filters)
                    {
                        if (filter.AliasOf != null)
                        {
                            bool known = list.Filters.Any(f => f.AliasOf == null && f.Name == filter.AliasOf) || ListDeclaration.PagingNames.Contains(filter.AliasOf);
                            if (!known) problems.Add(label + ": " + filter.Name + " stands for " + filter.AliasOf + ", which the list does not take");
                            continue;
                        }

                        if (filter.InBody() && list.PostRoute != null && ListQueryMembers.Find(list.QueryType, filter.Name) == null)
                            problems.Add(label + ": " + filter.Name + " is not a member of " + list.QueryType.Name);
                    }
                }

                AssertEqual("", String.Join("\n", problems), "declarations");
            }));

            cases.Add(Case("openapi_declares_the_filters", "The query parameters of each list in the API document are the names the list takes", async token =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                await Task.CompletedTask.ConfigureAwait(false);
                JsonObject paths = JsonNode.Parse(fx.Server.OpenApiEndpoint.Document)!["paths"]!.AsObject();
                List<string> problems = new List<string>();
                foreach (string route in ListFilterCatalog.Routes())
                {
                    string[] parts = route.Split(' ', 2);
                    JsonObject? operation = paths[parts[1]]?[parts[0].ToLowerInvariant()] as JsonObject;
                    if (operation == null)
                    {
                        problems.Add(route + " is not in the document");
                        continue;
                    }

                    List<string> declared = (operation["parameters"] as JsonArray ?? new JsonArray()).OfType<JsonObject>()
                        .Where(p => p["in"]?.GetValue<string>() == "query").Select(p => p["name"]!.GetValue<string>()).OrderBy(n => n, StringComparer.Ordinal).ToList();
                    List<string> expected = ListFilterCatalog.Find(parts[0], parts[1])!.QueryNames(parts[0]).OrderBy(n => n, StringComparer.Ordinal).ToList();
                    if (!declared.SequenceEqual(expected)) problems.Add(route + ": document " + String.Join(",", declared) + " catalog " + String.Join(",", expected));
                }

                AssertEqual("", String.Join("\n", problems), "query parameters of the lists");
            }));

            cases.Add(Case("unknown_filter_is_refused_on_every_list", "Every list refuses an unknown name in its querystring, and every POST list one in its body, with UnknownFilter naming it and the declared ones", async token =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                List<string> problems = new List<string>();
                foreach (string route in ListFilterCatalog.Routes())
                {
                    string[] parts = route.Split(' ', 2);
                    string path = Fill(parts[1]);
                    ListDeclaration list = ListFilterCatalog.Find(parts[0], parts[1])!;
                    bool post = parts[0] == "POST";
                    using (HttpResponseMessage response = post
                        ? await fx.AuthClient.PostAsync(path + "?" + _Bogus + "=1", JsonHelper.ToJsonContent(new { }), token).ConfigureAwait(false)
                        : await fx.AuthClient.GetAsync(path + "?" + _Bogus + "=1", token).ConfigureAwait(false))
                    {
                        await RequireRefusalAsync(response, route + " querystring", list.QueryNames(parts[0]), problems, token).ConfigureAwait(false);
                    }

                    if (!post) continue;
                    using (HttpResponseMessage response = await fx.AuthClient.PostAsync(path, JsonHelper.ToJsonContent(new Dictionary<string, object> { [_Bogus] = 1 }), token).ConfigureAwait(false))
                    {
                        await RequireRefusalAsync(response, route + " body", list.BodyNames(), problems, token).ConfigureAwait(false);
                    }
                }

                AssertEqual("", String.Join("\n", problems), "lists that did not refuse an unknown filter");
            }));

            cases.Add(Case("filters_a_list_does_not_read_are_refused", "A filter of another list is refused, a declared one is read, and a body member at its default counts as not sent", async token =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                using (HttpResponseMessage response = await fx.AuthClient.GetAsync("/api/v1/fleets?status=Active", token).ConfigureAwait(false))
                {
                    List<string> problems = new List<string>();
                    await RequireRefusalAsync(response, "fleets status", ListFilterCatalog.Find("GET", "/api/v1/fleets")!.QueryNames("GET"), problems, token).ConfigureAwait(false);
                    AssertEqual("", String.Join("\n", problems), "a fleet has no status filter");
                }

                using (HttpResponseMessage response = await fx.AuthClient.GetAsync("/api/v1/missions?status=Pending&employee=Worker&maxResults=2", token).ConfigureAwait(false))
                {
                    AssertEqual(HttpStatusCode.OK, response.StatusCode, "declared filters are read: " + await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                }

                using (HttpResponseMessage response = await fx.AuthClient.GetAsync("/api/v1/events?type=mission.created&limit=2", token).ConfigureAwait(false))
                {
                    AssertEqual(HttpStatusCode.OK, response.StatusCode, "documented aliases are read: " + await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                }

                using (HttpResponseMessage response = await fx.AuthClient.PostAsync("/api/v1/fleets/enumerate", JsonHelper.ToJsonContent(new EnumerationQuery { MaxResults = 2 }), token).ConfigureAwait(false))
                {
                    AssertEqual(HttpStatusCode.OK, response.StatusCode, "a whole EnumerationQuery with its defaults is read: " + await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                }

                using (HttpResponseMessage response = await fx.AuthClient.PostAsync("/api/v1/fleets/enumerate", JsonHelper.ToJsonContent(new EnumerationQuery { EventType = "mission.created" }), token).ConfigureAwait(false))
                {
                    List<string> problems = new List<string>();
                    await RequireRefusalAsync(response, "fleets eventType", ListFilterCatalog.Find("POST", "/api/v1/fleets/enumerate")!.BodyNames(), problems, token).ConfigureAwait(false);
                    AssertEqual("", String.Join("\n", problems), "a fleet has no eventType filter");
                }
            }));

            cases.Add(Case("mcp_enumerate_types_read_what_they_declare", "The enumerate tool's schema holds every argument a type declares, the types are those of the WebSocket enumerate command, and an argument a type does not read is refused with UnknownFilter", async token =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                ApiMcpTool tool = ApiSurfaceBuilder.Build(fx.Server).Mcp.Single(t => t.Name == "enumerate");
                HashSet<string> schema = tool.Arguments.Select(a => a.Name).ToHashSet(StringComparer.Ordinal);
                List<string> problems = new List<string>();
                HashSet<string> used = new HashSet<string>(McpEnumerateFilters.Common, StringComparer.Ordinal);
                foreach (McpEnumerateFilterSet set in McpEnumerateFilters.Types)
                {
                    foreach (string name in set.Filters)
                    {
                        used.Add(name);
                        if (!schema.Contains(name)) problems.Add(set.Name + " reads " + name + ", which the schema does not have");
                    }
                }

                foreach (string name in schema.Where(n => !used.Contains(n))) problems.Add("no type reads " + name);
                foreach (WebSocketEnumerateType type in WebSocketSurface.EnumerateTypes)
                {
                    if (McpEnumerateFilters.Find(type.Name) == null && type.Name != "memories") problems.Add("the WebSocket type " + type.Name + " is not a type of the MCP tool");
                    if (ListFilterCatalog.Find("POST", type.Route) == null) problems.Add("the WebSocket type " + type.Name + " mirrors " + type.Route + ", which is not a declared list");
                }

                AssertEqual("", String.Join("\n", problems), "the enumerate tool and its types");

                using HttpClient mcp = new HttpClient();
                mcp.BaseAddress = fx.McpClient.BaseAddress;
                mcp.DefaultRequestHeaders.Add("Authorization", "Bearer " + fx.AdminToken);
                string refused = ToolText(await McpTestCalls.CallToolAsync(mcp, "enumerate", new { entityType = "fleets", status = "Active" }).ConfigureAwait(false));
                AssertContains(_Code, refused, "fleets read no status");
                AssertContains("status", refused, "the refusal names the argument");
                AssertContains("createdAfter", refused, "the refusal names the declared arguments");
                string read = ToolText(await McpTestCalls.CallToolAsync(mcp, "enumerate", new { entityType = "missions", status = "Pending", maxResults = 1 }).ConfigureAwait(false));
                AssertFalse(read.Contains(_Code, StringComparison.Ordinal), "missions read status: " + read);
            }));

            cases.Add(Case("websocket_list_command_refuses_unknown_filter", "A WebSocket list command and the enumerate command refuse an unknown filter with the same code as REST", async token =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                using (WebSocketTestClient client = await WebSocketTestClient.ConnectAsync(fx.RestPort, fx.Admin.Session, null).ConfigureAwait(false))
                {
                    CommandReplyFrame listed = await CommandReplyFrame.CallAsync(client, "list_fleets", new Dictionary<string, object> { ["query"] = new Dictionary<string, object> { [_Bogus] = 1 } }).ConfigureAwait(false);
                    AssertEqual("command.error", listed.Type, "list_fleets refuses it");
                    AssertEqual(_Code, listed.Data!["code"]!.GetValue<string>(), "data.code");
                    AssertEqual(_Bogus, listed.Data!["filter"]!.GetValue<string>(), "data.filter");
                    CommandReplyFrame any = await CommandReplyFrame.CallAsync(client, "enumerate", new Dictionary<string, object> { ["entityType"] = "vessels", ["query"] = new Dictionary<string, object> { ["status"] = "Active" } }).ConfigureAwait(false);
                    AssertEqual("command.error", any.Type, "enumerate refuses it");
                    AssertEqual(_Code, any.Data!["code"]!.GetValue<string>(), "data.code of enumerate");
                    CommandReplyFrame read = await CommandReplyFrame.CallAsync(client, "list_vessels", new Dictionary<string, object> { ["query"] = new Dictionary<string, object> { ["fleetId"] = "flt_none", ["maxResults"] = 1 } }).ConfigureAwait(false);
                    AssertEqual("command.result", read.Type, "a declared filter is read: " + read.Error);
                }
            }));

            cases.Add(Case("a_value_a_filter_cannot_have_is_refused", "A status the records do not have and a date that is none are refused on REST, the WebSocket and MCP, and the message names the values", async token =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                foreach (ListDeclaration list in ListFilterCatalog.Lists.Where(l => l.StatusType != null))
                {
                    if (list.GetRoute != null)
                    {
                        using HttpResponseMessage got = await fx.AuthClient.GetAsync(list.GetRoute + "?status=Runing", token).ConfigureAwait(false);
                        await RequireInvalidAsync(got, list.GetRoute, Enum.GetNames(list.StatusType!)[0], token).ConfigureAwait(false);
                    }

                    if (list.PostRoute != null)
                    {
                        using HttpResponseMessage posted = await fx.AuthClient.PostAsync(list.PostRoute, JsonHelper.ToJsonContent(new { Status = "Runing" }), token).ConfigureAwait(false);
                        await RequireInvalidAsync(posted, list.PostRoute, Enum.GetNames(list.StatusType!)[0], token).ConfigureAwait(false);
                    }
                }

                foreach (string bad in new[] { "createdAfter=yesterday", "createdBefore=2026-13-45", "order=newest" })
                {
                    using HttpResponseMessage got = await fx.AuthClient.GetAsync("/api/v1/fleets?" + bad, token).ConfigureAwait(false);
                    await RequireInvalidAsync(got, bad, "must be", token).ConfigureAwait(false);
                }

                using (HttpResponseMessage read = await fx.AuthClient.GetAsync("/api/v1/missions?status=pending&createdAfter=2026-01-01T00%3A00%3A00%2B01%3A00&order=CreatedAscending", token).ConfigureAwait(false))
                    AssertEqual(HttpStatusCode.OK, read.StatusCode, "values in any case, with a time zone, are read");

                using WebSocketTestClient client = await WebSocketTestClient.ConnectAsync(fx.RestPort, fx.Admin.Session, null).ConfigureAwait(false);
                CommandReplyFrame listed = await CommandReplyFrame.CallAsync(client, "list_missions", new Dictionary<string, object> { ["query"] = new Dictionary<string, object> { ["status"] = "Runing" } }).ConfigureAwait(false);
                AssertEqual("command.error", listed.Type, "list_missions refuses it");
                AssertContains("Pending", listed.Error!, "the message names the values");

                AssertNotNull(McpEnumerateFilters.CheckValues("mission", new EnumerateArgs { Status = "Runing" }), "MCP refuses the status");
                AssertNotNull(McpEnumerateFilters.CheckValues("fleets", new EnumerateArgs { CreatedAfter = "yesterday" }), "MCP refuses the date");
                AssertNull(McpEnumerateFilters.CheckValues("missions", new EnumerateArgs { Status = "pending", Order = "CreatedAscending" }), "MCP reads good ones");
            }));

            cases.Add(Case("search_reads_every_page", "A search finds a mission that is not on the first page, counts its matches, and takes wildcards as text, on REST, the WebSocket and MCP", async token =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                string mark = "Sextant 50%_" + Guid.NewGuid().ToString("N").Substring(0, 8);
                List<string> found = new List<string>();
                foreach (string title in new[] { "Polish the " + mark, "Sell the " + mark, "Other one", "Other two", "Other three" })
                {
                    using HttpResponseMessage made = await fx.AuthClient.PostAsync("/api/v1/missions", JsonHelper.ToJsonContent(new { Title = title }), token).ConfigureAwait(false);
                    AssertEqual(HttpStatusCode.Created, made.StatusCode, await made.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                }

                string wanted = Uri.EscapeDataString(mark.ToUpperInvariant());
                foreach (string route in new[] { "/api/v1/missions", "/api/v1/missions/summaries" })
                {
                    found.Clear();
                    for (int page = 1; page <= 2; page++)
                    {
                        using HttpResponseMessage got = await fx.AuthClient.GetAsync(route + "?maxResults=1&skip=" + (page - 1) + "&search=" + wanted, token).ConfigureAwait(false);
                        EnumerationResult<Mission> read = await JsonHelper.DeserializeAsync<EnumerationResult<Mission>>(got).ConfigureAwait(false);
                        AssertEqual(2L, read.TotalRecords, route + " counts the matches: " + await got.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                        found.AddRange(read.Objects.Select(m => m.Title));
                    }

                    AssertEqual("Polish the " + mark + "|Sell the " + mark, String.Join("|", found.OrderBy(t => t, StringComparer.Ordinal)), route);
                }

                using (HttpResponseMessage none = await fx.AuthClient.GetAsync("/api/v1/missions?search=" + Uri.EscapeDataString("Sextant%" + mark.Substring(12)), token).ConfigureAwait(false))
                    AssertEqual(0L, (await JsonHelper.DeserializeAsync<EnumerationResult<Mission>>(none).ConfigureAwait(false)).TotalRecords, "a percent sign is text");

                // The other lists with a search box read it as well.
                foreach (string route in new[] { "/api/v1/voyages", "/api/v1/docks", "/api/v1/events", "/api/v1/merge-queue" })
                {
                    using HttpResponseMessage got = await fx.AuthClient.GetAsync(route + "?search=" + Uri.EscapeDataString(mark + "-none"), token).ConfigureAwait(false);
                    string body = await got.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                    AssertEqual(HttpStatusCode.OK, got.StatusCode, route + ": " + body);
                    AssertEqual(0L, JsonNode.Parse(body)!["TotalRecords"]!.GetValue<long>(), route + " has no such row");
                }

                Dictionary<string, object> query = new Dictionary<string, object> { ["search"] = mark, ["maxResults"] = 1 };
                using (WebSocketTestClient client = await WebSocketTestClient.ConnectAsync(fx.RestPort, fx.Admin.Session, null).ConfigureAwait(false))
                {
                    CommandReplyFrame listed = await CommandReplyFrame.CallAsync(client, "list_missions", new Dictionary<string, object> { ["query"] = query }).ConfigureAwait(false);
                    AssertEqual("command.result", listed.Type, "list_missions: " + listed.Error);
                    AssertContains("\"totalRecords\":2", listed.Data!.ToJsonString(), "the WebSocket counts the matches");
                }

                using HttpClient mcp = new HttpClient { BaseAddress = fx.McpClient.BaseAddress };
                mcp.DefaultRequestHeaders.Add("Authorization", "Bearer " + fx.AdminToken);
                string told = ToolText(await McpTestCalls.CallToolAsync(mcp, "enumerate", new { entityType = "missions", search = mark, maxResults = 1 }).ConfigureAwait(false));
                AssertEqual(2L, (JsonNode.Parse(told)!["TotalRecords"] ?? JsonNode.Parse(told)!["totalRecords"])!.GetValue<long>(), "MCP counts the matches: " + told);
            }));

            cases.Add(Case("mistakes_say_what_to_do", "A wrong address, method, credential or command is answered with what to send instead", async token =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                await RequireTextAsync(fx.AuthClient, HttpMethod.Get, "/api/v1/employees", HttpStatusCode.NotFound, "POST /api/v1/employees/enumerate", token).ConfigureAwait(false);
                await RequireTextAsync(fx.AuthClient, HttpMethod.Get, "/api/v1/vessel", HttpStatusCode.NotFound, "/api/v1/vessels", token).ConfigureAwait(false);
                await RequireTextAsync(fx.AuthClient, HttpMethod.Delete, "/api/v1/vessels", HttpStatusCode.NotFound, "This address takes GET, POST", token).ConfigureAwait(false);
                using (HttpClient nobody = new HttpClient { BaseAddress = fx.AuthClient.BaseAddress })
                {
                    await RequireTextAsync(nobody, HttpMethod.Get, "/api/v1/fleets", HttpStatusCode.Unauthorized, "No credential was sent", token).ConfigureAwait(false);
                    nobody.DefaultRequestHeaders.Add("X-Token", "wrong");
                    await RequireTextAsync(nobody, HttpMethod.Get, "/api/v1/fleets", HttpStatusCode.Unauthorized, "mistyped, expired or revoked", token).ConfigureAwait(false);
                }

                using (HttpResponseMessage single = await fx.AuthClient.PostAsync("/api/v1/missions", JsonHelper.ToJsonContent(new { Title = "Alone", OwnedPaths = new[] { "src/" } }), token).ConfigureAwait(false))
                {
                    AssertEqual(HttpStatusCode.BadRequest, single.StatusCode, "a mission on its own has no owned paths");
                    AssertContains("POST /api/v1/voyages", await single.Content.ReadAsStringAsync(token).ConfigureAwait(false), "where they go");
                }

                using WebSocketTestClient client = await WebSocketTestClient.ConnectAsync(fx.RestPort, fx.Admin.Session, null).ConfigureAwait(false);
                AssertContains("Did you mean list_fleets?", (await CommandReplyFrame.CallAsync(client, "list_fleet", new Dictionary<string, object>()).ConfigureAwait(false)).Error!, "a near command");
            }));

            cases.Add(Case("check_reads_body_defaults", "The check counts null and default members as not sent, and refuses a member the query type does not have", async token =>
            {
                await Task.CompletedTask.ConfigureAwait(false);
                ListDeclaration fleets = ListFilterCatalog.Find("POST", "/api/v1/fleets/enumerate")!;
                System.Text.Json.JsonSerializerOptions options = Armada.Server.ArmadaServer.JsonOptions;
                AssertNull(ListFilterCheck.Find(fleets, "POST", new string[0], "{\"Order\":\"CreatedDescending\",\"Status\":null,\"MaxResults\":5}", options), "defaults and nulls");
                AssertNull(ListFilterCheck.Find(fleets, "POST", new string[] { "maxResults", "ORDER" }, "{}", options), "names match without case");
                UnknownFilterNotice? member = ListFilterCheck.Find(fleets, "POST", new string[0], "{\"VesselId\":\"vsl_x\"}", options);
                AssertNotNull(member, "a member the list does not read");
                AssertEqual("body", member!.Carrier, "carrier");
                AssertNotNull(ListFilterCheck.Find(fleets, "POST", new string[0], "{\"bogus\":false}", options), "a member the type does not have, whatever its value");
                ListDeclaration conversations = ListFilterCatalog.Find("POST", "/api/v1/conversations/enumerate")!;
                AssertNotNull(ListFilterCheck.Find(conversations, "POST", new string[] { "maxResults" }, null, options), "a list that reads no querystring refuses paging there");
                AssertEqual(ListFilterCarrierEnum.Query, ListFilter.Parse("type=eventType").Carrier, "an alias is read from the querystring");
            }));

            return new TestSuiteDescriptor(SuiteId, "Declared list filters", cases);
        }

        #endregion

        #region Private-Methods

        private TestCaseDescriptor Case(string name, string description, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, name, description, body);
        }

        private static async Task RequireInvalidAsync(HttpResponseMessage response, string label, string names, CancellationToken token)
        {
            string body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.BadRequest, response.StatusCode, label + ": " + Short(body));
            AssertContains(InvalidFilterNotice.InvalidFilterCode, body, label);
            AssertContains(names, body, label);
        }

        private static async Task RequireTextAsync(HttpClient client, HttpMethod method, string path, HttpStatusCode status, string text, CancellationToken token)
        {
            using HttpRequestMessage request = new HttpRequestMessage(method, path);
            using HttpResponseMessage response = await client.SendAsync(request, token).ConfigureAwait(false);
            AssertEqual(status, response.StatusCode, method + " " + path);
            AssertContains(text, await response.Content.ReadAsStringAsync(token).ConfigureAwait(false), method + " " + path);
        }

        private static string Fill(string template)
        {
            return String.Join("/", template.Split('/').Select(s => s.StartsWith("{", StringComparison.Ordinal) ? "x_none" : s));
        }

        private static async Task RequireRefusalAsync(HttpResponseMessage response, string label, List<string> declared, List<string> problems, CancellationToken token)
        {
            string text = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            if (response.StatusCode != HttpStatusCode.BadRequest)
            {
                problems.Add(label + ": " + (int)response.StatusCode + " " + Short(text));
                return;
            }

            JsonObject? data = (JsonNode.Parse(text) as JsonObject)?["Data"] as JsonObject;
            string code = data?["Code"]?.GetValue<string>() ?? "";
            if (code != _Code)
            {
                problems.Add(label + ": code " + code + " " + Short(text));
                return;
            }

            List<string> named = (data!["Declared"] as JsonArray ?? new JsonArray()).Select(n => n!.GetValue<string>()).ToList();
            if (!named.SequenceEqual(declared)) problems.Add(label + ": declared " + String.Join(",", named) + " expected " + String.Join(",", declared));
        }

        private static string Short(string text)
        {
            return text.Length > 200 ? text.Substring(0, 200) : text;
        }

        private static string ToolText(string rpc)
        {
            return JsonHelper.Deserialize<E2eMcpToolEnvelope>(rpc).Result?.Content.FirstOrDefault()?.Text ?? rpc;
        }

        #endregion
    }
}
