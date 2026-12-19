namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Insights;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;

    /// <summary>
    /// UX pass of Insights, Concurrency, the organization's health and the lineage timeline in the terminal (AG-9.15) at 80x24
    /// and 120x40, in English and German. Frames are written to ARMADA_TUI_UX_DIR when it is set.
    /// </summary>
    public sealed class TuiInsightsUxSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.InsightsUx";
        private static readonly string[] _Tabs = new[] { "attention", "organization", "people", "feedback", "guards", "wakes", "a2a", "publishing", "capacity" };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (int[] size in new[] { new[] { 80, 24 }, new[] { 120, 40 } })
            {
                int width = size[0];
                int height = size[1];
                foreach (string locale in new[] { "en", "de" })
                {
                    bool german = locale == "de";
                    string suffix = locale + "-" + width;
                    cases.Add(TuiCase.Sync(Suite, "pages_" + suffix, "Every tab and table of Insights at " + width + "x" + height + " in " + locale, () =>
                    {
                        using TuiTestHost host = TuiEntityFixtures.Open(TuiInsightsFixtures.Server(), "/missions", width, height);
                        if (german) TuiPlanningFixtures.InGerman(host);
                        host.Tui.Context.Status.PollAllAsync().GetAwaiter().GetResult();
                        host.Pump();
                        Shot(host, "/insights", "insights-" + suffix + "-overview", german);
                        foreach (string tab in _Tabs.Append("cost"))
                        {
                            Shot(host, tab == "cost" ? InsightLinks.Cost() : InsightLinks.Tab(tab), "insights-" + suffix + "-" + tab, german);
                            InsightsScreen screen = TuiEntityFixtures.Screen<InsightsScreen>(host);
                            foreach (InsightSection section in screen.Sections())
                            {
                                screen.Show(section.Key);
                                host.Pump();
                                string frame = TuiUxCaptureSuite.Save(host, "insights-" + suffix + "-" + section.Key.Replace('/', '-'));
                                if (german) English(frame, section.Key);
                                TuiCase.NotContains(frame, "emp_", section.Key + " shows names");
                            }
                        }

                        Shot(host, "/activity?source=concurrency", "insights-" + suffix + "-concurrency", german);
                        host.Tui.Context.Navigate(InsightLinks.Tab("organization", "Organization/retunes"));
                        host.SettleRequests();
                        host.Press("enter");
                        host.SettleRequests();
                        TuiUxCaptureSuite.Save(host, "insights-" + suffix + "-effect");
                        host.Press("esc").Press("v");
                        host.Pump();
                        TuiUxCaptureSuite.Save(host, "insights-" + suffix + "-values");
                    }));
                    cases.Add(TuiCase.Sync(Suite, "tree_and_timeline_" + suffix, "The tree with health and the lineage timeline at " + width + "x" + height + " in " + locale, () =>
                    {
                        StubHttpHandler stub = TuiFeedbackFixtures.Server();
                        stub.Json("GET", "/api/v1/lineages/lin_1/timeline", TuiEntityFixtures.Page(TuiInsightsFixtures.Timeline().Select(e => ArmadaJson.Serialize(e)).ToArray()));
                        stub.Json("GET", "/api/v1/organization/tree", TuiEntityFixtures.Page(ArmadaJson.Serialize(Tree())));
                        stub.Page("/api/v1/organization/advice/enumerate", "[]");
                        using TuiTestHost host = TuiEntityFixtures.Open(stub, "/missions", width, height);
                        if (german) TuiPlanningFixtures.InGerman(host);
                        Shot(host, "/organization", "insights-" + suffix + "-tree", german);
                        host.Press("down").Press("down");
                        TuiUxCaptureSuite.Save(host, "insights-" + suffix + "-tree-reason");
                        host.Tui.Context.Navigate("/lineages/lin_1");
                        host.SettleRequests();
                        host.Press("]");
                        host.Press("down");
                        string frame = TuiUxCaptureSuite.Save(host, "insights-" + suffix + "-timeline");
                        if (german) English(frame, "timeline");
                    }));
                }

                cases.Add(TuiCase.Sync(Suite, "empty_" + width, "Insights of a new organization at " + width + "x" + height, () =>
                {
                    using TuiTestHost host = TuiEntityFixtures.Open(TuiInsightsFixtures.Server(Enum.GetValues<InsightViewEnum>()), "/missions", width, height);
                    foreach (string tab in new[] { "overview", "attention", "organization", "capacity" }) Shot(host, InsightLinks.Tab(tab), "insights-empty-" + width + "-" + tab, false);
                }));
            }

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI Insights UX", cases: cases);
        }

        internal static OrganizationTreeNode Tree()
        {
            OrganizationTreeNode Node(string id, string name, string title, ReportHealthEnum health, string? reason, params OrganizationTreeNode[] reports)
            {
                OrganizationTreeNode node = new OrganizationTreeNode(new Employee { Id = id, Name = name, Title = title, TenantId = "ten_default", Duties = new List<DutyEnum> { DutyEnum.Build } }, 0) { Health = health };
                if (reason != null) node.HealthReasons.Add(reason);
                node.Reports.AddRange(reports);
                return node;
            }

            return Node("emp_ada", "Ada", "Chief Engineer", ReportHealthEnum.Healthy, null,
                Node("emp_grace", "Grace", "Release engineering and customer escalation lead for the payments team", ReportHealthEnum.AtRisk, "1 employee below it reports Unhealthy.",
                    Node("emp_linus", "Linus", "Reviewer", ReportHealthEnum.Unhealthy, "Its latest report (rpt_1) says Unhealthy.")),
                Node("emp_new", "Margaret", "Tester", ReportHealthEnum.Unknown, null));
        }

        private static void Shot(TuiTestHost host, string route, string name, bool german)
        {
            host.Tui.Context.Navigate(route);
            host.SettleRequests();
            host.Pump();
            string frame = TuiUxCaptureSuite.Save(host, name);
            if (german) English(frame, route);
        }

        private static void English(string frame, string label)
        {
            foreach (string word in new[] { "Loading", " of ", " for ", "measured", "Unavailable", "Nothing", "Summary", "Range", "Employee", "Missions ", "First pass" }) TuiCase.NotContains(frame, word, label);
        }
    }
}
