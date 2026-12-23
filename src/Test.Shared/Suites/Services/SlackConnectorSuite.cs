namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Chat;
    using Armada.Core.Services.Chat.Slack;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-16.2: the Slack connector against Slack on loopback.
    /// </summary>
    public sealed class SlackConnectorSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.SlackConnector";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("connect", "It learns who it is, and a wrong token, a removed app and an address the policy refuses say what to do", TestTags.Negative, ConnectAsync),
                Case("receive", "Messages, mentions, threads, files, edits and deletions are read and acknowledged, and its own and other apps' are marked", TestTags.Positive, ReceiveAsync),
                Case("not_acknowledged", "An event that could not be stored is not acknowledged", TestTags.Negative, NotAcknowledgedAsync),
                Case("sockets_are_replaced", "A socket that Slack announces to close is replaced before it ends, and one that breaks fails the connection", TestTags.Positive, ReplaceAsync),
                Case("post", "A post carries its thread and its employee's name, mentions nobody, and puts the name in the text when the app may not use another", TestTags.Positive, PostAsync),
                Case("post_failures", "A pause carries its time, a missing channel is final, and an unknown passing error is tried again", TestTags.Negative, PostFailuresAsync),
                Case("cards", "A card is blocks of plain text with buttons, and a click comes back as one", TestTags.Positive, CardsAsync),
                Case("text", "Markdown becomes the markup of Slack and back, without a way to mention", TestTags.Positive, Text)
            };
            return new TestSuiteDescriptor(SuiteId, "Slack connector (AG-16.2)", cases);
        }

        private static async Task ConnectAsync(Rig rig)
        {
            ChatIdentity identity = await rig.Slack().ConnectAsync();
            AssertEqual("T1,Example,UBOT", identity.WorkspaceId + "," + identity.WorkspaceName + "," + identity.BotUserId);
            AssertEqual("invalid_auth,True", await CodeAsync(() => rig.Slack("xoxb-wrong").ConnectAsync()));
            AssertEqual("invalid_auth,True", await CodeAsync(() => rig.Slack(null, "xapp-wrong").ReceiveAsync(new RecordingChatReceiver())));
            rig.Server.Answer("auth.test", "{\"ok\":false,\"error\":\"account_inactive\"}");
            AssertEqual("account_inactive,True", await CodeAsync(() => rig.Slack().ConnectAsync()));
            rig.Server.Answer("auth.test", "not json");
            AssertEqual("bad_answer,False", await CodeAsync(() => rig.Slack().ConnectAsync()));
            ChatChannel channel = (await rig.Slack().FindChannelAsync("C1"))!;
            AssertEqual("partners,True,", channel.Name + "," + channel.HasOutsidePeople + "," + channel.AppIsIn);
            rig.Server.Answer("conversations.info", "{\"ok\":true,\"channel\":{\"id\":\"C1\",\"name\":\"old\",\"is_member\":false,\"is_archived\":true}}");
            channel = (await rig.Slack().FindChannelAsync("C1"))!;
            AssertEqual("False,True", channel.AppIsIn + "," + channel.IsArchived);
            rig.Server.Answer("conversations.info", "{\"ok\":false,\"error\":\"channel_not_found\"}");
            AssertNull(await rig.Slack().FindChannelAsync("C9"), "Slack knows none");
            rig.Server.Answer("conversations.info", "{\"ok\":false,\"error\":\"missing_scope\"}");
            AssertEqual("missing_scope,True", await CodeAsync(() => rig.Slack().FindChannelAsync("C1")), "it does not say");
            rig.Server.Answer("conversations.list", "{\"ok\":true,\"channels\":[{\"id\":\"C1\",\"name\":\"general\"}],\"response_metadata\":{\"next_cursor\":\"page=2\"}}");
            rig.Server.Answer("conversations.list", "{\"ok\":true,\"channels\":[{\"id\":\"C2\",\"name\":\"builds\",\"is_member\":true}],\"response_metadata\":{\"next_cursor\":\"\"}}");
            channel = (await rig.Slack().FindChannelAsync("#builds"))!;
            AssertEqual("C2,builds,True", channel.Id + "," + channel.Name + "," + channel.AppIsIn, "by name, on the second page");
            AssertContains("cursor=page%3D2", rig.Server.Calls.Last());
            AssertNull(await rig.Slack().FindChannelAsync("#nowhere"), "no channel of that name");
            rig.Server.Answer("conversations.list", "{\"ok\":false,\"error\":\"missing_scope\"}");
            AssertEqual("missing_scope,True", await CodeAsync(() => rig.Slack().FindChannelAsync("#builds")), "it may not list");
            rig.Server.Answer("users.info", "{\"ok\":true,\"user\":{\"id\":\"U1\",\"name\":\"spengler\",\"real_name\":\"Egon Spengler\",\"profile\":{\"display_name\":\"\",\"real_name\":\"Egon Spengler\"}}}");
            AssertEqual("Egon Spengler", await rig.Slack().FindNameAsync("U1"), "without a display name");
            rig.Server.Answer("users.info", "{\"ok\":false,\"error\":\"user_not_found\"}");
            AssertNull(await rig.Slack().FindNameAsync("U9"), "Slack knows none");
            rig.Server.Answer("users.info", "{\"ok\":false,\"error\":\"missing_scope\"}");
            AssertEqual("missing_scope,True", await CodeAsync(() => rig.Slack().FindNameAsync("U1")));
            AssertNull(identity.MissingPermissions, "Slack named no scopes");
            rig.Server.Scopes = "chat:write,app_mentions:read,channels:history,groups:history,im:history,groups:read";
            AssertEqual("chat:write.customize,users:read,channels:read", String.Join(",", (await rig.Slack().ConnectAsync()).MissingPermissions!));
            await RemoteVault.AllowAsync(rig.Database.Driver, rig.Policy, EmployeeFixture.TenantA);
            AssertEqual("address_refused,True", await CodeAsync(() => rig.Slack().ConnectAsync()));
        }

        private static async Task ReceiveAsync(Rig rig)
        {
            SlackConnector slack = rig.Slack();
            await slack.ConnectAsync();
            RecordingChatReceiver receiver = new RecordingChatReceiver();
            using CancellationTokenSource stop = new CancellationTokenSource();
            Task running = slack.ReceiveAsync(receiver, stop.Token);
            await rig.OpenedAsync(1);
            await rig.Server.EventAsync("1", "{\"type\":\"app_mention\",\"user\":\"U1\",\"text\":\"<@UBOT> ship &lt;it&gt; with <@U2> in <#C5|builds> see <https://example.com|docs>\",\"ts\":\"10.1\",\"channel\":\"C1\",\"event_ts\":\"10.1\"}");
            await rig.Server.EventAsync("2", "{\"type\":\"message\",\"subtype\":\"file_share\",\"user\":\"U1\",\"text\":\"look\",\"ts\":\"10.2\",\"thread_ts\":\"10.1\",\"channel\":\"C1\",\"channel_type\":\"channel\",\"files\":[{\"id\":\"F1\"}]}");
            await rig.Server.EventAsync("3", "{\"type\":\"message\",\"user\":\"U1\",\"text\":\"hi\",\"ts\":\"10.3\",\"channel\":\"D1\",\"channel_type\":\"im\"}");
            await rig.Server.EventAsync("4", "{\"type\":\"message\",\"user\":\"UBOT\",\"bot_id\":\"BBOT\",\"text\":\"mine\",\"ts\":\"10.4\",\"channel\":\"C1\",\"channel_type\":\"channel\"}");
            await rig.Server.EventAsync("5", "{\"type\":\"message\",\"subtype\":\"bot_message\",\"bot_id\":\"B7\",\"text\":\"build done\",\"ts\":\"10.5\",\"channel\":\"C1\",\"channel_type\":\"channel\"}");
            await rig.Server.EventAsync("6", "{\"type\":\"message\",\"subtype\":\"message_changed\",\"channel\":\"C1\",\"ts\":\"10.6\",\"message\":{\"type\":\"message\",\"user\":\"U1\",\"text\":\"changed\",\"ts\":\"10.1\"}}");
            await rig.Server.EventAsync("7", "{\"type\":\"message\",\"subtype\":\"message_deleted\",\"channel\":\"C1\",\"ts\":\"10.7\",\"deleted_ts\":\"10.1\"}");
            await rig.Server.EventAsync("8", "{\"type\":\"message\",\"subtype\":\"channel_join\",\"user\":\"U1\",\"text\":\"joined\",\"ts\":\"10.8\",\"channel\":\"C1\"}");
            await rig.Server.SendAsync("{\"type\":\"interactive\",\"envelope_id\":\"9\",\"payload\":{\"type\":\"block_actions\"}}");
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(rig.Server.Acknowledged.Count == 9)), "every envelope is acknowledged");
            AssertEqual("{\"envelope_id\":\"1\"}", rig.Server.Acknowledged.First());
            List<ChatIncoming> events = receiver.Events.ToList();
            AssertEqual(7, events.Count);
            AssertEqual("ship <it> with @U2 in #builds see docs (https://example.com)", events[0].Text);
            AssertTrue(events[0].Mentioned && !events[0].IsDirect && events[0].ThreadId == null && events[0].AccountId == "U1");
            AssertTrue(events[1].HasFiles && events[1].ThreadId == "10.1" && !events[1].Mentioned);
            AssertTrue(events[2].IsDirect);
            AssertTrue(events[3].IsOwn && !events[3].IsBot);
            AssertTrue(events[4].IsBot && !events[4].IsOwn);
            AssertEqual("Edited,10.1,changed", events[5].Kind + "," + events[5].MessageId + "," + events[5].Text);
            AssertEqual("Deleted,10.1", events[6].Kind + "," + events[6].MessageId);
            stop.Cancel();
            await AssertThrowsAsync<OperationCanceledException>(() => running);
        }

        private static async Task NotAcknowledgedAsync(Rig rig)
        {
            SlackConnector slack = rig.Slack();
            await slack.ConnectAsync();
            RecordingChatReceiver receiver = new RecordingChatReceiver { Failure = new InvalidOperationException("the database is busy") };
            Task running = slack.ReceiveAsync(receiver);
            await rig.OpenedAsync(1);
            await rig.Server.EventAsync("1", "{\"type\":\"message\",\"user\":\"U1\",\"text\":\"hi\",\"ts\":\"1\",\"channel\":\"C1\"}");
            await AssertThrowsAsync<InvalidOperationException>(() => running);
            AssertEqual(0, rig.Server.Acknowledged.Count, "so Slack sends it again");
        }

        private static async Task ReplaceAsync(Rig rig)
        {
            SlackConnector slack = rig.Slack();
            await slack.ConnectAsync();
            RecordingChatReceiver receiver = new RecordingChatReceiver();
            Task running = slack.ReceiveAsync(receiver);
            await rig.OpenedAsync(1);
            await rig.Server.SendAsync("{\"type\":\"disconnect\",\"reason\":\"warning\",\"debug_info\":{\"host\":\"h\"}}", 0);
            await rig.OpenedAsync(2);
            await rig.Server.EventAsync("late", "{\"type\":\"message\",\"user\":\"U1\",\"text\":\"on the old one\",\"ts\":\"1\",\"channel\":\"C1\"}", 0);
            await rig.Server.EventAsync("new", "{\"type\":\"message\",\"user\":\"U1\",\"text\":\"on the new one\",\"ts\":\"2\",\"channel\":\"C1\"}", 1);
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(rig.Server.Acknowledged.Count == 2)), "both sockets are read");
            AssertEqual(2, receiver.Ready);
            rig.Server.Break(1);
            AssertEqual("unreachable,False", await CodeAsync(() => running));

            Task disabled = slack.ReceiveAsync(receiver);
            await rig.OpenedAsync(3);
            await rig.Server.SendAsync("{\"type\":\"disconnect\",\"reason\":\"link_disabled\"}");
            AssertEqual("link_disabled,True", await CodeAsync(() => disabled));
        }

        private static async Task PostAsync(Rig rig)
        {
            SlackConnector slack = rig.Slack();
            string id = await slack.SendAsync(new ChatOutgoing { ChannelId = "C1", ThreadId = "10.1", Text = "**Done** <!channel> & more", AuthorName = "VP" });
            AssertStartsWith("1700000000.", id);
            string body = rig.Server.CallsOf("chat.postMessage").Single();
            SlackPost sent = ChatHttp.Read<SlackPost>(body)!;
            AssertEqual("C1|10.1|*Done* &lt;!channel&gt; &amp; more|VP (agent)", sent.Channel + "|" + sent.ThreadTs + "|" + sent.Text + "|" + sent.Username);
            rig.Server.Answer("chat.postMessage", "{\"ok\":false,\"error\":\"missing_scope\",\"needed\":\"chat:write.customize\"}");
            await slack.SendAsync(new ChatOutgoing { ChannelId = "C1", Text = "plain", AuthorName = "VP" });
            await slack.SendAsync(new ChatOutgoing { ChannelId = "C1", Text = "again", AuthorName = "VP" });
            List<string> bodies = rig.Server.CallsOf("chat.postMessage");
            AssertEqual(4, bodies.Count, "one refusal, and it is remembered");
            AssertEqual("*VP* (agent)\nagain", ChatHttp.Read<SlackPost>(bodies[3])!.Text);
            AssertNull(ChatHttp.Read<SlackPost>(bodies[3])!.Username);
            await slack.UpdateAsync("10.9", new ChatOutgoing { ChannelId = "C1", Text = "answered", Mentions = new List<ChatMention> { new ChatMention { AccountId = "U7", Name = "Ann" } } });
            AssertStartsWith("<@U7> answered", ChatHttp.Read<SlackPost>(rig.Server.CallsOf("chat.update").Single())!.Text!);
            AssertEqual("10.9", ChatHttp.Read<SlackPost>(rig.Server.CallsOf("chat.update").Single())!.Ts);
        }

        private static async Task CardsAsync(Rig rig)
        {
            SlackConnector slack = rig.Slack();
            await slack.ConnectAsync();
            ChatOutgoing message = new ChatOutgoing { ChannelId = "C1", Text = "Ship <!channel>?", PostId = "chp_1", CardVersion = 3, Card = ConnectorCard.Create() };
            await slack.SendAsync(message);
            SlackPost sent = ChatHttp.Read<SlackPost>(rig.Server.CallsOf("chat.postMessage").Single())!;
            AssertEqual("header,section,section,actions", String.Join(",", sent.Blocks!.Select(b => b.Type)));
            AssertTrue(sent.Blocks!.Where(b => b.Text != null).All(b => b.Text!.Type == "plain_text"), "nothing in it can mention or link");
            AssertEqual("Ship <!channel>?", sent.Blocks![0].Text!.Text);
            SlackButton deny = sent.Blocks[3].Elements![0];
            AssertEqual("Deny|deny|armada|chp_1|3|deny", deny.Text!.Text + "|" + deny.ActionId + "|" + deny.Value);
            AssertEqual("https://armada.example/x", sent.Blocks[3].Elements![1].Url);
            message.Card = new ChatCard { Title = new string('t', 400), Outcome = "Deny: Ada" };
            await slack.UpdateAsync("10.9", message);
            sent = ChatHttp.Read<SlackPost>(rig.Server.CallsOf("chat.update").Single())!;
            AssertEqual("header,section", String.Join(",", sent.Blocks!.Select(b => b.Type)), "nothing is left to click");
            AssertEqual(150, sent.Blocks![0].Text!.Text.Length);

            RecordingChatReceiver receiver = new RecordingChatReceiver();
            using CancellationTokenSource stop = new CancellationTokenSource();
            Task running = slack.ReceiveAsync(receiver, stop.Token);
            await rig.OpenedAsync(1);
            string head = "{\"type\":\"interactive\",\"accepts_response_payload\":true,\"envelope_id\":\"ID\",\"payload\":{\"type\":\"block_actions\",\"user\":{\"id\":\"U1\",\"team_id\":\"T1\"},\"channel\":{\"id\":\"C1\",\"name\":\"x\"},\"message\":{\"type\":\"message\",\"ts\":\"10.9\"},\"actions\":[{\"type\":\"button\",\"action_ts\":\"11.ID\"";
            await rig.Server.SendAsync(head.Replace("ID", "1", StringComparison.Ordinal) + ",\"action_id\":\"deny\",\"value\":\"" + deny.Value + "\"}]}}");
            await rig.Server.SendAsync(head.Replace("ID", "2", StringComparison.Ordinal) + ",\"action_id\":\"open\"}]}}");
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(rig.Server.Acknowledged.Count == 2)), "both are acknowledged");
            ChatIncoming click = receiver.Events.Single();
            AssertEqual("Action|C1|10.9|U1|U1:11.1|" + deny.Value, click.Kind + "|" + click.ChannelId + "|" + click.MessageId + "|" + click.AccountId + "|" + click.ActionId + "|" + click.Text);
            stop.Cancel();
            await AssertThrowsAsync<OperationCanceledException>(() => running);
        }

        private static async Task PostFailuresAsync(Rig rig)
        {
            SlackConnector slack = rig.Slack();
            ChatOutgoing message = new ChatOutgoing { ChannelId = "C1", Text = "x" };
            rig.Server.Answer("chat.postMessage", "429:7");
            try
            {
                await slack.SendAsync(message);
                throw new InvalidOperationException("no pause");
            }
            catch (ChatConnectorException ex)
            {
                AssertEqual(ChatConnectorException.Limited, ex.Code);
                AssertEqual(7.0, ex.RetryAfter!.Value.TotalSeconds);
                AssertFalse(ex.IsPermanent);
            }

            rig.Server.Answer("chat.postMessage", "{\"ok\":false,\"error\":\"not_in_channel\"}");
            AssertEqual("not_in_channel,True", await CodeAsync(() => slack.SendAsync(message)));
            rig.Server.Answer("chat.postMessage", "{\"ok\":false,\"error\":\"internal_error\"}");
            AssertEqual("internal_error,False", await CodeAsync(() => slack.SendAsync(message)));
            rig.Server.Dispose();
            AssertEqual("unreachable,False", await CodeAsync(() => slack.SendAsync(message)));
        }

        private static Task Text(Rig rig)
        {
            AssertEqual("*Title*\n\u2022 one *two*\n```\na **b** &lt;c&gt;\n```\n<https://example.com|docs>", SlackText.FromMarkdown("## Title\n- one **two**\n```csharp\na **b** <c>\n```\n[docs](https://example.com)"));
            AssertEqual("&lt;@U1&gt; &lt;!here&gt;", SlackText.FromMarkdown("<@U1> <!here>"));
            AssertEqual("@here hello", SlackText.ToPlain("<!here> hello", "UBOT", out bool mentioned));
            AssertFalse(mentioned);
            AssertEqual("", SlackText.ToPlain("<@UBOT|armada>", "UBOT", out mentioned));
            AssertTrue(mentioned);
            return Task.CompletedTask;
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
                using Rig rig = new Rig(await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false));
                await rig.Database.Driver.Tenants.CreateAsync(new TenantMetadata(EmployeeFixture.TenantA) { Id = EmployeeFixture.TenantA }).ConfigureAwait(false);
                await RemoteVault.AllowAsync(rig.Database.Driver, rig.Policy, EmployeeFixture.TenantA, "127.0.0.1").ConfigureAwait(false);
                await body(rig).ConfigureAwait(false);
            }, tags: new List<string> { tag, TestTags.Database });
        }

        private sealed class Rig : IDisposable
        {
            internal TestDatabase Database { get; }

            internal FakeSlack Server { get; } = new FakeSlack();

            internal OutboundAddressPolicy Policy { get; }

            private readonly LoggingModule _Logging = LocalLogging.Create(true);

            internal Rig(TestDatabase database)
            {
                Database = database;
                _Logging.Settings.EnableConsole = false;
                Policy = new OutboundAddressPolicy(database.Driver, new ArmadaSettings());
            }

            internal SlackConnector Slack(string? bot = null, string? app = null)
            {
                ChatConnection connection = new ChatConnection { TenantId = EmployeeFixture.TenantA, Provider = ChatProviderEnum.Slack };
                return new SlackConnector(new ChatConnectorContext { Connection = connection, Secret = bot ?? FakeSlack.BotToken, AppSecret = app ?? FakeSlack.AppToken }, Policy, _Logging, Server.BaseUrl) { KeepAlive = TimeSpan.FromSeconds(1) };
            }

            internal async Task OpenedAsync(int count)
            {
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(Server.Opened >= count)).ConfigureAwait(false), "socket " + count + " was opened");
            }

            /// <inheritdoc />
            public void Dispose()
            {
                Server.Dispose();
                Database.Dispose();
            }
        }
    }
}
