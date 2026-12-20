namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Collections.Specialized;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Net.WebSockets;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Proxy.Services;
    using Armada.Server;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Traffic that comes through the Proxy is marked by the Admiral's relay, nobody else can claim or read the mark, and
    /// the Admiral refuses on it what the Proxy blocks, as a request and as a WebSocket command.
    /// </summary>
    public sealed class RelayedTrafficSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.RelayedTraffic";

        private static readonly string[][] _Blocked = new string[][]
        {
            new string[] { "POST", "/api/v1/server/stop" },
            new string[] { "POST", "/api/v1/server/restart" },
            new string[] { "POST", "/api/v1/server/rebuild" },
            new string[] { "POST", "/api/v1/server/rollback" },
            new string[] { "POST", "/api/v1/server/reset" },
            new string[] { "POST", "/api/v1/status/shutdown" },
            new string[] { "POST", "/api/v1/status/factory-reset" },
            new string[] { "POST", "/api/v1/restore" },
            new string[] { "PUT", "/api/v1/settings" },
            new string[] { "POST", "/api/v1/tenants" },
            new string[] { "PUT", "/api/v1/users/usr_1" },
            new string[] { "DELETE", "/api/v1/credentials/crd_1" },
            new string[] { "POST", "/api/v1/credentials/crd_1/reveal" },
            new string[] { "PUT", "/api/v1/credentials/crd_1/approvals" },
            new string[] { "POST", "/api/v1/credentials" },
            new string[] { "POST", "/api/v1/credentials/harbor" },
            new string[] { "POST", "/api/v1/users" },
            new string[] { "PUT", "/api/v1/account/password" },
            new string[] { "POST", "/api/v1/harbors/hbr_1/probe" },
            new string[] { "POST", "/api/v1/workspace/vessels/vsl_1/exec" },
            new string[] { "POST", "/api/v1/standing-approvals" }
        };

        private static readonly string[][] _Allowed = new string[][]
        {
            new string[] { "GET", "/api/v1/settings" },
            new string[] { "GET", "/api/v1/server/rebuild/status" },
            new string[] { "GET", "/api/v1/users" },
            new string[] { "POST", "/api/v1/authenticate" },
            new string[] { "POST", "/api/v1/tenants/lookup" },
            new string[] { "GET", "/api/v1/employees" },
            new string[] { "POST", "/api/v1/employees" },
            new string[] { "POST", "/api/v1/employees/enumerate" },
            new string[] { "GET", "/api/v1/employees/emp_abc" },
            new string[] { "PUT", "/api/v1/employees/emp_abc" },
            new string[] { "POST", "/api/v1/employees/emp_abc/retire" },
            new string[] { "GET", "/api/v1/employees/emp_abc/revisions" },
            new string[] { "POST", "/api/v1/employees/emp_abc/revisions/rev_1/rollback" },
            new string[] { "PUT", "/api/v1/employees/emp_abc/duties" },
            new string[] { "GET", "/api/v1/organization/tree" },
            new string[] { "GET", "/api/v1/organization/tree/emp_abc" },
            new string[] { "POST", "/api/v1/users/enumerate" },
            new string[] { "POST", "/api/v1/credentials/enumerate" },
            new string[] { "POST", "/api/v1/account/elevate" },
            new string[] { "POST", "/api/v1/executives" },
            new string[] { "POST", "/api/v1/executives/enumerate" },
            new string[] { "POST", "/api/v1/conversations" },
            new string[] { "POST", "/api/v1/conversations/cnv_1/messages" },
            new string[] { "POST", "/api/v1/freezes" },
            new string[] { "GET", "/api/v1/lineages/lin_1" },
            new string[] { "GET", "/api/v1/harbors/hbr_1" },
            new string[] { "GET", "/api/v1/workspace/vessels/vsl_1/tree" },
            new string[] { "POST", "/api/v1/check-runs" },
            new string[] { "POST", "/api/v1/standing-approvals/enumerate" },
            new string[] { "DELETE", "/api/v1/standing-approvals/sap_1" }
        };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("proxy_and_admiral_agree", "The Proxy and the Admiral refuse the same routes and pass the employee and organization routes unchanged", TestTags.Positive, () =>
            {
                ProxyRoutePolicyService proxy = new ProxyRoutePolicyService();
                RelayedTrafficGuard admiral = new RelayedTrafficGuard();
                foreach (string[] route in _Blocked)
                {
                    RemoteTunnelHttpRelayRequest request = new RemoteTunnelHttpRelayRequest { Method = route[0], Path = route[1] };
                    AssertFalse(proxy.TryAuthorize(request, out int status, out string? _), String.Join(" ", route));
                    AssertEqual(403, status, String.Join(" ", route));
                    AssertNotNull(RelayedTrafficGuard.RefuseRoute(route[0], route[1]), String.Join(" ", route));
                    AssertNotNull(RelayedTrafficGuard.RefuseRoute(route[0], route[1].Replace("/v1/", "//%761/")), "another spelling of " + String.Join(" ", route));
                }

                foreach (string[] route in _Allowed)
                {
                    RemoteTunnelHttpRelayRequest request = new RemoteTunnelHttpRelayRequest { Method = route[0], Path = route[1] };
                    AssertTrue(proxy.TryAuthorize(request, out int _, out string? why), String.Join(" ", route) + " " + why);
                    AssertEqual(route[1], request.Path, "relayed unchanged");
                    AssertNull(RelayedTrafficGuard.RefuseRoute(route[0], route[1]), String.Join(" ", route));
                }

                // Only the commands the socket carries out itself; the others go to their marked route (next case).
                AssertNotNull(RelayedTrafficGuard.RefuseCommand("stop_server"));
                AssertNotNull(RelayedTrafficGuard.RefuseCommand("restore"));
                AssertNull(RelayedTrafficGuard.RefuseCommand("list_fleets"));
                AssertNull(RelayedTrafficGuard.RefuseCommand(null));
                return Task.CompletedTask;
            }));

            cases.Add(CaseAsync("mark_cannot_be_claimed", "Only the secret of this run counts as a mark, and the header is always removed", TestTags.Negative, () =>
            {
                RelayedTrafficGuard guard = new RelayedTrafficGuard();
                using HttpRequestMessage marked = new HttpRequestMessage(HttpMethod.Get, "http://127.0.0.1/");
                marked.Headers.TryAddWithoutValidation(RelayedTrafficGuard.HeaderName, "forged");
                guard.Mark(marked);
                string secret = marked.Headers.GetValues(RelayedTrafficGuard.HeaderName).Single();
                AssertTrue(secret.Length >= 64, "at least 32 random bytes");

                AssertTrue(guard.TakeMark(Headers(secret)), "the secret");
                AssertTrue(guard.TakeMark(Headers("forged, " + secret)), "a value added in front does not hide the mark");
                foreach (string forged in new string[] { "", "1", "true", secret.ToLowerInvariant(), secret.Substring(1) })
                {
                    NameValueCollection headers = Headers(forged);
                    AssertFalse(guard.TakeMark(headers), "'" + forged + "'");
                    AssertNull(headers.Get(RelayedTrafficGuard.HeaderName), "removed");
                    AssertEqual("kept", headers.Get("X-Other"));
                }

                AssertFalse(new RelayedTrafficGuard().TakeMark(Headers(secret)), "another run has another secret");
                return Task.CompletedTask;
            }));

            cases.Add(CaseAsync("admiral_refuses_relayed_acts", "The Admiral refuses blocked acts on a relayed request and a relayed socket, and serves the same caller directly", TestTags.Negative, async () =>
            {
                string dir = TestTemp.NewDirectory("relayed_traffic");
                using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dir,
                    new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dir, "armada.db") }, settings => settings.RequestHistoryEnabled = true).ConfigureAwait(false);
                RemoteDashboardRelayService relay = server.Server!.RemoteDashboardRelay;
                string adminToken = server.AdminToken;

                // Relayed requests: blocked acts are refused whatever the caller may do; the rest is served.
                foreach (string[] route in _Blocked)
                {
                    RemoteTunnelHttpRelayResponse refused = await RelayAsync(relay, route[0], route[1], adminToken).ConfigureAwait(false);
                    AssertEqual(403, refused.StatusCode, String.Join(" ", route));
                    AssertContains("blocked by proxy policy", Text(refused));
                }

                AssertEqual(200, (await RelayAsync(relay, "GET", "/api/v1/fleets", adminToken).ConfigureAwait(false)).StatusCode, "a relayed read");
                AssertEqual(200, (await RelayAsync(relay, "GET", "/api/v1/settings", adminToken).ConfigureAwait(false)).StatusCode, "a relayed read of settings");

                // The same caller directly, with a forged mark: not treated as relayed.
                using (HttpRequestMessage direct = new HttpRequestMessage(HttpMethod.Post, "/api/v1/restore") { Content = new StringContent("{}", Encoding.UTF8, "application/json") })
                {
                    direct.Headers.TryAddWithoutValidation(RelayedTrafficGuard.HeaderName, "forged");
                    using HttpResponseMessage response = await server.Client.SendAsync(direct).ConfigureAwait(false);
                    AssertTrue(response.StatusCode != HttpStatusCode.Forbidden, "a direct call is not refused: " + response.StatusCode);
                }

                // The mark never reaches the request history, genuine or forged.
                string history = await HistoryAsync(server).ConfigureAwait(false);
                AssertContains("/api/v1/fleets", history, "history has the relayed read");
                AssertFalse(history.Contains(RelayedTrafficGuard.HeaderName, StringComparison.OrdinalIgnoreCase), "no mark in the history");

                // A relayed socket may run commands, but not the blocked ones; a direct socket is not refused for its path.
                string relayedStop = await RelayCommandAsync(server, "stop_server").ConfigureAwait(false);
                AssertContains("Forbidden", relayedStop);
                AssertContains("blocked by proxy policy", relayedStop);
                foreach (string command in new string[] { "restart_server", "rebuild_server", "rollback_server", "restore", "reveal_credential" })
                    AssertContains("blocked by proxy policy", await RelayCommandAsync(server, command).ConfigureAwait(false), command);
                AssertContains("command.result", await RelayCommandAsync(server, "list_fleets").ConfigureAwait(false));
                string directRestore = await DirectCommandAsync(server, "restore").ConfigureAwait(false);
                AssertContains("command.error", directRestore, "a restore that names no file fails");
                AssertFalse(directRestore.Contains("blocked by proxy policy", StringComparison.Ordinal), "and not for being relayed");

                // The same acts as a quick action, and as the approval of a proposal, are refused and change nothing.
                Conversation thread = JsonHelper.Deserialize<Conversation>(Text(await RelayAsync(relay, "POST", "/api/v1/conversations", adminToken).ConfigureAwait(false)));
                string actions = "/api/v1/conversations/" + thread.Id + "/actions";
                foreach (string tool in new string[] { "stop_server" })
                {
                    RemoteTunnelHttpRelayResponse quick = await RelayAsync(relay, "POST", actions, adminToken, "{\"ToolName\":\"" + tool + "\"}").ConfigureAwait(false);
                    AssertEqual(403, quick.StatusCode, "quick action " + tool + ": " + Text(quick));
                    Proposal proposed = JsonHelper.Deserialize<Proposal>(Text(await RelayAsync(relay, "POST", actions, adminToken, "{\"ToolName\":\"" + tool + "\",\"Propose\":true}").ConfigureAwait(false)));
                    string approve = "/api/v1/conversations/" + thread.Id + "/proposals/" + proposed.Id + "/approve";
                    AssertEqual(403, (await RelayAsync(relay, "POST", approve, adminToken).ConfigureAwait(false)).StatusCode, "approving " + tool);
                }
                AssertEqual(200, (await RelayAsync(relay, "GET", "/api/v1/fleets", adminToken).ConfigureAwait(false)).StatusCode, "the server still runs");

                // A command a person chooses on a host stays at the Admiral (O-26), also for an elevated session: a check whose
                // body overrides its command, and the same as a quick action, whose tool runs as a relayed caller.
                Dictionary<string, string> person = new Dictionary<string, string> { { "X-Token", server.Admin.Session }, { ElevationService.HeaderName, server.Admin.Elevation } };
                RemoteTunnelHttpRelayResponse check = await RelayAsync(relay, "POST", "/api/v1/check-runs", person, "{\"VesselId\":\"vsl_none\",\"Type\":\"Build\",\"CommandOverride\":\"id\"}").ConfigureAwait(false);
                AssertEqual(403, check.StatusCode, "a relayed check with a command override: " + Text(check));
                AssertContains("remote-access Proxy", Text(check));
                RemoteTunnelHttpRelayResponse quickCheck = await RelayAsync(relay, "POST", actions, person,
                    "{\"ToolName\":\"run_check\",\"Arguments\":{\"vesselId\":\"vsl_none\",\"type\":\"Build\",\"commandOverride\":\"id\"}}").ConfigureAwait(false);
                // Refused before anything is recorded, as the answer of a proposal is (HostCommandRule.CheckApprovalAsync).
                AssertEqual(403, quickCheck.StatusCode, "a relayed quick action with a command override: " + Text(quickCheck));
                AssertContains("remote-access Proxy", Text(quickCheck));
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Relayed Traffic", cases: cases);
        }

        private static NameValueCollection Headers(string mark)
        {
            NameValueCollection headers = new NameValueCollection(StringComparer.OrdinalIgnoreCase);
            headers.Add("X-Other", "kept");
            headers.Add(RelayedTrafficGuard.HeaderName.ToLowerInvariant(), mark);
            return headers;
        }

        private static Task<RemoteTunnelHttpRelayResponse> RelayAsync(RemoteDashboardRelayService relay, string method, string path, string adminToken, string body = "{}")
        {
            return RelayAsync(relay, method, path, new Dictionary<string, string> { { "Authorization", "Bearer " + adminToken } }, body);
        }

        private static async Task<RemoteTunnelHttpRelayResponse> RelayAsync(RemoteDashboardRelayService relay, string method, string path, Dictionary<string, string> credentials, string body = "{}")
        {
            Dictionary<string, string> headers = new Dictionary<string, string>(credentials) { { RelayedTrafficGuard.HeaderName, "forged" } };
            RemoteTunnelRequestResult result = await relay.HandleAsync(RemoteTunnelProtocol.CreateRequest("armada.http.request", new RemoteTunnelHttpRelayRequest
            {
                Method = method,
                Path = path,
                ContentType = "application/json",
                BodyBase64 = method == "GET" ? null : Convert.ToBase64String(Encoding.UTF8.GetBytes(body)),
                // A browser behind the Proxy cannot talk the relay out of its mark.
                Headers = headers
            }), CancellationToken.None).ConfigureAwait(false);
            return (RemoteTunnelHttpRelayResponse)result.Payload!;
        }

        private static string Text(RemoteTunnelHttpRelayResponse response)
        {
            return String.IsNullOrEmpty(response.BodyBase64) ? String.Empty : Encoding.UTF8.GetString(Convert.FromBase64String(response.BodyBase64));
        }

        private static async Task<string> HistoryAsync(InProcessArmadaServer server)
        {
            StringBuilder all = new StringBuilder();
            RequestHistoryQuery query = new RequestHistoryQuery { MaxResults = 100 };
            MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromSeconds(20));
            while (true)
            {
                all.Clear();
                EnumerationResult<RequestHistoryEntry> page = await server.Server!.Database.RequestHistory.EnumerateAsync(query).ConfigureAwait(false);
                foreach (RequestHistoryEntry entry in page.Objects)
                {
                    RequestHistoryRecord? record = await server.Server.Database.RequestHistory.ReadAsync(entry.Id).ConfigureAwait(false);
                    all.AppendLine(JsonSerializer.Serialize(record));
                }

                // An entry is written after the response is sent.
                if (all.ToString().Contains("/api/v1/restore", StringComparison.Ordinal) && all.ToString().Contains("/api/v1/fleets", StringComparison.Ordinal)) return all.ToString();
                if (deadline.Passed) return all.ToString();
                await Task.Delay(50).ConfigureAwait(false);
            }
        }

        private static async Task<string> RelayCommandAsync(InProcessArmadaServer server, string action)
        {
            TaskCompletionSource<string> reply = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            SyslogLogging.LoggingModule logging = new SyslogLogging.LoggingModule();
            logging.Settings.EnableConsole = false;
            await using RemoteDashboardRelayService relay = new RemoteDashboardRelayService(logging, server.Settings, (name, payload, token) =>
            {
                if (payload is RemoteTunnelWebSocketMessage message && (message.Data ?? String.Empty).Contains("\"command.", StringComparison.Ordinal)) reply.TrySetResult(message.Data!);
                return Task.CompletedTask;
            }, server.Server!.RelayedTraffic);
            RemoteTunnelRequestResult opened = await relay.HandleAsync(RemoteTunnelProtocol.CreateRequest("armada.ws.open", new RemoteTunnelWebSocketOpenRequest
            {
                ProxySocketId = "sock",
                Path = "/ws",
                QueryString = "token=" + Uri.EscapeDataString(server.AdminToken)
            }), CancellationToken.None).ConfigureAwait(false);
            AssertEqual(200, opened.StatusCode, "relayed socket opens");
            await relay.HandleAsync(RemoteTunnelProtocol.CreateRequest("armada.ws.message", new RemoteTunnelWebSocketMessage { ProxySocketId = "sock", Data = Command(action) }), CancellationToken.None).ConfigureAwait(false);
            return await reply.Task.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
        }

        private static async Task<string> DirectCommandAsync(InProcessArmadaServer server, string action)
        {
            using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            using ClientWebSocket socket = new ClientWebSocket();
            socket.Options.SetRequestHeader("Authorization", "Bearer " + server.AdminToken);
            socket.Options.SetRequestHeader(RelayedTrafficGuard.HeaderName, "forged");
            await socket.ConnectAsync(new Uri("ws://127.0.0.1:" + server.Settings.AdmiralPort + "/ws"), timeout.Token).ConfigureAwait(false);
            await socket.SendAsync(Encoding.UTF8.GetBytes(Command(action)), WebSocketMessageType.Text, true, timeout.Token).ConfigureAwait(false);
            byte[] buffer = new byte[65536];
            while (true)
            {
                using MemoryStream stream = new MemoryStream();
                WebSocketReceiveResult part;
                do
                {
                    part = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), timeout.Token).ConfigureAwait(false);
                    stream.Write(buffer, 0, part.Count);
                }
                while (!part.EndOfMessage);
                string text = Encoding.UTF8.GetString(stream.ToArray());
                if (text.Contains("\"command.", StringComparison.Ordinal)) return text;
            }
        }

        private static string Command(string action)
        {
            return JsonSerializer.Serialize(new { Route = "command", action = action, id = "none" });
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { tag });
        }
    }
}
