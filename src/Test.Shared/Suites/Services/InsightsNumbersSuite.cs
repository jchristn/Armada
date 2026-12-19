namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Insights;
    using Armada.Server.Mcp.Tools;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The number rules of Insights (AG-9.4, AG-9.26) and what is written with them: the interval, withholding below five, an
    /// unavailable value that is never zero, the overlap rule, the export and the weekly digest.
    /// </summary>
    public sealed class InsightsNumbersSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.InsightsNumbers";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Pure("proportion_interval", "A proportion carries its 95% Wilson interval", TestTags.Positive, Proportion),
                Pure("ratio_interval", "A ratio carries a 95% Poisson interval of its numerator", TestTags.Positive, Ratio),
                Pure("withheld_below_five", "A rate over fewer than five is withheld and its counts stay", TestTags.Negative, Withheld),
                Pure("unavailable_is_not_zero", "A value with no source has a reason and no number, and a count of zero is zero", TestTags.Negative, Unavailable),
                Pure("overlap_rule", "Two values differ only when their intervals do not overlap", TestTags.Negative, Overlap),
                Pure("durations", "A time has two units at most, no second one that is zero, and nothing is 0 s", TestTags.Positive, Durations),
                Pure("part_of_the_range_before", "A count over a range before that was only partly counted is not compared; a rate is", TestTags.Negative, PartOfTheRangeBefore),
                Pure("definitions", "Every value says what it divides, and the document has the definitions word for word", TestTags.Positive, Definitions),
                Pure("csv", "An exported row keeps its interval and its reason, and no name runs as a formula", TestTags.Negative, Csv),
                Case("digest", "The digest goes out once on Monday morning where the tenant lives, only to a tenant that takes it", TestTags.Positive, DigestAsync),
                Case("brief", "The brief of a root executive counts the week as Insights does, and links to the tab that shows it", TestTags.Positive, BriefAsync),
                Case("team", "A manager reads its direct reports, each with its own work only", TestTags.Positive, TeamAsync),
                Case("tenant_usage", "An operator counts wakes and tasks of peers of one tenant", TestTags.Positive, UsageAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Insights numbers", cases);
        }

        private static void Proportion()
        {
            InsightValue value = Rate(9, 11);
            AssertEqual("9 of 11 (82%, 52 to 95)", value.Text);
            AssertTrue(value.Lower > 0.52 && value.Lower < 0.53 && value.Upper > 0.94 && value.Upper < 0.95, value.Lower + " to " + value.Upper);
            InsightValue all = Rate(20, 20);
            AssertTrue(all.Value == 1 && all.Upper <= 1 && all.Lower < 1, "twenty of twenty is not certain");
        }

        private static void Ratio()
        {
            InsightValue value = InsightNumbers.Compute(Definition(InsightCatalog.AttentionPerChange), 10, 20);
            // The exact interval of a count of ten is 4.80 to 18.39.
            AssertTrue(Math.Abs(value.Lower!.Value - 4.80 / 20) < 0.005 && Math.Abs(value.Upper!.Value - 18.39 / 20) < 0.005, value.Text);
            InsightValue none = InsightNumbers.Compute(Definition(InsightCatalog.AttentionPerChange), 0, 20);
            AssertTrue(none.Value == 0 && none.Lower == 0 && none.Upper > 0.1, "no act in twenty changes is not proof of none");
        }

        private static void Withheld()
        {
            InsightValue four = Rate(3, 4);
            AssertTrue(four.Withheld && four.Value == null && four.Lower == null && four.Upper == null);
            AssertEqual("3/4", four.Numerator + "/" + four.Denominator);
            AssertContains("too few", four.Text);
            AssertFalse(Rate(4, 5).Withheld, "five is enough");
            InsightValue nothing = Rate(0, 0);
            AssertTrue(nothing.Withheld && nothing.Value == null && !nothing.Unavailable, "nothing of nothing is no rate");
        }

        private static void Unavailable()
        {
            InsightValue missing = InsightNumbers.Unavailable(Definition(InsightCatalog.FirstPassRate), "No rollup.");
            AssertTrue(missing.Unavailable && missing.Value == null && missing.Numerator == null && missing.Denominator == null);
            AssertEqual("No rollup.", missing.UnavailableReason);
            InsightValue time = InsightNumbers.FromDurations(Definition(InsightCatalog.AttentionHandling), null);
            AssertTrue(time.Unavailable && time.Value == null, "no time measured is not zero seconds");
            InsightValue zero = InsightNumbers.Compute(Definition(InsightCatalog.GuardTrips), 0, null);
            AssertTrue(!zero.Unavailable && zero.Value == 0 && zero.Text == "0", "counted, and none");
        }

        private static void Overlap()
        {
            InsightDefinition rate = Definition(InsightCatalog.FirstPassRate);
            AssertEqual(InsightVerdictEnum.NoMeasurableChange, InsightNumbers.Compare(rate, Rate(6, 10), Rate(8, 10)).Verdict, "60% and 80% of ten");
            AssertEqual(InsightVerdictEnum.Better, InsightNumbers.Compare(rate, Rate(60, 100), Rate(80, 100)).Verdict, "the same rates of a hundred");
            AssertEqual(InsightVerdictEnum.Worse, InsightNumbers.Compare(rate, Rate(80, 100), Rate(60, 100)).Verdict);
            AssertEqual(InsightVerdictEnum.Better, InsightNumbers.Compare(Definition(InsightCatalog.FailureRate), Rate(80, 100), Rate(60, 100)).Verdict, "fewer failures are better");
            AssertEqual(InsightVerdictEnum.NotEnoughData, InsightNumbers.Compare(rate, Rate(1, 2), Rate(80, 100)).Verdict);
            InsightComparison unknown = InsightNumbers.Compare(rate, InsightNumbers.Unavailable(rate, "No rollup."), Rate(80, 100));
            AssertEqual(InsightVerdictEnum.Unavailable, unknown.Verdict);
            AssertContains("No rollup.", unknown.Text);
        }

        private static void Durations()
        {
            foreach (KeyValuePair<double, string> one in new Dictionary<double, string>
            {
                [0] = "0 s", [40] = "40 ms", [1500] = "1.5 s", [9960] = "10 s", [45000] = "45 s", [1800000] = "30 min", [90000] = "1 min 30 s", [3600000] = "1 h", [4620000] = "1 h 17 min",
                [518400000] = "6 d", [527400000] = "6 d 2 h"
            }) AssertEqual(one.Value, InsightNumbers.Duration(one.Key));
        }

        private static void PartOfTheRangeBefore()
        {
            InsightDefinition acts = Definition(InsightCatalog.AttentionActs);
            InsightValue eleven = InsightNumbers.WholeOnly(acts, InsightNumbers.Compute(acts, 37, null), 11, 30);
            AssertTrue(eleven.Unavailable && eleven.Value == null, "37 acts of 11 days are no acts of 30 days");
            AssertEqual("Only 11 of the 30 days before were counted, so there is nothing to compare with.", eleven.UnavailableReason);
            AssertEqual(InsightVerdictEnum.Unavailable, InsightNumbers.Compare(acts, eleven, InsightNumbers.Compute(acts, 108, null)).Verdict);
            AssertEqual("37", InsightNumbers.WholeOnly(acts, InsightNumbers.Compute(acts, 37, null), 30, 30).Text, "every day counted");
            AssertEqual("$2.00 (estimate)", McpInsightTools.Text(new InsightValue { Text = "$2.00", Estimated = true }), "an executive is told what is estimated");
            AssertFalse(InsightNumbers.WholeOnly(Definition(InsightCatalog.FirstPassRate), Rate(37, 63), 11, 30).Unavailable, "a rate has its own denominator");
            AssertFalse(InsightNumbers.WholeOnly(Definition(InsightCatalog.Employees), InsightNumbers.Compute(Definition(InsightCatalog.Employees), 18, null), 11, 30).Unavailable, "a headcount is no sum of days");
        }

        private static void Definitions()
        {
            List<InsightDefinition> all = InsightsService.Definitions();
            AssertEqual(all.Count, all.Select(d => d.Id).Distinct(StringComparer.Ordinal).Count(), "one id each");
            foreach (InsightDefinition definition in all)
            {
                AssertTrue(definition.Text.Length > 10 && definition.CountedFrom.Length > 0, definition.Id);
                bool divides = definition.Kind == InsightKindEnum.Proportion || definition.Kind == InsightKindEnum.Ratio || definition.Kind == InsightKindEnum.Mean;
                if (divides) AssertTrue(definition.Numerator != null && definition.Denominator != null && definition.SmallestDenominator == 5, definition.Id + " says what it divides");
                AssertFalse(definition.Text.Contains('|'), definition.Id + " fits a table");
            }

            string document = File.ReadAllText(Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "docs", InsightDefinitionMarkdown.FileName)).Replace("\r\n", "\n");
            AssertTrue(document == InsightDefinitionMarkdown.Apply(document), "run scripts/common/generate-api-surface.sh");
        }

        private static void Csv()
        {
            InsightTable table = new InsightTable { Id = "by_employee", Columns = new List<string> { InsightCatalog.FirstPassRate } };
            table.Rows.Add(new InsightRow { Key = "emp_1", Name = "=HYPERLINK(\"http://x\")", Values = new Dictionary<string, InsightValue> { [InsightCatalog.FirstPassRate] = Rate(9, 11) } });
            table.Rows.Add(new InsightRow { Key = "emp_2", Name = "Ann, Lead", Values = new Dictionary<string, InsightValue> { [InsightCatalog.FirstPassRate] = InsightNumbers.Unavailable(Definition(InsightCatalog.FirstPassRate), "No rollup.") } });
            string[] lines = InsightsCsv.Write(new InsightsReport { View = InsightViewEnum.People, Tables = new List<InsightTable> { table }, TimeZone = "UTC" }).Split("\r\n");
            AssertStartsWith("View,Table,", lines[0]);
            AssertContains("\"'=HYPERLINK(\"\"http://x\"\")\"", lines[1]);
            AssertContains(",0.818182,9,11,", lines[1]);
            AssertContains("\"Ann, Lead\",firstPassRate,,,,,,,Rate,false,false,true,No rollup.", lines[2], "an unavailable value is empty, not zero");
        }

        private static async Task DigestAsync(InsightsFixture fx)
        {
            // Monday 08:30 in Tokyo is still Sunday in UTC.
            DateTime monday = fx.Noon.Date;
            while (monday.DayOfWeek != DayOfWeek.Monday) monday = monday.AddDays(-1);
            DateTime now = monday.AddMinutes(-30);
            for (int i = 0; i < 6; i++) await fx.WorkAsync(fx.Org.Report, i < 5, monday.AddDays(-3));
            await fx.ActAsync(fx.Org.Report, at: monday.AddDays(-3), waitedMs: 60000);
            await fx.RollAsync();
            TenantMetadata tenant = await fx.TenantAsync();
            tenant.TimeZone = "Asia/Tokyo";
            await fx.Db.Tenants.UpdateAsync(tenant);
            await fx.RollAsync();
            RecordingNotificationEvents sent = new RecordingNotificationEvents();
            InsightsDigestService digest = new InsightsDigestService(fx.Db, fx.Org.Settings, fx.Org.Logging, fx.Insights, sent, () => now);
            await digest.RunAsync();
            AssertEqual(0, sent.Raised.Count, "no endpoint takes it");
            await fx.Db.NotificationEndpoints.CreateAsync(new NotificationEndpoint { TenantId = Constants.DefaultTenantId, Name = "digest", Url = "https://example.com/hook", Events = new List<string> { NotificationEventCatalog.InsightsDigest } });
            await digest.RunAsync();
            NotificationOccurrence week = sent.Raised.Single();
            AssertEqual(NotificationEventCatalog.InsightsDigest + ":" + InsightDays.Text(DateOnly.FromDateTime(monday.AddDays(-7))), week.DedupeKey, "one a week");
            foreach (string part in new[] { "Attention. ", "Waiting. ", "Work. 6 missions finished", "Retunes. ", "Allowance. ", "Asia/Tokyo" }) AssertContains(part, week.Detail!);
            now = monday.AddHours(-2);
            await digest.RunAsync();
            AssertEqual(1, sent.Raised.Count, "not before eight there");
            now = monday.AddMinutes(-30);
            fx.Org.Settings.Insights.WeeklyDigest = false;
            await digest.RunAsync();
            AssertEqual(1, sent.Raised.Count, "switched off");
            AssertNull(await digest.ComposeAsync(tenant, DateOnly.FromDateTime(monday.AddDays(-21))), "a week with no work has no digest");
        }

        private static async Task BriefAsync(InsightsFixture fx)
        {
            for (int i = 0; i < 6; i++) await fx.WorkAsync(fx.Org.Report, i < 4);
            await fx.RollAsync();
            Employee root = (await fx.Db.Employees.ReadAsync(fx.Org.Executive.Id))!;
            root.HasOffice = true;
            root.OwnerUserId = Constants.DefaultUserId;
            await fx.Db.Employees.UpdateAsync(root, null, null);
            ReportService reports = new ReportService(fx.Db, fx.Org.Logging) { Insights = fx.Insights };
            Report brief = await reports.FileAsync(root, new ReportFiling { Title = "Your week", Kind = ReportKindEnum.Brief }, null, null);
            InsightsReport week = await fx.Insights.ReadAsync(InsightsFixture.Run(fx.Org.Executive), InsightViewEnum.Organization, new InsightsQuery { SubtreeId = root.Id });
            ReportMetric missions = brief.Metrics.Single(m => m.Name == "week_" + InsightCatalog.MissionsFinished);
            AssertEqual(6.0, missions.Value);
            AssertEqual(week.Values[InsightCatalog.MissionsFinished].Value, missions.Value, "the same number");
            ReportMetric rate = brief.Metrics.Single(m => m.Name == "week_" + InsightCatalog.FirstPassRate);
            AssertContains(week.Values[InsightCatalog.FirstPassRate].Text, rate.Label, "counts and interval");
            AssertStartsWith("/insights?tab=organization&", rate.Source);
        }

        private static async Task TeamAsync(InsightsFixture fx)
        {
            for (int i = 0; i < 6; i++) await fx.WorkAsync(fx.Org.Report, i < 3);
            await fx.FindAsync(fx.Org.Other, fx.Org.Report, true);
            await fx.RollAsync();
            InsightsReport team = await fx.Insights.ReadTeamAsync(InsightsFixture.Run(fx.Org.Executive));
            InsightRow row = team.Tables.Single().Rows.Single(r => r.Key == fx.Org.Report.Id);
            AssertEqual("3/6", row.Values[InsightCatalog.FirstPassRate].Numerator + "/" + row.Values[InsightCatalog.FirstPassRate].Denominator);
            AssertEqual(1L, row.Values[InsightCatalog.FindingsUpheld].Numerator);
            AssertFalse(team.Tables.Single().Rows.Any(r => r.Key == fx.Org.Executive.Id), "the manager is not its own report");
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Insights.ReadTeamAsync(InsightsFixture.Run(fx.Org.Report), fx.Org.Executive.Id), "the team of somebody above").ConfigureAwait(false);
            List<InsightValue> performance = await fx.Insights.ReadPerformanceAsync(InsightsFixture.Run(fx.Org.Executive), fx.Org.Report.Id);
            AssertEqual(6L, performance.Single(v => v.DefinitionId == InsightCatalog.FirstPassRate).Denominator, "what a retune preview shows");
        }

        private static async Task UsageAsync(InsightsFixture fx)
        {
            await fx.Db.AgentTasks.CreateAsync(new AgentTask { TenantId = Constants.DefaultTenantId, CallerKind = AgentTaskCallerKindEnum.Peer, Title = "asked", Instructions = "x", EmployeeId = fx.Org.Report.Id }, "x");
            await fx.Db.AgentTasks.CreateAsync(new AgentTask { TenantId = Constants.DefaultTenantId, CallerKind = AgentTaskCallerKindEnum.Employee, Title = "own", Instructions = "x", EmployeeId = fx.Org.Report.Id }, "x");
            TenantProvisioningService provisioning = new TenantProvisioningService(fx.Db, fx.Org.Settings, fx.Org.Logging);
            TenantUsageSummary usage = await provisioning.GetUsageAsync(Constants.DefaultTenantId, null, DateTime.UtcNow.AddMinutes(1));
            AssertEqual(1L, usage.A2ATasksInRange, "work between employees is no task of a peer");
            AssertEqual(0L, usage.WakesInRange);
        }

        private static InsightValue Rate(long part, long of)
        {
            return InsightNumbers.Compute(Definition(InsightCatalog.FirstPassRate), part, of);
        }

        private static InsightDefinition Definition(string id)
        {
            return InsightCatalog.Get(id).Definition;
        }

        private static TestCaseDescriptor Pure(string id, string name, string tag, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, ct =>
            {
                body();
                return Task.CompletedTask;
            }, tags: new List<string> { tag });
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<InsightsFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using InsightsFixture fx = await InsightsFixture.CreateAsync().ConfigureAwait(false);
                await body(fx).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
