namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Chat.Teams;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-16.2: the Teams connector against Microsoft's side of a bot on loopback.
    /// </summary>
    public sealed class TeamsConnectorSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.TeamsConnector";
        private const string Bot = "28:" + FakeTeams.App;

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("connect", "It signs in with the app's credentials, and wrong ones say what to do", TestTags.Negative, ConnectAsync),
                Case("post", "A post goes to its channel or thread under its employee's name, at the address the last call named", TestTags.Positive, PostAsync),
                Case("post_failures", "A pause carries its time, a refusal is final, a busy service is tried again", TestTags.Negative, PostFailuresAsync),
                Case("inbound", "A signed call becomes one event, with its thread, its mention and its tenant checked", TestTags.Positive, InboundAsync),
                Case("inbound_refused", "A call that Microsoft did not sign for this bot, this service and Teams stores nothing", TestTags.Negative, InboundRefusedAsync),
                Case("keys", "The keys are read once, and an unknown key does not make Armada read them at will", TestTags.Negative, KeysAsync),
                Case("cards", "A card is an Adaptive Card of text runs with buttons, and a click comes back as one", TestTags.Positive, CardsAsync),
                Case("socket", "Each region has its own socket, activities are answered after they are stored, and a button is declined", TestTags.Positive, SocketAsync),
                Case("socket_replaced", "A socket is replaced before its token ends and after it breaks", TestTags.Positive, SocketReplacedAsync),
                Case("socket_off", "Socket mode that is off ends the connection with what to do, and a busy region is asked again", TestTags.Negative, SocketOffAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Microsoft Teams connector (AG-16.2)", cases);
        }

        private static async Task ConnectAsync(Rig rig)
        {
            ChatIdentity identity = await rig.Teams().ConnectAsync();
            AssertEqual(FakeTeams.Tenant + "," + Bot, identity.WorkspaceId + "," + identity.BotUserId);
            AssertEqual("invalid_client,True", await CodeAsync(() => rig.Teams(ChatDeliveryEnum.Https, "wrong").ConnectAsync()));
            AssertEqual(true, (await rig.Teams().FindChannelAsync("19:a@thread.tacv2"))!.AppIsIn);
            rig.Server.NextStatus.Enqueue(403);
            AssertEqual(false, (await rig.Teams().FindChannelAsync("19:a@thread.tacv2"))!.AppIsIn);
        }

        private static async Task PostAsync(Rig rig)
        {
            TeamsConnector teams = rig.Teams();
            string id = await teams.SendAsync(new ChatOutgoing { ChannelId = "19:a@thread.tacv2", Text = "**Done**", AuthorName = "VP" });
            AssertStartsWith("17000", id);
            string call = rig.Server.CallsOf("POST /service/").Single();
            AssertStartsWith("POST /service/v3/conversations/19:a@thread.tacv2/activities ", call);
            TeamsActivity sent = ChatHttp.Read<TeamsActivity>(call.Substring(call.IndexOf('{')))!;
            AssertEqual("message|markdown|**VP** (agent)\n\n**Done**", sent.Type + "|" + sent.TextFormat + "|" + sent.Text);
            rig.Service = rig.Server.Root + "emea/tenant/";
            await teams.SendAsync(new ChatOutgoing { ChannelId = "19:a@thread.tacv2", ThreadId = "100", Text = "in the thread" });
            AssertEqual(1, rig.Server.CallsOf("POST /emea/tenant/v3/conversations/19:a@thread.tacv2/replyChains/100 ").Count);
            await teams.UpdateAsync("101", new ChatOutgoing { ChannelId = "19:a@thread.tacv2", Text = "answered", Mentions = new List<ChatMention> { new ChatMention { AccountId = "29:ann", Name = "Ann <b>" } } });
            string put = rig.Server.CallsOf("PUT /").Single();
            TeamsActivity called = ChatHttp.Read<TeamsActivity>(put.Substring(put.IndexOf('{')))!;
            AssertEqual("<at>Ann b</at> answered|mention|29:ann", called.Text + "|" + called.Entities!.Single().Type + "|" + called.Entities!.Single().Mentioned!.Id);
            AssertEqual(1, rig.Server.CallsOf("PUT /emea/tenant/v3/conversations/19:a@thread.tacv2/activities/101 ").Count);
            AssertEqual(1, rig.Server.CallsOf("POST /login/").Count, "the token is kept");
        }

        private static async Task PostFailuresAsync(Rig rig)
        {
            TeamsConnector teams = rig.Teams();
            ChatOutgoing message = new ChatOutgoing { ChannelId = "19:a@thread.tacv2", Text = "x" };
            rig.Server.NextStatus.Enqueue(429);
            AssertEqual(ChatConnectorException.Limited + ",False", await CodeAsync(() => teams.SendAsync(message)));
            rig.Server.NextStatus.Enqueue(403);
            AssertEqual("http_403,True", await CodeAsync(() => teams.SendAsync(message)));
            foreach (int status in new[] { 412, 502, 504 })
            {
                rig.Server.NextStatus.Enqueue(status);
                AssertEqual("http_" + status + ",False", await CodeAsync(() => teams.SendAsync(message)));
            }

            rig.Server.NextStatus.Enqueue(401);
            await teams.SendAsync(message);
            AssertEqual(2, rig.Server.CallsOf("POST /login/").Count, "a refused token is replaced once");
        }

        private static async Task InboundAsync(Rig rig)
        {
            ChatConnection connection = await rig.ConnectionAsync();
            TeamsInbound inbound = rig.Inbound();
            AssertEqual(200, await rig.CallAsync(inbound, connection, Activity("5", "100", "<at>Armada</at> ship it &nbsp;with <at>Ada</at>")));
            AssertEqual(200, await rig.CallAsync(inbound, connection, Activity("5", "100", "<at>Armada</at> ship it &nbsp;with <at>Ada</at>")), "a repeat is taken quietly");
            List<ChatEvent> events = await rig.Chat.Db.ChatEvents.EnumerateReceivedAsync(connection.Id, 10);
            AssertEqual(1, events.Count);
            AssertEqual("5|100|19:a@thread.tacv2|29:ada|ship it  with @Ada", events[0].MessageId + "|" + events[0].ThreadId + "|" + events[0].ChannelId + "|" + events[0].AccountId + "|" + events[0].Text);
            AssertTrue(events[0].Mentioned && !events[0].IsDirect);
            AssertEqual(rig.Server.Root + "emea/", (await rig.Chat.Db.ChatConnections.ReadAsync(connection.Id))!.ServiceUrl);
            AssertEqual(200, await rig.CallAsync(inbound, connection, Activity("6", "6", "new post")));
            ChatIncoming root = TeamsActivityReader.Read(ChatHttp.Read<TeamsActivity>(Encoding.UTF8.GetString(rig.Fill(Activity("6", "6", "new post"))))!, FakeTeams.App)!;
            AssertNull(root.ThreadId, "the first message of a thread");
            AssertFalse(root.HasFiles, "the text as HTML is not a file");
            AssertEqual(200, await rig.CallAsync(inbound, connection, Activity("7", "6", "x").Replace("\"type\":\"message\"", "\"type\":\"typing\"")));
            AssertEqual(501, await rig.CallAsync(inbound, connection, Activity("8", "6", "x").Replace("\"type\":\"message\"", "\"type\":\"invoke\"")));
        }

        private static async Task CardsAsync(Rig rig)
        {
            TeamsConnector teams = rig.Teams();
            await teams.ConnectAsync();
            await teams.SendAsync(new ChatOutgoing { ChannelId = "19:a@thread.tacv2", Text = "Ship?", PostId = "chp_1", CardVersion = 3, Card = ConnectorCard.Create() });
            string body = rig.Server.Calls.Last();
            AssertContains("\"contentType\":\"application/vnd.microsoft.card.adaptive\"", body);
            AssertContains("\"type\":\"AdaptiveCard\"", body);
            AssertContains("\"type\":\"RichTextBlock\"", body);
            AssertFalse(body.Contains("TextBlock\",\"text", StringComparison.Ordinal), "no text of an item is Markdown");
            AssertContains("\"type\":\"Action.Submit\",\"title\":\"Deny\",\"data\":{\"armadaClick\":\"armada|chp_1|3|deny\"}", body);
            AssertContains("\"type\":\"Action.OpenUrl\"", body);
            string click = Activity("9", "100", "").Replace("\"textFormat\":\"plain\"", "\"replyToId\":\"100\",\"value\":{\"armadaClick\":\"armada|chp_1|3|deny\"}", StringComparison.Ordinal);
            ChatIncoming read = TeamsActivityReader.Read(ChatHttp.Read<TeamsActivity>(Encoding.UTF8.GetString(rig.Fill(click)))!, FakeTeams.App)!;
            AssertEqual("Action|9|19:a@thread.tacv2|29:ada|armada|chp_1|3|deny", read.Kind + "|" + read.ActionId + "|" + read.ChannelId + "|" + read.AccountId + "|" + read.Text);
            foreach (string other in new[] { "\"text\"", "{\"armadaClick\":7}", "[1]" })
                AssertEqual(ChatEventKindEnum.Message, TeamsActivityReader.Read(ChatHttp.Read<TeamsActivity>(Encoding.UTF8.GetString(rig.Fill(click.Replace("{\"armadaClick\":\"armada|chp_1|3|deny\"}", other, StringComparison.Ordinal))))!, FakeTeams.App)!.Kind, other);
        }

        private static async Task InboundRefusedAsync(Rig rig)
        {
            ChatConnection connection = await rig.ConnectionAsync();
            TeamsInbound inbound = rig.Inbound();
            string activity = Activity("5", "100", "hello");
            byte[] body = rig.Fill(activity);
            long now = rig.Chat.Time.GetUtcNow().ToUnixTimeSeconds();
            string service = rig.Server.Root + "emea/";
            string good = Claims(now, service);
            using RSA other = RSA.Create(2048);
            AssertEqual(401, await inbound.ReceiveAsync(connection.Id, null, body), "no token");
            AssertEqual(401, await inbound.ReceiveAsync(connection.Id, "Bearer a.b", body));
            AssertEqual(401, await inbound.ReceiveAsync(connection.Id, rig.Server.Sign(good, null, other), body), "another key");
            AssertEqual(401, await inbound.ReceiveAsync(connection.Id, rig.Server.Sign(good, "{\"alg\":\"none\",\"kid\":\"k1\"}"), body), "no algorithm");
            AssertEqual(401, await inbound.ReceiveAsync(connection.Id, rig.Server.Sign(good, "{\"alg\":\"HS256\",\"kid\":\"k1\"}"), body), "another algorithm");
            AssertEqual(401, await inbound.ReceiveAsync(connection.Id, rig.Server.Sign(good.Replace("api.botframework.com", "example.com")), body), "another issuer");
            AssertEqual(401, await inbound.ReceiveAsync(connection.Id, rig.Server.Sign(good.Replace(FakeTeams.App, FakeTeams.Tenant)), body), "another bot");
            AssertEqual(401, await inbound.ReceiveAsync(connection.Id, rig.Server.Sign(Claims(now - 7200, service)), body), "run out");
            AssertEqual(401, await inbound.ReceiveAsync(connection.Id, rig.Server.Sign(Claims(now + 3600, service)), body), "not yet");
            AssertEqual(401, await inbound.ReceiveAsync(connection.Id, rig.Server.Sign(Claims(now, "https://example.com/")), body), "another service");
            AssertEqual(200, await inbound.ReceiveAsync(connection.Id, rig.Server.Sign(Claims(now - 3600 - 240, service)), rig.Fill(Activity("6", "6", "late"))), "five minutes of tolerance");
            string signed = rig.Server.Sign(good);
            AssertEqual(403, await inbound.ReceiveAsync(connection.Id, signed, rig.Fill(activity.Replace(FakeTeams.Tenant, "another"))), "another tenant");
            AssertEqual(403, await inbound.ReceiveAsync(connection.Id, signed, rig.Fill(activity.Replace("msteams", "webchat"))), "another channel");
            AssertEqual(403, await inbound.ReceiveAsync(connection.Id, signed, rig.Fill(activity.Replace(Bot, "28:other"))), "another recipient");
            AssertEqual(404, await inbound.ReceiveAsync("chc_none", signed, body));
            AssertEqual(413, await inbound.ReceiveAsync(connection.Id, signed, new byte[TeamsInbound.MaxBodyBytes + 1]));
            rig.Server.Endorsement = "webchat";
            AssertEqual(403, await rig.Inbound().ReceiveAsync(connection.Id, signed, body), "a key for another channel");
            connection = (await rig.Chat.Db.ChatConnections.ReadAsync(connection.Id))!;
            await rig.Chat.Connections.UpdateAsync(rig.Chat.Fx.Admin, connection.Id, new ChatConnectionRequest { Enabled = false });
            AssertEqual(404, await inbound.ReceiveAsync(connection.Id, signed, body), "turned off");
            AssertEqual(1, (await rig.Chat.Db.ChatEvents.EnumerateReceivedAsync(connection.Id, 10)).Count, "only the one in time");
        }

        private static async Task KeysAsync(Rig rig)
        {
            ChatConnection connection = await rig.ConnectionAsync();
            TeamsInbound inbound = rig.Inbound();
            for (int i = 0; i < 3; i++) AssertEqual(200, await rig.CallAsync(inbound, connection, Activity("m" + i, "m" + i, "x")));
            AssertEqual(1, rig.Server.CallsOf("GET /keys").Count);
            string unknown = rig.Server.Sign(Claims(rig.Chat.Time.GetUtcNow().ToUnixTimeSeconds(), rig.Server.Root + "emea/"), "{\"alg\":\"RS256\",\"kid\":\"k9\"}");
            for (int i = 0; i < 3; i++) AssertEqual(401, await inbound.ReceiveAsync(connection.Id, unknown, rig.Fill(Activity("u", "u", "x"))));
            AssertEqual(1, rig.Server.CallsOf("GET /keys").Count, "not at will");
            rig.Chat.Time.Advance(TimeSpan.FromHours(25));
            AssertEqual(200, await rig.CallAsync(inbound, connection, Activity("n", "n", "x")));
            AssertEqual(2, rig.Server.CallsOf("GET /keys").Count, "read again after a day");
        }

        private static async Task SocketAsync(Rig rig)
        {
            rig.Regions = 3;
            RecordingChatReceiver receiver = new RecordingChatReceiver();
            using CancellationTokenSource stop = new CancellationTokenSource();
            Task running = rig.Teams(ChatDeliveryEnum.Socket).ReceiveAsync(receiver, stop.Token);
            await rig.OpenedAsync(3);
            for (int i = 0; i < 3; i++) await rig.Server.InvokeAsync("Activity", Envelope("e" + i, "activity", Encoding.UTF8.GetString(rig.Fill(Activity("5" + i, "100", "<at>Armada</at> hi")))), "i" + i, i);
            await rig.RepliesAsync(3);
            AssertEqual(3, receiver.Events.Count);
            AssertTrue(receiver.Events.All(e => e.Text == "hi" && e.Mentioned && e.ThreadId == "100"));
            AssertTrue(rig.Server.Replies.All(r => r.Contains("\"status\":200") && r.Contains("\"protocolVersion\":1")), String.Join("\n", rig.Server.Replies));
            await rig.Server.InvokeAsync("Activity", Envelope("button", "invoke", "{\"type\":\"invoke\"}"), "i3");
            await rig.RepliesAsync(4);
            AssertContains("\"status\":501", rig.Server.Replies.Last());
            receiver.Failure = new InvalidOperationException("the database is busy");
            await rig.Server.InvokeAsync("Activity", Envelope("lost", "activity", Encoding.UTF8.GetString(rig.Fill(Activity("60", "100", "hi")))), "i4");
            await rig.RepliesAsync(5);
            AssertContains("\"status\":500", rig.Server.Replies.Last());
            stop.Cancel();
            await AssertThrowsAsync<OperationCanceledException>(() => running);
        }

        private static async Task SocketReplacedAsync(Rig rig)
        {
            rig.Server.SocketSeconds = 62;
            RecordingChatReceiver receiver = new RecordingChatReceiver();
            using CancellationTokenSource stop = new CancellationTokenSource();
            Task running = rig.Teams(ChatDeliveryEnum.Socket).ReceiveAsync(receiver, stop.Token);
            await rig.OpenedAsync(1);
            rig.Server.SocketSeconds = 3600;
            await rig.OpenedAsync(2);
            AssertEqual(",s1", String.Join(",", rig.Server.Replaces));
            await rig.Server.InvokeAsync("Activity", Envelope("old", "activity", Encoding.UTF8.GetString(rig.Fill(Activity("1", "1", "on the old one")))), "i1", 0);
            await rig.RepliesAsync(1);
            rig.Server.Break(1);
            await rig.OpenedAsync(3);
            AssertEqual(",s1,", String.Join(",", rig.Server.Replaces), "a broken socket is not replaced but opened anew");
            AssertFalse(running.IsCompleted);
            stop.Cancel();
            await AssertThrowsAsync<OperationCanceledException>(() => running);
        }

        private static async Task SocketOffAsync(Rig rig)
        {
            rig.Server.NextStatus.Enqueue(503);
            rig.Server.NextStatus.Enqueue(429);
            Task running = rig.Teams(ChatDeliveryEnum.Socket).ReceiveAsync(new RecordingChatReceiver());
            await rig.OpenedAsync(1);
            await rig.Server.InvokeAsync("SocketClosing", "{\"protocolVersion\":1,\"code\":\"SocketModeDisabled\",\"reason\":\"off\",\"reconnect\":false}");
            await Task.Delay(300);
            rig.Server.Break(0);
            AssertEqual("socket_mode_disabled,True", await CodeAsync(() => running));
            rig.Server.NextStatus.Enqueue(403);
            AssertEqual("http_403,True", await CodeAsync(() => rig.Teams(ChatDeliveryEnum.Socket).ReceiveAsync(new RecordingChatReceiver())));
        }

        // SERVICE stands for the address of the service.
        private static string Activity(string id, string root, string text)
        {
            return "{\"type\":\"message\",\"id\":\"" + id + "\",\"timestamp\":\"2026-12-19T10:00:00Z\",\"serviceUrl\":\"SERVICE\",\"channelId\":\"msteams\",\"from\":{\"id\":\"29:ada\",\"name\":\"Ada\",\"aadObjectId\":\"a\"},"
                + "\"conversation\":{\"isGroup\":true,\"conversationType\":\"channel\",\"tenantId\":\"" + FakeTeams.Tenant + "\",\"id\":\"19:a@thread.tacv2;messageid=" + root + "\"},\"recipient\":{\"id\":\"" + Bot + "\",\"name\":\"Armada\"},"
                + "\"textFormat\":\"plain\",\"text\":\"" + text + "\",\"attachments\":[{\"contentType\":\"text/html\",\"content\":\"<p>x</p>\"}],"
                + "\"entities\":[{\"type\":\"mention\",\"mentioned\":{\"id\":\"" + Bot + "\",\"name\":\"Armada\"},\"text\":\"<at>Armada</at>\"},{\"type\":\"clientInfo\",\"locale\":\"en-US\"}],"
                + "\"channelData\":{\"tenant\":{\"id\":\"" + FakeTeams.Tenant + "\"},\"team\":{\"id\":\"19:t@thread.tacv2\"},\"channel\":{\"id\":\"19:a@thread.tacv2\"},\"replyChain\":{\"id\":\"" + root + "\"}}}";
        }

        private static string Envelope(string id, string type, string payload)
        {
            return "{\"protocolVersion\":1,\"type\":\"" + type + "\",\"envelopeId\":\"" + id + "\",\"botKey\":\"" + FakeTeams.App + "\",\"deadlineMs\":25000,\"ackRequired\":true,\"headers\":{\"x-ms-tenant-id\":[\"" + FakeTeams.Tenant + "\"]},\"payload\":" + payload + "}";
        }

        private static string Claims(long now, string service)
        {
            return "{\"serviceurl\":\"" + service + "\",\"nbf\":" + now + ",\"exp\":" + (now + 3600) + ",\"iss\":\"https://api.botframework.com\",\"aud\":\"" + FakeTeams.App + "\"}";
        }

        private static async Task<string> CodeAsync(Func<Task> act)
        {
            try
            {
                await act().ConfigureAwait(false);
                return "none";
            }
            catch (ChatConnectorException ex)
            {
                return ex.Code + "," + ex.IsPermanent;
            }
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Rig, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                await using Rig rig = new Rig(new ChatRig(await AuthorityFixture.CreateAsync().ConfigureAwait(false)));
                await RemoteVault.AllowAsync(rig.Chat.Db, rig.Policy, EmployeeFixture.TenantA, "127.0.0.1").ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.Database });
        }

        private sealed class Rig : IAsyncDisposable
        {
            internal ChatRig Chat { get; }

            internal FakeTeams Server { get; } = new FakeTeams();

            internal OutboundAddressPolicy Policy { get; }

            internal string? Service { get; set; } = null;

            internal int Regions { get; set; } = 1;

            internal Rig(ChatRig chat)
            {
                Chat = chat;
                Policy = new OutboundAddressPolicy(chat.Db, new ArmadaSettings());
            }

            internal TeamsConnector Teams(ChatDeliveryEnum delivery = ChatDeliveryEnum.Https, string secret = FakeTeams.Secret)
            {
                ChatConnection connection = new ChatConnection { TenantId = EmployeeFixture.TenantA, Provider = ChatProviderEnum.Teams, Delivery = delivery, WorkspaceId = FakeTeams.Tenant, AppId = FakeTeams.App };
                return new TeamsConnector(new ChatConnectorContext { Connection = connection, Secret = secret, ServiceUrl = _ => Task.FromResult(Service) }, Policy, Chat.Logging, Addresses());
            }

            internal TeamsInbound Inbound()
            {
                return new TeamsInbound(Chat.Db, Chat.Intake, Policy, Chat.Time, Addresses());
            }

            internal async Task<ChatConnection> ConnectionAsync()
            {
                ChatConnection connection = await Chat.Connections.CreateAsync(Chat.Fx.Admin, new ChatConnectionRequest { Name = "teams", Provider = ChatProviderEnum.Teams, WorkspaceId = FakeTeams.Tenant, AppId = FakeTeams.App, ClientSecret = FakeTeams.Secret }).ConfigureAwait(false);
                await Chat.OfficeAsync(connection, "19:a@thread.tacv2").ConfigureAwait(false);
                return connection;
            }

            internal byte[] Fill(string activity)
            {
                return Encoding.UTF8.GetBytes(activity.Replace("SERVICE", Server.Root + "emea/"));
            }

            internal Task<int> CallAsync(TeamsInbound inbound, ChatConnection connection, string activity)
            {
                return inbound.ReceiveAsync(connection.Id, Server.Sign(Claims(Chat.Time.GetUtcNow().ToUnixTimeSeconds(), Server.Root + "emea/")), Fill(activity));
            }

            internal async Task OpenedAsync(int count)
            {
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(Server.Opened >= count)).ConfigureAwait(false), "socket " + count + " was opened");
            }

            internal async Task RepliesAsync(int count)
            {
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(Server.Replies.Count >= count)).ConfigureAwait(false), "reply " + count + " arrived");
            }

            /// <inheritdoc />
            public async ValueTask DisposeAsync()
            {
                Server.Dispose();
                await Chat.DisposeAsync().ConfigureAwait(false);
            }

            private TeamsAddresses Addresses()
            {
                return new TeamsAddresses
                {
                    Login = Server.Root + "login/", OpenId = Server.Root + "openid", Service = Server.Root + "service/", AllowsPlainHttp = true, SocketSilence = TimeSpan.FromSeconds(4),
                    Sockets = Enumerable.Range(0, Regions).Select(i => Server.Root + "connect/" + i).ToList()
                };
            }
        }
    }
}
