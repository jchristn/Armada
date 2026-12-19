namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Insights;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// A server with Insights of a small organization. Every value is made by the number rules of the Admiral, so the texts are
    /// the ones a person gets.
    /// </summary>
    internal static class TuiInsightsFixtures
    {
        internal static readonly DateTime Today = DateTime.UtcNow.Date;
        internal static readonly string[][] People = new[]
        {
            new[] { "emp_ada", "Ada" }, new[] { "emp_grace", "Grace" }, new[] { "emp_release", "Payments Release Engineering" }, new[] { "emp_linus", "Linus" }, new[] { "direct", "Direct" }, new[] { "unattributed", "Before attribution" }
        };

        internal static StubHttpHandler Server(params InsightViewEnum[] empty)
        {
            StubHttpHandler stub = TuiEntityFixtures.Server();
            stub.Page("/api/v1/employees/enumerate", "[" + String.Join(",", People.Take(4).Select(p => ArmadaJson.Serialize(new Employee { Id = p[0], Name = p[1], TenantId = "ten_default" }))) + "]");
            foreach (InsightViewEnum view in Enum.GetValues<InsightViewEnum>())
                stub.Json("GET", "/api/v1/insights/" + view.ToString().ToLowerInvariant(), ArmadaJson.Serialize(empty.Contains(view) ? Empty(view) : Report(view)));
            stub.Json("GET", "/api/v1/employees/emp_ada/revisions/4/effect", ArmadaJson.Serialize(Effect()));
            stub.Json("GET", "/api/v1/metrics/concurrency", ArmadaJson.Serialize(Waits()));
            stub.Json("GET", "/api/v1/vessels", TuiEntityFixtures.Page("{\"Id\":\"vsl_lib\",\"Name\":\"Billing.Core\"}"));
            stub.Page("/api/v1/inbox/enumerate", "[" + ArmadaJson.Serialize(new InboxItem { Kind = "release_approval", Title = "Publish Billing.Core 2.4.0", EntityType = "release", EntityId = "rel_1", AskedBy = "Grace", WaitingSinceUtc = DateTime.UtcNow.AddHours(-74) }) + "]");
            return stub;
        }

        internal static InsightsReport Report(InsightViewEnum view)
        {
            InsightsReport report = Head(view);
            switch (view)
            {
                case InsightViewEnum.Attention:
                    Compare(report, "attentionPerChange", Value("attentionPerChange", 44, 18), Value("attentionPerChange", 12, 16));
                    Compare(report, "attentionActs", Value("attentionActs", 44), Value("attentionActs", 12));
                    Compare(report, "changesShipped", Value("changesShipped", 18), Value("changesShipped", 16));
                    Compare(report, "attentionHandling", InsightNumbers.Unavailable(Definition("attentionHandling"), "Nothing in this range has this time."), Time("attentionHandling", 4, 9, 11));
                    Compare(report, "attentionWait", Time("attentionWait", 184, 1600, 44), Time("attentionWait", 95, 700, 12));
                    report.Values["attentionBacklog"] = Value("attentionBacklog", 4);
                    report.Values["attentionOldest"] = Value("attentionOldest", 3 * 86400000L + 7200000L);
                    Add(report, "trend", "Attention per shipped change", new[] { "attentionPerChange", "attentionActs", "changesShipped", "attentionWait" }, Days((d, i) => Row(Day(d), null, null, Day(d),
                        i == 2 ? InsightNumbers.Unavailable(Definition("attentionPerChange"), "This day was not rolled up.") : Value("attentionPerChange", 3 + i * 2, 1 + i), i == 2 ? InsightNumbers.Unavailable(Definition("attentionActs"), "This day was not rolled up.") : Value("attentionActs", 3 + i * 2),
                        i == 2 ? InsightNumbers.Unavailable(Definition("changesShipped"), "This day was not rolled up.") : Value("changesShipped", 1 + i), Time("attentionWait", 30 + i * 20, 300, 4 + i))));
                    Add(report, "by_kind_trend", "Attention by kind over time", new[] { "attentionActs" }, Days((d, i) => d).SelectMany((d, i) => new[] { "Proposal", "MissionReview", "CliPermission", "Mission", "Escalation", "Freeze", "OrgAlert", "Conversation" }.Take(3 + i).Select((k, n) => Row(Day(d), null, k, Day(d), Value("attentionActs", 1 + (i + n) % 4)))).ToArray());
                    Add(report, "by_kind", "Attention by kind", new[] { "attentionActs", "attentionWait", "attentionHandling" }, new[] { "MissionReview", "CliPermission", "Mission", "OrgAlert" }.Select((k, i) => Row(k, null, null, null, Value("attentionActs", 20 - i * 6), Time("attentionWait", 60 * (i + 1), 900, 20 - i * 6), InsightNumbers.Unavailable(Definition("attentionHandling"), "Nothing in this range has this time."))).ToArray());
                    ByEmployee(report, "by_employee", "Attention by the employee that caused it", "attentionActs", "escalations", "missionsFinished");
                    Add(report, "heatmap", "When people act", new[] { "attentionActs" }, Enumerable.Range(0, 168).Select(n => Row((n % 24).ToString("00", CultureInfo.InvariantCulture), null, ((DayOfWeek)((n / 24 + 1) % 7)).ToString(), null, Value("attentionActs", n % 24 is > 7 and < 19 && n / 24 < 5 ? n * 7 % 13 : 0))).ToArray());
                    report.Tables[^1].Note = "Hours are those of Europe/Berlin.";
                    break;
                case InsightViewEnum.Escalations:
                    Compare(report, "escalations", Value("escalations", 9), Value("escalations", 5));
                    Compare(report, "escalationRate", InsightNumbers.Compute(Definition("escalationRate"), 9, 120, 100), InsightNumbers.Compute(Definition("escalationRate"), 5, 96, 100));
                    Compare(report, "escalationsToPerson", Value("escalationsToPerson", 3, 9), Value("escalationsToPerson", 2, 5));
                    Add(report, "by_level", "Where escalations ended", new[] { "escalations", "escalationAnswerTime" }, new[] { "Manager", "Executive", "Person" }.Select((k, i) => Row(k, null, null, null, Value("escalations", 5 - i * 2), Time("escalationAnswerTime", 10 * (i + 1), 100, 5 - i * 2))).ToArray());
                    break;
                case InsightViewEnum.Organization:
                    Compare(report, "employees", Value("employees", 14), Value("employees", 12));
                    Compare(report, "changesLanded", Value("changesLanded", 1218), Value("changesLanded", 1040));
                    Compare(report, "firstPassRate", Value("firstPassRate", 88, 110), Value("firstPassRate", 52, 98));
                    Compare(report, "autonomyRate", Value("autonomyRate", 3, 4), Value("autonomyRate", 1, 2));
                    Add(report, "trend", "Work over time", new[] { "changesLanded", "missionsFinished", "firstPassRate", "failureRate", "autonomyRate" }, Days((d, i) => Row(Day(d), null, null, Day(d), Value("changesLanded", 120 + i * 17), Value("missionsFinished", 150 + i * 9), i == 4 ? Value("firstPassRate", 2, 3) : Value("firstPassRate", 10 + i, 20), Value("failureRate", i, 30), Value("autonomyRate", i, 8))));
                    ByEmployee(report, "by_executive", "Organizations", "missionsFinished", "firstPassRate", "failureRate", "tokens");
                    ByEmployee(report, "by_employee", "The tree", "missionsFinished", "firstPassRate", "failureRate", "attentionActs", "guardTrips");
                    Add(report, "retunes", "Retunes", new[] { "firstPassRate" }, Row("erv_4", "Ada r4", "emp_ada", Day(Today.AddDays(-1)), Value("firstPassRate", 24, 30)), Row("erv_3", "Payments Release Engineering r3", "emp_release", Day(Today.AddDays(-3)), Value("firstPassRate", 2, 4)));
                    report.Tables[^1].Note = "The first-pass rate is that of the revision itself within the range. GET /api/v1/employees/{id}/revisions/{n}/effect compares it with the revision before.";
                    break;
                case InsightViewEnum.People:
                    Compare(report, "employees", Value("employees", 14), Value("employees", 12));
                    Compare(report, "firstPassRate", Value("firstPassRate", 88, 110), Value("firstPassRate", 52, 98));
                    Compare(report, "reworkRounds", Value("reworkRounds", 31, 110), Value("reworkRounds", 40, 98));
                    ByEmployee(report, "by_employee", "Scorecards", "missionsFinished", "firstPassRate", "reworkRounds", "failureRate", "findingsReceived", "findingsRaised", "reviewerPrecision", "wakes", "wakeYield", "escalations", "attentionActs", "guardTrips", "seatTime", "tokens", "cost");
                    Add(report, "by_duty", "By duty", new[] { "missionsFinished", "firstPassRate", "reworkRounds", "failureRate" }, new[] { "Build", "Judge", "ReviewUsability" }.Select((k, i) => Row(k, null, null, null, Value("missionsFinished", 40 - i * 9), Value("firstPassRate", 20 - i, 30), Value("reworkRounds", i, 30), Value("failureRate", i, 40))).ToArray());
                    break;
                case InsightViewEnum.Feedback:
                    Compare(report, "findingsRaised", Value("findingsRaised", 32), Value("findingsRaised", 20));
                    Compare(report, "reviewerPrecision", Value("reviewerPrecision", 25, 32), Value("reviewerPrecision", 12, 20));
                    Add(report, "by_disposition_trend", "Dispositions over time", new[] { "findingsReceived" }, Days((d, i) => d).SelectMany((d, i) => new[] { "Fixed", "Rejected", "Open" }.Select((k, n) => Row(Day(d), null, k, Day(d), Value("findingsReceived", (i + n) % 4)))).ToArray());
                    ByEmployee(report, "by_reviewer", "Reviewers", "findingsRaised", "reviewerPrecision", "reviewerCatchRate", "disputeRate");
                    break;
                case InsightViewEnum.Guards:
                    Compare(report, "guardTrips", Value("guardTrips", 7), Value("guardTrips", 2));
                    Compare(report, "falseTripRate", Value("falseTripRate", 1, 3), Value("falseTripRate", 0, 1));
                    Add(report, "by_guard", "Trips by guard", new[] { "guardTrips" }, Enum.GetNames<GuardEnum>().Take(4).Select((k, i) => Row(k, null, null, null, Value("guardTrips", 4 - i))).ToArray());
                    Add(report, "trend", "Trips and frozen lineages", new[] { "guardTrips", "lineagesFrozen" }, Days((d, i) => Row(Day(d), null, null, Day(d), Value("guardTrips", i % 3), Value("lineagesFrozen", i % 2))));
                    break;
                case InsightViewEnum.Wakes:
                    Compare(report, "wakes", Value("wakes", 210), Value("wakes", 190));
                    Compare(report, "wakeYield", Value("wakeYield", 30, 210), Value("wakeYield", 28, 190));
                    Compare(report, "wakeLag", Time("wakeLag", 1, 3, 205), Time("wakeLag", 1, 4, 186));
                    Add(report, "trend", "Wakes, yield and lag", new[] { "wakes", "wakeYield", "wakeLag" }, Days((d, i) => Row(Day(d), null, null, Day(d), Value("wakes", 30), Value("wakeYield", 3 + i, 30), Time("wakeLag", 1, 2, 30))));
                    Add(report, "by_outcome", "Outcomes", new[] { "wakes" }, new[] { "Quiet", "Acted", "Attention", "Unreported" }.Select((k, i) => Row(k, null, null, null, Value("wakes", 160 / (i + 1)))).ToArray());
                    break;
                case InsightViewEnum.A2a:
                    Compare(report, "remoteTasks", Value("remoteTasks", 12), Value("remoteTasks", 0));
                    Add(report, "by_state", "Tasks by direction and state", new[] { "remoteTasks" }, Row("Inbound:Completed", null, null, null, Value("remoteTasks", 9)), Row("Outbound:Failed", null, null, null, Value("remoteTasks", 3)));
                    report.Values["remoteAuthFailures"] = InsightNumbers.Unavailable(Definition("remoteAuthFailures"), "Armada keeps no row of a refused request. See the A2A dashboard in Grafana.");
                    break;
                case InsightViewEnum.Publishing:
                    Compare(report, "releaseSuccess", Value("releaseSuccess", 5, 6), Value("releaseSuccess", 3, 3));
                    Add(report, "releases", "Releases", new[] { "releaseDuration", "releaseDelay" }, Row("rel_1", "Billing.Core 2.4.0", "Completed", Day(Today.AddDays(-1)), Value("releaseDuration", 1560000), Time("releaseDelay", 600, 2000, 7)), Row("rel_2", "Billing.Web 1.9.2", "Failed", Day(Today.AddDays(-2)), InsightNumbers.Unavailable(Definition("releaseDuration"), "The release did not go live."), InsightNumbers.Unavailable(Definition("releaseDelay"), "The release did not go live.")));
                    break;
                case InsightViewEnum.Capacity:
                    Compare(report, "seatTime", Value("seatTime", 412 * 3600000L), Value("seatTime", 300 * 3600000L));
                    Compare(report, "capacityWait", Value("capacityWait", 9 * 3600000L), Value("capacityWait", 14 * 3600000L));
                    Add(report, "allowance", "Usage windows", new[] { "allowanceUsed", "windowResetsIn", "windowRunsOutIn" },
                        Row("rlg_team", "team@example.com on build-host", "FiveHours", null, Share("allowanceUsed", 72), Value("windowResetsIn", 5400000), Value("windowRunsOutIn", 2500000)), Row("rlg_team", "team@example.com on build-host", "Week", null, Share("allowanceUsed", 31), Value("windowResetsIn", 300000000), InsightNumbers.Unavailable(Definition("windowRunsOutIn"), "The window starts again first.")));
                    Add(report, "allowance_share", "Who used each login", new[] { "allowanceShare" }, Row("emp_ada", "Ada", "rlg_team", null, Share("allowanceShare", 61)), Row("emp_release", "Payments Release Engineering", "rlg_team", null, Share("allowanceShare", 27)), Row("direct", "Direct", "rlg_team", null, Share("allowanceShare", 12)));
                    report.Tables[^1].Note = "An estimate: the tokens Armada recorded under the login, shared out by organization.";
                    Add(report, "trend", "Seats and waiting over time", new[] { "seatTime", "capacityWait", "tokens" }, Days((d, i) => Row(Day(d), null, null, Day(d), Value("seatTime", (40 + i * 5) * 3600000L), Value("capacityWait", i * 1800000L), Value("tokens", 900000 + i * 250000))));
                    Add(report, "by_gate", "What missions waited for", new[] { "capacityWait" }, Row("CaptainSlot", null, null, null, Value("capacityWait", 7 * 3600000L)), Row("VesselVoyageSlot", null, null, null, Value("capacityWait", 2 * 3600000L)));
                    Add(report, "tier_regret", "Slices first sent to a lower tier, by how they ended", new[] { "lowerTierSlices" }, Row("FirstPass", null, "Economy", null, Value("lowerTierSlices", 14)), Row("TieredUp", null, "Economy", null, Value("lowerTierSlices", 3)), Row("Reworked", null, "Standard", null, Value("lowerTierSlices", 5)));
                    break;
                default:
                    Compare(report, "cost", Value("cost", 41250000), Value("cost", 1238900000));
                    Compare(report, "tokens", Value("tokens", 9412345), Value("tokens", 7312000));
                    ByEmployee(report, "by_employee", "By employee", "cost", "tokens", "unpricedTokens", "coordinationShare");
                    ByEmployee(report, "by_subtree", "By team", "cost", "tokens", "unpricedTokens", "coordinationShare");
                    Add(report, "by_lineage", "By lineage closed in the range", new[] { "cost", "tokens" }, Row("lin_01k9x2m4n6p8q0r2s4t6v8w0", "Ada", "Person", Day(Today.AddDays(-2)), Value("cost", 1250000), Value("tokens", 812000)));
                    break;
            }

            return report;
        }

        internal static InsightsReport Empty(InsightViewEnum view)
        {
            InsightsReport report = Head(view);
            string first = view == InsightViewEnum.Feedback ? "findingsRaised" : view == InsightViewEnum.Guards ? "guardTrips" : view == InsightViewEnum.Wakes ? "wakes" : view == InsightViewEnum.A2a ? "remoteTasks" : view == InsightViewEnum.Publishing ? "releaseSuccess" : "missionsFinished";
            bool rate = Definition(first).Denominator != null;
            Compare(report, first, rate ? Value(first, 0, 0) : Value(first, 0), rate ? Value(first, 0, 0) : Value(first, 0));
            report.Tables.Add(new InsightTable { Id = "trend", Title = "Work over time", Columns = new List<string> { first } });
            report.FirstRolledDay = Day(Today.AddDays(-2));
            report.Notes.Add("Days before " + report.FirstRolledDay + " were not rolled up. They are left out, not counted as zero.");
            return report;
        }

        internal static RevisionEffect Effect()
        {
            return new RevisionEffect
            {
                EmployeeId = "emp_ada", EmployeeName = "Ada", Number = 4, PreviousNumber = 3, RevisionId = "erv_4", PreviousRevisionId = "erv_3", AppliedUtc = Today.AddDays(-1), TimeZone = "Europe/Berlin", Summary = "First-pass rate: better.",
                Measures = new List<InsightComparison>
                {
                    InsightNumbers.Compare(Definition("firstPassRate"), Value("firstPassRate", 12, 30), Value("firstPassRate", 24, 30)), InsightNumbers.Compare(Definition("failureRate"), Value("failureRate", 4, 33), Value("failureRate", 3, 31)),
                    InsightNumbers.Compare(Definition("reworkRounds"), Value("reworkRounds", 22, 30), Value("reworkRounds", 8, 30)), InsightNumbers.Compare(Definition("wakeYield"), Value("wakeYield", 1, 3), Value("wakeYield", 2, 4))
                }
            };
        }

        internal static ConcurrencyMetrics Waits()
        {
            ConcurrencyMetrics metrics = new ConcurrencyMetrics { FromUtc = DateTime.UtcNow.AddHours(-24), ToUtc = DateTime.UtcNow, BucketSeconds = 3600, SlotWait = new SlotWaitStatistics { Missions = 14, P50Seconds = 95, P95Seconds = 1900, MaxSeconds = 4100, WindowHours = 24 } };
            metrics.ByGate.AddRange(new[] { new GateWaitTotal { Gate = MissionWaitGateEnum.CaptainSlot, Seconds = 9000, Missions = 9 }, new GateWaitTotal { Gate = MissionWaitGateEnum.VesselVoyageSlot, Seconds = 2400, Missions = 4 }, new GateWaitTotal { Gate = MissionWaitGateEnum.Dependency, Seconds = 700, Missions = 3 } });
            for (int i = 0; i < 24; i++)
                metrics.Buckets.Add(new ConcurrencyMetricsBucket { StartUtc = metrics.FromUtc.AddHours(i), MissionsWaiting = i % 5, ByGate = new List<GateWaitTotal> { new GateWaitTotal { Gate = MissionWaitGateEnum.CaptainSlot, Seconds = i % 5 * 200, Missions = 1 }, new GateWaitTotal { Gate = MissionWaitGateEnum.Dependency, Seconds = i % 3 * 60, Missions = 1 } } });
            return metrics;
        }

        internal static List<LineageTimelineEntry> Timeline()
        {
            DateTime start = DateTime.UtcNow.AddHours(-5);
            LineageTimelineEntry Entry(LineageTimelineKindEnum kind, string id, string? who, string label, string state, int at, int? minutes, int? hop = null) => new LineageTimelineEntry
            {
                Kind = kind, Id = id, LineageId = "lin_1", EmployeeId = who == null ? null : "emp_" + who.ToLowerInvariant(), EmployeeName = who, Label = label, State = state, StartUtc = start.AddMinutes(at), EndUtc = minutes.HasValue ? start.AddMinutes(at + minutes.Value) : null, Hop = hop, Depth = hop
            };
            return new List<LineageTimelineEntry>
            {
                Entry(LineageTimelineKindEnum.Turn, "trn_1", "Ada", "Office", "Completed", 0, 4, 0), Entry(LineageTimelineKindEnum.Mission, "msn_1", "Grace", "Move the payment retries to the new queue and keep the old one readable", "Complete", 6, 88, 1),
                Entry(LineageTimelineKindEnum.Guard, "gev_1", "Grace", "HopLimit", "Freeze", 70, 0), Entry(LineageTimelineKindEnum.HumanAct, "att_1", null, "Freeze", "Released", 95, 0), Entry(LineageTimelineKindEnum.Finding, "fnd_1", "Linus", "Major", "Closed", 110, 60),
                Entry(LineageTimelineKindEnum.Escalation, "esc_1", "Grace", "Executive", "Answered", 130, 25), Entry(LineageTimelineKindEnum.Mission, "msn_2", "Grace", "Answer the review", "InProgress", 180, null, 2)
            };
        }

        internal static InsightDefinition Definition(string id)
        {
            return InsightCatalog.Get(id).Definition;
        }

        internal static InsightValue Value(string id, long top, long? bottom = null)
        {
            return InsightNumbers.Compute(Definition(id), top, bottom);
        }

        #region Private-Methods

        private static InsightValue Time(string id, double medianMinutes, double highMinutes, int count)
        {
            return InsightNumbers.FromDurations(Definition(id), new InsightDurations { Count = count, MedianMs = (long)(medianMinutes * 60000), P90Ms = (long)(highMinutes * 60000) });
        }

        private static InsightValue Share(string id, int percent)
        {
            return InsightNumbers.Compute(Definition(id), percent, 100);
        }

        private static InsightsReport Head(InsightViewEnum view)
        {
            return new InsightsReport
            {
                View = view, Bucket = InsightBucketEnum.Day, TimeZone = "Europe/Berlin", GeneratedUtc = DateTime.UtcNow, RolledUtc = DateTime.UtcNow.AddMinutes(-12).AddSeconds(-30),
                Period = new InsightPeriod { From = Day(Today.AddDays(-6)), To = Day(Today) }, Previous = new InsightPeriod { From = Day(Today.AddDays(-13)), To = Day(Today.AddDays(-7)) }
            };
        }

        private static void Compare(InsightsReport report, string id, InsightValue now, InsightValue before)
        {
            report.Values[id] = now;
            report.Comparisons.Add(InsightNumbers.Compare(Definition(id), before, now));
        }

        private static void ByEmployee(InsightsReport report, string id, string title, params string[] columns)
        {
            Add(report, id, title, columns, People.Select((p, i) => Row(p[0], p[1], i == 0 || i > 3 ? null : "emp_ada", null, columns.Select(c => Sample(c, i)).ToArray())).ToArray());
            report.Tables[^1].TotalRows = People.Length + 3;
            report.Tables[^1].Dropped = 3;
        }

        private static InsightValue Sample(string id, int i)
        {
            InsightDefinition definition = Definition(id);
            if (id == "cost" && i == 3) return InsightNumbers.Unavailable(definition, "None of these models has a known price.");
            if (definition.Unit == InsightUnitEnum.Usd) return Value(id, 18250000 / (i + 1));
            if (definition.Unit == InsightUnitEnum.Tokens) return Value(id, 4812345 / (i + 1));
            if (definition.Unit == InsightUnitEnum.Milliseconds) return Value(id, 90000000 / (i + 1));
            if (definition.Denominator == null) return Value(id, 40 / (i + 1));
            return i == 2 ? Value(id, 6, 30) : i == 3 ? Value(id, 2, 3) : Value(id, 25 - i, 30);
        }

        private static void Add(InsightsReport report, string id, string title, string[] columns, params InsightRow[] rows)
        {
            report.Tables.Add(new InsightTable { Id = id, Title = title, Columns = columns.ToList(), Rows = rows.ToList(), TotalRows = rows.Length });
        }

        private static InsightRow Row(string key, string? name, string? group, string? bucket, params InsightValue[] values)
        {
            return new InsightRow { Key = key, Name = name, Group = group, Bucket = bucket, Values = values.ToDictionary(v => v.DefinitionId, v => v) };
        }

        private static T[] Days<T>(Func<DateTime, int, T> make)
        {
            return Enumerable.Range(0, 7).Select(i => make(Today.AddDays(i - 6), i)).ToArray();
        }

        private static string Day(DateTime day)
        {
            return day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
