namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server for Slack and Microsoft Teams: connections, the channel check, links, the
    /// test post, linked accounts and manifests, on the fixture's scripted chat service.
    /// </summary>
    public sealed class ClientContractChatSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.Contract.Chat";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("connections", "Chat connections: create, connect, read by name, list, turn off, delete", ConnectionsAsync),
                Case("links_and_posts", "Chat links: check a channel, link it, change the link, post a test that arrives, list the post, delete", LinksAsync),
                Case("people", "Chat accounts: a code sent to the app links the account of its person, and unlinking removes it", PeopleAsync),
                Case("manifest", "Chat manifests: the one for Slack carries the name, the one for Teams the address of its connection", ManifestAsync)
            };
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: Slack and Microsoft Teams", cases: cases);
        }

        private static async Task ConnectionsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            ChatConnection created = await ConnectAsync(c);
            AssertTrue(created.Id.StartsWith(Constants.ChatConnectionIdPrefix, StringComparison.Ordinal), "created id");
            AssertTrue(created.HasCredentials, "the credentials are kept");
            AssertEqual("Scripted", created.WorkspaceName, "the name that the service gave");
            AssertTrue(fx.Chat.Opened.Any(o => o.Secret == "xoxb-" + created.Name && o.AppSecret == "xapp-" + created.Name), "opened with its credentials");
            AssertEqual(created.Id, (await c.Chat.GetConnectionAsync(created.Name))!.Id, "read by name");
            AssertTrue((await c.Chat.EnumerateConnectionsAsync(new ChatConnectionEnumerateRequest { MaxResults = 100 }))!.Objects.Any(x => x.Id == created.Id), "listed");

            ChatConnection off = (await c.Chat.UpdateConnectionAsync(created.Id, new ChatConnectionRequest { Enabled = false }))!;
            AssertFalse(off.Enabled, "turned off");
            AssertEqual(created.Name, off.Name, "a change leaves the rest");
            await UntilAsync(async () => (await c.Chat.GetConnectionAsync(created.Id))!.State == ChatConnectionStateEnum.Off, "the connection is closed");

            await c.Chat.DeleteConnectionAsync(created.Id);
            await ClientContract.ExpectErrorAsync(() => c.Chat.GetConnectionAsync(created.Id), "deleted", 404, 404);
        }

        private static async Task LinksAsync(ArmadaClient c, E2EServerFixture fx)
        {
            ChatConnection connection = await ConnectAsync(c);
            string channel = "C" + ClientContract.Suffix().ToUpperInvariant();
            fx.Chat.Channels[channel] = new ChatChannel { Id = channel, Name = "builds", AppIsIn = true };
            ChatChannelCheck check = (await c.Chat.CheckChannelAsync(connection.Id, channel))!;
            AssertTrue(check.Ready, check.Message);
            AssertEqual("builds", check.Name, "the channel's name");

            ChatLink link = (await c.Chat.CreateLinkAsync(new ChatLinkRequest { ConnectionId = connection.Id, ChannelId = channel, Kind = ChatLinkKindEnum.NeedsYou }))!;
            AssertTrue(link.Id.StartsWith(Constants.ChatLinkIdPrefix, StringComparison.Ordinal), "created id");
            AssertEqual("builds", link.ChannelName, "the service named the channel");
            AssertEqual("linked", (await c.Chat.CheckChannelAsync(connection.Id, channel))!.Code, "a channel is linked once");
            AssertEqual(ChatShowEnum.Full, (await c.Chat.UpdateLinkAsync(link.Id, new ChatLinkRequest { Show = ChatShowEnum.Full }))!.Show, "the answer has the change");
            AssertEqual(ChatShowEnum.Full, (await c.Chat.GetLinkAsync(link.Id))!.Show, "the change is stored");
            AssertEqual(link.Id, (await c.Chat.EnumerateLinksAsync(new ChatLinkEnumerateRequest { ConnectionId = connection.Id }))!.Objects.Single().Id, "listed by its connection");

            ChatPost test = (await c.Chat.TestLinkAsync(link.Id))!;
            AssertEqual(link.Id, test.LinkId, "a post of this link");
            await UntilAsync(async () => (await PostsAsync(c, connection, ChatPostStateEnum.Sent)).Any(p => p.Id == test.Id && p.ProviderMessageId != null), "the post is shown as sent");
            AssertTrue(fx.Chat.Sent.Any(m => m.ChannelId == channel && m.Text == test.Text), "the service received it");
            AssertEqual(0, (await PostsAsync(c, connection, ChatPostStateEnum.Undelivered)).Count, "the filter is used");

            await c.Chat.DeleteLinkAsync(link.Id);
            await ClientContract.ExpectErrorAsync(() => c.Chat.GetLinkAsync(link.Id), "deleted", 404, 404);
            await c.Chat.DeleteConnectionAsync(connection.Id);
        }

        private static async Task PeopleAsync(ArmadaClient c, E2EServerFixture fx)
        {
            ChatConnection connection = await ConnectAsync(c);
            ChatLinkCodeResult code = (await c.Chat.CreateLinkCodeAsync(connection.Id))!;
            AssertTrue(code.ExpiresUtc > DateTime.UtcNow, "still good");
            AssertContains(code.Code, code.Instruction);

            string account = "U" + ClientContract.Suffix();
            fx.Chat.Deliver(new ChatIncoming { MessageId = account, ChannelId = "D" + account, IsDirect = true, AccountId = account, AccountName = "Contract", Text = "link " + code.Code });
            await UntilAsync(async () => (await PeopleOfAsync(c, connection)).Count == 1, "the account is linked");
            ChatPerson person = (await PeopleOfAsync(c, connection)).Single();
            AssertEqual(account, person.AccountId, "the account that sent the code");
            AssertEqual((await c.Auth.WhoamiAsync())!.User!.Id, person.UserId, "the person who asked for the code");

            await c.Chat.UnlinkAccountAsync(person.Id);
            AssertEqual(0, (await PeopleOfAsync(c, connection)).Count, "unlinked");
            await c.Chat.DeleteConnectionAsync(connection.Id);
        }

        private static async Task ManifestAsync(ArmadaClient c, E2EServerFixture fx)
        {
            ChatAppManifest slack = (await c.Chat.GetManifestAsync(ChatProviderEnum.Slack, "Contract & Co"))!;
            AssertEqual(ChatProviderEnum.Slack, slack.Provider, "provider");
            AssertContains("\"name\": \"Contract & Co\"", slack.Content);

            ChatConnection teams = (await c.Chat.CreateConnectionAsync(new ChatConnectionRequest
            {
                Name = "teams-" + ClientContract.Suffix(), Provider = ChatProviderEnum.Teams, WorkspaceId = Guid.NewGuid().ToString("D"), AppId = Guid.NewGuid().ToString("D"), ClientSecret = "scripted", Enabled = false
            }))!;
            ChatAppManifest package = (await c.Chat.GetManifestAsync(ChatProviderEnum.Teams, null, teams.Id, null, "https://armada.example.com"))!;
            AssertEqual("https://armada.example.com/api/v1/chat/connections/" + teams.Id + "/teams", package.MessagingEndpoint, "where Teams calls");
            AssertContains(teams.AppId!, package.Content);
            AssertFalse(String.IsNullOrEmpty(package.Package), "a package to upload");
            await c.Chat.DeleteConnectionAsync(teams.Id);
        }

        // The scripted service is one app, which one connection holds at a time: every case deletes its own.
        private static async Task<ChatConnection> ConnectAsync(ArmadaClient c)
        {
            string name = "contract-" + ClientContract.Suffix();
            ChatConnection created = (await c.Chat.CreateConnectionAsync(new ChatConnectionRequest { Name = name, Provider = ChatProviderEnum.Slack, BotToken = "xoxb-" + name, AppToken = "xapp-" + name }))!;
            await UntilAsync(async () => (await c.Chat.GetConnectionAsync(created.Id))!.State == ChatConnectionStateEnum.Connected, "connected");
            return (await c.Chat.GetConnectionAsync(created.Id))!;
        }

        private static async Task<List<ChatPost>> PostsAsync(ArmadaClient c, ChatConnection connection, ChatPostStateEnum state)
        {
            return (await c.Chat.EnumeratePostsAsync(new ChatPostEnumerateRequest { ConnectionId = connection.Id, State = state }))!.Objects;
        }

        private static async Task<List<ChatPerson>> PeopleOfAsync(ArmadaClient c, ChatConnection connection)
        {
            return (await c.Chat.EnumeratePeopleAsync(new ChatPersonEnumerateRequest { ConnectionId = connection.Id }))!.Objects;
        }

        private static async Task UntilAsync(Func<Task<bool>> condition, string what)
        {
            AssertTrue(await AskTestHarness.WaitUntilAsync(condition), what);
        }

        private TestCaseDescriptor Case(string id, string name, Func<ArmadaClient, E2EServerFixture, Task> body)
        {
            return ClientContract.Case(Suite, this, id, name, body);
        }
    }
}
