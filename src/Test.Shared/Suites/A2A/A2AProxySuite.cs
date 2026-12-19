namespace Test.Shared.Suites.A2A
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Triggers;
    using Armada.Core.Settings;
    using Armada.Proxy;
    using Armada.Proxy.Services;
    using Armada.Proxy.Settings;
    using Armada.Server;
    using Armada.Server.Responses;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using Voltaic.A2A;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// E2E.A2AProxy (AG-4.17, AG-4.31): a real Admiral behind a real proxy. An outside caller reads a signed card, sends a
    /// task and follows a stream through the tunnel; the proxy limits it by address, and relays nothing but A2A to it.
    /// </summary>
    public sealed class A2AProxySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.A2AProxy";
        private const string _Password = "a2a-proxy-password";
        private const string _Instance = "home-admiral";

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "A2A through the proxy to an Admiral behind a router", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "address", "a2a.publicBaseUrl is compared with the address the tunnel gives", token => { Address(); return Task.CompletedTask; }, tags: new[] { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "limiter", "The limiter counts requests by the minute and open ones, for each address apart", token => { Limiter(); return Task.CompletedTask; }, tags: new[] { TestTags.Positive }),
                Case("card_and_task", "A card read through the proxy names the proxy and verifies; a task is sent with a credential and refused without one; the doctor finds the address", null, CardAndTaskAsync),
                Case("stream", "A stream arrives piece by piece, outlives the proxy's timeouts, and holds up nothing else in the tunnel", settings => settings.RequestTimeoutSeconds = 1, StreamAsync),
                Case("caller_leaves", "When the caller of a stream leaves, the Admiral stops following for it", null, CallerLeavesAsync),
                Case("limits", "The proxy refuses bodies over 8 MiB, callers over their rate, other methods, and everything that is not A2A", settings => settings.A2ARequestsPerMinute = 12, LimitsAsync),
                Case("portal", "The portal reads which cards an instance publishes, for a signed-in person only", null, PortalAsync),
                Case("webhook", "A delivery to a trigger goes through the proxy with no session, its signature checked by the Admiral, and nothing else of the REST API does", settings => settings.WebhooksPerMinute = 8, WebhookAsync),
                Case("webhook_off", "A proxy with the webhook relay off answers for no trigger", settings => settings.WebhookRelay = false, async (world, proxy, agentUrl) =>
                {
                    using HttpClient sender = new HttpClient();
                    AssertEqual(HttpStatusCode.NotFound, (await sender.PostAsync(world.Server.Settings.A2A.PublicBaseUrl + "/api/v1/triggers/trg_x/webhook", new StringContent("{}")).ConfigureAwait(false)).StatusCode);
                }),
                Case("off", "A proxy with the relay off answers for no agent", settings => settings.A2ARelay = false, OffAsync)
            });
        }

        private static void Address()
        {
            Uri tunnel = new Uri("wss://proxy.example.com/tunnel");
            AssertEqual("https://proxy.example.com/instances/home", A2ARelayPath.PublicBaseUrl(tunnel, "home"));
            AssertEqual("http://127.0.0.1:7893/edge/instances/a%20b", A2ARelayPath.PublicBaseUrl(new Uri("ws://127.0.0.1:7893/edge/tunnel"), "a b"));
            ArmadaSettings settings = new ArmadaSettings();
            AssertContains("set a2a.publicBaseUrl to https://proxy.example.com/instances/home", A2APublicAddressCheck.Compare(settings, tunnel, "home").Message);
            settings.A2A.PublicBaseUrl = "https://PROXY.example.com/instances/home/";
            AssertFalse(A2APublicAddressCheck.Compare(settings, tunnel, "home").Mismatch, "the same address");
            settings.A2A.PublicBaseUrl = "https://proxy.example.com/instances/other";
            A2APublicAddress other = A2APublicAddressCheck.Compare(settings, tunnel, "home");
            AssertTrue(other.Mismatch, "another instance");
            AssertContains("https://proxy.example.com/instances/home", other.Message);
            AssertFalse(A2APublicAddressCheck.Compare(settings, null, "home").Mismatch, "without a tunnel there is nothing to differ from");

            AssertTrue(A2ARelayPath.TryNormalize("/a2a/default/lead/message:send", out string path));
            AssertEqual("/a2a/default/lead/message:send", path, "the colon stays a colon");
            foreach (string foreign in new[] { "/api/v1/secrets", "/a2a", "/a2a/../api/v1/secrets", "/a2a/%2e%2e/api", "/ws", "" })
                AssertFalse(A2ARelayPath.TryNormalize(foreign, out string _), foreign);
            AssertFalse(RelayedRoutePolicy.Evaluate("POST", "/api/v1/a2a/peers").Allowed, "registering a peer gives a credential out");
            AssertTrue(RelayedRoutePolicy.Evaluate("GET", "/api/v1/a2a/peers").Allowed);
            AssertTrue(RelayedRoutePolicy.Evaluate("POST", "/api/v1/a2a/peers/enumerate").Allowed);
            AssertTrue(RelayedRoutePolicy.Evaluate("DELETE", "/api/v1/a2a/peers/apr_1").Allowed, "removing one only narrows");
        }

        private static void Limiter()
        {
            DateTime now = new DateTime(2026, 1, 1, 0, 0, 10, DateTimeKind.Utc);
            A2ACallerLimiter limiter = new A2ACallerLimiter(new ProxySettings { A2ARequestsPerMinute = 3, A2AOpenRequestsPerCaller = 2 }, () => now);
            AssertTrue(limiter.TryEnter("one", out int _) && limiter.TryEnter("one", out int _), "two open");
            AssertFalse(limiter.TryEnter("one", out int soon), "a third open one");
            AssertEqual(5, soon);
            limiter.Leave("one");
            AssertFalse(limiter.TryEnter("one", out int wait), "three asked for in this minute");
            AssertEqual(50, wait, "until the minute ends");
            AssertTrue(limiter.TryEnter("two", out int _), "another address");
            now = now.AddMinutes(1);
            AssertTrue(limiter.TryEnter("one", out int _), "the next minute");
            AssertFalse(limiter.TryEnter("one", out int _), "the one left open still counts");
        }

        private static async Task CardAndTaskAsync(A2AWorld world, ArmadaProxyServer proxy, string agentUrl)
        {
            using HttpClient anyone = new HttpClient();
            using A2ACardResolver resolver = new A2ACardResolver(anyone);
            A2ACardFetchResult card = await resolver.FetchAgentCardAsync(agentUrl).ConfigureAwait(false);
            AssertTrue(card.Card.SupportedInterfaces.All(i => i.Url!.StartsWith(agentUrl, StringComparison.Ordinal)), "the card names the proxy: " + String.Join(", ", card.Card.SupportedInterfaces.Select(i => i.Url)));
            string keySet = agentUrl.Substring(0, agentUrl.LastIndexOf('/')) + "/.well-known/jwks.json";
            A2ACardVerificationResult verified = await new A2ACardVerifier(new FetchedCardKeys(keySet)).VerifyAsync(card.Json, default).ConfigureAwait(false);
            AssertTrue(verified.IsValid, "verified through the proxy: " + verified.Error);

            using HttpResponseMessage refused = await anyone.PostAsync(agentUrl, new StringContent("{}", Encoding.UTF8, "application/json")).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.Unauthorized, refused.StatusCode, "no credential");
            AssertEqual("Bearer", refused.Headers.WwwAuthenticate.Single().Scheme);

            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().Say("Through the tunnel."));
            foreach (IA2AClientCall binding in new IA2AClientCall[] { new RpcCall(new A2AClient(agentUrl, world.Http(world.Server.AdminToken))), new RestCall(new A2AHttpJsonClient(agentUrl, world.Http(world.Server.AdminToken))) })
            {
                SendMessageResponse sent = await binding.SendAsync(A2AWorld.Ask("Hello from outside")).ConfigureAwait(false);
                AssertNotNull(sent.Task, binding.GetType().Name);
                Voltaic.A2A.AgentTask done = sent.Task!.Status.State == TaskState.Completed ? sent.Task : await world.WaitForAsync(new A2AClient(agentUrl, world.Http(world.Server.AdminToken)), sent.Task.Id, TaskState.Completed).ConfigureAwait(false);
                AssertContains("Through the tunnel.", JsonSerializer.Serialize(done, A2AJson.DefaultOptions), binding.GetType().Name);
            }

            List<DoctorCheckResult> doctor = JsonSerializer.Deserialize<List<DoctorCheckResult>>(await world.Server.Client.GetStringAsync("/api/v1/doctor").ConfigureAwait(false), ArmadaServer.JsonOptions)!;
            DoctorCheckResult address = doctor.Single(r => r.Name == DoctorCheckNames.A2AAddress);
            AssertEqual(DoctorCheckStatusEnum.Pass, address.Status, address.Message);
            AssertContains("answers there", address.Message);
            string right = world.Server.Settings.A2A.PublicBaseUrl!;
            world.Server.Settings.A2A.PublicBaseUrl = right + "-typo";
            doctor = JsonSerializer.Deserialize<List<DoctorCheckResult>>(await world.Server.Client.GetStringAsync("/api/v1/doctor").ConfigureAwait(false), ArmadaServer.JsonOptions)!;
            world.Server.Settings.A2A.PublicBaseUrl = right;
            address = doctor.Single(r => r.Name == DoctorCheckNames.A2AAddress);
            AssertEqual(DoctorCheckStatusEnum.Warn, address.Status, address.Message);
            AssertContains(right, address.Message, "it names the address to set");
            AssertContains("status 404", address.Message);
        }

        private static async Task StreamAsync(A2AWorld world, ArmadaProxyServer proxy, string agentUrl)
        {
            proxy.A2A.KeepAliveInterval = TimeSpan.FromSeconds(1);
            TaskCompletionSource gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().WaitFor(gate.Task).Say("Late answer."));
            List<TaskState> states = new List<TaskState>();
            Task reader = Task.Run(async () =>
            {
                A2AClient client = new A2AClient(agentUrl, world.Http(world.Server.AdminToken));
                await foreach (StreamResponse item in client.SendStreamingMessageAsync(A2AWorld.Ask("Take your time")).ConfigureAwait(false))
                {
                    lock (states)
                    {
                        if (item.StatusUpdate != null) states.Add(item.StatusUpdate.Status.State);
                        if (item.Task != null) states.Add(item.Task.Status.State);
                    }
                }
            });
            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(Seen(states).Contains(TaskState.Working)), A2AWorld.TimeoutMs).ConfigureAwait(false), "the first pieces arrive while the employee works: " + reader.Exception?.Message);
            AssertEqual(1, proxy.A2A.OpenStreams);
            using (HttpClient anyone = new HttpClient { Timeout = TimeSpan.FromSeconds(10) })
                AssertEqual(HttpStatusCode.OK, (await anyone.GetAsync(agentUrl + "/.well-known/agent-card.json").ConfigureAwait(false)).StatusCode, "the tunnel answers others meanwhile");
            // Longer than the proxy's request timeout and Watson's for its routes (10 seconds here).
            await Task.Delay(TimeSpan.FromSeconds(12)).ConfigureAwait(false);
            AssertFalse(reader.IsCompleted, "the stream is still open: " + String.Join(",", Seen(states)) + " " + reader.Exception?.Message);
            gate.SetResult();
            AssertTrue(await Task.WhenAny(reader, Task.Delay(A2AWorld.TimeoutMs)).ConfigureAwait(false) == reader, "the stream ends");
            await reader.ConfigureAwait(false);
            AssertEqual(TaskState.Completed, Seen(states).Last(), String.Join(",", Seen(states)));
            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(proxy.A2A.OpenStreams == 0 && world.Server.Server!.Components.RemoteA2ARelay.OpenCount == 0), 10000).ConfigureAwait(false), "nothing stays open");
        }

        private static async Task CallerLeavesAsync(A2AWorld world, ArmadaProxyServer proxy, string agentUrl)
        {
            proxy.A2A.KeepAliveInterval = TimeSpan.FromMilliseconds(300);
            TaskCompletionSource gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            world.Organization.Play(world.Captain.Name, run => new ScriptedCaptainScript().WaitFor(gate.Task).Say("Nobody listens."));
            RemoteA2ARelayService relay = world.Server.Server!.Components.RemoteA2ARelay;
            using (CancellationTokenSource leave = new CancellationTokenSource())
            {
                Task reader = Task.Run(async () =>
                {
                    await foreach (StreamResponse item in new A2AClient(agentUrl, world.Http(world.Server.AdminToken)).SendStreamingMessageAsync(A2AWorld.Ask("I will leave"), leave.Token).ConfigureAwait(false))
                        if (item.StatusUpdate != null || item.Task != null) await leave.CancelAsync().ConfigureAwait(false);
                });
                try { await reader.ConfigureAwait(false); }
                catch (OperationCanceledException) { }
            }

            AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(proxy.A2A.OpenStreams == 0 && relay.OpenCount == 0), 20000).ConfigureAwait(false), "open: proxy " + proxy.A2A.OpenStreams + ", Admiral " + relay.OpenCount);
            AssertEqual(RemoteTunnelStateEnum.Connected, world.Server.Server!.Components.RemoteTunnel.GetStatus().State, "the tunnel stays up");
            gate.SetResult();
        }

        private static async Task LimitsAsync(A2AWorld world, ArmadaProxyServer proxy, string agentUrl)
        {
            string root = agentUrl.Substring(0, agentUrl.IndexOf("/instances/", StringComparison.Ordinal));
            using HttpClient anyone = new HttpClient();
            AssertEqual(HttpStatusCode.RequestEntityTooLarge, (await anyone.PostAsync(agentUrl, new ByteArrayContent(new byte[Constants.DefaultRemoteRelayMaxBodyBytes + 1])).ConfigureAwait(false)).StatusCode, "over 8 MiB");
            AssertEqual(HttpStatusCode.NotFound, (await anyone.GetAsync(root + "/instances/nobody/a2a/default/lead/.well-known/agent-card.json").ConfigureAwait(false)).StatusCode, "an instance that is not there");
            AssertEqual(HttpStatusCode.NotFound, (await anyone.PostAsync(root + "/instances/" + _Instance + "/api/v1/secrets/x/reveal", null).ConfigureAwait(false)).StatusCode, "the REST API has no address here");
            AssertEqual(HttpStatusCode.MethodNotAllowed, (await anyone.PutAsync(agentUrl, new StringContent("{}")).ConfigureAwait(false)).StatusCode, "another method");
            using HttpRequestMessage forged = new HttpRequestMessage(HttpMethod.Get, agentUrl.Substring(0, agentUrl.LastIndexOf('/') + 1));
            forged.Headers.TryAddWithoutValidation(Constants.ProxySessionTokenHeader, "not-a-session");
            forged.Headers.TryAddWithoutValidation(RelayedTrafficGuard.HeaderName, "forged");
            AssertEqual(HttpStatusCode.Unauthorized, (await anyone.SendAsync(forged).ConfigureAwait(false)).StatusCode, "the directory needs a credential of the Admiral");
            HttpResponseMessage? limited = null;
            for (int i = 0; i < 30 && limited == null; i++)
            {
                HttpResponseMessage answer = await anyone.GetAsync(agentUrl + "/.well-known/agent-card.json").ConfigureAwait(false);
                if (answer.StatusCode == HttpStatusCode.TooManyRequests) limited = answer;
                else AssertEqual(HttpStatusCode.OK, answer.StatusCode);
            }

            AssertNotNull(limited, "the rate is held");
            AssertTrue(limited!.Headers.RetryAfter?.Delta > TimeSpan.Zero, "it says when to come back");
            AssertContains("SlowDown", await limited.Content.ReadAsStringAsync().ConfigureAwait(false));
        }

        private static async Task PortalAsync(A2AWorld world, ArmadaProxyServer proxy, string agentUrl)
        {
            string root = agentUrl.Substring(0, agentUrl.IndexOf("/instances/", StringComparison.Ordinal));
            string cards = root + "/proxy-api/v1/instances/" + _Instance + "/a2a";
            using HttpClient anyone = new HttpClient();
            using HttpClient person = new HttpClient();
            AssertEqual(HttpStatusCode.Unauthorized, (await person.GetAsync(cards).ConfigureAwait(false)).StatusCode, "without a proxy session");
            ChallengeAnswer challenge = JsonSerializer.Deserialize<ChallengeAnswer>(await person.GetStringAsync(root + "/proxy-api/v1/auth/challenge").ConfigureAwait(false), RemoteTunnelProtocol.JsonOptions)!;
            string login = JsonSerializer.Serialize(new { nonce = challenge.Nonce, proofSha256 = RemoteTunnelAuth.ComputeBrowserLoginProof(_Password, challenge.Nonce!) });
            AssertEqual(HttpStatusCode.OK, (await person.PostAsync(root + "/proxy-api/v1/auth/login", new StringContent(login, Encoding.UTF8, "application/json")).ConfigureAwait(false)).StatusCode);
            CardsAnswer answer = JsonSerializer.Deserialize<CardsAnswer>(await person.GetStringAsync(cards).ConfigureAwait(false), RemoteTunnelProtocol.JsonOptions)!;
            AssertEqual(1, answer.Published!.PublicCount);
            AssertEqual(world.Executive.Name, answer.Published.Cards.Single().Name);
            AssertTrue(agentUrl.EndsWith(answer.Published.Cards.Single().Path, StringComparison.Ordinal), answer.Published.Cards.Single().Path);
            AssertFalse(answer.Published.AddressMismatch);
            AssertContains("\"publicCount\":1", (await person.GetStringAsync(cards).ConfigureAwait(false)).Replace(" ", "", StringComparison.Ordinal), "the names the portal reads");
            await world.ExposeAsync(world.Executive, EmployeeExposureEnum.Tenant).ConfigureAwait(false);
            string tenantOnly = await person.GetStringAsync(cards).ConfigureAwait(false);
            answer = JsonSerializer.Deserialize<CardsAnswer>(tenantOnly, RemoteTunnelProtocol.JsonOptions)!;
            AssertEqual(0, answer.Published!.PublicCount);
            AssertEqual(1, answer.Published.TenantCount);
            AssertFalse(tenantOnly.Contains(world.Executive.Name, StringComparison.Ordinal), "a card for the tenant is counted and not named");

            // What other agents and senders of webhooks asked through the proxy, for each instance (AG-9.20).
            string instances = root + "/proxy-api/v1/instances";
            AssertEqual(HttpStatusCode.Unauthorized, (await anyone.GetAsync(instances).ConfigureAwait(false)).StatusCode, "the counts need a session too");
            string before = (await person.GetStringAsync(instances).ConfigureAwait(false)).Replace(" ", "", StringComparison.Ordinal);
            AssertContains("\"a2ARequestsRelayed\":0,\"webhooksRelayed\":0", before);
            (await anyone.GetAsync(agentUrl + "/.well-known/agent-card.json").ConfigureAwait(false)).Dispose();
            (await anyone.PostAsync(agentUrl.Substring(0, agentUrl.IndexOf("/a2a/", StringComparison.Ordinal)) + "/api/v1/triggers/trg_none/webhook", new StringContent("{}")).ConfigureAwait(false)).Dispose();
            (await anyone.PostAsync(root + "/instances/elsewhere/api/v1/triggers/trg_none/webhook", new StringContent("{}")).ConfigureAwait(false)).Dispose();
            AssertContains("\"a2ARequestsRelayed\":1,\"webhooksRelayed\":1", (await person.GetStringAsync(instances).ConfigureAwait(false)).Replace(" ", "", StringComparison.Ordinal), "one of each, and none for an instance it does not know");
        }

        private static async Task WebhookAsync(A2AWorld world, ArmadaProxyServer proxy, string agentUrl)
        {
            TriggerWriteResult trigger = (await world.Person.Triggers.CreateAsync(new TriggerWriteRequest { Name = "deploys", Kind = TriggerKindEnum.Webhook, TargetKind = TriggerTargetKindEnum.Employee, Employee = world.Executive.Id }).ConfigureAwait(false))!;
            string root = world.Server.Settings.A2A.PublicBaseUrl!;
            byte[] body = Encoding.UTF8.GetBytes("{\"service\":\"api\",\"status\":\"failed\"}");
            string signature = TriggerSignature.SignArmada(trigger.SigningSecret!, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), body);
            using HttpClient sender = new HttpClient();
            const string trace = "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01";
            async Task<HttpResponseMessage> DeliverAsync(string path, byte[] bytes, string? signed)
            {
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, root + path) { Content = new ByteArrayContent(bytes) };
                request.Headers.TryAddWithoutValidation(LineageTrace.TraceParentHeader, trace);
                if (signed != null) request.Headers.TryAddWithoutValidation(TriggerSignature.ArmadaHeader, signed);
                return await sender.SendAsync(request).ConfigureAwait(false);
            }

            using HttpResponseMessage accepted = await DeliverAsync(trigger.Trigger.WebhookPath!, body, signature).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.Accepted, accepted.StatusCode, await accepted.Content.ReadAsStringAsync().ConfigureAwait(false));
            TriggerFire fire = (await world.Server.Server!.Database.TriggerFires.ReadAsync(trigger.Trigger.TenantId!, JsonSerializer.Deserialize<TriggerReceipt>(await accepted.Content.ReadAsStringAsync().ConfigureAwait(false), RemoteTunnelProtocol.JsonOptions)!.FireId!).ConfigureAwait(false))!;
            AssertEqual(trace, fire.TraceParent, "the trace of the sender goes on");
            using HttpResponseMessage replayed = await DeliverAsync(trigger.Trigger.WebhookPath!, body, signature).ConfigureAwait(false);
            AssertContains("Replayed", await replayed.Content.ReadAsStringAsync().ConfigureAwait(false));
            using HttpResponseMessage forged = await DeliverAsync(trigger.Trigger.WebhookPath!, body, "t=1,v1=00").ConfigureAwait(false);
            AssertEqual(HttpStatusCode.Unauthorized, forged.StatusCode);
            using HttpResponseMessage large = await DeliverAsync(trigger.Trigger.WebhookPath!, new byte[300 * 1024], signature).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.RequestEntityTooLarge, large.StatusCode);
            using HttpResponseMessage test = await DeliverAsync("/api/v1/triggers/" + trigger.Trigger.Id + "/test", body, signature).ConfigureAwait(false);
            AssertEqual(HttpStatusCode.NotFound, test.StatusCode, "only the webhook has an address");
            HttpStatusCode last = HttpStatusCode.OK;
            for (int i = 0; i < 12 && last != HttpStatusCode.TooManyRequests; i++)
                using (HttpResponseMessage more = await DeliverAsync(trigger.Trigger.WebhookPath!, body, null).ConfigureAwait(false)) last = more.StatusCode;
            AssertEqual(HttpStatusCode.TooManyRequests, last, "the proxy's rate");
        }

        private static async Task OffAsync(A2AWorld world, ArmadaProxyServer proxy, string agentUrl)
        {
            using HttpClient anyone = new HttpClient();
            AssertEqual(HttpStatusCode.NotFound, (await anyone.GetAsync(agentUrl + "/.well-known/agent-card.json").ConfigureAwait(false)).StatusCode);
        }

        private static List<TaskState> Seen(List<TaskState> states)
        {
            lock (states) return states.ToList();
        }

        private static TestCaseDescriptor Case(string id, string name, Action<ProxySettings>? configure, Func<A2AWorld, ArmadaProxyServer, string, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async (CancellationToken token) =>
            {
                string directory = TestTemp.NewDirectory("a2a-proxy");
                ProxySettings settings = new ProxySettings { Hostname = "127.0.0.1", Password = _Password, DataDirectory = directory, LogDirectory = Path.Combine(directory, "logs") };
                configure?.Invoke(settings);
                settings.InitializeDirectories();
                LoggingModule quiet = new LoggingModule();
                quiet.Settings.EnableConsole = false;
                using ArmadaProxyServer proxy = await TestPorts.StartOnFreePortsAsync(1, async ports =>
                {
                    settings.Port = ports[0];
                    ArmadaProxyServer candidate = new ArmadaProxyServer(quiet, settings, quiet: true);
                    try
                    {
                        await candidate.StartAsync().ConfigureAwait(false);
                        return candidate;
                    }
                    catch
                    {
                        candidate.Dispose();
                        throw;
                    }
                }).ConfigureAwait(false);
                string root = "http://127.0.0.1:" + settings.Port;
                using A2AWorld world = await A2AWorld.StartAsync("a2a-proxy-home", admiral =>
                {
                    admiral.RemoteControl.Enabled = true;
                    admiral.RemoteControl.TunnelUrl = "ws://127.0.0.1:" + settings.Port + "/tunnel";
                    admiral.RemoteControl.Password = _Password;
                    admiral.RemoteControl.InstanceId = _Instance;
                    admiral.A2A.PublicBaseUrl = root + "/instances/" + _Instance;
                }).ConfigureAwait(false);
                await world.ExposeAsync(world.Executive, EmployeeExposureEnum.Public).ConfigureAwait(false);
                AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(world.Server.Server!.Components.RemoteTunnel.GetStatus().State == RemoteTunnelStateEnum.Connected), A2AWorld.TimeoutMs).ConfigureAwait(false), "the tunnel connects");
                await body(world, proxy, world.Server.Settings.A2A.PublicBaseUrl + "/a2a/" + Constants.DefaultTenantId + "/" + world.Executive.Handle).ConfigureAwait(false);
            }, tags: new[] { TestTags.Positive });
        }

        private interface IA2AClientCall
        {
            Task<SendMessageResponse> SendAsync(SendMessageRequest request);
        }

        private sealed class RpcCall : IA2AClientCall
        {
            private readonly A2AClient _Client;

            internal RpcCall(A2AClient client)
            {
                _Client = client;
            }

            public Task<SendMessageResponse> SendAsync(SendMessageRequest request) => _Client.SendMessageAsync(request);
        }

        private sealed class RestCall : IA2AClientCall
        {
            private readonly A2AHttpJsonClient _Client;

            internal RestCall(A2AHttpJsonClient client)
            {
                _Client = client;
            }

            public Task<SendMessageResponse> SendAsync(SendMessageRequest request) => _Client.SendMessageAsync(request);
        }

        private sealed class ChallengeAnswer
        {
            public string? Nonce { get; set; } = null;
        }

        private sealed class CardsAnswer
        {
            public RemoteTunnelA2APublished? Published { get; set; } = null;
        }
    }
}
