namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Feedback;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Feedback and Guards screens as a person sees them at 80x24 and 120x40: full, empty, failing, with very long text and
    /// with many items, in English and in German. The frames are written to the folder that ARMADA_TUI_UX_DIR names.
    /// </summary>
    public sealed class TuiFeedbackUxSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.FeedbackUx";

        private static readonly string[] _Lists =
        {
            "findings", "/missions?tab=feedback", "/api/v1/findings/enumerate", "disputes", "/missions?tab=feedback&view=disputes", "/api/v1/disputes/enumerate",
            "escalations", "/missions?tab=feedback&view=escalations", "/api/v1/escalations/enumerate", "consults", "/missions?tab=feedback&view=consults", "/api/v1/consults/enumerate",
            "messages", "/missions?tab=feedback&view=messages", "/api/v1/message-threads/enumerate", "trips", "/server?tab=guards&view=trips", "/api/v1/guards/events/enumerate",
            "budgets", "/server?tab=guards&view=budgets", "/api/v1/budgets/enumerate"
        };

        /// <summary>
        /// Build the descriptor for this suite.
        /// </summary>
        /// <returns>Descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (int[] size in new[] { new[] { 80, 24 }, new[] { 120, 40 } })
            {
                int width = size[0];
                int height = size[1];
                string suffix = width + "x" + height;
                foreach (string locale in new[] { "en", "de" })
                {
                    string name = suffix + (locale == "en" ? "" : "-" + locale);
                    cases.Add(TuiCase.Sync(Suite, "frames_" + name, "Every screen and form with records at " + name, () => Frames(width, height, locale, name)));
                }

                cases.Add(TuiCase.Sync(Suite, "states_" + suffix, "Every list empty, failing and full at " + suffix, () => States(width, height, suffix)));
                cases.Add(TuiCase.Sync(Suite, "long_text_" + suffix, "Text of thousands of characters can be read to its end with the arrow keys at " + suffix, () => LongTexts(width, height, suffix)));
            }

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI feedback and guards UX", cases: cases);
        }

        private static void Frames(int width, int height, string locale, string name)
        {
            using TuiTestHost host = TuiCase.SignedIn(width, height, "/server?tab=guards", TuiFeedbackFixtures.Server());
            host.Tui.Context.Loc.SetCatalog(ArmadaJson.Deserialize<I18nCatalog>(File.ReadAllText(Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Armada.Core", "Resources", "i18n", "armada.json"))));
            host.Tui.Context.Loc.SetLocale(locale);
            foreach (string[] list in _Lists.Chunk(3)) Shot(host, list[1], "feedback-" + list[0] + "-" + name);
            Shot(host, "/server?tab=guards&view=limits", "feedback-limits-" + name);
            Shot(host, "/server?tab=guards", "feedback-freezes-" + name);
            Shot(host, "/findings/fnd_1", "feedback-finding-" + name);
            Shot(host, "/findings/fnd_2", "feedback-dispute-" + name);
            Shot(host, "/findings/fnd_2?tab=history", "feedback-finding-history-" + name);
            Shot(host, "/escalations/esc_1", "feedback-escalation-" + name);
            Shot(host, "/escalations/esc_1?tab=history", "feedback-escalation-history-" + name);
            Shot(host, "/consults/cns_1", "feedback-consult-" + name);
            Shot(host, "/message-threads/mth_1", "feedback-thread-" + name);
            Shot(host, "/lineages/lin_1", "feedback-lineage-" + name);
            Shot(host, "/employees/emp_builder", "feedback-employee-" + name);
            for (int i = 0; i < 5; i++)
            {
                if (i == 0) Shot(host, "/inbox", "feedback-inbox-" + i + "-" + name);
                else
                {
                    host.Press("down").SettleRequests();
                    TuiUxCaptureSuite.Save(host, "feedback-inbox-" + i + "-" + name);
                }
            }

            foreach (string[] form in new[]
            {
                new[] { "/findings/fnd_1", "a", "answer" }, new[] { "/findings/fnd_2", "d", "decide" }, new[] { "/escalations/esc_1", "a", "escalation" }, new[] { "/message-threads/mth_1", "w", "reply" },
                new[] { "/employees/emp_builder", "m", "message" }, new[] { "/server?tab=guards&view=limits", "e", "limit" }, new[] { "/server?tab=guards&view=limits", "enter", "limit-explained" }, new[] { "/server?tab=guards&view=trips", "enter", "trip" },
                new[] { "/server?tab=guards&view=budgets", "n", "budget" }, new[] { "/inbox?item=frz_1", "l", "raise" }, new[] { "/inbox?item=frz_1", "c", "end" }
            })
            {
                Open(host, form[0]);
                host.Press(form[1]).SettleRequests();
                AssertTrue(host.PumpUntil(() => host.App.Modals.Top != null), form[2] + " opens\n" + host.Screen());
                TuiUxCaptureSuite.Save(host, "feedback-form-" + form[2] + "-" + name);
                host.Press("esc");
                if (host.App.Modals.Top != null) host.Press("esc");
            }
        }

        private static void States(int width, int height, string suffix)
        {
            foreach (string[] list in _Lists.Chunk(3))
            {
                StubHttpHandler stub = TuiFeedbackFixtures.Server();
                stub.Page(list[2], "[]");
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, list[1], width, height))
                {
                    host.SettleRequests();
                    string empty = TuiUxCaptureSuite.Save(host, "feedback-empty-" + list[0] + "-" + suffix);
                    AssertTrue(empty.Contains("No ", StringComparison.Ordinal), list[0] + " says that it is empty\n" + empty);
                }

                stub = TuiFeedbackFixtures.Server();
                stub.Json("POST", list[2], "{\"Error\":\"InternalError\",\"Message\":\"The database is locked.\"}", HttpStatusCode.InternalServerError);
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, list[1], width, height))
                {
                    host.SettleRequests();
                    TuiCase.Contains(TuiUxCaptureSuite.Save(host, "feedback-error-" + list[0] + "-" + suffix), "The database is locked.", list[0] + " says what went wrong");
                }
            }

            StubHttpHandler many = TuiFeedbackFixtures.Server();
            List<Finding> findings = Enumerable.Range(1, 250).Select(i =>
            {
                Finding finding = TuiFeedbackFixtures.Finding(FindingStateEnum.Open);
                finding.Id = "fnd_m" + i;
                finding.Scenario = "Finding number " + i + ": " + finding.Scenario;
                return finding;
            }).ToList();
            many.Page("/api/v1/findings/enumerate", TuiFeedbackFixtures.List(findings.ToArray()));
            using (TuiTestHost host = TuiEntityFixtures.Open(many, "/missions?tab=feedback", width, height))
            {
                AssertTrue(host.WaitForText("Finding number 1:"), "rows\n" + host.Screen());
                host.Press("end").SettleRequests();
                TuiUxCaptureSuite.Save(host, "feedback-many-" + suffix);
                host.Tui.Context.Navigate("/lineages/lin_1");
                AssertTrue(host.WaitForText("lin_1"), "lineage");
                host.SettleRequests();
            }
        }

        private static void LongTexts(int width, int height, string suffix)
        {
            string text = String.Join(" ", Enumerable.Range(1, 900).Select(i => "word" + i)) + " LASTWORD";
            StubHttpHandler stub = TuiFeedbackFixtures.Server();
            Finding finding = TuiFeedbackFixtures.Finding(FindingStateEnum.Open);
            finding.Scenario = text;
            TuiFeedbackFixtures.Add(stub, finding);
            EscalationDetail escalation = TuiFeedbackFixtures.EscalationDetail();
            escalation.Escalation.Context = text;
            stub.Json("GET", "/api/v1/escalations/esc_1", ArmadaJson.Serialize(escalation));
            MessageThreadDetail thread = TuiFeedbackFixtures.ThreadDetail(MessageThreadStateEnum.Open);
            thread.Messages[1].BodyText = text;
            stub.Json("GET", "/api/v1/message-threads/mth_1", ArmadaJson.Serialize(thread));
            using TuiTestHost host = TuiEntityFixtures.Open(stub, "/findings/fnd_1", width, height);
            foreach (string path in new[] { "/findings/fnd_1", "/escalations/esc_1", "/message-threads/mth_1" })
            {
                Open(host, path);
                for (int i = 0; i < 60 && !host.Screen().Contains("LASTWORD", StringComparison.Ordinal); i++) host.Press("down");
                TuiCase.Contains(TuiUxCaptureSuite.Save(host, "feedback-long-" + path.Split('/')[1] + "-" + suffix), "LASTWORD", "the end of " + path);
            }

            Open(host, "/findings/fnd_1");
            host.Press("a").SettleRequests();
            TuiCase.Contains(TuiUxCaptureSuite.Save(host, "feedback-long-form-" + suffix), "Commit that fixes it", "a long finding leaves room for its form");
            AssertEqual(1, LongText.Rows("one\n\n  ").Count, "empty lines are not rows");
        }

        private static string Shot(TuiTestHost host, string path, string name)
        {
            Open(host, path);
            return TuiUxCaptureSuite.Save(host, name);
        }

        private static void Open(TuiTestHost host, string path)
        {
            host.Tui.Context.Navigate(path);
            host.Pump();
            host.SettleRequests();
            host.Pump();
        }
    }
}
