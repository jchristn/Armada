namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// UX pass of the Phase 5 screens (AG-5.31) at 80x24 and 120x40: with data, empty, slow, broken, long and many. Frames are
    /// written to ARMADA_TUI_UX_DIR when it is set.
    /// </summary>
    public sealed class TuiStandingUxSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.StandingUx";

        private static readonly string[][] _Pages = new[]
        {
            new[] { "orders", "/organization?tab=orders", "Nightly build" },
            new[] { "order", "/standing-orders/sor_1", "Keep the nightly build green" },
            new[] { "order-wakes", "/standing-orders/sor_1?tab=wakes", "Its schedule" },
            new[] { "order-revisions", "/standing-orders/sor_1?tab=revisions", "Created" },
            new[] { "wakes", "/organization?tab=orders&view=wakes", "Its schedule" },
            new[] { "wake", "/wakes/wak_2", "The checkout test was red" },
            new[] { "triggers", "/organization?tab=orders&view=triggers", "Storefront issues" },
            new[] { "trigger", "/triggers/trg_1", "contoso/storefront" },
            new[] { "trigger-fires", "/triggers/trg_1?tab=fires", "Checkout fails" },
            new[] { "reports", "/organization?tab=reports", "Nightly build red" },
            new[] { "report", "/reports/rpt_1", "had it green again" },
            new[] { "report-figures", "/reports/rpt_1?tab=figures", "14" },
            new[] { "desk", "/employees/emp_ada?tab=desk", "One escalation waits." },
            new[] { "incoming", "/employees/emp_ada?tab=incoming", "I may not change" },
            new[] { "memory", "/employees/emp_ada?tab=memory", "Releases go out" },
            new[] { "preferences", "/server?tab=notifications", "Decisions work waits on" },
            new[] { "endpoints", "/server?tab=notifications&section=endpoints", "On-call chat" },
            new[] { "deliveries", "/server?tab=notifications&section=deliveries&endpoint=nep_1", "mission.failed" }
        };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (int[] size in new[] { new[] { 80, 24 }, new[] { 120, 40 } })
            {
                int width = size[0];
                int height = size[1];
                string suffix = width + "x" + height;

                cases.Add(TuiCase.Sync(Suite, "with_data_" + suffix, "Every page shows its main thing at " + suffix, () =>
                {
                    foreach (string[] page in _Pages)
                    {
                        using TuiTestHost host = TuiEntityFixtures.Open(TuiStandingFixtures.Server(), page[1], width, height);
                        AssertTrue(host.WaitForText(page[2]), page[0] + "\n" + host.Screen());
                        host.SettleRequests();
                        TuiUxCaptureSuite.Save(host, "standing-" + page[0] + "-" + suffix);
                    }
                }));

                cases.Add(TuiCase.Sync(Suite, "dialogs_" + suffix, "The dialogs fit, and the five-minute floor can be read whole, at " + suffix, () =>
                {
                    using TuiTestHost host = TuiEntityFixtures.Open(TuiStandingFixtures.Server(), "/standing-orders/sor_1", width, height);
                    AssertTrue(host.WaitForText("Keep the nightly build green"), "page");
                    host.Press("e");
                    FormModal form = TuiOutsideFixtures.Form(host);
                    host.Pump();
                    TuiUxCaptureSuite.Save(host, "standing-order-form-" + suffix);
                    TuiOutsideFixtures.Field<InputField>(form, "At most every").Value = "1m";
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => !String.IsNullOrEmpty(form.Error)), "stopped");
                    host.Pump();
                    string frame = TuiUxCaptureSuite.Save(host, "standing-order-floor-" + suffix);
                    TuiCase.Contains(Words(frame), "An order cannot wake an employee more often than every 5 minutes", "its start");
                    TuiCase.Contains(Words(frame), "use a trigger.", "its end");
                    host.Press("esc");
                    host.SettleRequests();
                    if (host.App.Modals.Top is ConfirmDialog) host.Press("y");
                    host.Press("k");
                    TuiOutsideFixtures.Form(host);
                    TuiUxCaptureSuite.Save(host, "standing-wake-form-" + suffix);
                    host.Press("esc");
                    host.Tui.Context.Navigate("/organization?tab=orders&view=triggers");
                    AssertTrue(host.WaitForText("Storefront issues"), "triggers");
                    host.SettleRequests();
                    host.Press("n");
                    form = TuiOutsideFixtures.Form(host);
                    TuiUxCaptureSuite.Save(host, "standing-trigger-form-" + suffix);
                    host.Press("esc");
                    host.Press("t");
                    TuiOutsideFixtures.Form(host);
                    TuiUxCaptureSuite.Save(host, "standing-trigger-try-form-" + suffix);
                    host.Press("ctrl+s");
                    AssertTrue(host.WaitForText("What would start"), "tried\n" + host.Screen());
                    TuiUxCaptureSuite.Save(host, "standing-trigger-tried-" + suffix);
                    host.Press("esc");
                    host.Tui.Context.Navigate("/server?tab=notifications&section=endpoints");
                    AssertTrue(host.WaitForText("On-call chat"), "webhooks");
                    host.SettleRequests();
                    host.Press("n");
                    TuiOutsideFixtures.Form(host);
                    TuiUxCaptureSuite.Save(host, "standing-endpoint-form-" + suffix);
                }));
            }

            cases.Add(TuiCase.Sync(Suite, "empty", "Nothing set up yet: each page says what it is for and how to start", () =>
            {
                foreach (string[] page in new[]
                {
                    new[] { "orders", "/organization?tab=orders", "No standing order yet. Press n" }, new[] { "wakes", "/organization?tab=orders&view=wakes", "Nobody woke yet." }, new[] { "triggers", "/organization?tab=orders&view=triggers", "No trigger yet. Press n" },
                    new[] { "reports", "/organization?tab=reports", "No report yet." }, new[] { "fires", "/triggers/trg_1?tab=fires", "Nothing arrived yet. Press t" }, new[] { "desk", "/employees/emp_ada?tab=desk", "Nothing is on its desk." },
                    new[] { "incoming", "/employees/emp_ada?tab=incoming", "Nothing was sent to it yet." }, new[] { "memory", "/employees/emp_ada?tab=memory", "It remembers nothing yet." },
                    new[] { "endpoints", "/server?tab=notifications&section=endpoints", "No webhook yet. Press n" }, new[] { "deliveries", "/server?tab=notifications&section=deliveries", "Nothing was posted yet." }
                })
                {
                    using TuiTestHost host = TuiEntityFixtures.Open(TuiStandingFixtures.Empty(), page[1], 80, 24);
                    AssertTrue(host.PumpUntil(() => Words(host.Screen()).Contains(page[2], StringComparison.Ordinal)), page[0] + "\n" + host.Screen());
                    host.SettleRequests();
                    TuiUxCaptureSuite.Save(host, "standing-empty-" + page[0] + "-80x24");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "slow_then_broken", "While it loads a page says so, and when it cannot load it says why, and nothing is asked twice", () =>
            {
                foreach (string[] page in _Pages)
                {
                    using TuiTestHost host = TuiEntityFixtures.Open(TuiStandingFixtures.Broken(), page[1], 80, 24);
                    AssertTrue(host.WaitForText("The database is busy."), page[0] + " says why\n" + host.Screen());
                    host.SettleRequests();
                    TuiUxCaptureSuite.Save(host, "standing-error-" + page[0] + "-80x24");
                }
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "loading", "A slow server: the page is there and says that it is loading", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                stub.Delay("POST", "/api/v1/standing-orders/enumerate", 1500);
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=orders", 80, 24);
                host.Pump();
                string frame = TuiUxCaptureSuite.Save(host, "standing-loading-orders-80x24");
                TuiCase.Contains(frame, "Loading", "said");
                TuiCase.NotContains(frame, "No standing order yet", "not called empty");
                AssertTrue(host.WaitForText("Nightly build"), "then it is there");
            }));

            cases.Add(TuiCase.Sync(Suite, "long_and_many", "Long text keeps the columns and can be read whole; many wakes fit the chart", () =>
            {
                StandingOrder order = TuiStandingFixtures.Order();
                order.Definition.Title = String.Join(" ", Enumerable.Repeat("Watch the nightly build of the storefront and the warehouse", 4));
                order.Definition.Objective = String.Join(" ", Enumerable.Repeat("Look at every failed test and say which change broke it.", 30)) + " This is the end.";
                order.EmployeeName = "Ada of the platform and infrastructure organization";
                List<Wake> many = new List<Wake>();
                for (int i = 0; i < 120; i++)
                {
                    Wake wake = TuiStandingFixtures.Wake(1 + i % 8, i % 5 == 0 ? WakeOutcomeEnum.Acted : WakeOutcomeEnum.Quiet, String.Join(" ", Enumerable.Repeat("Read the log of the run.", 20)));
                    wake.Id = "wak_m" + i;
                    many.Add(wake);
                }

                StubHttpHandler stub = TuiStandingFixtures.Server();
                stub.Page("/api/v1/standing-orders/enumerate", TuiStandingFixtures.List(order));
                stub.Json("GET", "/api/v1/standing-orders/sor_1", ArmadaJson.Serialize(TuiStandingFixtures.Detail(order, many)));
                stub.Page("/api/v1/wakes/enumerate", TuiStandingFixtures.List(many.Take(25).ToArray<object>()));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=orders", 80, 24);
                AssertTrue(host.WaitForText("Watch the nightly"), "listed\n" + host.Screen());
                string list = TuiUxCaptureSuite.Save(host, "standing-long-orders-80x24");
                TuiCase.Contains(list, "in 3 h", "the next look is not pushed out");
                host.Press("enter");
                AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is StandingOrderScreen s && s.Entity != null), "page");
                host.SettleRequests();
                TuiUxCaptureSuite.Save(host, "standing-long-order-80x24");
                for (int i = 0; i < 12 && !host.Screen().Contains("This is the end.", StringComparison.Ordinal); i++) host.Press("pgdn");
                TuiCase.Contains(host.Screen(), "This is the end.", "the whole text can be reached");
                TuiEntityFixtures.Screen<StandingOrderScreen>(host).ShowPanel("wakes");
                host.Pump();
                string wakes = TuiUxCaptureSuite.Save(host, "standing-many-wakes-80x24");
                AssertTrue(wakes.Split('\n').All(l => l.TrimEnd('\r').Length <= 80), "inside the screen");
            }));

            cases.Add(TuiCase.Sync(Suite, "words_translated", "Every phrase these screens can say is in every catalog locale with its placeholders", () =>
            {
                string path = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Armada.Core", "Resources", "i18n", "armada.json");
                I18nCatalog catalog = ArmadaJson.Deserialize<I18nCatalog>(File.ReadAllText(path)) ?? throw new AssertionException("catalog");
                List<string> missing = new List<string>();
                foreach (KeyValuePair<string, I18nLocalePack> locale in catalog.Locales)
                {
                    foreach (string phrase in Spoken())
                    {
                        string? text = locale.Value.Phrases?.GetValueOrDefault(phrase) ?? locale.Value.Terms?.GetValueOrDefault(phrase);
                        if (String.IsNullOrWhiteSpace(text)) missing.Add(locale.Key + ": " + phrase);
                        else if (Placeholders(phrase) != Placeholders(text)) missing.Add(locale.Key + " (placeholders): " + phrase);
                    }
                }

                if (missing.Count > 0) throw new AssertionException("untranslated: " + String.Join("; ", missing));
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI standing orders, triggers and briefs UX", cases: cases);
        }

        // The text of a frame with its boxes and line breaks taken out.
        private static string Words(string frame)
        {
            return Regex.Replace(Regex.Replace(frame, "[^\\x20-\\x7e]|[|+]", " "), " +", " ");
        }

        // What the screens say by value, read from the enums so that a new value is caught.
        private static IEnumerable<string> Spoken()
        {
            List<string> words = new List<string>(TuiStandingPhrases.All);
            foreach (WakeOutcomeEnum value in Enum.GetValues<WakeOutcomeEnum>()) words.AddRange(new[] { WakeText.Outcome(value), WakeText.Meaning(value) });
            foreach (WakeSourceEnum value in Enum.GetValues<WakeSourceEnum>()) words.Add(WakeText.Source(value));
            foreach (StandingOrderStateEnum value in Enum.GetValues<StandingOrderStateEnum>()) words.Add(value.ToString());
            foreach (ReportKindEnum value in Enum.GetValues<ReportKindEnum>()) words.Add(ReportText.Kind(value));
            foreach (ReportHealthEnum value in Enum.GetValues<ReportHealthEnum>()) words.Add(ReportText.Health(value));
            foreach (ReportAudienceEnum value in Enum.GetValues<ReportAudienceEnum>()) words.Add(ReportText.Audience(value));
            foreach (TriggerKindEnum value in Enum.GetValues<TriggerKindEnum>()) words.Add(TriggerText.Kind(value));
            foreach (TriggerTargetKindEnum value in Enum.GetValues<TriggerTargetKindEnum>()) words.Add(TriggerText.Target(value));
            foreach (TriggerIntakeActionEnum value in Enum.GetValues<TriggerIntakeActionEnum>()) words.Add(TriggerText.Intake(value));
            foreach (TriggerFireOutcomeEnum value in Enum.GetValues<TriggerFireOutcomeEnum>()) words.Add(TriggerText.Outcome(value));
            foreach (TriggerStartKindEnum value in Enum.GetValues<TriggerStartKindEnum>()) words.Add(TriggerText.Started(value));
            foreach (NotificationDeliveryStateEnum value in Enum.GetValues<NotificationDeliveryStateEnum>()) words.Add(NotificationText.State(value));
            foreach (NotificationEventDefinition value in NotificationEventCatalog.Events) words.Add(value.Description);
            return words.Where(w => w != "GitHub").Distinct(StringComparer.Ordinal);
        }

        private static string Placeholders(string text)
        {
            return String.Join(",", Regex.Matches(text, "{{[a-zA-Z]+}}").Select(m => m.Value).OrderBy(v => v, StringComparer.Ordinal));
        }
    }
}
