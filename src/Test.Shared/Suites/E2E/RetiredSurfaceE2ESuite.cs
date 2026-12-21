namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Net.WebSockets;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Every name removed in 2.0 answers with its notice and does nothing else (AG-1.35). E2E.ApiContract checks the shape
    /// of the REST and WebSocket answers; this suite calls each removed name on a server that has something to change.
    /// </summary>
    public sealed class RetiredSurfaceE2ESuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.RetiredSurface";

        private const string Body = "{\"Name\":\"Worker\",\"Description\":\"changed by a removed name\",\"Active\":false}";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("routes", "Each removed route answers its notice and changes no employee", RoutesAsync),
                Case("socket_commands", "Each removed WebSocket command answers its notice and changes no employee", SocketCommandsAsync),
                Case("tools", "Each removed tool is gone from MCP, and calling it answers its notice and changes no employee", ToolsAsync),
                Case("tool_arguments", "Each removed tool argument answers its notice before the tool runs", ToolArgumentsAsync),
                Case("page_numbers_rest", "pageNumber, pageSize and threadId, in a query or a body, answer the notice and change nothing", PageNumbersRestAsync),
                Case("page_numbers_tools", "Every list tool answers the notice for pageNumber and pageSize", PageNumbersToolsAsync),
                Case("page_numbers_socket", "A WebSocket list with a page number or a page size answers code Removed", PageNumbersSocketAsync),
                Case("old_harbor", "A 1.x Harbor is told to install 2.0, not to get another key; a 2.x Harbor with a person's key is told about the key", OldHarborAsync),
                Case("command_line", "Each removed command and option matches its own entry and names its replacement", fx => CommandLineAsync())
            };
            return new TestSuiteDescriptor(SuiteId, "Removed names answer with their notice", cases);
        }

        private static async Task RoutesAsync(E2EServerFixture fx)
        {
            string before = await EmployeesAsync(fx).ConfigureAwait(false);
            foreach (string route in RetiredSurface.Routes())
            {
                string[] parts = route.Split(' ');
                string path = parts[1].Replace("{name}", "Worker", StringComparison.Ordinal).Replace("{persona}", "Worker", StringComparison.Ordinal).Replace("{id}", "x_1", StringComparison.Ordinal);
                using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(parts[0]), path);
                if (parts[0] != "GET") request.Content = new StringContent(Body, Encoding.UTF8, "application/json");
                using HttpResponseMessage response = await fx.AuthClient.SendAsync(request).ConfigureAwait(false);
                string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                AssertEqual(410, (int)response.StatusCode, route + ": " + body);
                // A replacement that starts with "nothing: " is told as "Nothing replaces it: ".
                AssertContains(RetiredSurface.Find(RetiredSurfaceKindEnum.Route, route)!.Replacement.Replace("nothing: ", "Nothing replaces it: ", StringComparison.Ordinal), body, route);
            }

            AssertEqual(before, await EmployeesAsync(fx).ConfigureAwait(false), "no employee changed");
        }

        private static async Task SocketCommandsAsync(E2EServerFixture fx)
        {
            string before = await EmployeesAsync(fx).ConfigureAwait(false);
            using ArmadaSocket socket = new ArmadaSocket(new ArmadaSocketOptions(fx.BaseUrl, () => fx.AdminToken));
            TaskCompletionSource ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            socket.MessageReceived += (sender, message) => { if (message.Type == ArmadaEventTypes.StatusSnapshot) ready.TrySetResult(); };
            socket.Start();
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(15)).ConfigureAwait(false);
            foreach (string action in RetiredSurface.Names(RetiredSurfaceKindEnum.WebSocketCommand))
            {
                string? answer = null;
                try
                {
                    await socket.CommandAsync<Employee>(action, new ArmadaSocketCommand("Worker", new { Name = "Worker", Active = false })).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not TimeoutException)
                {
                    answer = ex.Message;
                }

                AssertContains(RetiredSurface.Find(RetiredSurfaceKindEnum.WebSocketCommand, action)!.Replacement, answer ?? "it was accepted", action);
            }

            AssertEqual(before, await EmployeesAsync(fx).ConfigureAwait(false), "no employee changed");
        }

        private static async Task ToolsAsync(E2EServerFixture fx)
        {
            string before = await EmployeesAsync(fx).ConfigureAwait(false);
            ApiSurfaceDocument live = ApiSurfaceBuilder.Build(fx.Server);
            foreach (string tool in RetiredSurface.Tools())
            {
                AssertFalse(live.Mcp.Any(t => t.Name == tool), tool + " is registered");
                string answer = await McpTestCalls.CallToolAsync(fx.McpClient, tool, new { name = "Worker", active = false }).ConfigureAwait(false);
                RetiredSurfaceEntry entry = RetiredSurface.Find(RetiredSurfaceKindEnum.Tool, tool)!;
                AssertContains("\"isError\":true", answer, tool);
                AssertContains("was removed in " + entry.RetiredIn, answer, tool);
                AssertContains(entry.Replacement, answer, tool);
            }

            string unknown = await McpTestCalls.CallToolAsync(fx.McpClient, "no_such_tool", new { }).ConfigureAwait(false);
            AssertContains("-32602", unknown, "a name Armada never had");
            AssertFalse(unknown.Contains("was removed", StringComparison.Ordinal), unknown);

            AssertEqual(before, await EmployeesAsync(fx).ConfigureAwait(false), "no employee changed");
        }

        private static async Task ToolArgumentsAsync(E2EServerFixture fx)
        {
            ApiSurfaceDocument live = ApiSurfaceBuilder.Build(fx.Server);
            int called = 0;
            foreach (RetiredSurfaceEntry entry in RetiredSurface.Entries.Where(e => e.InEffect && e.Kind == RetiredSurfaceKindEnum.Field))
            {
                string[] parts = entry.Name.Split('.');
                ApiMcpTool? tool = parts.Length == 2 ? live.Mcp.FirstOrDefault(t => t.Name == parts[0]) : null;
                if (tool == null) continue;

                // The schema is checked first, so the required arguments have to be there.
                Dictionary<string, object> arguments = tool.Arguments.Where(a => a.Required).ToDictionary(a => a.Name, a => Sample(a.Type));
                arguments[parts[1]] = "Worker";
                string answer = await McpTestCalls.CallToolAsync(fx.McpClient, tool.Name, arguments).ConfigureAwait(false);
                AssertContains("was removed in " + entry.RetiredIn, answer, entry.Name);
                AssertContains(entry.Replacement, answer, entry.Name);
                called++;
            }

            AssertTrue(called > 10, "tool arguments on the removal list: " + called);
        }

        private static async Task PageNumbersRestAsync(E2EServerFixture fx)
        {
            string fleet = "paged by number " + Guid.NewGuid().ToString("N");
            foreach (string name in new[] { "pageNumber", "pageSize", "PageNumber", "PAGESIZE", "threadId" })
            {
                string replacement = RetiredSurface.FindArgument(name)!.Replacement;
                string member = "\"" + name + "\":1";
                List<HttpRequestMessage> requests = new List<HttpRequestMessage>
                {
                    new HttpRequestMessage(HttpMethod.Get, "/api/v1/fleets?order=CreatedAscending&" + name + "=1"),
                    new HttpRequestMessage(HttpMethod.Post, "/api/v1/fleets/enumerate?" + name + "=1") { Content = new StringContent("{}", Encoding.UTF8, "application/json") },
                    new HttpRequestMessage(HttpMethod.Post, "/api/v1/fleets/enumerate") { Content = new StringContent("{\"Order\":\"CreatedAscending\"," + member + "}", Encoding.UTF8, "application/json") },
                    new HttpRequestMessage(HttpMethod.Post, "/api/v1/fleets") { Content = new StringContent("{\"Name\":\"" + fleet + "\"," + member + "}", Encoding.UTF8, "application/json") }
                };
                foreach (HttpRequestMessage request in requests)
                {
                    string label = request.Method + " " + request.RequestUri + " " + name;
                    using HttpResponseMessage response = await fx.AuthClient.SendAsync(request).ConfigureAwait(false);
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    AssertEqual(400, (int)response.StatusCode, label + ": " + body);
                    AssertContains("\"StatusCode\":400", body, label);
                    Armada.Client.Models.ApiErrorBody error = JsonHelper.Deserialize<Armada.Client.Models.ApiErrorBody>(body);
                    AssertEqual("Removed", error.Error, label + " Error");
                    AssertEqual(replacement, error.Data!.Replacement, label + " Data.Replacement");
                    request.Dispose();
                }
            }

            using HttpResponseMessage fleets = await fx.AuthClient.GetAsync("/api/v1/fleets?maxResults=1000").ConfigureAwait(false);
            AssertFalse((await fleets.Content.ReadAsStringAsync().ConfigureAwait(false)).Contains(fleet, StringComparison.Ordinal), "no refused request created a fleet");

            // A member below the top is the request's own data, and the GitHub sync reads GitHub's own page.
            using HttpResponseMessage nested = await fx.AuthClient.PostAsync("/api/v1/fleets/enumerate", new StringContent("{\"MaxResults\":1,\"Note\":{\"PageSize\":1}}", Encoding.UTF8, "application/json")).ConfigureAwait(false);
            string nestedBody = await nested.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertFalse(nestedBody.Contains("was removed in", StringComparison.Ordinal), "a nested member is not a removed name: " + nestedBody);
            AssertContains("UnknownFilter", nestedBody, "the list names Note as a filter it does not take");
            using HttpResponseMessage sync = await fx.AuthClient.PostAsync("/api/v1/check-runs/sync/github-actions", new StringContent("{\"VesselId\":\"vsl_missing\",\"PageNumber\":2}", Encoding.UTF8, "application/json")).ConfigureAwait(false);
            string syncBody = await sync.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertFalse(syncBody.Contains("was removed in", StringComparison.Ordinal), "GitHub's page number: " + syncBody);
        }

        private static async Task PageNumbersToolsAsync(E2EServerFixture fx)
        {
            int lists = 0;
            foreach (ApiMcpTool tool in ApiSurfaceBuilder.Build(fx.Server).Mcp)
            {
                bool nested = tool.Name == "get_captain_selection_history";
                if (!nested && !tool.Arguments.Any(a => a.Name == "maxResults")) continue;
                lists++;
                foreach (string name in new[] { "pageNumber", "pageSize" })
                {
                    Dictionary<string, object> arguments = tool.Arguments.Where(a => a.Required).ToDictionary(a => a.Name, a => Sample(a.Type));
                    if (nested) arguments["query"] = new Dictionary<string, object> { [name] = 1 };
                    else arguments[name] = 1;

                    // Below the default rate limit of 100 calls a second, so no reply is a throttle message.
                    await Task.Delay(15).ConfigureAwait(false);
                    string answer = await McpTestCalls.CallToolAsync(fx.McpClient, tool.Name, arguments).ConfigureAwait(false);
                    AssertContains(name + " was removed in 2.0.0", answer, tool.Name);
                    AssertContains(RetiredSurface.FindArgument(name)!.Replacement, answer, tool.Name);
                }
            }

            AssertTrue(lists > 30, "list tools: " + lists);
        }

        private static async Task PageNumbersSocketAsync(E2EServerFixture fx)
        {
            using WebSocketTestClient client = await WebSocketTestClient.ConnectAsync(fx.RestPort, headers: new Dictionary<string, string> { ["Authorization"] = "Bearer " + fx.AdminToken }).ConfigureAwait(false);
            foreach (string name in new[] { "pageNumber", "pageSize" })
                foreach (string action in new[] { "enumerate", "list_fleets" })
                {
                    Dictionary<string, object> query = new Dictionary<string, object> { [name] = 1 };
                    int before = client.Received().Count;
                    await client.SendAsync(new { route = "command", action = action, entityType = "FLEET", query = query }).ConfigureAwait(false);
                    string answer = await client.WaitForAfterAsync(before, E2eWebSocketFrame.IsCommandReply).ConfigureAwait(false) ?? "no reply";
                    AssertContains("\"Removed\"", answer, action + " " + name);
                    AssertContains(RetiredSurface.FindArgument(name)!.Replacement, answer, action + " " + name);
                }
        }

        private static object Sample(string type)
        {
            if (type.StartsWith("array", StringComparison.Ordinal)) return Array.Empty<string>();
            if (type == "object") return new Dictionary<string, object>();
            if (type == "boolean") return true;
            if (type == "integer" || type == "number") return 1;
            return "x_1";
        }

        private static Task CommandLineAsync()
        {
            foreach (string name in RetiredSurface.Names(RetiredSurfaceKindEnum.CliCommand))
            {
                RetiredSurfaceEntry? match = RetiredSurface.MatchCommandLine(name.Split(' ').Append("Worker").ToList());
                AssertEqual(name, match?.Name, "armada " + name);
                AssertContains(match!.Replacement, RemovedNotice.FromEntry(match).ToMessage(), name);
            }

            return Task.CompletedTask;
        }

        private static async Task<string> EmployeesAsync(E2EServerFixture fx)
        {
            using ArmadaClient client = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = fx.AdminToken });
            EnumerationResult<Employee> all = (await client.Employees.EnumerateAsync(new EmployeeEnumerateRequest { MaxResults = 1000 }).ConfigureAwait(false))!;
            AssertTrue(all.Objects.Any(e => e.Name == "Software Engineer"), "the server has employees");
            return String.Join("\n", all.Objects.OrderBy(e => e.Id, StringComparer.Ordinal).Select(e => e.Id + " " + e.Name + " " + e.Status + " " + e.ChangeNumber));
        }

        private async Task OldHarborAsync(E2EServerFixture fx)
        {
            AssertContains("Install Armada Harbor 2.0.0 or later", await RefusalAsync(fx, "1.0").ConfigureAwait(false));
            AssertContains("This is not a Harbor token", await RefusalAsync(fx, HarborProtocol.Version).ConfigureAwait(false));
        }

        private static async Task<string> RefusalAsync(E2EServerFixture fx, string version)
        {
            using ClientWebSocket socket = new ClientWebSocket();
            socket.Options.SetRequestHeader("x-access-key", fx.AdminToken);
            await socket.ConnectAsync(new Uri("ws://127.0.0.1:" + fx.RestPort + "/v1.0/harbor/connect"), CancellationToken.None).ConfigureAwait(false);
            string handshake = HarborProtocol.Serialize(new HarborHandshake { HarborId = "hbr_old_version", Name = "old", ProtocolVersion = version });
            await socket.SendAsync(Encoding.UTF8.GetBytes(handshake), WebSocketMessageType.Text, true, CancellationToken.None).ConfigureAwait(false);
            byte[] buffer = new byte[65536];
            WebSocketReceiveResult read = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None).ConfigureAwait(false);
            HarborHandshakeAck ack = (HarborHandshakeAck)HarborProtocol.Deserialize(Encoding.UTF8.GetString(buffer, 0, read.Count));
            AssertFalse(ack.Accepted, "refused");
            return ack.Reason ?? "";
        }

        private TestCaseDescriptor Case(string id, string name, Func<E2EServerFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct => await body(await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false)).ConfigureAwait(false),
                tags: new List<string> { TestTags.EndToEnd, TestTags.Negative });
        }
    }
}
