namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Insights;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The daily rollups and what is read from them (AG-9.2, AG-9.4): idempotent, in the tenant's time zone, with the chain of
    /// the day, and never shown outside the caller's scope.
    /// </summary>
    public sealed class InsightsRollupSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.InsightsRollup";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("every_view", "Every view and table reads on this database, with and without every filter", TestTags.Positive, EveryViewAsync),
                Case("counts", "The numbers are those of the rows they were counted from", TestTags.Positive, CountsAsync),
                Case("idempotent", "Rolling a day up again changes no row", TestTags.Positive, IdempotentAsync),
                Case("organizations_agree", "Employee rows add up to the organization rows", TestTags.Positive, AgreeAsync),
                Case("backfill_and_late", "The first pass fills in the days since the tenant began, and a finding answered later corrects its day", TestTags.Positive, BackfillAsync),
                Case("price_outage", "Counting a day again while the prices are not loaded does not lose its cost", TestTags.Reliability, PriceOutageAsync),
                Case("range", "A range can be rolled up again; a bad one is refused", TestTags.Negative, RangeAsync),
                Case("time_zone", "A day begins at midnight where the tenant lives, and a new time zone counts the days again", TestTags.Positive, TimeZoneAsync),
                Case("chain_of_the_day", "A past day keeps the managers it had when an employee moves", TestTags.Positive, ChainAsync),
                Case("status", "The job reports its lag, and a table that falls behind is not healthy", TestTags.Negative, StatusAsync),
                Case("retention", "Rollups are deleted after their own number of days", TestTags.Positive, RetentionAsync),
                Case("not_zero", "A range with no rollup, and a filter a value cannot take, read as unavailable and never as zero", TestTags.Negative, NotZeroAsync),
                Case("scope_employee", "An employee reads its own subtree and nothing else", TestTags.Negative, EmployeeScopeAsync),
                Case("scope_person", "A person reads the organizations whose executive they may talk to, and no work without an executive", TestTags.Negative, PersonScopeAsync),
                Case("scope_tenant", "Nothing of another tenant is counted or named", TestTags.Negative, TenantScopeAsync),
                Case("revision_effect", "A revision is compared with the one before it, and a small sample says nothing", TestTags.Positive, EffectAsync),
                Case("lineage", "A closed lineage has a stored summary and a timeline in pages", TestTags.Positive, LineageAsync),
                Case("arguments", "A bad range, time zone or table is refused with what is allowed", TestTags.Negative, ArgumentsAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Insights rollups", cases);
        }

        private static async Task EveryViewAsync(InsightsFixture fx)
        {
            await SeedAsync(fx);
            await fx.RollAsync();
            InsightsQuery[] queries = new[]
            {
                new InsightsQuery(),
                new InsightsQuery { Range = "90d" },
                new InsightsQuery { ExecutiveId = fx.Org.Executive.Id },
                new InsightsQuery { SubtreeId = fx.Org.Report.Id, Bucket = InsightBucketEnum.Week },
                new InsightsQuery { EmployeeId = fx.Org.Report.Id, Bucket = InsightBucketEnum.Month },
                new InsightsQuery { Duty = DutyEnum.Build },
                new InsightsQuery { CaptainId = fx.Captain.Id, VesselId = fx.Vessel.Id },
                new InsightsQuery { LoginId = "rlg_x" }
            };
            foreach (InsightViewEnum view in Enum.GetValues<InsightViewEnum>())
            {
                foreach (InsightsQuery query in queries)
                {
                    InsightsReport report = await fx.Insights.ReadAsync(fx.Org.Admin, view, query);
                    AssertTrue(report.Tables.Count > 0 && report.Values.Count > 0, view.ToString());
                    foreach (InsightValue value in report.Values.Values.Concat(report.Tables.SelectMany(t => t.Rows).SelectMany(r => r.Values.Values)))
                    {
                        AssertTrue(InsightsService.Definitions().Any(d => d.Id == value.DefinitionId), view + " uses " + value.DefinitionId);
                        AssertTrue(value.Text.Length > 0, "every value has a text");
                        if (value.Unavailable) AssertTrue(value.Value == null && !String.IsNullOrEmpty(value.UnavailableReason), value.DefinitionId + " is unavailable with a reason and no number");
                        if (value.Withheld) AssertTrue(value.Value == null && value.Denominator < 5, value.DefinitionId + " is withheld over a small denominator");
                    }

                    foreach (InsightTable table in report.Tables) AssertTrue(table.Rows.All(r => r.Values.Keys.All(table.Columns.Contains)), table.Id + " names its columns");
                }
            }
        }

        private static async Task CountsAsync(InsightsFixture fx)
        {
            await SeedAsync(fx);
            await fx.RollAsync();
            InsightsReport people = await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.People);
            InsightValue passed = people.Values["firstPassRate"];
            AssertEqual("6/8", passed.Numerator + "/" + passed.Denominator);
            AssertTrue(passed.Value > 0.74 && passed.Value < 0.76 && passed.Lower < 0.75 && passed.Upper > 0.75);
            InsightTable cards = people.Tables.Single(t => t.Id == "by_employee");
            InsightRow report = cards.Rows.Single(r => r.Key == fx.Org.Report.Id);
            AssertEqual("Report", report.Name);
            AssertEqual("4/6", report.Values["firstPassRate"].Numerator + "/" + report.Values["firstPassRate"].Denominator);
            AssertEqual(6L, report.Values["missionsFinished"].Numerator);
            AssertEqual(3L, report.Values["findingsReceived"].Numerator);
            AssertEqual(2L, report.Values["attentionActs"].Numerator);

            InsightRow lead = cards.Rows.Single(r => r.Key == fx.Org.Executive.Id);
            AssertTrue(lead.Values["firstPassRate"].Withheld, "two reviews are too few for a rate");
            AssertEqual("2/2", lead.Values["firstPassRate"].Numerator + "/" + lead.Values["firstPassRate"].Denominator);

            InsightsReport attention = await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Attention);
            InsightValue ratio = attention.Values["attentionPerChange"];
            AssertEqual("3/9", ratio.Numerator + "/" + ratio.Denominator);
            AssertEqual(1L, attention.Values["harnessApprovals"].Numerator);
            AssertEqual(60000d, attention.Values["attentionHandling"].Value);
            AssertEqual(9L, attention.Values["changesShipped"].Numerator);
            InsightTable kinds = attention.Tables.Single(t => t.Id == "by_kind");
            AssertEqual(2L, kinds.Rows.Single(r => r.Key == "Mission").Values["attentionActs"].Numerator);
            InsightTable heat = attention.Tables.Single(t => t.Id == "heatmap");
            AssertEqual(168, heat.Rows.Count);
            AssertEqual(3L, heat.Rows.Sum(r => r.Values["attentionActs"].Numerator));
            AssertEqual(3L, heat.Rows.Single(r => r.Key == "12" && r.Group == fx.Noon.DayOfWeek.ToString()).Values["attentionActs"].Numerator);

            InsightsReport feedback = await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Feedback);
            AssertEqual("1/3", feedback.Values["reviewerPrecision"].Numerator + "/" + feedback.Values["reviewerPrecision"].Denominator);
            AssertTrue(feedback.Values["reviewerPrecision"].Withheld);

            InsightsReport cost = await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Cost);
            AssertEqual(1100L, cost.Values["tokens"].Numerator);
            AssertEqual(1500000L, cost.Values["cost"].Numerator);
            AssertEqual(1.5d, cost.Values["cost"].Value);
            AssertTrue(cost.Values["cost"].Estimated, "a cost is always an estimate");
            AssertEqual(100L, cost.Values["unpricedTokens"].Numerator);
            AssertEqual("100/1100", cost.Values["coordinationShare"].Numerator + "/" + cost.Values["coordinationShare"].Denominator);
            InsightTable spent = cost.Tables.Single(t => t.Id == "by_employee");
            AssertTrue(spent.Rows.Single(r => r.Key == fx.Org.Executive.Id).Values["cost"].Unavailable, "tokens with no price cost something, so the cost is unknown");
            AssertEqual("direct", (await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Organization, new InsightsQuery { ExecutiveId = "direct" })).Tables.Single(t => t.Id == "by_executive").Rows.Single().Key);
        }

        private static async Task IdempotentAsync(InsightsFixture fx)
        {
            await SeedAsync(fx);
            await fx.RollAsync();
            List<string> employees = await fx.RowsAsync(EmployeeDailyRollupsSchema.Table);
            List<string> organizations = await fx.RowsAsync(OrgDailyRollupsSchema.Table);
            AssertTrue(employees.Count > 20);
            await fx.RollAsync();
            DateOnly day = DateOnly.FromDateTime(fx.Noon);
            await fx.Rollup.RollRangeAsync(await fx.TenantAsync(), day.AddDays(-3), day);
            AssertEqual(String.Join("\n", employees), String.Join("\n", await fx.RowsAsync(EmployeeDailyRollupsSchema.Table)));
            AssertEqual(String.Join("\n", organizations), String.Join("\n", await fx.RowsAsync(OrgDailyRollupsSchema.Table)));
        }

        private static async Task AgreeAsync(InsightsFixture fx)
        {
            await SeedAsync(fx);
            await fx.RollAsync();
            foreach (InsightViewEnum view in new[] { InsightViewEnum.Organization, InsightViewEnum.Cost, InsightViewEnum.Capacity })
            {
                InsightsReport report = await fx.Insights.ReadAsync(fx.Org.Admin, view);
                InsightTable organizations = report.Tables.Single(t => t.Id == "by_executive");
                InsightTable employees = report.Tables.Single(t => t.Id == "by_employee");
                foreach (string column in organizations.Columns.Intersect(employees.Columns).Where(c => c != "employees"))
                {
                    long? all = report.Values.TryGetValue(column, out InsightValue? whole) ? whole.Numerator : organizations.Rows.Sum(r => r.Values[column].Numerator ?? 0);
                    AssertEqual(all ?? 0, organizations.Rows.Sum(r => r.Values[column].Numerator ?? 0), view + " " + column + " by organization");
                    AssertEqual(all ?? 0, employees.Rows.Sum(r => r.Values[column].Numerator ?? 0), view + " " + column + " by employee");
                }
            }

            InsightsReport capacity = await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Capacity);
            InsightTable days = capacity.Tables.Single(t => t.Id == "by_executive_trend");
            foreach (InsightRow organization in capacity.Tables.Single(t => t.Id == "by_executive").Rows.Where(r => r.Values["tokens"].Numerator > 0))
                AssertEqual(organization.Values["tokens"].Numerator, days.Rows.Where(r => r.Group == organization.Key).Sum(r => r.Values["tokens"].Numerator ?? 0), "the days of " + organization.Name + " add up");
            AssertTrue(days.Rows.Count > 0 && days.Rows.All(r => r.Bucket != null && r.Name != null), "each point names its organization");
        }

        private static async Task PriceOutageAsync(InsightsFixture fx)
        {
            FixedUsageCostEstimator prices = new FixedUsageCostEstimator { Price = 2m };
            fx.Rollup.Pricing = () => prices;
            TokenUsageRecord old = await fx.SpendAsync(fx.Org.Report, 1000);
            TokenUsageRecord recent = await fx.SpendAsync(fx.Org.Report, 1000);
            await fx.StampAsync("token_usage", "created_utc", old.Id, fx.Noon.AddDays(-20));
            await fx.RollAsync();
            InsightsQuery month = new InsightsQuery { Range = "30d" };
            AssertEqual(4000000L, (await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Cost, month)).Values["cost"].Numerator);

            prices.Price = null;
            TenantMetadata tenant = await fx.TenantAsync();
            foreach (DateTime day in new[] { fx.Noon.AddDays(-20), fx.Noon })
                await fx.Rollup.RollRangeAsync(tenant, DateOnly.FromDateTime(day), DateOnly.FromDateTime(day));
            prices.Price = 2m;
            await fx.RollAsync();
            AssertEqual(4000000L, (await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Cost, month)).Values["cost"].Numerator, "the cost is back when the prices are");
        }

        private static async Task BackfillAsync(InsightsFixture fx)
        {
            Finding open = await fx.FindAsync(fx.Org.Other, fx.Org.Report, null);
            await fx.WorkAsync(fx.Org.Report, true, fx.Noon.AddDays(-20));
            AssertTrue(await fx.RollAsync() >= 30, "every day whose rows are still kept");
            InsightsReport month = await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Organization, new InsightsQuery { Range = "30d" });
            AssertEqual(1L, month.Values["missionsFinished"].Numerator);
            AssertTrue(await fx.RollAsync() <= 2, "a second pass writes only the days that can still change");

            // The Admiral stopped on that day, and did more on it after the last count. It starts again weeks later.
            DateTime cut = fx.Noon.AddDays(-25);
            await fx.ExecuteAsync("UPDATE org_daily_rollups SET rolled_utc = @at WHERE day = @id", cut.AddHours(-1), InsightDays.Text(DateOnly.FromDateTime(cut)));
            await fx.WorkAsync(fx.Org.Report, true, cut);
            await fx.RollAsync();
            month = await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Organization, new InsightsQuery { Range = "30d" });
            AssertEqual(2L, month.Values["missionsFinished"].Numerator, "the day of the stop was counted whole");

            open.State = FindingStateEnum.Closed;
            open.Disposition = FindingDispositionEnum.Fixed;
            open.Upheld = true;
            open.DisposedUtc = open.ClosedUtc = fx.Now.AddSeconds(5);
            open.LastUpdateUtc = fx.Now.AddSeconds(5);
            await fx.StampAsync("findings", "created_utc", open.Id, fx.Noon.AddDays(-5));
            await fx.Rollup.RollRangeAsync(await fx.TenantAsync(), DateOnly.FromDateTime(fx.Noon.AddDays(-5)), DateOnly.FromDateTime(fx.Noon));
            AssertTrue(await fx.Db.Findings.TransitionAsync(open, FindingStateEnum.Open, new FindingEvent { FindingId = open.Id, TenantId = open.TenantId, Act = FindingActEnum.Disposed }));
            await fx.ExecuteAsync("UPDATE findings SET last_update_utc = @at WHERE id = @id", fx.Now.AddSeconds(5), open.Id);
            fx.Now = fx.Now.AddMinutes(10);
            await fx.RollAsync();
            InsightsReport feedback = await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Feedback);
            AssertEqual("1/1", feedback.Values["reviewerPrecision"].Numerator + "/" + feedback.Values["reviewerPrecision"].Denominator, "the day of the finding was counted again");
        }

        private static async Task RangeAsync(InsightsFixture fx)
        {
            await fx.RollAsync();
            string today = InsightDays.Text(DateOnly.FromDateTime(DateTime.UtcNow));
            InsightsRollupResult result = await fx.Insights.RollUpAsync(fx.Org.Admin, new InsightsRollupRequest { From = today, To = today });
            AssertEqual(1, result.Days);
            AssertEqual("UTC", result.TimeZone);
            await AssertThrowsAsync<ArgumentException>(() => fx.Insights.RollUpAsync(fx.Org.Admin, new InsightsRollupRequest { From = today, To = "2020-01-01" }), "ends before it begins");
            await AssertThrowsAsync<ArgumentException>(() => fx.Insights.RollUpAsync(fx.Org.Admin, new InsightsRollupRequest { From = "2020-01-01", To = today }), "older than the rows");
            await AssertThrowsAsync<ArgumentException>(() => fx.Insights.RollUpAsync(fx.Org.Admin, new InsightsRollupRequest { From = today, To = "2090-01-01" }), "in the future");
            await AssertThrowsAsync<ArgumentException>(() => fx.Insights.RollUpAsync(fx.Org.Admin, new InsightsRollupRequest { From = "yesterday", To = today }), "not a day");
            await AssertThrowsAsync<UnauthorizedAccessException>(() => fx.Insights.RollUpAsync(InsightsFixture.Run(fx.Org.Executive), new InsightsRollupRequest { From = today, To = today }), "a run is no administrator");
        }

        private static async Task TimeZoneAsync(InsightsFixture fx)
        {
            // 04:30 UTC is still the day before in Los Angeles.
            DateTime early = fx.Noon.Date.AddHours(4).AddMinutes(30);
            await fx.WorkAsync(fx.Org.Report, true, early);
            await fx.RollAsync();
            string day = InsightDays.Text(DateOnly.FromDateTime(early));
            string before = InsightDays.Text(DateOnly.FromDateTime(early.AddDays(-1)));
            AssertEqual(1L, await OnDayAsync(fx, day));
            AssertEqual("America/Los_Angeles", (await fx.Insights.SetTimeZoneAsync(fx.Org.Admin, new InsightsTimeZoneRequest { TimeZone = "America/Los_Angeles" })).TimeZone);
            await fx.RollAsync();
            AssertEqual(0L, await OnDayAsync(fx, day), "the day was counted again");
            AssertEqual(1L, await OnDayAsync(fx, before));
            InsightsReport report = await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Organization);
            AssertEqual("America/Los_Angeles", report.TimeZone, "every answer says its time zone");
            await AssertThrowsAsync<ArgumentException>(() => fx.Insights.SetTimeZoneAsync(fx.Org.Admin, new InsightsTimeZoneRequest { TimeZone = "Mars/Olympus" }));
            await AssertThrowsAsync<UnauthorizedAccessException>(async () => await fx.Insights.SetTimeZoneAsync(await fx.PersonAsync("tz@example.com"), new InsightsTimeZoneRequest { TimeZone = "UTC" }));

            // A day with 23 hours and one with 25 hold every minute once.
            TimeZoneInfo zone = InsightDays.Parse("America/New_York");
            AssertEqual(23d, (InsightDays.EndUtc(new DateOnly(2026, 3, 8), zone) - InsightDays.StartUtc(new DateOnly(2026, 3, 8), zone)).TotalHours);
            AssertEqual(25d, (InsightDays.EndUtc(new DateOnly(2026, 11, 1), zone) - InsightDays.StartUtc(new DateOnly(2026, 11, 1), zone)).TotalHours);
        }

        private static async Task<long?> OnDayAsync(InsightsFixture fx, string day)
        {
            return (await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Organization, new InsightsQuery { From = day, To = day, Table = "trend" })).Values["missionsFinished"].Numerator;
        }

        private static async Task ChainAsync(InsightsFixture fx)
        {
            await fx.WorkAsync(fx.Org.Report, true);
            await fx.RollAsync();
            Employee moved = (await fx.Db.Employees.ReadAsync(fx.Org.Report.Id))!;
            await fx.ExecuteAsync("UPDATE employees SET parent_employee_id = '" + fx.Org.Other.Id + "' WHERE id = @id", null, moved.Id);
            DateOnly day = DateOnly.FromDateTime(fx.Noon);
            await fx.Rollup.RollRangeAsync(await fx.TenantAsync(), day, day);
            AssertEqual(1L, (await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Organization, new InsightsQuery { SubtreeId = fx.Org.Executive.Id })).Values["missionsFinished"].Numerator, "the day keeps its managers");
            AssertEqual(0L, (await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Organization, new InsightsQuery { SubtreeId = fx.Org.Other.Id })).Values["missionsFinished"].Numerator);
        }

        private static async Task StatusAsync(InsightsFixture fx)
        {
            InsightsRollupStatus never = await fx.Insights.ReadStatusAsync(fx.Org.Admin);
            AssertFalse(never.Healthy);
            AssertContains("never written", never.Problem!);
            using (MeasurementLog log = new MeasurementLog("armada.insights."))
            {
                await fx.Rollup.RunAsync();
                foreach (string table in new[] { EmployeeDailyRollupsSchema.Table, OrgDailyRollupsSchema.Table })
                {
                    AssertTrue(log.Entries.Any(e => e.Name == "armada.insights.rollup.duration" && e.Tags.Contains("table=" + table)), "the time of " + table);
                    AssertTrue(log.Entries.Any(e => e.Name == "armada.insights.rollup.lag" && e.Tags.Contains("table=" + table) && e.Value < 60), "the lag of " + table);
                }
            }

            AssertTrue((await fx.Insights.ReadStatusAsync(fx.Org.Admin)).Healthy);
            fx.Now = fx.Now.AddHours(2);
            InsightsRollupStatus late = await fx.Insights.ReadStatusAsync(fx.Org.Admin);
            AssertFalse(late.Healthy);
            AssertTrue(late.Tables.First(t => t.Table == EmployeeDailyRollupsSchema.Table).LagSeconds > 7000);
            AssertContains("behind", late.Problem!);
        }

        private static async Task RetentionAsync(InsightsFixture fx)
        {
            await fx.WorkAsync(fx.Org.Report, true);
            await fx.RollAsync();
            RollupRetention rule = new RollupRetention(fx.Db, fx.Org.Settings);
            AssertEqual(0, await rule.PruneAsync(fx.Org.Settings.Retention, fx.Now));
            AssertTrue(await rule.DeleteBeforeAsync("ten_other", fx.Now.AddDays(1)) == 0, "another tenant's plan deletes nothing here");
            AssertTrue(await rule.DeleteBeforeAsync(Constants.DefaultTenantId, fx.Now.AddDays(-10)) > 0);
            AssertTrue((await fx.RowsAsync(OrgDailyRollupsSchema.Table)).All(r => String.CompareOrdinal(r, InsightDays.Text(DateOnly.FromDateTime(fx.Now.AddDays(-11)))) > 0));
        }

        private static async Task NotZeroAsync(InsightsFixture fx)
        {
            await fx.WorkAsync(fx.Org.Report, true);
            InsightsReport unrolled = await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Organization);
            AssertTrue(unrolled.Values.Values.All(v => v.Unavailable && v.Value == null), "nothing was rolled up, so nothing is known");
            AssertTrue(unrolled.Notes.Count > 0);
            await fx.RollAsync();
            InsightsReport report = await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Organization, new InsightsQuery { Range = "90d" });
            AssertTrue(report.Notes.Any(n => n.Contains("not rolled up", StringComparison.Ordinal)), "the missing days are named");
            InsightTable trend = report.Tables.Single(t => t.Id == "trend");
            AssertTrue(trend.Rows.First().Values["missionsFinished"].Unavailable, "a bucket before the tenant began");
            InsightComparison change = report.Comparisons.First(c => c.DefinitionId == "missionsFinished");
            AssertEqual(InsightVerdictEnum.Unavailable, change.Verdict, "there was nothing to compare with");
            InsightsReport byLogin = await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Organization, new InsightsQuery { LoginId = "rlg_x" });
            AssertTrue(byLogin.Values["missionsFinished"].Unavailable, "missions have no login");
            AssertTrue(byLogin.Values["firstPassRate"].Denominator == 0, "reviews do, and there was none");
            AssertNull(byLogin.Values["firstPassRate"].Value);
            InsightsReport a2a = await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.A2a);
            AssertTrue(a2a.Values["remoteAuthFailures"].Unavailable);
        }

        private static async Task EmployeeScopeAsync(InsightsFixture fx)
        {
            await SeedAsync(fx);
            await fx.RollAsync();
            AuthContext manager = InsightsFixture.Run(fx.Org.Executive);
            AuthContext worker = InsightsFixture.Run(fx.Org.Report);
            InsightsReport own = await fx.Insights.ReadAsync(manager, InsightViewEnum.Organization);
            AssertEqual(InsightScopeKindEnum.Subtree, own.Scope.Kind);
            AssertEqual(8L, own.Values["missionsFinished"].Numerator, "its own work and its report's, not the direct mission");
            AssertEqual(6L, (await fx.Insights.ReadAsync(worker, InsightViewEnum.Organization)).Values["missionsFinished"].Numerator, "a report does not see its manager");
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Insights.ReadAsync(manager, InsightViewEnum.People, new InsightsQuery { EmployeeId = fx.Org.Other.Id }), "another organization");
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Insights.ReadAsync(worker, InsightViewEnum.People, new InsightsQuery { SubtreeId = fx.Org.Executive.Id }), "its own manager");
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Insights.ReadAsync(manager, InsightViewEnum.People, new InsightsQuery { ExecutiveId = "direct" }));
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Insights.ReadEffectAsync(worker, fx.Org.Executive.Id, 1));
            await AssertThrowsAsync<UnauthorizedAccessException>(() => fx.Insights.ReadAsync(InsightsFixture.Run(null), InsightViewEnum.People), "a run with no employee");
            foreach (InsightViewEnum view in Enum.GetValues<InsightViewEnum>())
            {
                InsightsReport report = await fx.Insights.ReadAsync(worker, view);
                foreach (InsightRow row in report.Tables.SelectMany(t => t.Rows))
                    AssertFalse(new[] { row.Key, row.Group, row.Name }.Any(v => v == fx.Org.Other.Id || v == fx.Org.Other.Name || v == "direct"), view + " names somebody outside: " + row.Key + " " + row.Group);
            }
        }

        private static async Task PersonScopeAsync(InsightsFixture fx)
        {
            await SeedAsync(fx);
            await fx.RollAsync();
            AuthContext stranger = await fx.PersonAsync("stranger@example.com");
            InsightsReport nothing = await fx.Insights.ReadAsync(stranger, InsightViewEnum.Organization);
            AssertEqual(InsightScopeKindEnum.Offices, nothing.Scope.Kind);
            AssertTrue((nothing.Values["missionsFinished"].Numerator ?? 0) == 0 && nothing.Notes.Any(n => n.Contains("no executive", StringComparison.Ordinal)));
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Insights.ReadAsync(stranger, InsightViewEnum.People, new InsightsQuery { EmployeeId = fx.Org.Report.Id }));

            AuthContext owner = await fx.PersonAsync("owner@example.com");
            await fx.ExecuteAsync("UPDATE employees SET owner_user_id = '" + owner.UserId + "', has_office = 1 WHERE id = @id", null, fx.Org.Executive.Id);
            InsightsReport mine = await fx.Insights.ReadAsync(owner, InsightViewEnum.Organization);
            AssertEqual(8L, mine.Values["missionsFinished"].Numerator);
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Insights.ReadAsync(owner, InsightViewEnum.Organization, new InsightsQuery { ExecutiveId = fx.Org.Other.Id }));
            InsightTable share = (await fx.Insights.ReadAsync(owner, InsightViewEnum.Capacity, new InsightsQuery { Table = "allowance_share" })).Tables.Single();
            AssertEqual(0, share.Rows.Count, "how a login was shared would tell what others used");
            AssertContains("administrator", share.Note!);
        }

        private static async Task TenantScopeAsync(InsightsFixture fx)
        {
            await SeedAsync(fx);
            TenantMetadata other = await fx.Db.Tenants.CreateAsync(new TenantMetadata("Other"));
            await fx.RollAsync();
            await fx.Rollup.RunTenantAsync(other);
            AuthContext outsider = new AuthContext { IsAuthenticated = true, TenantId = other.Id, UserId = "usr_other", IsTenantAdmin = true, IsAdmin = true, AuthMethod = "Session" };
            foreach (InsightViewEnum view in Enum.GetValues<InsightViewEnum>())
            {
                InsightsReport report = await fx.Insights.ReadAsync(outsider, view);
                AssertTrue(report.Values.Values.All(v => (v.Numerator ?? 0) == 0), view + " counts another tenant");
                AssertTrue(report.Tables.SelectMany(t => t.Rows).All(r => r.Values.Values.All(v => (v.Numerator ?? 0) == 0)), view + " has rows of another tenant");
            }

            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Insights.ReadAsync(outsider, InsightViewEnum.People, new InsightsQuery { EmployeeId = fx.Org.Report.Id }));
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Insights.ReadEffectAsync(outsider, fx.Org.Report.Id, 1));
        }

        private static async Task EffectAsync(InsightsFixture fx)
        {
            EmployeeRevision first = (await fx.Db.EmployeeRevisions.ReadByNumberAsync(Constants.DefaultTenantId, fx.Org.Report.Id, 1))!;
            EmployeeService employees = new EmployeeService(fx.Db, new OrganizationTreeService(fx.Db));
            EmployeeWriteResult written = await employees.UpdateAsync(fx.Org.Admin, fx.Org.Report.Id, new EmployeeUpdateRequest { Description = "Writes tests first." });
            AssertNotNull(written.Employee, written.Message);
            EmployeeRevision second = (await fx.Db.EmployeeRevisions.ReadByNumberAsync(Constants.DefaultTenantId, fx.Org.Report.Id, 2))!;
            for (int i = 0; i < 4; i++) await fx.WorkAsync(fx.Org.Report, i == 0, revisionId: first.Id);
            await fx.WorkAsync(fx.Org.Report, true, revisionId: second.Id);
            await fx.RollAsync();
            RevisionEffect small = await fx.Insights.ReadEffectAsync(fx.Org.Admin, fx.Org.Report.Id, 2);
            AssertEqual(1, small.PreviousNumber);
            AssertEqual(InsightVerdictEnum.NotEnoughData, small.Measures.Single(m => m.DefinitionId == "firstPassRate").Verdict, small.Summary);
            AssertContains("1", small.Summary);

            for (int i = 0; i < 36; i++) await fx.WorkAsync(fx.Org.Report, i % 9 == 0, revisionId: first.Id);
            for (int i = 0; i < 39; i++) await fx.WorkAsync(fx.Org.Report, i % 13 != 0, revisionId: second.Id);
            await fx.Rollup.RollRangeAsync(await fx.TenantAsync(), DateOnly.FromDateTime(fx.Noon), DateOnly.FromDateTime(fx.Noon));
            RevisionEffect clear = await fx.Insights.ReadEffectAsync(fx.Org.Admin, fx.Org.Report.Id, 2);
            InsightComparison rate = clear.Measures.Single(m => m.DefinitionId == "firstPassRate");
            AssertEqual(InsightVerdictEnum.Better, rate.Verdict, clear.Summary);
            AssertEqual("5/40 to 37/40", rate.Before.Numerator + "/" + rate.Before.Denominator + " to " + rate.After.Numerator + "/" + rate.After.Denominator);
            AssertTrue(rate.Before.Upper < rate.After.Lower);
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Insights.ReadEffectAsync(fx.Org.Admin, fx.Org.Report.Id, 9));
            await AssertThrowsAsync<ArgumentException>(() => fx.Insights.ReadEffectAsync(fx.Org.Admin, fx.Org.Report.Id, 2, 2));
            InsightTable revisions = (await fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.People, new InsightsQuery { EmployeeId = fx.Org.Report.Id, Table = "by_revision" })).Tables.Single();
            AssertTrue(revisions.Rows.Any(r => r.Name == "Revision 2"));
        }

        private static async Task LineageAsync(InsightsFixture fx)
        {
            Lineage root = await fx.Org.OpenAsync(fx.Org.Executive.Id);
            await fx.WorkAsync(fx.Org.Report, true, lineage: root);
            await fx.ActAsync(fx.Org.Report);
            LineageSummary open = await fx.Insights.ReadLineageSummaryAsync(fx.Org.Admin, root);
            AssertEqual(1L, open.Missions, "an open lineage is counted now");
            AssertEqual(1L, open.Employees, "who did the mission");
            for (int i = 0; i < 2; i++)
                await fx.Db.Turns.CreateAsync(new Turn { TenantId = Constants.DefaultTenantId, UserId = fx.Org.Admin.UserId!, EmployeeId = fx.Org.Executive.Id, LineageId = root.Id, State = TurnStateEnum.Finished });
            AssertEqual(2L, (await fx.Insights.ReadLineageSummaryAsync(fx.Org.Admin, root)).Employees, "and who only answered, counted once");
            await new LineageService(fx.Db, fx.Org.Lineages).CloseAsync(fx.Org.Admin, root.Id);
            await fx.RollAsync();
            Lineage closed = (await fx.Db.Lineages.ReadAsync(root.Id))!;
            LineageSummary stored = (await fx.Db.Insights.ReadSummaryAsync(Constants.DefaultTenantId, root.Id))!;
            AssertEqual(1L, stored.Missions);
            AssertEqual(2L, stored.Employees, "the stored summary says the same");
            AssertEqual(fx.Org.Executive.Id, stored.ExecutiveId);
            AssertEqual(LineageOutcomeEnum.Stopped, stored.Outcome, "a person closed it");
            AssertEqual(stored.RolledUtc, (await fx.Insights.ReadLineageSummaryAsync(fx.Org.Admin, closed)).RolledUtc, "the stored one is served");
            EnumerationResult<LineageTimelineEntry> page = await fx.Insights.ReadLineageTimelineAsync(fx.Org.Admin, closed, new EnumerationQuery(10));
            AssertTrue(page.Objects.Any(e => e.Kind == LineageTimelineKindEnum.Mission));
            AssertTrue(page.TotalRecords >= page.Objects.Count);
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Insights.ReadLineageSummaryAsync(InsightsFixture.Run(fx.Org.Other), closed), "another organization's lineage");
            await AssertThrowsAsync<KeyNotFoundException>(() => fx.Insights.ReadLineageTimelineAsync(InsightsFixture.Run(fx.Org.Report), closed, new EnumerationQuery(10)), "opened for its manager");
            await fx.Insights.ReadLineageSummaryAsync(InsightsFixture.Run(fx.Org.Executive), closed);
        }

        private static async Task ArgumentsAsync(InsightsFixture fx)
        {
            foreach (string range in new[] { "soon", "0d", "-3d", "d", "9999d" }) await AssertThrowsAsync<ArgumentException>(() => fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Cost, new InsightsQuery { Range = range }), range);
            await AssertThrowsAsync<ArgumentException>(() => fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Cost, new InsightsQuery { Range = "200d", Bucket = InsightBucketEnum.Day }), "two hundred points");
            await AssertThrowsAsync<ArgumentException>(() => fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Cost, new InsightsQuery { From = "2026-02-30" }));
            await AssertThrowsAsync<ArgumentException>(() => fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Cost, new InsightsQuery { Table = "nope" }));
            await AssertThrowsAsync<ArgumentException>(() => fx.Insights.ReadAsync(fx.Org.Admin, InsightViewEnum.Attention, new InsightsQuery { ViewerTimeZone = "Nowhere" }));
        }

        // Six missions of the report (four passed at once), two of its executive and one with no employee, three acts of a person
        // and one of a harness, three findings about the report, and tokens with and without a price.
        private static async Task SeedAsync(InsightsFixture fx)
        {
            for (int i = 0; i < 6; i++) await fx.WorkAsync(fx.Org.Report, i < 4, rounds: i < 4 ? 0 : 1);
            for (int i = 0; i < 2; i++) await fx.WorkAsync(fx.Org.Executive, true);
            await fx.WorkAsync(null, null);
            await fx.ActAsync(fx.Org.Report, AttentionItemKindEnum.Mission, openMs: 60000, waitedMs: 5000);
            await fx.ActAsync(fx.Org.Report, AttentionItemKindEnum.Mission, waitedMs: 7000);
            await fx.ActAsync(null, AttentionItemKindEnum.Proposal);
            await fx.ActAsync(null, AttentionItemKindEnum.CliPermission, false);
            await fx.FindAsync(fx.Org.Other, fx.Org.Report, true);
            await fx.FindAsync(fx.Org.Other, fx.Org.Report, false);
            await fx.FindAsync(fx.Org.Other, fx.Org.Report, null);
            await fx.SpendAsync(fx.Org.Report, 1000, "mission", "rlg_x", 1.5);
            await fx.SpendAsync(fx.Org.Executive, 100, "office", "rlg_x");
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
