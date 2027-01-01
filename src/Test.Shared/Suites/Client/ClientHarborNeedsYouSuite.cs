namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Harbor;
    using Armada.Core.Hosting;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What the Harbor app tells its person (AG-5.27): the count, the notices under the person's delivery preferences, and the
    /// commands that show them.
    /// </summary>
    public sealed class ClientHarborNeedsYouSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.HarborNeedsYou";
        private const string Url = "http://localhost:1";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(Suite, "What the Harbor app tells its person", new List<TestCaseDescriptor>
            {
                Case("notices", "The first tier is told once, more than one together, and the count holds every item", NoticesAsync),
                Case("preferences", "Delivery preferences and quiet hours hold a notice; an item still waiting when quiet hours end is told then", PreferencesAsync),
                Case("question_link", "A question opens its card in the conversation, from the tray and from the notice; other links stay as they are", QuestionLinkAsync),
                Case("question_among_others", "A question's link does not outlive it, does not reach other items, and keeps its set in the address the browser gets", QuestionAmongOthersAsync),
                Case("commands", "Text from outside reaches a notification as data only", () => { Commands(); return Task.CompletedTask; })
            });
        }

        private static async Task NoticesAsync()
        {
            string items = Page(Item("prp_1", "Decision"), Item("msn_1", "Problem"));
            StubHttpHandler stub = new StubHttpHandler();
            stub.On("POST", "/api/v1/inbox/enumerate", body => StubHttpHandler.Response(System.Net.HttpStatusCode.OK, items));
            stub.Json("GET", "/api/v1/inbox/preferences", "{}");
            bool signedIn = true;
            int changes = 0;
            HarborNeedsYouMonitor monitor = new HarborNeedsYouMonitor(() => signedIn ? new ArmadaClient(new ArmadaClientOptions(Url) { Token = "ses" }, stub) : null);
            monitor.Changed += (sender, args) => changes++;

            HarborNotice? first = await monitor.RefreshAsync().ConfigureAwait(false);
            AssertEqual("Title prp_1", first?.Title);
            AssertEqual("/inbox?item=prp_1", first!.Href, "it opens the item");
            AssertEqual(2, monitor.Count);
            AssertEqual(HarborNeedsYouMonitor.Page, monitor.Href, "several open the page");
            AssertNull(await monitor.RefreshAsync().ConfigureAwait(false), "told once");
            AssertEqual(1, changes, "the count did not change again");

            items = Page(Item("prp_2", "Decision"), Item("prp_3", "Decision"));
            HarborNotice? both = await monitor.RefreshAsync().ConfigureAwait(false);
            AssertEqual("2 decisions wait for you", both?.Title);
            AssertEqual(HarborNeedsYouMonitor.Page, both!.Href);
            items = Page(Item("prp_3", "Decision"));
            AssertNull(await monitor.RefreshAsync().ConfigureAwait(false));
            AssertEqual("/inbox?item=prp_3", monitor.Href, "one opens itself");

            signedIn = false;
            await monitor.RefreshAsync().ConfigureAwait(false);
            AssertNull(monitor.Count, "nobody is signed in");
        }

        private static async Task PreferencesAsync()
        {
            string preferences = "{\"Tiers\":[{\"Tier\":\"Decision\",\"Mode\":\"InAppOnly\"}]}";
            StubHttpHandler stub = new StubHttpHandler();
            stub.Json("POST", "/api/v1/inbox/enumerate", Page(Item("prp_1", "Decision")));
            stub.On("GET", "/api/v1/inbox/preferences", body => StubHttpHandler.Response(System.Net.HttpStatusCode.OK, preferences));
            SettableTimeProvider clock = new SettableTimeProvider();
            clock.Advance(TimeSpan.FromHours(11));
            HarborNeedsYouMonitor monitor = new HarborNeedsYouMonitor(() => new ArmadaClient(new ArmadaClientOptions(Url) { Token = "ses" }, stub), clock);
            AssertNull(await monitor.RefreshAsync().ConfigureAwait(false), "in the clients only");
            AssertEqual(1, monitor.Count, "counted all the same");
            preferences = "{\"QuietHours\":{\"TimeZone\":\"UTC\",\"Start\":\"22:00\",\"End\":\"07:00\"}}";
            AssertNull(await monitor.RefreshAsync().ConfigureAwait(false), "quiet hours");
            clock.Advance(TimeSpan.FromHours(8));
            AssertNotNull(await monitor.RefreshAsync().ConfigureAwait(false), "in the morning");
        }

        private static async Task QuestionLinkAsync()
        {
            await OpensAsync("question", "\"cqs_1\"", "/conversations/ath_1", "/conversations/ath_1?question=cqs_1").ConfigureAwait(false);
            await OpensAsync("question", "\"cqs 1&a=b\"", "/conversations/ath_1", "/conversations/ath_1?question=cqs%201%26a%3Db").ConfigureAwait(false);
            await OpensAsync("question", "null", "/conversations/ath_1", "/conversations/ath_1").ConfigureAwait(false);
            await OpensAsync("question", "\"\"", "/conversations/ath_1", "/conversations/ath_1").ConfigureAwait(false);
            await OpensAsync("question", "\"cqs_1\"", "https://elsewhere.example/", HarborNeedsYouMonitor.Page).ConfigureAwait(false);
            await OpensAsync("escalation", "\"esc_1\"", "/conversations/ath_1", "/conversations/ath_1").ConfigureAwait(false);
            await OpensAsync("proposal", "\"prp_1\"", "/inbox?item=prp_1", "/inbox?item=prp_1").ConfigureAwait(false);
        }

        private static async Task QuestionAmongOthersAsync()
        {
            const string card = "/conversations/ath_1?question=cqs_1";
            string items = Page(Question("cqs_1", "ath_1"), Item("msn_1", "Problem"));
            System.Net.HttpStatusCode status = System.Net.HttpStatusCode.OK;
            StubHttpHandler stub = new StubHttpHandler();
            stub.On("POST", "/api/v1/inbox/enumerate", body => StubHttpHandler.Response(status, items));
            stub.Json("GET", "/api/v1/inbox/preferences", "{}");
            bool signedIn = true;
            HarborNeedsYouMonitor monitor = new HarborNeedsYouMonitor(() => signedIn ? new ArmadaClient(new ArmadaClientOptions(Url) { Token = "ses" }, stub) : null);

            HarborNotice? notice = await monitor.RefreshAsync().ConfigureAwait(false);
            AssertEqual(card, notice?.Href, "the notice opens the question although another item waits");
            AssertEqual(HarborNeedsYouMonitor.Page, monitor.Href, "the tray opens the page while two items wait");

            items = Page(Question("cqs_1", "ath_1"));
            AssertNull(await monitor.RefreshAsync().ConfigureAwait(false), "told once");
            AssertEqual(card, monitor.Href, "the tray opens the question once it waits alone");
            AssertEqual("http://127.0.0.1:7890/dashboard" + card, HarborRunningJobView.DashboardPage("http://127.0.0.1:7890/dashboard/", monitor.Href), "the browser's address");

            status = System.Net.HttpStatusCode.InternalServerError;
            AssertNull(await monitor.RefreshAsync().ConfigureAwait(false), "a failed read tells nothing");
            AssertEqual(card, monitor.Href, "a failed read leaves the link");
            AssertEqual(1, monitor.Count, "a failed read leaves the count");
            status = System.Net.HttpStatusCode.OK;

            items = Page(Question("cqs_2", "ath_2"));
            AssertEqual("/conversations/ath_2?question=cqs_2", (await monitor.RefreshAsync().ConfigureAwait(false))?.Href, "the next question's notice names its own set");
            AssertEqual("/conversations/ath_2?question=cqs_2", monitor.Href, "the next question's tray link names its own set");

            items = Page(Question("cqs_3", "ath_3"), Question("cqs_4", "ath_4"));
            AssertEqual(HarborNeedsYouMonitor.Page, (await monitor.RefreshAsync().ConfigureAwait(false))?.Href, "two questions at once open the page");

            items = Page();
            AssertNull(await monitor.RefreshAsync().ConfigureAwait(false));
            AssertEqual(HarborNeedsYouMonitor.Page, monitor.Href, "a closed question leaves no link");

            items = Page(Question("cqs_5", "ath_5"));
            await monitor.RefreshAsync().ConfigureAwait(false);
            AssertEqual("/conversations/ath_5?question=cqs_5", monitor.Href, "a question waits before sign-out");
            signedIn = false;
            AssertNull(await monitor.RefreshAsync().ConfigureAwait(false));
            AssertEqual(HarborNeedsYouMonitor.Page, monitor.Href, "sign-out leaves no link");

            signedIn = true;
            items = Page("{\"Kind\":\"question\",\"Id\":\"cqs_6\",\"Tier\":\"Decision\",\"Title\":\"Title\",\"Href\":\"/conversations/ath_6\"}");
            AssertEqual("/conversations/ath_6", (await monitor.RefreshAsync().ConfigureAwait(false))?.Href, "no set in the answer: the conversation");
        }

        private static async Task OpensAsync(string kind, string entityId, string href, string expected)
        {
            StubHttpHandler stub = new StubHttpHandler();
            stub.Json("POST", "/api/v1/inbox/enumerate", Page("{\"Kind\":\"" + kind + "\",\"Id\":\"item_1\",\"Tier\":\"Decision\",\"Title\":\"Title\",\"Detail\":\"Detail\",\"EntityId\":" + entityId + ",\"Href\":\"" + href + "\"}"));
            stub.Json("GET", "/api/v1/inbox/preferences", "{}");
            HarborNeedsYouMonitor monitor = new HarborNeedsYouMonitor(() => new ArmadaClient(new ArmadaClientOptions(Url) { Token = "ses" }, stub));
            HarborNotice? notice = await monitor.RefreshAsync().ConfigureAwait(false);
            string what = kind + " " + entityId + " at " + href;
            AssertEqual(expected, notice?.Href, "the notice of " + what);
            AssertEqual(expected, monitor.Href, "the tray item for " + what);
        }

        private static void Commands()
        {
            const string title = "--help </text><img src=\"x\">'; calc \u0007";
            ShellLaunch windows = DesktopNotificationBuilder.Build(HostPlatformEnum.Windows, title, "a & b", "http://127.0.0.1:7890/dashboard/inbox?a=1&b=2");
            string script = Encoding.Unicode.GetString(Convert.FromBase64String(windows.Arguments.Last()));
            AssertFalse(script.Contains("calc", StringComparison.Ordinal), "nothing of the text is in the script");
            string encoded = script.Split("FromBase64String('")[1].Split('\'')[0];
            System.Xml.Linq.XDocument toast = System.Xml.Linq.XDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(encoded)));
            AssertEqual("http://127.0.0.1:7890/dashboard/inbox?a=1&b=2", toast.Root!.Attribute("launch")?.Value);
            AssertEqual("protocol", toast.Root.Attribute("activationType")?.Value);
            AssertContains("<img src=\"x\">", toast.Descendants("text").First().Value);

            ShellLaunch linux = DesktopNotificationBuilder.Build(HostPlatformEnum.Linux, title, "<b>x</b>", "http://x/");
            int dashes = linux.Arguments.IndexOf("--");
            AssertTrue(dashes > 0 && linux.Arguments.Count == dashes + 3, "the text follows --");
            AssertEqual("&lt;b&gt;x&lt;/b&gt;", linux.Arguments.Last());
            ShellLaunch mac = DesktopNotificationBuilder.Build(HostPlatformEnum.MacOS, title, new string('x', 500), null);
            AssertEqual(DesktopNotificationBuilder.MaxBodyChars, mac.Arguments.Last().Length);
            AssertThrows<ArgumentNullException>(() => DesktopNotificationBuilder.Build(HostPlatformEnum.MacOS, " ", null, null));
        }

        private static string Item(string id, string tier)
        {
            return "{\"Kind\":\"proposal\",\"Id\":\"" + id + "\",\"Tier\":\"" + tier + "\",\"Title\":\"Title " + id + "\",\"Detail\":\"Detail\",\"Href\":\"/inbox?item=" + id + "\"}";
        }

        private static string Question(string set, string conversation)
        {
            return "{\"Kind\":\"question\",\"Id\":\"" + set + "\",\"Tier\":\"Decision\",\"Title\":\"Title\",\"Detail\":\"Detail\",\"EntityType\":\"conversation_question_set\",\"EntityId\":\"" + set + "\",\"Href\":\"/conversations/" + conversation + "\"}";
        }

        private static string Page(params string[] items)
        {
            return "{\"Success\":true,\"PageNumber\":1,\"PageSize\":100,\"TotalPages\":1,\"TotalRecords\":" + items.Length + ",\"Objects\":[" + String.Join(",", items) + "]}";
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> body)
        {
            return new TestCaseDescriptor(Suite, id, name, (CancellationToken token) => body(), tags: new[] { TestTags.Positive });
        }
    }
}
