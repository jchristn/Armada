namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Threading;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Approvals;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;
    using TUIKit.Widgets;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using TUIKit;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Approvals center (W3.3) against a stubbed client: inbox and event sources, the header count, and every
    /// decision per source with the dashboard's API call, body, confirmation, and toast.
    /// </summary>
    public sealed class TuiApprovalsSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Approvals";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "sources", "The inbox and entity events feed the queue; the first sync is silent", () =>
            {
                using (TuiTestHost host = Host(out StubHttpHandler stub))
                {
                    int arrived = 0;
                    host.Tui.Context.Approvals.Arrived += (s, e) => arrived++;
                    host.Tui.Context.Status.PollAllAsync().GetAwaiter().GetResult();
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Approvals.Count == 4), "four inbox items");
                    AssertEqual(0, arrived, "first sync does not ring");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Needs You  (5 waiting)", "heading");
                    TuiCase.Contains(frame, "Mission review", "review kind");
                    TuiCase.Contains(frame, "Failed landing", "landing kind");
                    TuiCase.Contains(frame, "Stalled captain", "captain kind");
                    TuiCase.Contains(frame, "Deployment approval", "deployment kind");
                    TuiCase.Contains(frame, "[!5 Needs You]", "the header counts what the heading and the sidebar count");
                    AssertEqual(ApprovalKindEnum.FailedLanding, host.Tui.Context.Approvals.Items[0].Kind, "critical first");
                    host.Tui.Context.Events.Inject(AskFixtures.EventJson("mission.changed", "{\"id\":\"msn_9\",\"title\":\"Add tests\",\"status\":\"Review\"}"));
                    host.Pump();
                    AssertEqual(5, host.Tui.Context.Approvals.Count, "review from an event");
                    AssertEqual(1, arrived, "new item raises attention");
                    host.Tui.Context.Events.Inject(AskFixtures.EventJson("mission.changed", "{\"id\":\"msn_9\",\"title\":\"Add tests\",\"status\":\"InProgress\"}"));
                    host.Tui.Context.Events.Inject(AskFixtures.EventJson("captain.changed", "{\"id\":\"cpt_s\",\"name\":\"slow\",\"state\":\"Working\"}"));
                    host.Pump();
                    AssertEqual(3, host.Tui.Context.Approvals.Count, "resolved by events");
                    host.Tui.Context.Events.Inject(AskFixtures.EventJson("deployment.changed", "{\"id\":\"dpl_2\",\"title\":\"Prod\",\"status\":\"PendingApproval\"}"));
                    host.Pump();
                    AssertNotNull(host.Tui.Context.Approvals.Find(ApprovalKindEnum.DeploymentApproval, "dpl_2"), "deployment from an event");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "header_counts_every_decision", "The header counts everything Needs You lists, the same number as its heading and the sidebar, not a second count of decisions", () =>
            {
                string inbox = "[" +
                    "{\"Kind\":\"review\",\"Tier\":\"Decision\",\"Severity\":\"Warning\",\"Title\":\"Review: Fix tables\",\"EntityName\":\"Fix tables\",\"Detail\":\"\",\"EntityType\":\"mission\",\"EntityId\":\"msn_r\",\"Href\":\"/missions/msn_r\"}," +
                    "{\"Id\":\"esc_1\",\"Kind\":\"escalation\",\"Tier\":\"Decision\",\"Severity\":\"Warning\",\"Title\":\"Senior Engineer asks: Refund?\",\"EntityName\":\"Refund?\",\"Detail\":\"\",\"EntityType\":\"escalation\",\"EntityId\":\"esc_1\",\"Href\":\"/inbox?item=esc_1\"}," +
                    "{\"Id\":\"sec_1\",\"Kind\":\"key_expiry\",\"Tier\":\"Decision\",\"Severity\":\"Warning\",\"Title\":\"Registry key npm expires\",\"EntityName\":\"npm\",\"Detail\":\"\",\"EntityType\":\"secret\",\"EntityId\":\"sec_1\",\"Href\":\"/server?tab=vault\"}," +
                    "{\"Id\":\"sec_2\",\"Kind\":\"key_expiry\",\"Tier\":\"Notice\",\"Severity\":\"Info\",\"Title\":\"Registry key oci expires\",\"EntityName\":\"oci\",\"Detail\":\"\",\"EntityType\":\"secret\",\"EntityId\":\"sec_2\",\"Href\":\"/server?tab=vault\"}," +
                    "{\"Id\":\"msn_f\",\"Kind\":\"failed\",\"Tier\":\"Problem\",\"Severity\":\"Warning\",\"Title\":\"Failed: Other\",\"EntityName\":\"Other\",\"Detail\":\"\",\"EntityType\":\"mission\",\"EntityId\":\"msn_f\",\"Href\":\"/missions/msn_f\"}]";
                using (TuiTestHost host = Host(out StubHttpHandler stub, inbox))
                {
                    host.Tui.Context.Status.PollAllAsync().GetAwaiter().GetResult();
                    AssertTrue(host.PumpUntil(() => host.Screen().Contains("(5 waiting)", StringComparison.Ordinal)), "five items");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Waiting for your approval (3)", "the screen's decisions");
                    TuiCase.Contains(frame, "[!5 Needs You]", "the header says the heading's number");
                    TuiCase.NotContains(frame, "approvals]", "not a second count of decisions only");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "age_from_when_it_waits", "A decision says how long it has waited for a person, not how long the TUI has known it", () =>
            {
                string since = DateTime.UtcNow.AddHours(-3).AddMinutes(-5).ToString("o", System.Globalization.CultureInfo.InvariantCulture);
                string inbox = "[{\"Id\":\"esc_1\",\"Kind\":\"escalation\",\"Tier\":\"Decision\",\"Severity\":\"Warning\",\"Title\":\"Senior Engineer asks: Refund?\",\"EntityName\":\"Refund?\",\"Detail\":\"\",\"EntityType\":\"escalation\",\"EntityId\":\"esc_1\",\"Href\":\"/inbox?item=esc_1\",\"WaitingSinceUtc\":\"" + since + "\"}]";
                using (TuiTestHost host = Host(out StubHttpHandler stub, inbox))
                {
                    host.Tui.Context.Status.PollAllAsync().GetAwaiter().GetResult();
                    AssertTrue(host.PumpUntil(() => host.Screen().Contains("(1 waiting)", StringComparison.Ordinal)), "the question");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "3h ago", "asked three hours ago");
                    AssertFalse(frame.Contains("just now", StringComparison.Ordinal), "not since the TUI read it");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "several_and_put_aside", "Space selects several for z and t, the one that refuses is named, and Z brings back what was put aside", () =>
            {
                string Failed(string id) => "{\"Id\":\"" + id + "\",\"Kind\":\"failed\",\"Severity\":\"Warning\",\"Title\":\"Failed: " + id + "\",\"EntityName\":\"" + id + "\",\"Detail\":\"\",\"EntityType\":\"mission\",\"EntityId\":\"" + id + "\",\"Href\":\"/missions/" + id + "\",\"Options\":[\"restart\"]}";
                using (TuiTestHost host = Host(out StubHttpHandler stub, "[" + Failed("msn_1") + "," + Failed("msn_2") + "]"))
                {
                    stub.Json("POST", "/api/v1/inbox/msn_1/answer", "{\"Message\":\"Answered.\"}");
                    stub.Json("POST", "/api/v1/inbox/msn_2/answer", "{\"Error\":\"Conflict\",\"Message\":\"The vessel was deleted.\"}", HttpStatusCode.Conflict);
                    stub.Json("POST", "/api/v1/inbox/msn_2/snooze", "{\"ItemId\":\"msn_2\"}");
                    host.Tui.Context.Status.PollAllAsync().GetAwaiter().GetResult();
                    AssertTrue(host.PumpUntil(() => host.Screen().Contains("(2 waiting)", StringComparison.Ordinal)), "two failed missions");
                    host.Press("space");
                    host.Press("down");
                    host.Press("space");
                    TuiCase.Contains(host.Screen(), "2 selected", "both are selected");
                    host.Press("t");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "asks first");
                    // It starts on Cancel, so it names the key that confirms.
                    TuiCase.Contains(host.Screen(), "y Restart all  Esc Cancel", "the footer says that y restarts them (a narrow box leaves Enter out)");
                    host.Press("enter");
                    AssertFalse(host.App.Modals.IsActive, "Enter on Cancel closes it");
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/inbox/msn_1/answer"), "and sends nothing");
                    host.Press("t");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "asks again");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/inbox/msn_2/answer") == 1), "both are answered");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Notifications.ActiveToasts().Any(t => t.Text.Contains("Failed: msn_2: The vessel was deleted.", StringComparison.Ordinal))), "the one that refused is named");
                    host.Press("Z");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "what was put aside");
                    AssertEqual("Snoozed", stub.LastBody<Dictionary<string, object?>>("POST", "/api/v1/inbox/enumerate")["Status"]?.ToString());
                    host.Press("down");
                    host.Press("enter");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/inbox/msn_2/snooze") == 1), "comes back");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "every_option_has_a_key", "A failed landing offers every option it declares: x cancels the mission after a question, and an unknown option is numbered", () =>
            {
                using (TuiTestHost host = Host(out StubHttpHandler stub, "[{\"Id\":\"msn_l\",\"Kind\":\"landing_failed\",\"Severity\":\"Critical\",\"Title\":\"Landing failed: Ship it\",\"EntityName\":\"Ship it\",\"Detail\":\"The pull request was closed\",\"EntityType\":\"mission\",\"EntityId\":\"msn_l\",\"Href\":\"/missions/msn_l\",\"Options\":[\"retry_landing\",\"cancel\",\"hand_over\"]}]"))
                {
                    stub.Json("POST", "/api/v1/inbox/msn_l/answer", "{\"ItemId\":\"msn_l\",\"Kind\":\"landing_failed\",\"Option\":\"cancel\"}");
                    host.Tui.Context.Status.PollAllAsync().GetAwaiter().GetResult();
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Approvals.Count == 1), "the item");
                    Select(host, ApprovalKindEnum.FailedLanding);
                    TuiCase.Contains(host.Screen(), "[Retry Landing] l  [Cancel Mission] x  [Hand over] 2", "a button for each");
                    host.Press("x");
                    TuiCase.Contains(host.Screen(), "Cancel mission \"Ship it\"?", "asked first");
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/inbox/msn_l/answer"), "nothing sent yet");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/inbox/msn_l/answer") == 1), "answered");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "wake_attention_answers", "A wake that holds a standing order says what its keys do, and u and p answer it resume and pause", () =>
            {
                const string held = "[{\"Id\":\"wak_1\",\"Kind\":\"wake_attention\",\"Tier\":\"Decision\",\"Severity\":\"Warning\",\"Title\":\"Director needs you\",\"EntityName\":\"Keep main green\",\"Detail\":\"main is red\",\"EntityType\":\"wake\",\"EntityId\":\"wak_1\",\"Href\":\"/employees/emp_1\"}]";
                foreach (string key in new[] { "u", "p" })
                {
                    using (TuiTestHost host = Host(out StubHttpHandler stub, held))
                    {
                        stub.Json("POST", "/api/v1/inbox/wak_1/answer", "{\"Message\":\"Answered.\"}");
                        host.Tui.Context.Status.PollAllAsync().GetAwaiter().GetResult();
                        AssertTrue(host.PumpUntil(() => host.Screen().Contains("Director needs you", StringComparison.Ordinal)), "the item");
                        TuiCase.Contains(host.Screen(), "Wake needs you", "the kind in words");
                        TuiCase.Contains(host.Screen(), "Resume the order", "what u does");
                        host.Press(key);
                        AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/inbox/wak_1/answer") == 1), key + " answers");
                        AssertEqual(key == "u" ? "resume" : "pause", stub.LastBody<InboxAnswerRequest>("POST", "/api/v1/inbox/wak_1/answer").Option);
                    }
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "deployment_name_agrees_across_sources", "A deployment approval reads the same from a live event and from the inbox, so its confirmation names it the same way", () =>
            {
                // Regression: the live path named the item by the deployment title and the inbox by the environment,
                // so whichever source reported last decided the row and the confirmation text (an end-to-end test that
                // pressed a after an inbox poll replaced the live item saw a different name than it expected).
                using (TuiTestHost host = Host(out StubHttpHandler stub, "[]"))
                {
                    host.Tui.Context.Events.Inject(AskFixtures.EventJson("deployment.changed", "{\"id\":\"dpl_1\",\"title\":\"Deploy web v1.2\",\"environmentName\":\"Staging\",\"status\":\"PendingApproval\"}"));
                    host.Pump();
                    ApprovalItem live = host.Tui.Context.Approvals.Find(ApprovalKindEnum.DeploymentApproval, "dpl_1")
                        ?? throw new AssertionException("deployment from the event");
                    AssertEqual("Live", live.Source, "item came from the event");

                    InboxItem inbox = new InboxItem { Kind = InboxItemKinds.DeploymentApproval, Title = "Deploy to Staging: Deploy web v1.2", EntityName = "Staging", EnvironmentName = "Staging", DeploymentTitle = "Deploy web v1.2", EntityType = "deployment", EntityId = "dpl_1", Href = "/deployments/dpl_1" };
                    ApprovalItem polled = ApprovalSources.FromInbox(inbox)!;
                    AssertEqual(polled.EntityName, live.EntityName, "entity name");
                    AssertEqual(polled.Title, live.Title, "row title");
                    AssertEqual(polled.Route, live.Route, "route");

                    Select(host, ApprovalKindEnum.DeploymentApproval);
                    host.Press("a");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "confirm");
                    TuiCase.Contains(host.Screen(), "Approve and execute \"Deploy to Staging: Deploy web v1.2\"?", "the confirmation names the environment, then the title");
                    host.Press("n");

                    host.Tui.Context.Events.Inject(AskFixtures.EventJson("deployment.changed", "{\"id\":\"dpl_3\",\"title\":\"No environment\",\"status\":\"PendingApproval\"}"));
                    host.Pump();
                    AssertEqual("Deploy: No environment", host.Tui.Context.Approvals.Find(ApprovalKindEnum.DeploymentApproval, "dpl_3")?.EntityName, "no environment leads with the title, like the inbox");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "deployment_label_environment_first", "Deployment approvals read \"Deploy to {environment}: {title}\" in the queue, the Inbox screen, and notifications, with graceful fallbacks", () =>
            {
                // Owner decision: every surface labels a deployment approval with the environment first and the
                // deployment title second. Before, the TUI named it by the environment alone.
                InboxItem typed = new InboxItem { Kind = InboxItemKinds.DeploymentApproval, Title = "server text", EntityName = "Staging", EnvironmentName = "Staging", DeploymentTitle = "Release 2.3 hotfix", EntityType = "deployment", EntityId = "dpl_1", Href = "/deployments/dpl_1" };
                ApprovalItem mapped = ApprovalSources.FromInbox(typed)!;
                AssertEqual("Deploy to Staging: Release 2.3 hotfix", mapped.Title, "row title");
                AssertEqual("Deploy to Staging: Release 2.3 hotfix", mapped.EntityName, "confirmation name");
                AssertEqual("Deploy to Staging: Release 2.3 hotfix", InboxItemText.Title(null, typed), "Inbox screen title");

                InboxItem noEnvironment = new InboxItem { Kind = InboxItemKinds.DeploymentApproval, EntityName = "dpl_2", DeploymentTitle = "Ad hoc", EntityId = "dpl_2" };
                AssertEqual("Deploy: Ad hoc", ApprovalSources.FromInbox(noEnvironment)!.Title, "no environment leads with the title");
                InboxItem legacy = new InboxItem { Kind = InboxItemKinds.DeploymentApproval, Title = "Deployment awaiting approval: Staging", EntityName = "Staging", EntityId = "dpl_3" };
                AssertEqual("Deploy to Staging", ApprovalSources.FromInbox(legacy)!.Title, "an older server's EntityName is the environment");
                InboxItem legacyId = new InboxItem { Kind = InboxItemKinds.DeploymentApproval, Title = "Deployment awaiting approval: dpl_4", EntityName = "dpl_4", EntityId = "dpl_4" };
                AssertEqual("Deploy: dpl_4", ApprovalSources.FromInbox(legacyId)!.Title, "never \"Deploy to <id>\"");

                InboxItem review = new InboxItem { Kind = InboxItemKinds.Review, Title = "Review: Fix tables", EntityName = "Fix tables", EntityId = "msn_1" };
                AssertEqual("Review: Fix tables", InboxItemText.Title(null, review), "other kinds keep the server title");

                NotificationService notifications = new NotificationService(new SystemClock(), new LocalizationService(), null, null, null);
                notifications.HandleSocketMessage(ArmadaSocketMessage.Parse("{\"type\":\"deployment.changed\",\"data\":{\"id\":\"dpl_5\",\"title\":\"Release 2.3 hotfix\",\"environmentName\":\"production\",\"status\":\"PendingApproval\"}}")!);
                AssertEqual("Deploy to production: Release 2.3 hotfix", notifications.History[0].Name, "pending approval notification");
                notifications.HandleSocketMessage(ArmadaSocketMessage.Parse("{\"type\":\"deployment.changed\",\"data\":{\"id\":\"dpl_5\",\"title\":\"Release 2.3 hotfix\",\"environmentName\":\"production\",\"status\":\"Running\"}}")!);
                AssertEqual("Release 2.3 hotfix", notifications.History[0].Name, "other statuses keep the deployment title");
            }));

            cases.Add(TuiCase.Sync(Suite, "deployment_label_localized", "The deployment approval label comes from the shared catalog in every locale, environment before title", () =>
            {
                string path = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Armada.Core", "Resources", "i18n", "armada.json");
                I18nCatalog catalog = ArmadaJson.Deserialize<I18nCatalog>(File.ReadAllText(path)) ?? throw new AssertionException("catalog");
                AssertTrue(catalog.Locales.Count >= 8, "every maintained locale is present");
                LocalizationService loc = new LocalizationService();
                loc.SetCatalog(catalog);
                foreach (string locale in catalog.Locales.Keys)
                {
                    loc.SetLocale(locale);
                    string label = DeploymentApprovalText.Label(loc, "production", "Release 2.3 hotfix", "dpl_1");
                    AssertTrue(label != "Deploy to production: Release 2.3 hotfix", locale + " is translated: " + label);
                    int environment = label.IndexOf("production", StringComparison.Ordinal);
                    int title = label.IndexOf("Release 2.3 hotfix", StringComparison.Ordinal);
                    AssertTrue(environment >= 0 && title > environment, locale + " names the environment first: " + label);
                    AssertTrue(DeploymentApprovalText.Label(loc, "production", null, "dpl_1").Contains("production"), locale + " environment only");
                    AssertTrue(DeploymentApprovalText.Label(loc, null, "Release 2.3 hotfix", "dpl_1").Contains("Release 2.3 hotfix"), locale + " title only");
                }

                loc.SetLocale("ja");
                InboxItem typed = new InboxItem { Kind = InboxItemKinds.DeploymentApproval, EnvironmentName = "Staging", DeploymentTitle = "Release 2.3 hotfix", EntityId = "dpl_1" };
                AssertEqual("Staging \u3078\u306e\u30c7\u30d7\u30ed\u30a4: Release 2.3 hotfix", ApprovalSources.FromInbox(typed, loc)!.Title, "Japanese queue row");
            }));

            cases.Add(TuiCase.Sync(Suite, "review_decisions", "Mission reviews: approve, conditionally approve and more work need feedback, deny", () =>
            {
                using (TuiTestHost host = Host(out StubHttpHandler stub))
                {
                    Load(host);
                    InboxScreen screen = Select(host, ApprovalKindEnum.MissionReview);
                    host.Press("c");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "resolve dialog");
                    TuiCase.Contains(host.Screen(), "Resolve Review", "dialog title");
                    host.Press("enter");
                    AssertTrue(host.WaitForText("Add feedback first"), "feedback required for conditional");
                    host.Type("Rename the helper").Press("enter");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/missions/msn_r/review/approve") == 1), "approve endpoint");
                    MissionReviewApproveRequest approve = stub.LastBody<MissionReviewApproveRequest>("POST", "/api/v1/missions/msn_r/review/approve");
                    AssertEqual("Rename the helper", approve.Comment, "feedback sent");
                    AssertEqual(true, approve.Conditional, "conditional flag");
                    AssertTrue(TuiToasts.WaitForSuccess(host, "Conditionally approved"), "toast");
                    AssertNull(host.Tui.Context.Approvals.Find(ApprovalKindEnum.MissionReview, "msn_r"), "left the queue");

                    Load(host);
                    Select(host, ApprovalKindEnum.MissionReview);
                    host.Press("m").Type("Add tests").Press("enter");
                    AssertTrue(host.PumpUntil(() => stub.BodiesFor<MissionReviewDenyRequest>("POST", "/api/v1/missions/msn_r/review/deny").Any(d => d.Action == "RetryStage" && d.Comment == "Add tests")), "more work: deny with RetryStage");
                    Decided(host, ApprovalKindEnum.MissionReview, "msn_r", "more work resolved");
                    Load(host);
                    Select(host, ApprovalKindEnum.MissionReview);
                    host.Press("d").Press("enter");
                    AssertTrue(host.PumpUntil(() => stub.BodiesFor<MissionReviewDenyRequest>("POST", "/api/v1/missions/msn_r/review/deny").Any(d => d.Action == "FailPipeline")), "deny with FailPipeline");
                    Decided(host, ApprovalKindEnum.MissionReview, "msn_r", "deny resolved");
                    Load(host);
                    Select(host, ApprovalKindEnum.MissionReview);
                    int approvals = stub.CountFor("POST", "/api/v1/missions/msn_r/review/approve");
                    host.Press("a").Press("enter");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/missions/msn_r/review/approve") == approvals + 1), "plain approve");
                    AssertTrue(host.PumpUntil(() => TuiToasts.Has(host, NotificationSeverityEnum.Success, "Review approved for")), "approve toast");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "review_answered_elsewhere", "A review that another device answered while its dialog was open says so instead of showing a server error", () =>
            {
                using (TuiTestHost host = Host(out StubHttpHandler stub))
                {
                    Load(host);
                    Select(host, ApprovalKindEnum.MissionReview);
                    stub.Json("POST", "/api/v1/missions/msn_r/review/approve", "{\"Message\":\"Mission msn_r is not waiting for an explicit review decision.\"}", System.Net.HttpStatusCode.BadRequest);
                    stub.Json("GET", "/api/v1/missions/msn_r", "{\"Id\":\"msn_r\",\"Title\":\"Fix tables\",\"Status\":\"Complete\"}");
                    host.Press("a").Press("enter");
                    AssertTrue(host.PumpUntil(() => TuiToasts.Has(host, NotificationSeverityEnum.Info, "This no longer waits for an answer.")), "said\n" + host.Screen());
                    AssertFalse(host.App.Modals.IsActive, "no error dialog");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "deployment_decisions", "Deployments approve and deny after the dashboard's confirmation", () =>
            {
                using (TuiTestHost host = Host(out StubHttpHandler stub))
                {
                    Load(host);
                    Select(host, ApprovalKindEnum.DeploymentApproval);
                    host.Press("a");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "confirm");
                    TuiCase.Contains(host.Screen(), "Approve and execute \"Deploy to Staging: Release 2.3 hotfix\"?", "dashboard text: environment first, then title");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/deployments/dpl_1/approve") == 1), "approve call");
                    AssertTrue(host.PumpUntil(() => TuiToasts.Has(host, NotificationSeverityEnum.Success, "Deployment \"Release 2.3 hotfix\" updated.")), "toast");
                    Decided(host, ApprovalKindEnum.DeploymentApproval, "dpl_1", "approve resolved");
                    Load(host);
                    Select(host, ApprovalKindEnum.DeploymentApproval);
                    host.Press("d");
                    TuiCase.Contains(host.Screen(), "Deny \"Deploy to Staging: Release 2.3 hotfix\" without executing it?", "deny text");
                    host.Press("n");
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/deployments/dpl_1/deny"), "cancel does nothing");
                    host.Press("d").Press("y");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/deployments/dpl_1/deny") == 1), "deny call");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "landing_and_captains", "Retry landing; stop, recall, and restart a stalled captain", () =>
            {
                LandingAndCaptains(0);
            }));

            cases.Add(TuiCase.Sync(Suite, "landing_and_captains_slow_server", "Stop, recall, and restart a stalled captain when each decision returns slowly: the next step starts after the previous decision resolved", () =>
            {
                // Regression: the flow waited only for the stop request to reach the server, then re-seeded the queue
                // and pressed the next key. A slow stop/recall response resolved the decision afterwards and removed
                // the re-seeded item, so the restart key landed on another row (CI macOS net10.0).
                LandingAndCaptains(400);
            }));

            cases.Add(TuiCase.Sync(Suite, "changed_proposal_read_again", "The details of a proposal are dropped once the inbox says it asks for something else, so they are read again", () =>
            {
                ApprovalService approvals = new ApprovalService();
                Proposal read = AskFixtures.Proposal("aap_8", "ath_2", "dispatch", ProposalStatusEnum.Pending);
                InboxItem shown = new InboxItem { Id = "aap_8", Kind = InboxItemKinds.Proposal, EntityId = "aap_8", ArgumentsBasis = read.ArgumentsBasis };
                approvals.Upsert(new ApprovalItem { Kind = ApprovalKindEnum.Proposal, EntityId = "aap_8", Inbox = shown, Proposal = read }, false);
                approvals.Upsert(new ApprovalItem { Kind = ApprovalKindEnum.Proposal, EntityId = "aap_8", Inbox = shown }, false);
                AssertTrue(ReferenceEquals(read, approvals.Find(ApprovalKindEnum.Proposal, "aap_8")!.Proposal), "kept while it asks the same");
                InboxItem changed = new InboxItem { Id = "aap_8", Kind = InboxItemKinds.Proposal, EntityId = "aap_8", ArgumentsBasis = Proposal.ArgumentsBasisOf("dispatch", "{\"vesselId\":\"vsl_b\"}") };
                approvals.Upsert(new ApprovalItem { Kind = ApprovalKindEnum.Proposal, EntityId = "aap_8", Inbox = changed }, false);
                ApprovalItem now = approvals.Find(ApprovalKindEnum.Proposal, "aap_8")!;
                AssertNull(now.Proposal, "the old details are gone");
                AssertEqual(changed.ArgumentsBasis, now.ArgumentsBasis, "an approval now sends what the inbox says");
                Proposal again = AskFixtures.Proposal("aap_8", "ath_2", "dispatch", ProposalStatusEnum.Pending);
                approvals.Upsert(new ApprovalItem { Kind = ApprovalKindEnum.Proposal, EntityId = "aap_8", Inbox = shown, Proposal = again }, false);
                approvals.Upsert(new ApprovalItem { Kind = ApprovalKindEnum.Proposal, EntityId = "aap_8", ToolName = "dispatch", Arguments = "{\"vesselId\":\"vsl_c\"}" }, false);
                AssertNull(approvals.Find(ApprovalKindEnum.Proposal, "aap_8")!.Proposal, "a proposal read again with other arguments drops them too");
            }));

            cases.Add(TuiCase.Sync(Suite, "changed_proposal_shown_again", "An approval refused because the proposal changed shows the proposal again as it asks now", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_2", "Greeting rollout"));
                Proposal p = AskFixtures.Proposal("aap_7", "ath_2", "dispatch", ProposalStatusEnum.Pending);
                fx.Stub.Json("POST", "/api/v1/conversations/ath_2/proposals/aap_7/approve", "{\"Error\":\"Conflict\",\"Message\":\"This proposal changed after you read it, so nothing ran.\",\"Data\":{\"Code\":\"ProposalChanged\"}}", HttpStatusCode.Conflict);
                using (TuiTestHost host = TuiCase.SignedIn(140, 45, "/inbox?tier=decision", fx.Stub))
                {
                    host.PumpUntil(() => host.Tui.Ask.Threads.Count == 1);
                    host.Tui.Context.Events.Inject(AskFixtures.Event("proposal.changed", new ProposalEvent { ConversationId = "ath_2", Proposal = p }));
                    host.Pump();
                    TuiCase.Contains(host.Screen(), "\"vesselId\": \"vsl_a\"", "the arguments as read");
                    Proposal changed = AskFixtures.Proposal("aap_7", "ath_2", "dispatch", ProposalStatusEnum.Pending);
                    changed.ArgumentsText = "{\"vesselId\":\"vsl_z\"}";
                    fx.Pending["ath_2"] = new List<Proposal> { changed };
                    host.Press("a");
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_2/proposals/aap_7/approve") == 1), "approve call");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Approvals.Find(ApprovalKindEnum.Proposal, "aap_7")?.ArgumentsBasis == changed.ArgumentsBasis), "read again");
                    if (host.App.Modals.IsActive) host.Press("esc");
                    host.Pump();
                    TuiCase.Contains(host.Screen(), "\"vesselId\": \"vsl_z\"", "the arguments it asks for now");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "ask_proposals", "Ask proposals approve, deny, and show arguments from the center", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_2", "Greeting rollout"));
                Proposal p = AskFixtures.Proposal("aap_7", "ath_2", "dispatch", ProposalStatusEnum.Pending);
                fx.Decisions(p);
                using (TuiTestHost host = TuiCase.SignedIn(140, 45, "/inbox?tier=decision", fx.Stub))
                {
                    host.PumpUntil(() => host.Tui.Ask.Threads.Count == 1);
                    host.Tui.Context.Events.Inject(AskFixtures.Event("proposal.changed", new ProposalEvent { ConversationId = "ath_2", Proposal = p }));
                    host.Pump();
                    TuiCase.Contains(host.Screen(), "Proposal ", "listed");
                    TuiCase.Contains(host.Screen(), "\"vesselId\": \"vsl_a\"", "arguments in the detail");
                    host.Press("x");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "arguments viewer");
                    host.Press("esc");
                    host.Press("a");
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_2/proposals/aap_7/approve") == 1), "approve call");
                    AssertEqual(p.ArgumentsBasis, fx.Stub.LastBody<ProposalAnswerRequest>("POST", "/api/v1/conversations/ath_2/proposals/aap_7/approve").ArgumentsBasis, "it approves the arguments it showed");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Approvals.Count == 0), "left the queue");
                    Proposal q = AskFixtures.Proposal("aap_8", "ath_2", "cancel_voyage", ProposalStatusEnum.Pending);
                    fx.Decisions(q);
                    host.Tui.Context.Events.Inject(AskFixtures.Event("proposal.changed", new ProposalEvent { ConversationId = "ath_2", Proposal = q }));
                    host.Pump();
                    host.Press("r");
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_2/proposals/aap_8/deny") == 1), "reject call");
                    host.Tui.Context.Events.Inject(AskFixtures.Event("proposal.changed", new ProposalEvent { ConversationId = "ath_2", Proposal = AskFixtures.Proposal("aap_9", "ath_2", "dispatch", ProposalStatusEnum.Pending) }));
                    host.Pump();
                    host.Press("enter");
                    AssertEqual("/conversations/ath_2", host.Tui.Context.Router.Current!.FullPath, "Enter opens the conversation");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "keyboard_flow_back", "Keyboard flow: select a proposal, view its arguments, open its thread, and Alt+Left back to the center with the item kept", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_3", "Docs rollout"));
                Proposal p = AskFixtures.Proposal("aap_k", "ath_3", "dispatch", ProposalStatusEnum.Pending);
                fx.Decisions(p);
                using (TuiTestHost host = TuiCase.SignedIn(140, 45, "/inbox?tier=decision", fx.Stub))
                {
                    host.PumpUntil(() => host.Tui.Ask.Threads.Count == 1);
                    host.Tui.Context.Events.Inject(AskFixtures.Event("proposal.changed", new ProposalEvent { ConversationId = "ath_3", Proposal = p }));
                    host.Pump();
                    InboxScreen screen = Select(host, ApprovalKindEnum.Proposal);
                    AssertEqual("aap_k", screen.Current()?.EntityId, "selected");
                    host.Press("x");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "arguments modal");
                    host.Press("esc");
                    AssertTrue(host.PumpUntil(() => !host.App.Modals.IsActive), "modal closed");
                    host.Press("enter");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.FullPath == "/conversations/ath_3"), "Enter opens the conversation");
                    host.Press("esc");
                    host.Press("alt+left");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.Path == "/inbox"), "Alt+Left back to the center: " + host.Tui.Context.Router.Current!.FullPath);
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Approvals.Find(ApprovalKindEnum.Proposal, "aap_k") != null), "the item is still queued");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "decisions_do_not_block_each_other", "Rejecting one proposal while another proposal's approve call is still in flight sends the reject (no keypress is dropped)", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_4", "Two changes"));
                Proposal first = AskFixtures.Proposal("aap_h", "ath_4", "dispatch", ProposalStatusEnum.Pending);
                Proposal second = AskFixtures.Proposal("aap_j", "ath_4", "dispatch", ProposalStatusEnum.Pending);
                fx.Decisions(first).Decisions(second);
                using (ManualResetEventSlim releaseApprove = new ManualResetEventSlim(false))
                {
                    fx.Stub.On("POST", "/api/v1/conversations/ath_4/proposals/aap_h/approve", body =>
                    {
                        releaseApprove.Wait(TimeSpan.FromSeconds(30));
                        Proposal executed = AskFixtures.Proposal("aap_h", "ath_4", "dispatch", ProposalStatusEnum.Executed);
                        return StubHttpHandler.Response(HttpStatusCode.OK, ArmadaJson.Serialize(executed));
                    });

                    using (TuiTestHost host = TuiCase.SignedIn(140, 45, "/inbox?tier=decision", fx.Stub))
                    {
                        host.PumpUntil(() => host.Tui.Ask.Threads.Count == 1);
                        host.Tui.Context.Events.Inject(AskFixtures.Event("proposal.changed", new ProposalEvent { ConversationId = "ath_4", Proposal = first }));
                        host.Tui.Context.Events.Inject(AskFixtures.Event("proposal.changed", new ProposalEvent { ConversationId = "ath_4", Proposal = second }));
                        host.Pump();
                        InboxScreen screen = SelectProposal(host, "aap_h");
                        host.Press("a");
                        AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_4/proposals/aap_h/approve") == 1), "approve call started and is held");
                        AssertTrue(host.Tui.Ask.IsProposalBusy("aap_h"), "the approved proposal is busy");

                        SelectProposal(host, "aap_j");
                        host.Press("r");
                        AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_4/proposals/aap_j/deny") == 1, 10000), "reject call sent while the approve is in flight");
                        AssertTrue(host.Tui.Ask.IsProposalBusy("aap_h"), "the approve is still in flight");

                        releaseApprove.Set();
                        AssertTrue(host.PumpUntil(() => !host.Tui.Ask.IsProposalBusy("aap_h") && !host.Tui.Ask.IsProposalBusy("aap_j")), "both calls finish");
                        AssertTrue(host.PumpUntil(() => host.Tui.Context.Approvals.Count == 0), "both proposals left the queue");
                        AssertEqual(screen, (InboxScreen)host.Tui.Shell.Screen!, "still on the center");
                    }
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "buttons_at_80_columns", "A long detail gives way to the buttons of its row on a narrow terminal", () =>
            {
                AskFixtures fx = new AskFixtures();
                string detail = String.Concat(Enumerable.Repeat("The refund export waits for the audit. ", 4));
                fx.Stub.Page("/api/v1/inbox/enumerate", "[{\"Kind\":\"deployment_approval\",\"Severity\":\"Warning\",\"Title\":\"Deploy to Staging\",\"EntityName\":\"Staging\",\"EnvironmentName\":\"Staging\",\"DeploymentTitle\":\"Hotfix\",\"Detail\":\"" + detail + "\",\"EntityType\":\"deployment\",\"EntityId\":\"dpl_1\",\"Href\":\"/deployments/dpl_1\"}]");
                using (TuiTestHost host = TuiCase.SignedIn(80, 24, "/inbox?tier=decision", fx.Stub))
                {
                    host.Tui.ApprovalSources.SyncInbox();
                    host.Tui.Context.Status.PollAllAsync().GetAwaiter().GetResult();
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Approvals.Count == 1), "queued");
                    TuiCase.Contains(host.Screen(), "[Approve] a  [Deny] d", "both buttons are on the row");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "mouse_buttons", "Rows carry clickable [Approve] / [Deny] buttons that run the same confirmation and call as the keys, on their own row", () =>
            {
                AskFixtures fx = new AskFixtures();
                fx.AddThread(AskFixtures.Thread("ath_2", "Greeting rollout"));
                Proposal p = AskFixtures.Proposal("aap_7", "ath_2", "dispatch", ProposalStatusEnum.Pending);
                fx.Decisions(p);
                fx.Stub.Page("/api/v1/inbox/enumerate", "[{\"Kind\":\"deployment_approval\",\"Severity\":\"Warning\",\"Title\":\"Deploy to Staging: Release 2.3 hotfix\",\"EntityName\":\"Staging\",\"EnvironmentName\":\"Staging\",\"DeploymentTitle\":\"Release 2.3 hotfix\",\"Detail\":\"v1.2\",\"EntityType\":\"deployment\",\"EntityId\":\"dpl_1\",\"Href\":\"/deployments/dpl_1\"}]");
                fx.Stub.Json("POST", "/api/v1/deployments/dpl_1/deny", "{\"Id\":\"dpl_1\",\"Title\":\"Release 2.3 hotfix\",\"EnvironmentName\":\"Staging\"}");
                using (TuiTestHost host = TuiCase.SignedIn(140, 45, "/inbox?tier=decision", fx.Stub))
                {
                    host.PumpUntil(() => host.Tui.Ask.Threads.Count == 1);
                    host.Tui.ApprovalSources.SyncInbox();
                    host.Tui.Context.Status.PollAllAsync().GetAwaiter().GetResult();
                    host.Tui.Context.Events.Inject(AskFixtures.Event("proposal.changed", new ProposalEvent { ConversationId = "ath_2", Proposal = p }));
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Approvals.Count == 2), "a deployment and a proposal are queued");
                    InboxScreen screen = (InboxScreen)host.Tui.Shell.Screen!;
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "[Approve] a  [Deny] d  [Details] x", "proposal row buttons with their keys");
                    TuiCase.Contains(frame, "[Approve] a  [Deny] d", "deployment row buttons with their keys");

                    // Each button is a TUIKit click region over "[Label] key"; the gap after it is not a button.
                    ApprovalItem deploymentRow = host.Tui.Context.Approvals.Items.First(i => i.Kind == ApprovalKindEnum.DeploymentApproval);
                    ClickRegion<ApprovalButton> deny = screen.Buttons().First(b => b.Action.ItemKey == deploymentRow.Key && b.Action.DecisionKey == 'd');
                    Rect inner = host.Tui.Shell.LastLayout!.MainInner;
                    AssertEqual("[Deny] d", frame.Split('\n')[inner.Y + deny.Area.Y].Substring(inner.X + deny.Area.X, deny.Area.Width), "the region covers the button and its key");
                    host.Click(inner.X + deny.Area.Right, inner.Y + deny.Area.Y);
                    AssertFalse(host.App.Modals.IsActive, "a click in the gap after a button decides nothing");

                    // Keyboard focus is in the sidebar and the cursor is on the other row: the click still acts on the
                    // button's own row.
                    host.Tui.Shell.FocusPane("sidebar");
                    ApprovalItem proposal = host.Tui.Context.Approvals.Items.First(i => i.Kind == ApprovalKindEnum.Proposal);
                    ApprovalItem deployment = host.Tui.Context.Approvals.Items.First(i => i.Kind == ApprovalKindEnum.DeploymentApproval);
                    ClickButton(host, screen, deployment.Key, 'd');
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "Deny asks for the same confirmation as d");
                    TuiCase.Contains(host.Screen(), "Deny \"Deploy to Staging: Release 2.3 hotfix\" without executing it?", "deny confirmation text");
                    host.Press("y");
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/deployments/dpl_1/deny") == 1), "deny call");

                    host.Pump();
                    ClickButton(host, screen, proposal.Key, 'a');
                    AssertTrue(host.PumpUntil(() => fx.Stub.CountFor("POST", "/api/v1/conversations/ath_2/proposals/aap_7/approve") == 1), "Approve sends the approve call");
                    AssertEqual(0, fx.Stub.CountFor("POST", "/api/v1/conversations/ath_2/proposals/aap_7/deny"), "no reject");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "model_alert_suggested_actions", "Needs You lists a model alert's suggested actions; an unavailable one is disabled with its reason, nothing is applied until one is chosen, and the alert stays out of the approvals queue", () =>
            {
                ModelAlert alert = new ModelAlert();
                alert.Id = "mal_1";
                alert.Title = "qwen3-coder:30b as Worker on Armada: first pass 4 of 11";
                alert.Actions.Add(new ModelAlertActionRecord { Action = ModelAlertActionEnum.Reevaluate, Changed = true, Result = "Queued probe run mpr_1." });
                alert.SuggestedActions.Add(new ModelAlertSuggestedAction { Action = ModelAlertActionEnum.MoveDown, Label = "Move captains down", Available = true, Recommended = true });
                alert.SuggestedActions.Add(new ModelAlertSuggestedAction { Action = ModelAlertActionEnum.CompactTemplate, Label = "Use the compact template", Available = false, UnavailableReason = "No compact variant exists." });
                alert.SuggestedActions.Add(new ModelAlertSuggestedAction { Action = ModelAlertActionEnum.Ignore, Label = "Ignore for 7 days", Available = true });

                List<ModelAlertSuggestedAction> applied = new List<ModelAlertSuggestedAction>();
                List<ActionMenuItem> rows = ModelAlertActions.MenuItems(null, alert, a => applied.Add(a));
                AssertEqual(3, rows.Count, "one row per suggested action");
                AssertEqual("Move captains down (Recommended)", rows[0].Label, "recommended label");
                AssertTrue(rows[0].Enabled, "available action is enabled");
                AssertFalse(rows[1].Enabled, "unavailable action is disabled");
                AssertEqual("Use the compact template - No compact variant exists.", rows[1].Label, "unavailable label names the reason");
                AssertEqual(0, applied.Count, "building the menu applies nothing");
                rows[2].Action();
                AssertEqual(ModelAlertActionEnum.Ignore, applied.Single().Action, "a row applies its own action");

                InboxItem inbox = new InboxItem { Kind = InboxItemKinds.ModelAlert, Severity = InboxSeverityEnum.Info, Title = alert.Title, Detail = "First pass 4 of 11 is below 50%.", EntityType = "model_alert", EntityId = "mal_1", Href = "/inbox?modelAlert=mal_1", ModelAlert = alert };
                AssertEqual("First pass 4 of 11 is below 50%. | Last action: Queued probe run mpr_1.", InboxItemText.Detail(null, inbox), "detail carries the latest applied action");
                AssertNull(ApprovalSources.FromInbox(inbox, null), "a model alert is not an approval");

                StubHttpHandler stub = TuiFixtures.SignedInServer();
                stub.Page("/api/v1/inbox/enumerate", "[" + System.Text.Json.JsonSerializer.Serialize(inbox) + "]");
                stub.Json("POST", "/api/v1/model-alerts/mal_1/apply", "{\"Record\":{\"Action\":\"MoveDown\",\"Changed\":true,\"Result\":\"Moved captain cpt_1 down.\"},\"Alert\":{\"Id\":\"mal_1\"}}");
                using (TuiTestHost host = TuiCase.SignedIn(160, 45, "/inbox", stub))
                {
                    AssertTrue(host.WaitForText("| Last action: Queued"), "the grid shows the latest applied action\n" + host.Screen());
                    TuiCase.Contains(host.Screen(), "a Suggested actions", "the key hint names the suggested actions");
                    TuiCase.Contains(host.Screen(), alert.Title, "alert title");
                    host.Press("enter");
                    AssertTrue(host.PumpUntil(() => host.App.Modals.IsActive), "Enter on a model alert opens its suggested actions\n" + host.Screen());
                    AssertEqual("/inbox", host.Tui.Context.Router.Current!.FullPath, "Enter does not navigate away");
                    string frame = host.Screen();
                    TuiCase.Contains(frame, "Move captains down (Recommended)", "available action listed");
                    TuiCase.Contains(frame, "Use the compact template - No compact variant exists.", "unavailable action listed with its reason");
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/model-alerts/mal_1/apply"), "opening the menu applies nothing");
                    host.Press("enter");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/model-alerts/mal_1/apply") == 1), "choosing the action applies it");
                    AssertEqual(ModelAlertActionEnum.MoveDown, stub.LastBody<ModelAlertApplyRequest>("POST", "/api/v1/model-alerts/mal_1/apply").Action, "the chosen action is sent");
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/model-alerts/mal_1/ignore"), "no ignore");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "helm_inbox_model_alert_actions", "armada inbox prints a model alert's suggested actions with availability and its latest applied action; other kinds print none", () =>
            {
                ModelAlert alert = new ModelAlert();
                alert.Actions.Add(new ModelAlertActionRecord { Action = ModelAlertActionEnum.Ignore, Result = "Ignored for 7 days." });
                alert.SuggestedActions.Add(new ModelAlertSuggestedAction { Action = ModelAlertActionEnum.MoveDown, Label = "Move captains down", Available = true, Recommended = true });
                alert.SuggestedActions.Add(new ModelAlertSuggestedAction { Action = ModelAlertActionEnum.CompactTemplate, Label = "Use the compact template", Available = false, UnavailableReason = "No compact variant exists." });
                InboxItem item = new InboxItem { Kind = InboxItemKinds.ModelAlert, Title = "alert", ModelAlert = alert };
                List<string> lines = Armada.Helm.Commands.InboxCommand.ModelAlertActionLines(item);
                AssertEqual(3, lines.Count, "two actions and the last result");
                AssertEqual("- Move captains down [MoveDown] (recommended) (available)", lines[0], "available action");
                AssertEqual("- Use the compact template [CompactTemplate] (unavailable: No compact variant exists.)", lines[1], "unavailable action with reason");
                AssertEqual("Last action: Ignored for 7 days.", lines[2], "latest applied action");
                AssertEqual(0, Armada.Helm.Commands.InboxCommand.ModelAlertActionLines(new InboxItem { Kind = InboxItemKinds.Review, Title = "Review" }).Count, "other kinds");
                AssertEqual(0, Armada.Helm.Commands.InboxCommand.ModelAlertActionLines(new InboxItem { Kind = InboxItemKinds.ModelAlert, Title = "no payload" }).Count, "model alert without its payload");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI approvals center", cases: cases);
        }

        /// <summary>
        /// Retry a landing, then stop, recall, and restart the stalled captain. Each step waits until the previous
        /// decision resolved (its item left the queue) before re-seeding the queue, and lets in-flight requests finish
        /// before pressing the next decision key, the way a user takes a moment between keys.
        /// </summary>
        /// <param name="delayMs">Delay for the captain decision routes (0 for none), to simulate a slow server.</param>
        private static void LandingAndCaptains(int delayMs)
        {
            using (TuiTestHost host = Host(out StubHttpHandler stub))
            {
                if (delayMs > 0)
                {
                    stub.Delay("POST", "/api/v1/captains/cpt_s/stop", delayMs);
                    stub.Delay("POST", "/api/v1/captains", delayMs);
                }

                Load(host);
                Select(host, ApprovalKindEnum.FailedLanding);
                host.Press("l");
                AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/missions/msn_l/retry-landing") == 1), "retry landing");
                AssertTrue(host.PumpUntil(() => TuiToasts.Has(host, NotificationSeverityEnum.Success, "Landing succeeded for \"Ship it\"")), "toast");
                Decided(host, ApprovalKindEnum.FailedLanding, "msn_l", "retry landing resolved");
                SelectSettled(host, ApprovalKindEnum.StalledCaptain);
                host.Press("s");
                TuiCase.Contains(host.Screen(), "The captain process will be terminated.", "stop text");
                host.Press("y");
                AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/captains/cpt_s/stop") == 1), "stop");
                Decided(host, ApprovalKindEnum.StalledCaptain, "cpt_s", "stop resolved");
                Load(host);
                SelectSettled(host, ApprovalKindEnum.StalledCaptain);
                host.Press("R").Press("y");
                AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/captains/cpt_s/stop") == 2), "recall uses the server's stop (recall) route");
                Decided(host, ApprovalKindEnum.StalledCaptain, "cpt_s", "recall resolved");
                Load(host);
                SelectSettled(host, ApprovalKindEnum.StalledCaptain);
                host.Press("t");
                TuiCase.Contains(host.Screen(), "deleted and recreated with", "restart text");
                host.Press("y");
                AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/captains") >= 1 && stub.CountFor("DELETE", "/api/v1/captains/cpt_s") == 1), "restart deletes and recreates");
                Decided(host, ApprovalKindEnum.StalledCaptain, "cpt_s", "restart resolved");
                Load(host);
                SelectSettled(host, ApprovalKindEnum.StalledCaptain);
                host.Tui.Context.External.UrlOpener = u => true;
                host.Press("enter");
                AssertEqual("/captains/cpt_s", host.Tui.Context.Router.Current!.FullPath, "Enter opens the item");
            }
        }

        /// <summary>
        /// Wait until a decision resolved: its item left the queue. Waiting only for the request to reach the server is
        /// not enough, because the response removes the item later and would remove an item the next step re-seeded.
        /// </summary>
        private static void Decided(TuiTestHost host, ApprovalKindEnum kind, string entityId, string what)
        {
            AssertTrue(host.PumpUntil(() => host.Tui.Context.Approvals.Find(kind, entityId) == null), what + "\n" + host.Screen());
        }

        private static InboxScreen SelectSettled(TuiTestHost host, ApprovalKindEnum kind)
        {
            AssertTrue(host.SettleRequests(), "requests settled");
            return Select(host, kind);
        }

        private static void ClickButton(TuiTestHost host, InboxScreen screen, string itemKey, char decision)
        {
            host.Screen();
            ClickRegion<ApprovalButton>? button = screen.Buttons().FirstOrDefault(b => b.Action.ItemKey == itemKey && b.Action.DecisionKey == decision);
            if (button == null) throw new AssertionException("no '" + decision + "' button for " + itemKey + "\n" + host.Screen());
            Rect main = host.Tui.Shell.LastLayout!.MainInner;
            host.Click(main.X + button.Area.X + 1, main.Y + button.Area.Y);
        }

        private static TuiTestHost Host(out StubHttpHandler stub, string? inbox = null)
        {
            stub = TuiFixtures.SignedInServer();
            stub.Page("/api/v1/inbox/enumerate", "[" +
                "{\"Kind\":\"review\",\"Severity\":\"Warning\",\"Title\":\"Review: Fix tables\",\"EntityName\":\"Fix tables\",\"Detail\":\"Waiting 5m\",\"EntityType\":\"mission\",\"EntityId\":\"msn_r\",\"Href\":\"/missions/msn_r\"}," +
                "{\"Kind\":\"landing_failed\",\"Severity\":\"Critical\",\"Title\":\"Landing failed: Ship it\",\"EntityName\":\"Ship it\",\"Detail\":\"Conflict\",\"EntityType\":\"mission\",\"EntityId\":\"msn_l\",\"Href\":\"/missions/msn_l\"}," +
                "{\"Kind\":\"stalled_captain\",\"Severity\":\"Warning\",\"Title\":\"Stalled captain: slow\",\"EntityName\":\"slow\",\"Detail\":\"No heartbeat\",\"EntityType\":\"captain\",\"EntityId\":\"cpt_s\",\"Href\":\"/captains/cpt_s\"}," +
                "{\"Kind\":\"deployment_approval\",\"Severity\":\"Warning\",\"Title\":\"Deploy to Staging: Release 2.3 hotfix\",\"EntityName\":\"Staging\",\"EnvironmentName\":\"Staging\",\"DeploymentTitle\":\"Release 2.3 hotfix\",\"Detail\":\"v1.2\",\"EntityType\":\"deployment\",\"EntityId\":\"dpl_1\",\"Href\":\"/deployments/dpl_1\"}," +
                "{\"Kind\":\"failed\",\"Severity\":\"Warning\",\"Title\":\"Failed: Other\",\"EntityName\":\"Other\",\"Detail\":\"\",\"EntityType\":\"mission\",\"EntityId\":\"msn_f\",\"Href\":\"/missions/msn_f\"}]");
            stub.Json("POST", "/api/v1/missions/msn_r/review/approve", "{\"Id\":\"msn_r\",\"Title\":\"Fix tables\"}");
            stub.Json("POST", "/api/v1/missions/msn_r/review/deny", "{\"Id\":\"msn_r\",\"Title\":\"Fix tables\"}");
            stub.Json("POST", "/api/v1/deployments/dpl_1/approve", "{\"Id\":\"dpl_1\",\"Title\":\"Release 2.3 hotfix\",\"EnvironmentName\":\"Staging\"}");
            stub.Json("POST", "/api/v1/deployments/dpl_1/deny", "{\"Id\":\"dpl_1\",\"Title\":\"Release 2.3 hotfix\",\"EnvironmentName\":\"Staging\"}");
            stub.Json("POST", "/api/v1/missions/msn_l/retry-landing", "{\"Success\":true}");
            stub.Json("POST", "/api/v1/captains/cpt_s/stop", "{}");
            stub.Json("GET", "/api/v1/captains/cpt_s", "{\"Id\":\"cpt_s\",\"Name\":\"slow\",\"Runtime\":\"ClaudeCode\"}");
            stub.On("DELETE", "/api/v1/captains/cpt_s", body => StubHttpHandler.Response(HttpStatusCode.NoContent, ""));
            stub.Json("POST", "/api/v1/captains", "{\"Id\":\"cpt_t\",\"Name\":\"slow\",\"Runtime\":\"ClaudeCode\"}");
            if (inbox != null) stub.Page("/api/v1/inbox/enumerate", inbox);
            return TuiCase.SignedIn(140, 45, "/inbox", stub);
        }

        private static void Load(TuiTestHost host)
        {
            host.Tui.Context.Status.PollAllAsync().GetAwaiter().GetResult();
            host.Pump();
            host.Tui.ApprovalSources.SyncInbox();
            ForceResync(host);
            AssertTrue(host.Tui.Context.Approvals.Count >= 4, "queue loaded\n" + host.Screen());
        }

        private static void ForceResync(TuiTestHost host)
        {
            // Re-add items a decision removed: the inbox stub is unchanged, so replay it through the mapping.
            foreach (InboxItem item in host.Tui.Context.Status.Inbox)
            {
                ApprovalItem? mapped = ApprovalSources.FromInbox(item);
                if (mapped != null && host.Tui.Context.Approvals.Find(mapped.Kind, mapped.EntityId) == null) host.Tui.Context.Approvals.Upsert(mapped, false);
            }

            host.Pump();
        }

        private static InboxScreen SelectProposal(TuiTestHost host, string proposalId)
        {
            InboxScreen screen = (InboxScreen)host.Tui.Shell.Screen!;
            host.Pump();
            host.Press("home");
            for (int i = 0; i < 20; i++)
            {
                ApprovalItem? current = screen.Current();
                if (current != null && current.Kind == ApprovalKindEnum.Proposal && current.EntityId == proposalId) return screen;
                host.Press("down");
            }

            throw new AssertionException("could not select proposal " + proposalId + "\n" + host.Screen());
        }

        private static InboxScreen Select(TuiTestHost host, ApprovalKindEnum kind)
        {
            InboxScreen screen = (InboxScreen)host.Tui.Shell.Screen!;
            host.Pump();
            for (int i = 0; i < 10; i++)
            {
                if (screen.Current()?.Kind == kind) return screen;
                host.Press("down");
            }

            host.Press("home");
            for (int i = 0; i < 10; i++)
            {
                if (screen.Current()?.Kind == kind) return screen;
                host.Press("down");
            }

            throw new AssertionException("no " + kind + " item");
        }
    }
}
