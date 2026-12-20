namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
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
                Case("link", "A channel is linked from its copied link; what is in the way is said; a test that did not arrive fails", LinkAsync),
                Case("account", "A person gets a code for their own account and unlinks it by name", AccountAsync),
                Case("grant", "Writing first in a channel is given by the channel's name, says where and how often, and where it does not count", GrantAsync),
                Case("manifest", "The manifest is printed and the Teams package saved; an existing file is kept", ManifestAsync),
                Case("teams_waits_for_microsoft", "A Teams connection over HTTPS that Microsoft never called says that it waits for Microsoft, and what to check", TeamsWaitsAsync),
                Case("admiral_version", "armada status names the Admiral's version and commit, which go into the evidence of the exit check", VersionAsync),
                Case("public_address", "config set takes the public address that Teams calls, refuses one that is no address, and clears it when empty", PublicAddressAsync)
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
            HelmCliRun added = await server.RunAsync("chat-link-add", "chat", "link", "add", "acme", "https://acme.slack.com/archives/C0123456789", "--kind", "Office", "--employee", "Ava", "--person", "admin@armada").ConfigureAwait(false);
            AssertEqual(0, added.ExitCode, added.StandardError + added.Output);
            AssertContains("The app is not in this channel", added.StandardError + added.Output);
            ChatLinkRequest sent = stub.LastBody<ChatLinkRequest>("POST", "/api/v1/chat/links");
            AssertEqual("C0123456789", sent.ChannelId, "channel");
            AssertEqual("Ava", sent.Employee, "employee");
            AssertEqual(ChatPostersEnum.NamedPeople, sent.Posters, "named people");
            AssertEqual("usr_admin", String.Join(",", sent.UserIds!), "the person by email");
            AssertTrue(sent.AnswerKinds == null, "an office answers no cards");
            string path = "/api/v1/chat/links/" + TuiChatFixtures.Direct;
            HelmCliRun answers = await server.RunAsync("chat-link-answers", "chat", "link", "update", TuiChatFixtures.Direct, "--answer-kind", "failed,landing_failed", "--answer-kind", "failed").ConfigureAwait(false);
            AssertEqual(0, answers.ExitCode, answers.StandardError + answers.Output);
            AssertEqual("failed,landing_failed", String.Join(",", stub.LastBody<ChatLinkRequest>("PUT", path).AnswerKinds!), "the kinds, once each");
            AssertContains("Answered only in Armada", answers.Output.Replace("\n", ""));
            await server.RunAsync("chat-link-answers-none", "chat", "link", "update", TuiChatFixtures.Direct, "--answer-kind", "none").ConfigureAwait(false);
            AssertEqual(0, stub.LastBody<ChatLinkRequest>("PUT", path).AnswerKinds!.Count, "none lets nobody answer from chat");
            await server.RunAsync("chat-link-show-only", "chat", "link", "update", TuiChatFixtures.Direct, "--show", "Full").ConfigureAwait(false);
            AssertTrue(stub.LastBody<ChatLinkRequest>("PUT", path).AnswerKinds == null, "left out, the kinds are kept");
            AssertContains("Answered in chat: nothing, only in Armada", await server.FitsAsync("chat-link-show-answers", "chat", "link", "show", TuiChatFixtures.Direct).ConfigureAwait(false));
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

        private static async Task GrantAsync()
        {
            StubHttpHandler stub = TuiChatFixtures.Server();
            string path = "/api/v1/employees/emp_reviewer/authority";
            stub.Json("GET", "/api/v1/employees/emp_reviewer", ArmadaJson.Serialize(new Employee("Reviewer", "Review.") { Id = "emp_reviewer" }));
            stub.Json("POST", path, ArmadaJson.Serialize(new AuthorityItem { Id = "aut_1", EmployeeId = "emp_reviewer", Kind = AuthorityKindEnum.UseChat, RatePerHour = 3, Scopes = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Channel, TuiChatFixtures.Office), new AuthorityScope(AuthorityScopeKindEnum.Channel, TuiChatFixtures.Teams) } }));
            using HelmStubServer server = new HelmStubServer(stub);
            string shown = (await server.FitsAsync("chat-grant", "authority", "grant", "emp_reviewer", "UseChat", "--scope", "Channel=#Builds", "--scope", "Channel=contoso-partners", "--rate", "3").ConfigureAwait(false)).Replace("\n", " ").Replace("  ", " ");
            AssertContains("may now write first, without asking, in #builds, every linked channel of contoso-partners: at most", shown);
            AssertContains("at most 3 posts an hour", shown);
            AssertContains("People from outside read #builds", shown);
            AuthorityGrantRequest sent = stub.LastBody<AuthorityGrantRequest>("POST", path);
            AssertEqual(TuiChatFixtures.Office + "," + TuiChatFixtures.Teams, String.Join(",", sent.Scopes.Select(s => s.Value)), "ids of what was named");
            HelmCliRun refused = await server.RunAsync("chat-grant-nowhere", "authority", "grant", "emp_reviewer", "UseChat", "--scope", "Channel=#nowhere").ConfigureAwait(false);
            AssertTrue(refused.ExitCode != 0, "no such channel");
            AssertContains("armada chat link list", (refused.StandardError + refused.Output).Replace("\n", " "));
            refused = await server.RunAsync("chat-grant-nothing", "authority", "grant", "emp_reviewer", "UseChat").ConfigureAwait(false);
            AssertContains("Say in which channel", refused.StandardError + refused.Output);
        }

        private static async Task ManifestAsync()
        {
            AssertEqual("#builds", ChatChannelReference.Read(ChatProviderEnum.Slack, " #Builds "), "the server looks a name up");
            AssertThrows<ArgumentException>(() => ChatChannelReference.Read(ChatProviderEnum.Teams, "#builds"));
            using HelmStubServer server = new HelmStubServer(TuiChatFixtures.Server());
            HelmCliRun printed = await server.RunAsync("chat-manifest", "chat", "manifest", "slack").ConfigureAwait(false);
            AssertEqual(0, printed.ExitCode, printed.StandardError + printed.Output);
            AssertContains("display_information", printed.Output + printed.StandardOutput);
            string hint = (printed.StandardError + printed.Output).Replace("\n", " ");
            foreach (string step in new[] { "App-Level Tokens", "connections:write", "xapp-", "Install to Workspace", "xoxb-" }) AssertContains(step, hint, "the hint says how to get both tokens");
            string folder = Directory.CreateTempSubdirectory("armada-chat-").FullName;
            string path = Path.Combine(folder, "armada-teams.zip");
            HelmCliRun saved = await server.RunAsync("chat-manifest-teams", "chat", "manifest", "Teams", "--connection", TuiChatFixtures.Teams, "--output", path).ConfigureAwait(false);
            AssertEqual(0, saved.ExitCode, saved.StandardError + saved.Output);
            AssertEqual(4, (await File.ReadAllBytesAsync(path).ConfigureAwait(false)).Length, "the package, not the text");
            AssertContains("https://armada.example.com/api/v1/chat/teams/", (saved.StandardError + saved.Output).Replace("\n", ""));
            HelmCliRun again = await server.RunAsync("chat-manifest-again", "chat", "manifest", "Teams", "--connection", TuiChatFixtures.Teams, "--output", path).ConfigureAwait(false);
            AssertEqual(1, again.ExitCode, "an existing file is kept");
            Directory.Delete(folder, true);
            await server.FitsAsync("chat-connection-teams", "chat", "connection", "show", TuiChatFixtures.Teams).ConfigureAwait(false);
        }

        private static async Task TeamsWaitsAsync()
        {
            StubHttpHandler stub = TuiChatFixtures.Server();
            ChatConnection waiting = new ChatConnection { Id = "chc_waiting0000000000000000", Name = "contoso", Provider = ChatProviderEnum.Teams, Delivery = ChatDeliveryEnum.Https, State = ChatConnectionStateEnum.Connected, HasCredentials = true, InboundPath = "/api/v1/chat/teams/chc_waiting0000000000000000" };
            stub.Json("GET", "/api/v1/chat/connections/" + waiting.Id, ArmadaJson.Serialize(waiting));
            using HelmStubServer server = new HelmStubServer(stub);
            string shown = System.Text.RegularExpressions.Regex.Replace(await server.FitsAsync("chat-connection-waiting", "chat", "connection", "show", waiting.Id).ConfigureAwait(false), "\\s+", " ");
            AssertContains("Waiting for Microsoft", shown);
            AssertContains("Microsoft has not called yet. Check the messaging endpoint and the public address.", shown);
            waiting.LastEventUtc = DateTime.UtcNow;
            stub.Json("GET", "/api/v1/chat/connections/" + waiting.Id, ArmadaJson.Serialize(waiting));
            string called = await server.FitsAsync("chat-connection-called", "chat", "connection", "show", waiting.Id).ConfigureAwait(false);
            AssertFalse(called.Contains("Waiting for Microsoft", StringComparison.Ordinal), called);
        }

        private static async Task VersionAsync()
        {
            StubHttpHandler stub = TuiChatFixtures.Server();
            stub.Json("GET", "/api/v1/status", ArmadaJson.Serialize(new ArmadaStatus()));
            using HelmStubServer server = new HelmStubServer(stub);
            stub.Json("GET", "/api/v1/status/health", "{\"Status\":\"healthy\",\"Version\":\"2.0.0\",\"ContractVersion\":\"2.0\",\"CommitHash\":\"4ee0749e5c70ada40cbd9623bc9a35eb068c3074\"}");
            HelmCliRun run = await server.RunAsync("status-version", "status", "--all").ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.StandardError + run.Output);
            AssertContains("Admiral 2.0.0, commit 4ee0749e5c70", (run.Output + run.StandardOutput).Replace("\n", " "));
            HelmCliRun admiral = await server.RunAsync("server-status-version", "server", "status").ConfigureAwait(false);
            AssertEqual(0, admiral.ExitCode, admiral.StandardError + admiral.Output);
            AssertContains("Version: 2.0.0, commit 4ee0749e5c70", (admiral.Output + admiral.StandardOutput).Replace("\n", " "));
        }

        private static async Task PublicAddressAsync()
        {
            string path = Armada.Core.Settings.ArmadaSettings.DefaultSettingsPath;
            string? before = File.Exists(path) ? await File.ReadAllTextAsync(path).ConfigureAwait(false) : null;
            try
            {
                HelmCliRun set = await HelmCliHarness.RunHandledAsync(new[] { "config", "set", "a2a.publicBaseUrl", "https://armada.example.com/" }).ConfigureAwait(false);
                AssertEqual(0, set.ExitCode, set.StandardError + set.Output);
                AssertEqual("https://armada.example.com", (await Armada.Core.Settings.ArmadaSettings.LoadAsync().ConfigureAwait(false)).A2A.PublicBaseUrl);
                AssertContains("restart", (set.Output + set.StandardOutput + set.StandardError).ToLowerInvariant(), "the Admiral reads it when it starts");
                HelmCliRun wrong = await HelmCliHarness.RunHandledAsync(new[] { "config", "set", "a2a.publicBaseUrl", "armada.example.com" }).ConfigureAwait(false);
                AssertEqual(1, wrong.ExitCode, "no address");
                AssertContains("absolute http or https URL", wrong.StandardError + wrong.Output);
                AssertEqual("https://armada.example.com", (await Armada.Core.Settings.ArmadaSettings.LoadAsync().ConfigureAwait(false)).A2A.PublicBaseUrl, "kept");
                HelmCliRun cleared = await HelmCliHarness.RunHandledAsync(new[] { "config", "set", "a2a.publicBaseUrl", "" }).ConfigureAwait(false);
                AssertEqual(0, cleared.ExitCode, cleared.StandardError + cleared.Output);
                AssertNull((await Armada.Core.Settings.ArmadaSettings.LoadAsync().ConfigureAwait(false)).A2A.PublicBaseUrl);
            }
            finally
            {
                if (before == null) File.Delete(path);
                else await File.WriteAllTextAsync(path, before).ConfigureAwait(false);
            }
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> body)
        {
            return new TestCaseDescriptor(Suite, id, name, _ => body(), tags: new[] { TestTags.Positive });
        }
    }
}
