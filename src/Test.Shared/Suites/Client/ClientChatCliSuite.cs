namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Chat;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// <c>armada chat</c> (AG-16.17): lists at 80 columns, credentials that are never arguments or output, channels from their links, and a test that tells the truth.
    /// </summary>
    public sealed class ClientChatCliSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.ChatCli";
        private const string BotToken = "xoxb-1-secret-value";
        private const string AppToken = "xapp-1-secret-value";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "CLI Slack and Teams", cases: new List<TestCaseDescriptor>
            {
                Case("lists", "Connections, channels, accounts and posts fit 80 columns, keep their IDs whole and speak in words", ListsAsync),
                Case("credentials", "Tokens come from files; none is an argument or is printed, and a swapped or missing one changes nothing", CredentialsAsync),
                Case("link", "A channel is linked from its copied link; a bare name is refused; a test that did not arrive fails", LinkAsync),
                Case("account", "A person gets a code for their own account and unlinks it by name", AccountAsync),
                Case("addresses", "The channel is read out of the links that Slack and Teams copy", AddressesAsync)
            });
        }

        private static async Task ListsAsync()
        {
            using HelmStubServer server = new HelmStubServer(TuiChatFixtures.Server());
            string connections = await server.FitsAsync("chat-connections", "chat", "connection", "list").ConfigureAwait(false);
            foreach (string text in new[] { TuiChatFixtures.Slack, TuiChatFixtures.Teams, "Needs you to act" }) AssertContains(text, connections);
            AssertFalse(connections.Contains("invalid_auth", StringComparison.Ordinal), "no codes");
            string links = await server.FitsAsync("chat-links", "chat", "link", "list").ConfigureAwait(false);
            foreach (string text in new[] { TuiChatFixtures.Office, TuiChatFixtures.Direct, "#builds", "Direct messages" }) AssertContains(text, links);
            string people = await server.FitsAsync("chat-people", "chat", "person", "list").ConfigureAwait(false);
            foreach (string text in new[] { TuiChatFixtures.Person, "dana", "acme" }) AssertContains(text, people);
            string posts = await server.FitsAsync("chat-posts", "chat", "post", "list").ConfigureAwait(false);
            foreach (string text in new[] { TuiChatFixtures.Refused, "Not delivered" }) AssertContains(text, posts);
            await server.FitsAsync("chat-connection", "chat", "connection", "show", "acme").ConfigureAwait(false);
            await server.FitsAsync("chat-link", "chat", "link", "show", "#builds").ConfigureAwait(false);
        }

        private static async Task CredentialsAsync()
        {
            StubHttpHandler stub = TuiChatFixtures.Server();
            using HelmStubServer server = new HelmStubServer(stub);
            string folder = Directory.CreateTempSubdirectory("armada-chat-").FullName;
            string bot = Path.Combine(folder, "bot.txt");
            string app = Path.Combine(folder, "app.txt");
            await File.WriteAllTextAsync(bot, BotToken + "\n").ConfigureAwait(false);
            await File.WriteAllTextAsync(app, AppToken + "\n").ConfigureAwait(false);
            HelmCliRun missing = await server.RunAsync("chat-missing", "chat", "connection", "add", "acme", "--provider", "Slack", "--app-token-file", app).ConfigureAwait(false);
            AssertEqual(1, missing.ExitCode, "no bot token and nobody to ask");
            AssertContains("--bot-token-file", missing.StandardError + missing.Output);
            HelmCliRun swapped = await server.RunAsync("chat-swapped", "chat", "connection", "add", "acme", "--provider", "Slack", "--app-token-file", bot, "--bot-token-file", app).ConfigureAwait(false);
            AssertTrue(swapped.ExitCode != 0, "swapped tokens");
            AssertContains("This is the bot token", swapped.StandardError + swapped.Output + swapped.StandardOutput);
            AssertEqual(0, stub.CountFor("POST", "/api/v1/chat/connections"), "nothing was sent");
            HelmCliRun added = await server.RunAsync("chat-added", "chat", "connection", "add", "acme", "--provider", "Slack", "--app-token-file", app, "--bot-token-file", bot).ConfigureAwait(false);
            AssertEqual(0, added.ExitCode, added.StandardError + added.Output);
            ChatConnectionRequest sent = stub.LastBody<ChatConnectionRequest>("POST", "/api/v1/chat/connections");
            AssertEqual(BotToken, sent.BotToken, "bot token");
            AssertEqual(AppToken, sent.AppToken, "app-level token");
            foreach (HelmCliRun run in new[] { missing, swapped, added })
            {
                string all = run.Output + run.StandardOutput + run.StandardError;
                AssertFalse(all.Contains(BotToken, StringComparison.Ordinal) || all.Contains(AppToken, StringComparison.Ordinal), "a token is never printed");
            }

            Directory.Delete(folder, true);
            IEnumerable<string> options = typeof(Armada.Helm.Commands.ChatConnectionFieldSettings).GetProperties().Select(p => p.Name);
            foreach (string name in new[] { "BotToken", "AppToken", "ClientSecret" }) AssertFalse(options.Contains(name), name + " is no option");
        }

        private static async Task LinkAsync()
        {
            StubHttpHandler stub = TuiChatFixtures.Server();
            stub.Json("POST", "/api/v1/chat/links/" + TuiChatFixtures.Direct + "/test", Armada.Client.ArmadaJson.Serialize(TuiChatFixtures.Posts()[1]));
            using HelmStubServer server = new HelmStubServer(stub);
            HelmCliRun named = await server.RunAsync("chat-link-name", "chat", "link", "add", "acme", "#builds", "--kind", "Office", "--employee", "Ava").ConfigureAwait(false);
            AssertTrue(named.ExitCode != 0, "a bare name");
            AssertEqual(0, stub.CountFor("POST", "/api/v1/chat/links"), "nothing was sent");
            await server.FitsAsync("chat-link-add", "chat", "link", "add", "acme", "https://acme.slack.com/archives/C0123456789", "--kind", "Office", "--employee", "Ava", "--person", "admin@armada").ConfigureAwait(false);
            ChatLinkRequest sent = stub.LastBody<ChatLinkRequest>("POST", "/api/v1/chat/links");
            AssertEqual("C0123456789", sent.ChannelId, "channel");
            AssertEqual("Ava", sent.Employee, "employee");
            AssertEqual(ChatPostersEnum.NamedPeople, sent.Posters, "named people");
            AssertEqual("usr_admin", String.Join(",", sent.UserIds!), "the person by email");
            AssertContains("Sent", await server.FitsAsync("chat-test", "chat", "link", "test", TuiChatFixtures.Office).ConfigureAwait(false));
            HelmCliRun refused = await server.RunAsync("chat-test-refused", "chat", "link", "test", TuiChatFixtures.Direct).ConfigureAwait(false);
            AssertEqual(1, refused.ExitCode, "not delivered is a failure");
            AssertContains("The app is not in this channel", refused.Output);
        }

        private static async Task AccountAsync()
        {
            StubHttpHandler stub = TuiChatFixtures.Server();
            using HelmStubServer server = new HelmStubServer(stub);
            AssertContains(TuiChatFixtures.Code, await server.FitsAsync("chat-code", "chat", "person", "link", "acme").ConfigureAwait(false));
            HelmCliRun asked = await server.RunAsync("chat-unlink-ask", "chat", "person", "unlink", "dana").ConfigureAwait(false);
            AssertEqual(1, asked.ExitCode, "without a terminal it needs --yes");
            AssertEqual(0, stub.CountFor("DELETE", "/api/v1/chat/people/" + TuiChatFixtures.Person), "not yet");
            await server.FitsAsync("chat-unlink", "chat", "person", "unlink", "dana", "--yes").ConfigureAwait(false);
            AssertEqual(1, stub.CountFor("DELETE", "/api/v1/chat/people/" + TuiChatFixtures.Person), "unlinked");
        }

        private static Task AddressesAsync()
        {
            AssertEqual("C0123456789", ChatChannelAddress.Read(ChatProviderEnum.Slack, "https://acme.slack.com/archives/C0123456789/p1700000000000000?thread_ts=1"), "a message's link");
            AssertEqual("G0123456789", ChatChannelAddress.Read(ChatProviderEnum.Slack, "https://app.slack.com/client/T0123456789/G0123456789"), "the address in a browser");
            AssertEqual("C0123456789", ChatChannelAddress.Read(ChatProviderEnum.Slack, " C0123456789 "), "the ID");
            AssertEqual(ChatLink.Direct, ChatChannelAddress.Read(ChatProviderEnum.Slack, "Direct"), "direct messages");
            AssertEqual("19:abc123@thread.tacv2", ChatChannelAddress.Read(ChatProviderEnum.Teams, "https://teams.microsoft.com/l/channel/19%3Aabc123%40thread.tacv2/General?groupId=1&tenantId=2"), "a Teams link");
            foreach (string text in new[] { "", "#builds", "builds", "https://acme.slack.com/", "19:abc123@thread.tacv2" }) AssertTrue(ChatChannelAddress.Read(ChatProviderEnum.Slack, text) == null, "no channel: " + text);
            return Task.CompletedTask;
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> body)
        {
            return new TestCaseDescriptor(Suite, id, name, _ => body(), tags: new[] { TestTags.Positive });
        }
    }
}
