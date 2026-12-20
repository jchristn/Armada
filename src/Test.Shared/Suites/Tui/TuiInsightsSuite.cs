namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Insights;
    using Armada.Tui;
    using Armada.Tui.Screens;
    using Armada.Tui.Screens.Activity;
    using Armada.Tui.Screens.Insights;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Insights in the terminal (AG-9.15): numbers as the API words them, gaps that stay gaps, tabs without numbers, filters,
    /// the effect of a retune, the Concurrency tab, the tree's health and the lineage timeline.
    /// </summary>
    public sealed class TuiInsightsSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Insights";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "words_cover_every_code", "Every value has a short name and every code of a table has words", () =>
            {
                foreach (InsightDefinition definition in InsightsService.Definitions()) AssertTrue(InsightWords.Short(definition.Id) != definition.Id, definition.Id + " has a short name");
                Covered<AttentionItemKindEnum>("by_kind_trend");
                Covered<WakeOutcomeEnum>("by_outcome");
                Covered<MissionWaitGateEnum>("by_gate");
                Covered<GuardEnum>("by_guard");
                Covered<FindingDispositionEnum>("by_disposition");
                Covered<EscalationLevelEnum>("by_level");
                Covered<AgentTaskStateEnum>("state");
                AssertEqual("From other teams: Needs an answer", InsightWords.Part("by_state", "Inbound:InputRequired"), "direction and state");
                AssertEqual("emp_1", InsightWords.Part("by_employee", "emp_1"), "an id stays");
            }));

            cases.Add(TuiCase.Sync(Suite, "words_are_translated", "Names, titles and words of Insights are in every locale", () =>
            {
                I18nCatalog catalog = System.Text.Json.JsonSerializer.Deserialize<I18nCatalog>(File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "src", "Armada.Core", "Resources", "i18n", "armada.json")), new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
                List<string> words = InsightWords.All.Concat(InsightsService.Definitions().Select(d => d.Name)).Concat(Enum.GetValues<InsightViewEnum>().SelectMany(v => TuiInsightsFixtures.Report(v).Tables.Select(t => t.Title)))
                    .Concat(InsightRange.All.Select(r => r.Value)).Concat(InsightRange.All.Select(r => InsightRange.Before(r.Key))).Distinct().ToList();
                foreach (KeyValuePair<string, I18nLocalePack> locale in catalog.Locales)
                {
                    List<string> missing = words.Where(w => !(locale.Value.Phrases?.ContainsKey(w) ?? false) && !(locale.Value.Terms?.ContainsKey(w) ?? false)).ToList();
                    AssertEqual("", String.Join("; ", missing), locale.Key);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "values_keep_the_text_of_the_api", "A value is the API's text; a narrow column drops the interval first and never the counts", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiInsightsFixtures.Server(), "/insights");
                LocalizationService loc = host.Tui.Context.Loc;
                InsightValue rate = TuiInsightsFixtures.Value("firstPassRate", 24, 30);
                AssertEqual(rate.Text, InsightText.Value(loc, rate), "as the API wrote it");
                AssertEqual("24 of 30 (80%)", InsightText.Fit(loc, rate, 15), "without the interval");
                AssertEqual("24 of 30", InsightText.Fit(loc, rate, 9), "the counts");
                InsightValue few = TuiInsightsFixtures.Value("firstPassRate", 2, 3);
                AssertTrue(few.Withheld, "too few");
                AssertEqual("2 of 3", InsightText.Fit(loc, few, 8), "no rate from three");
                InsightValue none = InsightNumbers.Unavailable(TuiInsightsFixtures.Definition("cost"), "It has no history.");
                AssertEqual("unavailable", InsightText.Fit(loc, none, 12), "unavailable in words, not zero");
                TuiPlanningFixtures.InGerman(host);
                AssertEqual("24 von 30 (80 %, 63 bis 90)", InsightText.Value(loc, rate), "German words, same digits");
                AssertEqual("22 auf 30 (0,73)", InsightText.Value(loc, TuiInsightsFixtures.Value("reworkRounds", 22, 30)), "German decimal comma");
                AssertEqual("Nicht verf\u00fcgbar: Es gibt keinen Verlauf.", InsightText.Value(loc, none), "reason");
            }));

            cases.Add(TuiCase.Sync(Suite, "a_day_not_counted_is_a_gap", "A day that was not rolled up is marked in the chart and is no zero", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiInsightsFixtures.Server(), InsightLinks.Tab("attention", "Attention/trend"));
                InsightsScreen screen = Loaded(host);
                AssertTrue(screen.TimeChart.Visible, "chart");
                AssertTrue(Double.IsNaN(screen.TimeChart.Series[0].Values[2]), "missing");
                TuiCase.Contains(host.Screen(), "~ not counted", "said in the legend");
                TuiCase.Contains(host.Screen(), "o Acts per change, up to", "the line has its own scale");
                host.Press("h");
                AssertFalse(screen.TimeChart.Visible, "h hides the chart and leaves the table");
            }));

            cases.Add(TuiCase.Sync(Suite, "tabs_without_numbers_are_left_out", "Feedback and Guards have no tab until something was counted; Capacity always has", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiInsightsFixtures.Server(InsightViewEnum.Feedback, InsightViewEnum.Guards), InsightLinks.Tab("capacity"));
                HubScreen hub = TuiEntityFixtures.Screen<HubScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => hub.VisibleTabs().Any(t => t.Key == "wakes"), "read");
                AssertEqual("overview,attention,organization,people,wakes,a2a,publishing,capacity", String.Join(",", hub.VisibleTabs().Select(t => t.Key)), "tabs");
            }));

            cases.Add(TuiCase.Sync(Suite, "range_and_team_reach_the_api_and_the_route", "Range and team are asked of the API and kept in the route", () =>
            {
                StubHttpHandler stub = TuiInsightsFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, InsightLinks.Tab("people", "People/by_employee"));
                InsightsScreen screen = Loaded(host);
                host.Press("down").Press("t");
                TuiEntityFixtures.WaitForQuery(host, stub, "GET", "/api/v1/insights/people", "subtreeId", "emp_grace");
                host.SettleRequests();
                TuiCase.Contains(host.Screen(), "Only Grace and the team below.", "says so");
                TuiCase.Contains(host.Tui.Context.Router.Current!.FullPath, "subtreeId=emp_grace", "route");
                screen.RangeField.Choose(screen.RangeField.Options[1]);
                TuiEntityFixtures.WaitForRequest(host, stub, "GET", "/api/v1/insights/people", r => r.Query.Contains("range=30d") && r.Query.Contains("subtreeId=emp_grace"), "both");
                host.SettleRequests();
                host.Press("x");
                AssertEqual("", screen.SubtreeId, "everyone again");
            }));

            cases.Add(TuiCase.Sync(Suite, "export_writes_every_row", "Export saves the CSV of the table on screen", () =>
            {
                StubHttpHandler stub = TuiInsightsFixtures.Server();
                stub.On("GET", "/api/v1/insights/capacity/export", b => new System.Net.Http.HttpResponseMessage(HttpStatusCode.OK) { Content = new System.Net.Http.StringContent("a,b\n", System.Text.Encoding.UTF8, "text/csv") });
                using TuiTestHost host = TuiEntityFixtures.Open(stub, InsightLinks.Tab("capacity", "Capacity/by_gate"));
                InsightsScreen screen = Loaded(host);
                string path = Path.Combine(Path.GetTempPath(), "armada-insights-" + Guid.NewGuid().ToString("N") + ".csv");
                try
                {
                    screen.ExportTo(path);
                    TuiEntityFixtures.WaitFor(host, () => File.Exists(path), "written");
                    TuiCase.Contains(stub.Last("GET", "/api/v1/insights/capacity/export").Query, "table=by_gate", "one table");
                }
                finally
                {
                    File.Delete(path);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "export_as_json", "j offers a .json file, and that name saves the API's JSON export", () =>
            {
                StubHttpHandler stub = TuiInsightsFixtures.Server();
                stub.Json("GET", "/api/v1/insights/capacity/export", ArmadaJson.Serialize(TuiInsightsFixtures.Report(InsightViewEnum.Capacity)));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, InsightLinks.Tab("capacity", "Capacity/by_gate"));
                InsightsScreen screen = Loaded(host);
                host.Press("j");
                AssertTrue(host.WaitForText("Export JSON"), "dialog");
                TuiCase.Contains(host.Screen(), "by_gate.json", "file name");
                host.Press("esc");
                string path = Path.Combine(Path.GetTempPath(), "armada-insights-" + Guid.NewGuid().ToString("N") + ".json");
                try
                {
                    screen.ExportTo(path);
                    TuiEntityFixtures.WaitFor(host, () => File.Exists(path), "written");
                    TuiCase.Contains(stub.Last("GET", "/api/v1/insights/capacity/export").Query, "format=json", "JSON was asked");
                    AssertEqual(InsightViewEnum.Capacity, ArmadaJson.Deserialize<InsightsReport>(File.ReadAllText(path))!.View, "a report");
                }
                finally
                {
                    File.Delete(path);
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "a_retune_says_whether_it_helped", "Enter on a retune sets it beside the revision before", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiInsightsFixtures.Server(), InsightLinks.Tab("organization", "Organization/retunes"));
                Loaded(host);
                host.Press("enter");
                AssertTrue(host.WaitForText("Yes. Better: First-pass rate."), "answer first");
                TuiCase.Contains(host.Screen(), "12 of 30 (40%, 25 to 58)", "before");
                TuiCase.Contains(host.Screen(), "Wake yield: Too little to compare", "few samples are no verdict");
            }));

            cases.Add(TuiCase.Sync(Suite, "answers_follow_the_shared_rules", "The overview answers like the dashboard, and says when it cannot", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiInsightsFixtures.Server(), "/insights");
                TuiContext context = host.Tui.Context;
                InsightsReport people = TuiInsightsFixtures.Report(InsightViewEnum.People);
                AssertEqual("Payments Release Engineering: its work passes the first review less often than that of the others.", InsightAnswers.Struggling(context, people).Lines[0], "whole interval below");
                people.Tables[0].Rows.RemoveAll(r => r.Key == "emp_release");
                AssertEqual("Nobody stands out.", InsightAnswers.Struggling(context, people).Lines[0], "overlapping intervals are no finding");
                AssertEqual("There is too little reviewed work to say.", InsightAnswers.Struggling(context, TuiInsightsFixtures.Empty(InsightViewEnum.People)).Lines[0], "nothing reviewed");
                AssertEqual("Nobody was retuned in the last 30 days.", InsightAnswers.Retune(context, TuiInsightsFixtures.Empty(InsightViewEnum.Organization), null).Lines[0], "no retune");
                AssertEqual("This could not be read.", InsightAnswers.Allowance(context, null).Lines[0], "not read");
                InsightAnswer attention = InsightAnswers.Attention(context, TuiInsightsFixtures.Report(InsightViewEnum.Attention), "30d");
                AssertEqual("People acted 44 times, against 12 in the 30 days before.", attention.Lines[0], "names the range");
                AssertEqual("!", attention.Sign, "worse");
                InsightAnswer allowance = InsightAnswers.Allowance(context, TuiInsightsFixtures.Report(InsightViewEnum.Capacity));
                TuiCase.Contains(allowance.Lines[0], "The largest part of team@example.com on build-host went to Ada: 61%", "share");
                TuiCase.Contains(allowance.Lines[1], "5-hour window, 72%", "the fullest window");
            }));

            cases.Add(TuiCase.Sync(Suite, "concurrency_shows_why_missions_waited", "The Concurrency tab charts the causes and the missions that wait, and w changes the window", () =>
            {
                StubHttpHandler stub = TuiInsightsFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/activity?source=concurrency");
                ConcurrencyScreen screen = TuiEntityFixtures.Screen<ConcurrencyScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.Chart.Series.Count > 0, "loaded");
                AssertEqual("Captain slot,Dependencies and parents", String.Join(",", screen.Chart.Series.Select(s => s.Name)), "causes with time");
                TuiCase.Contains(host.Screen(), "Missions that waited: 14", "figures");
                int before = stub.CountFor("GET", "/api/v1/metrics/concurrency");
                host.Press("w");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("GET", "/api/v1/metrics/concurrency") > before, "asked again");
            }));

            cases.Add(TuiCase.Sync(Suite, "timeline_opens_records", "The timeline of a lineage shows who did what when, and Enter opens the record", () =>
            {
                StubHttpHandler stub = TuiFeedbackFixtures.Server();
                stub.Json("GET", "/api/v1/lineages/lin_1/timeline", TuiEntityFixtures.Page(TuiInsightsFixtures.Timeline().Select(e => ArmadaJson.Serialize(e)).ToArray()));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/lineages/lin_1");
                host.SettleRequests();
                host.Press("]").Press("down");
                TuiCase.Contains(host.Screen(), "^ Question that went up", "legend");
                TuiCase.Contains(host.Screen(), "1 handover since the request", "hop");
                host.Press("enter");
                AssertEqual("/missions/msn_1", host.Tui.Context.Router.Current!.Path, "mission opened");
            }));

            cases.Add(TuiCase.Sync(Suite, "health_is_said_in_words", "The tree says health by sign and word, and the reason in the person's language", () =>
            {
                StubHttpHandler stub = TuiEntityFixtures.Server();
                stub.Json("GET", "/api/v1/organization/tree", TuiEntityFixtures.Page(ArmadaJson.Serialize(TuiInsightsUxSuite.Tree())));
                stub.Page("/api/v1/organization/advice/enumerate", "[]");
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization");
                AssertTrue(host.WaitForText("x In trouble"), "sign and word");
                host.Press("down").Press("down");
                TuiCase.Contains(host.Screen(), "Its latest report says: In trouble.", "reason without an id");
                LocalizationService loc = host.Tui.Context.Loc;
                AssertEqual("Its last wake ended: Needs a person.", ReportText.HealthReason(loc, "Its last wake ended Attention."), "wake");
                AssertEqual("2 problems were passed up to it.", ReportText.HealthReason(loc, "2 escalations wait for it."), "escalations");
                AssertEqual("Something new.", ReportText.HealthReason(loc, "Something new."), "unknown reason stays");
            }));

            cases.Add(TuiCase.Sync(Suite, "marks_and_sorting", "Marks show an interval in text, a missing number has none, and value columns sort by number", () =>
            {
                AssertEqual("....[O-]..", ChartMark.Interval(0.6, 0.45, 0.8, 10, true), "interval");
                AssertEqual("", ChartMark.Bar(Double.NaN, 1, 10, true).Trim(), "missing");
                AssertEqual(3d, new ChartSeries("a", new[] { 1, Double.NaN, 2 }).Sum, "a gap adds nothing");
                using TuiTestHost host = TuiEntityFixtures.Open(TuiInsightsFixtures.Server(), InsightLinks.Tab("people", "People/by_employee"));
                InsightsScreen screen = Loaded(host);
                GridColumn<InsightRow> column = screen.Grid.Columns.First(c => c.Key == "firstPassRate");
                AssertTrue(column.SortValue != null, "sorted by the number, not its text");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI Insights", cases: cases);
        }

        private static InsightsScreen Loaded(TuiTestHost host)
        {
            InsightsScreen screen = TuiEntityFixtures.Screen<InsightsScreen>(host);
            TuiEntityFixtures.WaitFor(host, () => screen.Reports.Count > 0, "loaded");
            host.SettleRequests();
            return screen;
        }

        private static void Covered<TEnum>(string table) where TEnum : struct, Enum
        {
            foreach (string name in Enum.GetNames<TEnum>())
            {
                string words = InsightWords.Part(table, name);
                AssertTrue(words.Length > 0 && InsightWords.All.Contains(words), table + " " + name + " has words: " + words);
            }
        }
    }
}
