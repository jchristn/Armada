namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Net.WebSockets;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.ApiSurface;
    using Armada.Core.Models;
    using Armada.Server.WebSocket;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// How a WebSocket command becomes a request: what fills the route, how refusals come back, what the Admiral records,
    /// when a socket loses its credential, and the contract header on REST and on the handshake.
    /// </summary>
    public sealed class WebSocketCommandsSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.WebSocketCommands";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("arguments_fill_the_route", "id, path, query and data fill the path, the query string and the body", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                using (WebSocketTestClient client = await AdminAsync(fx).ConfigureAwait(false))
                {
                    string name = "ws args " + Guid.NewGuid().ToString("N").Substring(0, 8);
                    CommandReplyFrame created = await CallAsync(client, "create_fleet", Fields("data", new { name = name })).ConfigureAwait(false);
                    AssertEqual("command.result", created.Type, created.Error);
                    AssertEqual("create_fleet", created.Action, "the reply names the command");
                    string id = created.Data!["id"]!.GetValue<string>();
                    AssertEqual(name, created.Data["name"]!.GetValue<string>(), "data is the body, and the reply is camelCase");

                    CommandReplyFrame byPath = await CallAsync(client, "get_fleet", Fields("path", new { id = id })).ConfigureAwait(false);
                    AssertEqual("command.result", byPath.Type, "path fills the first parameter by name: " + byPath.Error);

                    CommandReplyFrame listed = await CallAsync(client, "list_fleets", Fields("query", new { maxResults = 1 })).ConfigureAwait(false);
                    AssertEqual(1, listed.Data!["maxResults"]!.GetValue<int>(), "query is the body of a list route");
                    CommandReplyFrame any = await CallAsync(client, "enumerate", Fields("entityType", "FLEET", "query", new { maxResults = 1 })).ConfigureAwait(false);
                    AssertEqual(1, any.Data!["maxResults"]!.GetValue<int>(), "enumerate reaches the list route: " + any.Error);

                    string environment = "ws-ws-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                    CommandReplyFrame template = await CallAsync(client, "get_prompt_template", Fields("id", "no/such template?" + environment)).ConfigureAwait(false);
                    AssertEqual("command.error", template.Type, "a name with reserved characters stays one path segment");
                    AssertEqual(404, template.StatusCode, "and finds nothing");

                    CommandReplyFrame deleted = await CallAsync(client, "delete_fleet", Fields("id", id)).ConfigureAwait(false);
                    AssertEqual("command.result", deleted.Type, deleted.Error);
                }
            }));

            cases.Add(CaseAsync("bad_arguments_are_refused", "A message that does not fill the route is refused and calls nothing", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                using (WebSocketTestClient client = await AdminAsync(fx).ConfigureAwait(false))
                {
                    await RefusedAsync(client, "get_fleet", Fields(), "id is required").ConfigureAwait(false);
                    await RefusedAsync(client, "get_fleet", Fields("id", ".."), "not valid").ConfigureAwait(false);
                    await RefusedAsync(client, "get_fleet", Fields("id", "flt_x", "path", new { name = "y" }), "not a parameter").ConfigureAwait(false);
                    await RefusedAsync(client, "stop_harbor_job", Fields("id", "hbr_x"), "path.jobId is required").ConfigureAwait(false);
                    await RefusedAsync(client, "enumerate", Fields("entityType", "nothing"), "Valid types").ConfigureAwait(false);
                    await RefusedAsync(client, "list_fleets", Fields("query", "text"), "").ConfigureAwait(false);
                }
            }));

            cases.Add(CaseAsync("refusals_carry_the_rest_reply", "A refusal carries the REST category, status, message and data code", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                using (WebSocketTestClient client = await WebSocketTestClient.ConnectAsync(fx.RestPort, fx.Admin.Session, null).ConfigureAwait(false))
                {
                    E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, "wsdup").ConfigureAwait(false);
                    string email = "dup-" + Guid.NewGuid().ToString("N") + "@example.com";
                    object body = new { TenantId = user.TenantId, Email = email, PasswordSha256 = new string('a', 64) };
                    CommandReplyFrame first = await CallAsync(client, "create_user", Fields("data", body, "elevation", fx.Admin.Elevation)).ConfigureAwait(false);
                    AssertEqual("command.result", first.Type, first.Error);
                    CommandReplyFrame second = await CallAsync(client, "create_user", Fields("data", body, "elevation", fx.Admin.Elevation)).ConfigureAwait(false);
                    AssertEqual("command.error", second.Type, "a duplicate is refused");
                    AssertEqual("Conflict", second.Code, "category");
                    AssertEqual(409, second.StatusCode, "status");
                    AssertEqual("DuplicateEntity", second.Data!["code"]!.GetValue<string>(), "data.code names the refusal");
                }
            }));

            cases.Add(CaseAsync("history_records_the_client", "A command is recorded like a request, with the address of the socket's client, and no token is", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, "wshist").ConfigureAwait(false);
                using (WebSocketTestClient client = await WebSocketTestClient.ConnectAsync(fx.RestPort, user.BearerToken).ConfigureAwait(false))
                {
                    CommandReplyFrame reply = await CallAsync(client, "list_fleets", Fields()).ConfigureAwait(false);
                    AssertEqual("command.result", reply.Type, reply.Error);
                }

                RequestHistoryRecord record = await HistoryAsync(fx, user, "/api/v1/fleets/enumerate").ConfigureAwait(false);
                AssertEqual("127.0.0.1", record.Entry.ClientIp, "address of the socket's client");
                AssertFalse((record.Detail?.RequestHeadersJson ?? "").Contains(WebSocketCommandOrigin.HeaderName, StringComparison.Ordinal), "the internal header is not recorded");

                // The token of the handshake address never reaches the history.
                EnumerationResult<RequestHistoryEntry> page = await fx.Server.Components.Database.RequestHistory.EnumerateAsync(new RequestHistoryQuery { MaxResults = 1000 }).ConfigureAwait(false);
                foreach (RequestHistoryEntry entry in page.Objects)
                {
                    RequestHistoryRecord? full = await fx.Server.Components.Database.RequestHistory.ReadAsync(entry.Id).ConfigureAwait(false);
                    AssertFalse((JsonHelper.Serialize(full!)).Contains(user.BearerToken, StringComparison.Ordinal), "a recorded request holds the token");
                }
            }));

            cases.Add(CaseAsync("origin_header_cannot_be_forged", "Only the dispatcher's mark sets the client address", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser forger = await E2ETenantUser.CreateAsync(fx.AuthClient, "wsforge").ConfigureAwait(false);
                await GetAsync(fx, forger, WebSocketCommandOrigin.HeaderName, new string('A', 64) + ";203.0.113.7").ConfigureAwait(false);
                AssertEqual("127.0.0.1", (await HistoryAsync(fx, forger, "/api/v1/whoami").ConfigureAwait(false)).Entry.ClientIp, "a forged mark is ignored");

                E2ETenantUser marked = await E2ETenantUser.CreateAsync(fx.AuthClient, "wsmark").ConfigureAwait(false);
                await GetAsync(fx, marked, WebSocketCommandOrigin.HeaderName, fx.Server.Components.SocketCommandOrigin.ValueFor("203.0.113.7")).ConfigureAwait(false);
                AssertEqual("203.0.113.7", (await HistoryAsync(fx, marked, "/api/v1/whoami").ConfigureAwait(false)).Entry.ClientIp, "the dispatcher's mark carries the address");
            }));

            cases.Add(CaseAsync("revoked_credential_closes_the_socket", "A revoked credential closes the socket on its next command, and an idle one in the sweep", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, "wsrevoke").ConfigureAwait(false);
                using (WebSocketTestClient busy = await WebSocketTestClient.ConnectAsync(fx.RestPort, user.BearerToken).ConfigureAwait(false))
                using (WebSocketTestClient idle = await WebSocketTestClient.ConnectAsync(fx.RestPort, user.BearerToken).ConfigureAwait(false))
                {
                    AssertEqual("command.result", (await CallAsync(busy, "list_fleets", Fields()).ConfigureAwait(false)).Type, "the socket works");
                    Credential credential = (await fx.Server.Components.Database.Credentials.ReadByBearerTokenAsync(user.BearerToken).ConfigureAwait(false))!;
                    using (HttpResponseMessage deleted = await fx.AuthClient.DeleteAsync("/api/v1/credentials/" + credential.Id).ConfigureAwait(false))
                        AssertTrue(deleted.IsSuccessStatusCode, "the credential is revoked: " + deleted.StatusCode);

                    await busy.SendAsync(new { route = "command", action = "list_fleets", requestId = "after" }).ConfigureAwait(false);
                    await ClosedAsync(busy, "the socket that sends").ConfigureAwait(false);
                    AssertFalse(busy.Received().Any(m => m.Contains("\"after\"", StringComparison.Ordinal)), "the command did not run");

                    await fx.Server.Components.WebSocketHub.SweepCredentialsAsync().ConfigureAwait(false);
                    await ClosedAsync(idle, "the socket that only listens").ConfigureAwait(false);
                }
            }));

            cases.Add(CaseAsync("lost_role_closes_the_socket", "A socket closes when its user loses a role, and stays when the user gains one", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser user = await E2ETenantUser.CreateAsync(fx.AuthClient, "wsrole", false).ConfigureAwait(false);
                using (WebSocketTestClient client = await WebSocketTestClient.ConnectAsync(fx.RestPort, user.BearerToken).ConfigureAwait(false))
                {
                    await SetTenantAdminAsync(fx, user, true).ConfigureAwait(false);
                    AssertEqual("command.result", (await CallAsync(client, "list_users", Fields()).ConfigureAwait(false)).Type, "the new role works at once");
                    await SetTenantAdminAsync(fx, user, false).ConfigureAwait(false);
                    await client.SendAsync(new { route = "subscribe" }).ConfigureAwait(false);
                    await ClosedAsync(client, "the socket of a user who lost a role").ConfigureAwait(false);
                }
            }));

            cases.Add(Case("credential_policy", "Expiry, another identity and a lost role close a socket; agent tokens never open one", () =>
            {
                AuthContext admin = Session("ten_1", true, true);
                AssertFalse(WebSocketCredentialPolicy.MustClose(admin, Session("ten_1", true, true)), "unchanged");
                AssertTrue(WebSocketCredentialPolicy.MustClose(admin, new AuthContext()), "expired");
                AssertTrue(WebSocketCredentialPolicy.MustClose(admin, Session("ten_2", true, true)), "another tenant");
                AssertTrue(WebSocketCredentialPolicy.MustClose(admin, Session("ten_1", false, true)), "no longer global admin");
                AuthContext mission = Session("ten_1", false, false);
                mission.MissionId = "msn_1";
                mission.RunTokenId = "rtk_1";
                AssertFalse(WebSocketCredentialPolicy.MayConnect(mission), "a mission token");
                AuthContext thread = Session("ten_1", false, false);
                thread.ConversationId = "ath_1";
                thread.RunTokenId = "rtk_2";
                AssertFalse(WebSocketCredentialPolicy.MayConnect(thread), "a thread token");
                AssertTrue(WebSocketCredentialPolicy.MayRunWithoutRoute(admin), "an administrator's session");
                AssertFalse(WebSocketCredentialPolicy.MayRunWithoutRoute(AuthContext.Authenticated("ten_1", "usr_1", true, true, "Bearer")), "a credential is no session");
                AssertFalse(WebSocketCredentialPolicy.MayRunWithoutRoute(Session("ten_1", false, true)), "a tenant administrator");
            }));

            cases.Add(CaseAsync("contract_header_on_rest", "REST refuses another contract major and names the side to update", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                foreach (string served in new[] { "", Constants.ContractVersion, "2.99", "2" })
                {
                    using (HttpResponseMessage response = await WithContractAsync(fx, "/api/v1/whoami", served).ConfigureAwait(false))
                    {
                        AssertEqual(HttpStatusCode.OK, response.StatusCode, "contract '" + served + "' is served");
                        AssertEqual(Constants.ContractVersion, response.Headers.GetValues(Constants.ContractHeader).Single(), "every reply names the Admiral's contract");
                    }
                }

                foreach (string path in new[] { "/api/v1/whoami", "/api/v1/status/health", "/api/v1/no-such-route" })
                {
                    await AssertRefusedContractAsync(fx, path, "1.8", ContractMismatchNotice.UpdateClient).ConfigureAwait(false);
                    await AssertRefusedContractAsync(fx, path, "3.0", ContractMismatchNotice.UpdateAdmiral).ConfigureAwait(false);
                    await AssertRefusedContractAsync(fx, path, "latest", ContractMismatchNotice.UpdateClient).ConfigureAwait(false);
                }
            }));

            cases.Add(CaseAsync("contract_header_on_the_handshake", "The WebSocket handshake refuses another contract major", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                using (WebSocketTestClient same = await WebSocketTestClient.ConnectAsync(fx.RestPort, fx.AdminToken, new Dictionary<string, string> { [Constants.ContractHeader] = Constants.ContractVersion }).ConfigureAwait(false))
                    AssertEqual(WebSocketState.Open, same.Socket.State, "the same major opens");

                using (ClientWebSocket other = new ClientWebSocket())
                {
                    other.Options.CollectHttpResponseDetails = true;
                    other.Options.SetRequestHeader(Constants.ContractHeader, "1.8");
                    other.Options.SetRequestHeader("Authorization", "Bearer " + fx.AdminToken);
                    await AssertThrowsAsync<WebSocketException>(() => other.ConnectAsync(new Uri("ws://127.0.0.1:" + fx.RestPort + "/ws"), CancellationToken.None)).ConfigureAwait(false);
                    AssertEqual(422, (int)other.HttpStatusCode, "refused before the handshake");
                }
            }));

            cases.Add(CaseAsync("hop_cost_advisory", "Advisory: what a command costs beside the same REST call", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                const int rounds = 200;
                using (ClientWebSocket socket = await E2EServerFixture.ConnectAuthenticatedWebSocketAsync(fx.RestPort).ConfigureAwait(false))
                {
                    List<double> rest = new List<double>();
                    List<double> command = new List<double>();
                    byte[] buffer = new byte[65536];
                    for (int i = 0; i < rounds + 20; i++)
                    {
                        long started = Stopwatch.GetTimestamp();
                        using (HttpResponseMessage response = await fx.AuthClient.GetAsync("/api/v1/whoami").ConfigureAwait(false))
                            await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                        double restMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;

                        started = Stopwatch.GetTimestamp();
                        await socket.SendAsync(System.Text.Encoding.UTF8.GetBytes("{\"route\":\"command\",\"action\":\"whoami\"}"), WebSocketMessageType.Text, true, CancellationToken.None).ConfigureAwait(false);
                        bool answered = false;
                        while (!answered)
                        {
                            WebSocketReceiveResult received = await socket.ReceiveAsync(buffer, CancellationToken.None).ConfigureAwait(false);
                            answered = received.EndOfMessage && System.Text.Encoding.UTF8.GetString(buffer, 0, received.Count).Contains("\"command.result\"", StringComparison.Ordinal);
                        }

                        double commandMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                        if (i < 20) continue;
                        rest.Add(restMs);
                        command.Add(commandMs);
                    }

                    // Advisory: the numbers are printed, never judged, because the machine is shared.
                    Console.WriteLine("whoami, " + rounds + " rounds: REST p50 " + At(rest, 0.5) + " ms, p95 " + At(rest, 0.95) + " ms; command p50 " + At(command, 0.5) + " ms, p95 " + At(command, 0.95) + " ms");
                }
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "WebSocket commands", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static AuthContext Session(string tenantId, bool isAdmin, bool isTenantAdmin)
        {
            AuthContext caller = AuthContext.Authenticated(tenantId, "usr_1", isAdmin, isTenantAdmin, "Session");
            caller.CredentialKind = Armada.Core.Enums.CredentialKindEnum.Session;
            return caller;
        }

        private static Task<WebSocketTestClient> AdminAsync(E2EServerFixture fx)
        {
            return WebSocketTestClient.ConnectAsync(fx.RestPort, null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + fx.AdminToken });
        }

        private static Task<CommandReplyFrame> CallAsync(WebSocketTestClient client, string action, Dictionary<string, object> fields)
        {
            return CommandReplyFrame.CallAsync(client, action, fields);
        }

        private static Dictionary<string, object> Fields(params object[] namesAndValues)
        {
            Dictionary<string, object> fields = new Dictionary<string, object>();
            for (int i = 0; i < namesAndValues.Length; i += 2) fields[(string)namesAndValues[i]] = namesAndValues[i + 1];
            return fields;
        }

        private static async Task RefusedAsync(WebSocketTestClient client, string action, Dictionary<string, object> fields, string expected)
        {
            fields["requestId"] = "ignored";
            int before = client.Received().Count;
            await client.SendAsync(new Dictionary<string, object>(fields) { ["route"] = "command", ["action"] = action }).ConfigureAwait(false);
            string? reply = await client.WaitForAfterAsync(before, E2eWebSocketFrame.IsCommandReply).ConfigureAwait(false);
            AssertNotNull(reply, action + " is answered");
            CommandReplyFrame frame = JsonHelper.Deserialize<CommandReplyFrame>(reply!);
            AssertEqual("command.error", frame.Type, action + " is refused: " + reply);
            AssertEqual("InvalidArgument", frame.Code, action + ": " + reply);
            AssertNull(frame.StatusCode, "no route was called");
            AssertContains(expected, frame.Error ?? "", action);
        }

        private static async Task<RequestHistoryRecord> HistoryAsync(E2EServerFixture fx, E2ETenantUser user, string route)
        {
            // Capture runs after the reply is sent.
            RequestHistoryQuery query = new RequestHistoryQuery { UserId = user.UserId, MaxResults = 100 };
            for (int i = 0; i < 100; i++)
            {
                EnumerationResult<RequestHistoryEntry> page = await fx.Server.Components.Database.RequestHistory.EnumerateAsync(query).ConfigureAwait(false);
                RequestHistoryEntry? entry = page.Objects.FirstOrDefault(e => String.Equals(e.Route, route, StringComparison.OrdinalIgnoreCase));
                if (entry != null) return (await fx.Server.Components.Database.RequestHistory.ReadAsync(entry.Id).ConfigureAwait(false))!;
                await Task.Delay(100).ConfigureAwait(false);
            }

            throw new AssertionException("No request to " + route + " was recorded for " + user.UserId + ".");
        }

        private static async Task GetAsync(E2EServerFixture fx, E2ETenantUser user, string header, string value)
        {
            using (HttpClient client = user.CreateClient(fx.BaseUrl))
            {
                client.DefaultRequestHeaders.TryAddWithoutValidation(header, value);
                using (HttpResponseMessage response = await client.GetAsync("/api/v1/whoami").ConfigureAwait(false))
                    AssertEqual(HttpStatusCode.OK, response.StatusCode, "the request is served");
            }
        }

        private static async Task ClosedAsync(WebSocketTestClient client, string which)
        {
            for (int i = 0; i < 100 && client.Socket.State == WebSocketState.Open; i++) await Task.Delay(100).ConfigureAwait(false);
            AssertFalse(client.Socket.State == WebSocketState.Open, which + " is closed");
            AssertEqual(WebSocketCloseStatus.PolicyViolation, client.Socket.CloseStatus, which + " gets the reason");
        }

        private static async Task SetTenantAdminAsync(E2EServerFixture fx, E2ETenantUser user, bool isTenantAdmin)
        {
            UserMaster stored = (await fx.Server.Components.Database.Users.ReadByIdAsync(user.UserId).ConfigureAwait(false))!;
            stored.IsTenantAdmin = isTenantAdmin;
            await fx.Server.Components.Database.Users.UpdateAsync(stored).ConfigureAwait(false);
        }

        private static async Task<HttpResponseMessage> WithContractAsync(E2EServerFixture fx, string path, string contract)
        {
            using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, fx.BaseUrl + path))
            {
                request.Headers.Add("Authorization", "Bearer " + fx.AdminToken);
                if (contract.Length > 0) request.Headers.Add(Constants.ContractHeader, contract);
                return await fx.UnauthClient.SendAsync(request).ConfigureAwait(false);
            }
        }

        private static async Task AssertRefusedContractAsync(E2EServerFixture fx, string path, string contract, string update)
        {
            using (HttpResponseMessage response = await WithContractAsync(fx, path, contract).ConfigureAwait(false))
            {
                AssertEqual(422, (int)response.StatusCode, path + " with contract " + contract);
                Armada.Client.Models.ApiErrorBody error = JsonHelper.Deserialize<Armada.Client.Models.ApiErrorBody>(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                AssertEqual("UnprocessableEntity", error.Error, "category");
                AssertEqual(ContractMismatchNotice.MismatchCode, error.Data!.Code, "code");
                AssertEqual(Constants.ContractVersion, error.Data.AdmiralContract, "the Admiral's contract");
                AssertContains("Update the " + (update == ContractMismatchNotice.UpdateClient ? "client" : "Admiral"), error.Message ?? "", "the side to update");
            }
        }

        private static string At(List<double> values, double share)
        {
            List<double> sorted = values.OrderBy(v => v).ToList();
            return sorted[(int)Math.Min(sorted.Count - 1, sorted.Count * share)].ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { TestTags.Positive });
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Action body)
        {
            return CaseAsync(caseId, displayName, () =>
            {
                body();
                return Task.CompletedTask;
            });
        }

        #endregion
    }
}
