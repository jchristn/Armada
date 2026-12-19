namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What each view of Insights shows: its headline values and its tables. Every chart draws from one of these tables.
    /// </summary>
    internal sealed class InsightsViews
    {
        internal const string FiveHours = "FiveHours";

        internal const string Week = "Week";

        private readonly DatabaseDriver _Database;
        private readonly InsightsReader _Reader;
        private readonly InsightScope _Scope;
        private readonly CancellationToken _Token;

        // Where the hours of the attention heatmap are read.
        internal TimeZoneInfo ViewerZone { get; init; } = TimeZoneInfo.Utc;

        internal InsightsViews(DatabaseDriver database, InsightsRequest request, CancellationToken token)
        {
            _Database = database;
            _Reader = request.Now;
            _Scope = request.Scope;
            _Token = token;
        }

        internal static string[] Headline(InsightViewEnum view)
        {
            switch (view)
            {
                case InsightViewEnum.Attention: return new[] { InsightCatalog.AttentionPerChange, InsightCatalog.AttentionActs, InsightCatalog.ChangesShipped, InsightCatalog.AttentionHandling, InsightCatalog.AttentionWait, InsightCatalog.AutonomyRate, InsightCatalog.HarnessApprovals };
                case InsightViewEnum.Organization: return new[] { InsightCatalog.Employees, InsightCatalog.ChangesLanded, InsightCatalog.MissionsFinished, InsightCatalog.FirstPassRate, InsightCatalog.FailureRate, InsightCatalog.AutonomyRate, InsightCatalog.ObjectiveLeadTime, InsightCatalog.RetunesApplied, InsightCatalog.CoordinationShare };
                case InsightViewEnum.People: return new[] { InsightCatalog.Employees, InsightCatalog.FirstPassRate, InsightCatalog.ReworkRounds, InsightCatalog.ReworkLimitRate, InsightCatalog.MissionsFinished };
                case InsightViewEnum.Feedback: return new[] { InsightCatalog.FindingsRaised, InsightCatalog.ReviewerPrecision, InsightCatalog.ReviewerCatchRate, InsightCatalog.DisputeRate, InsightCatalog.DispositionTime, InsightCatalog.ReworkRounds };
                case InsightViewEnum.Escalations: return new[] { InsightCatalog.Escalations, InsightCatalog.EscalationRate, InsightCatalog.EscalationsToPerson, InsightCatalog.EscalationAnswerTime };
                case InsightViewEnum.Guards: return new[] { InsightCatalog.GuardTrips, InsightCatalog.LineagesFrozen, InsightCatalog.FalseTripRate };
                case InsightViewEnum.Wakes: return new[] { InsightCatalog.Wakes, InsightCatalog.WakeYield, InsightCatalog.WakeLag };
                case InsightViewEnum.A2a: return new[] { InsightCatalog.RemoteTasks, InsightCatalog.RemoteLatency, InsightCatalog.Consults, InsightCatalog.Messages };
                case InsightViewEnum.Publishing: return new[] { InsightCatalog.ReleaseSuccess, InsightCatalog.ReleaseDuration, InsightCatalog.ReleaseDelay, InsightCatalog.DependentsUpdated };
                case InsightViewEnum.Capacity: return new[] { InsightCatalog.SeatTime, InsightCatalog.CapacityWait, InsightCatalog.Tokens, InsightCatalog.FitRate, InsightCatalog.TierRegret };
                default: return new[] { InsightCatalog.Cost, InsightCatalog.Tokens, InsightCatalog.UnpricedTokens, InsightCatalog.CoordinationShare };
            }
        }

        internal List<InsightTableSpec> Tables(InsightViewEnum view)
        {
            switch (view)
            {
                case InsightViewEnum.Attention: return new List<InsightTableSpec>
                {
                    new InsightTableSpec("trend", "Attention per shipped change", t => _Reader.TrendAsync(t, InsightCatalog.AttentionPerChange, InsightCatalog.AttentionActs, InsightCatalog.ChangesShipped, InsightCatalog.AttentionWait)),
                    new InsightTableSpec("by_kind_trend", "Attention by kind over time", t => _Reader.StackAsync(t, InsightCatalog.AttentionActs)),
                    new InsightTableSpec("by_kind", "Attention by kind", t => _Reader.PartsAsync(t, InsightCatalog.AttentionActs, InsightCatalog.AttentionWait, InsightCatalog.AttentionHandling)),
                    new InsightTableSpec("by_executive", "Attention by organization", t => _Reader.ByAsync(t, InsightDimensionEnum.Executive, InsightCatalog.AttentionActs, InsightCatalog.ChangesShipped, InsightCatalog.AttentionPerChange, InsightCatalog.AutonomyRate)),
                    new InsightTableSpec("by_employee", "Attention by the employee that caused it", t => _Reader.ByAsync(t, InsightDimensionEnum.Employee, InsightCatalog.AttentionActs, InsightCatalog.Escalations, InsightCatalog.MissionsFinished)),
                    new InsightTableSpec("heatmap", "When people act", HeatmapAsync)
                };
                case InsightViewEnum.Organization: return new List<InsightTableSpec>
                {
                    new InsightTableSpec("trend", "Work over time", t => _Reader.TrendAsync(t, InsightCatalog.ChangesLanded, InsightCatalog.MissionsFinished, InsightCatalog.FirstPassRate, InsightCatalog.FailureRate, InsightCatalog.AutonomyRate)),
                    new InsightTableSpec("by_executive", "Organizations", t => _Reader.ByAsync(t, InsightDimensionEnum.Executive, InsightCatalog.MissionsFinished, InsightCatalog.Employees, InsightCatalog.ChangesLanded, InsightCatalog.FirstPassRate, InsightCatalog.FailureRate, InsightCatalog.AutonomyRate, InsightCatalog.Tokens, InsightCatalog.CoordinationShare)),
                    new InsightTableSpec("by_subtree", "Teams", t => _Reader.BySubtreeAsync(t, InsightCatalog.MissionsFinished, InsightCatalog.ChangesLanded, InsightCatalog.FirstPassRate, InsightCatalog.FailureRate, InsightCatalog.AttentionActs, InsightCatalog.Tokens)),
                    new InsightTableSpec("by_employee", "The tree", t => _Reader.ByAsync(t, InsightDimensionEnum.Employee, InsightCatalog.MissionsFinished, InsightCatalog.FirstPassRate, InsightCatalog.FailureRate, InsightCatalog.AttentionActs, InsightCatalog.GuardTrips)),
                    new InsightTableSpec("retunes", "Retunes", RetunesAsync)
                };
                case InsightViewEnum.People: return People();
                case InsightViewEnum.Feedback: return new List<InsightTableSpec>
                {
                    new InsightTableSpec("by_disposition_trend", "Dispositions over time", t => _Reader.StackAsync(t, InsightCatalog.FindingsReceived)),
                    new InsightTableSpec("by_disposition", "Dispositions", t => _Reader.PartsAsync(t, InsightCatalog.FindingsReceived, InsightCatalog.DispositionTime)),
                    new InsightTableSpec("by_reviewer", "Reviewers", t => _Reader.ByAsync(t, InsightDimensionEnum.Employee, InsightCatalog.FindingsRaised, InsightCatalog.ReviewerPrecision, InsightCatalog.ReviewerCatchRate, InsightCatalog.DisputeRate)),
                    new InsightTableSpec("by_author", "Whose work the findings are about", t => _Reader.ByAsync(t, InsightDimensionEnum.Employee, InsightCatalog.FindingsReceived, InsightCatalog.FirstPassRate, InsightCatalog.ReworkRounds))
                };
                case InsightViewEnum.Escalations: return new List<InsightTableSpec>
                {
                    new InsightTableSpec("by_level", "Where escalations ended", t => _Reader.PartsAsync(t, InsightCatalog.Escalations, InsightCatalog.EscalationAnswerTime)),
                    new InsightTableSpec("by_level_trend", "Escalations over time", t => _Reader.StackAsync(t, InsightCatalog.Escalations)),
                    new InsightTableSpec("by_employee", "Who escalated", t => _Reader.ByAsync(t, InsightDimensionEnum.Employee, InsightCatalog.Escalations, InsightCatalog.EscalationRate, InsightCatalog.EscalationsToPerson))
                };
                case InsightViewEnum.Guards: return new List<InsightTableSpec>
                {
                    new InsightTableSpec("by_guard", "Trips by guard", t => _Reader.PartsAsync(t, InsightCatalog.GuardTrips)),
                    new InsightTableSpec("by_guard_trend", "Trips over time", t => _Reader.StackAsync(t, InsightCatalog.GuardTrips)),
                    new InsightTableSpec("trend", "Trips and frozen lineages", t => _Reader.TrendAsync(t, InsightCatalog.GuardTrips, InsightCatalog.LineagesFrozen)),
                    new InsightTableSpec("by_employee", "Who tripped them", t => _Reader.ByAsync(t, InsightDimensionEnum.Employee, InsightCatalog.GuardTrips, InsightCatalog.LineagesFrozen))
                };
                case InsightViewEnum.Wakes: return new List<InsightTableSpec>
                {
                    new InsightTableSpec("trend", "Wakes, yield and lag", t => _Reader.TrendAsync(t, InsightCatalog.Wakes, InsightCatalog.WakeYield, InsightCatalog.WakeLag)),
                    new InsightTableSpec("by_outcome_trend", "Outcomes over time", t => _Reader.StackAsync(t, InsightCatalog.Wakes)),
                    new InsightTableSpec("by_outcome", "Outcomes", t => _Reader.PartsAsync(t, InsightCatalog.Wakes)),
                    new InsightTableSpec("by_employee", "Wakes by employee", t => _Reader.ByAsync(t, InsightDimensionEnum.Employee, InsightCatalog.Wakes, InsightCatalog.WakeYield))
                };
                case InsightViewEnum.A2a: return new List<InsightTableSpec>
                {
                    new InsightTableSpec("by_state_trend", "Tasks by direction and state over time", t => _Reader.StackAsync(t, InsightCatalog.RemoteTasks)),
                    new InsightTableSpec("by_state", "Tasks by direction and state", t => _Reader.PartsAsync(t, InsightCatalog.RemoteTasks)),
                    new InsightTableSpec("by_direction", "Latency by direction", DirectionsAsync),
                    new InsightTableSpec("by_peer", "Tasks by peer", PeersAsync),
                    new InsightTableSpec("by_employee", "Consults, messages and tasks by employee", t => _Reader.ByAsync(t, InsightDimensionEnum.Employee, InsightCatalog.RemoteTasks, InsightCatalog.Consults, InsightCatalog.Messages))
                };
                case InsightViewEnum.Publishing: return new List<InsightTableSpec>
                {
                    new InsightTableSpec("releases", "Releases", ReleasesAsync),
                    new InsightTableSpec("trend", "Release success over time", t => _Reader.TrendAsync(t, InsightCatalog.ReleaseSuccess, InsightCatalog.ChangesLanded, InsightCatalog.DependentsUpdated)),
                    new InsightTableSpec("by_vessel", "Releases by vessel", t => _Reader.ByAsync(t, InsightDimensionEnum.Vessel, InsightCatalog.ReleaseSuccess, InsightCatalog.ChangesLanded, InsightCatalog.DependentsUpdated))
                };
                case InsightViewEnum.Capacity: return new List<InsightTableSpec>
                {
                    new InsightTableSpec("allowance", "Usage windows", AllowanceAsync),
                    new InsightTableSpec("allowance_share", "Who used each login", ShareAsync),
                    new InsightTableSpec("trend", "Seats and waiting over time", t => _Reader.TrendAsync(t, InsightCatalog.SeatTime, InsightCatalog.CapacityWait, InsightCatalog.Tokens)),
                    new InsightTableSpec("by_executive", "By organization", t => _Reader.ByAsync(t, InsightDimensionEnum.Executive, InsightCatalog.SeatTime, InsightCatalog.CapacityWait, InsightCatalog.Tokens)),
                    new InsightTableSpec("by_executive_trend", "Tokens by organization over time", t => _Reader.StackByAsync(t, InsightDimensionEnum.Executive, InsightCatalog.Tokens)),
                    new InsightTableSpec("by_subtree", "By team", t => _Reader.BySubtreeAsync(t, InsightCatalog.SeatTime, InsightCatalog.CapacityWait, InsightCatalog.Tokens)),
                    new InsightTableSpec("by_employee", "By employee", t => _Reader.ByAsync(t, InsightDimensionEnum.Employee, InsightCatalog.SeatTime, InsightCatalog.CapacityWait, InsightCatalog.Tokens)),
                    new InsightTableSpec("by_login", "By login", t => _Reader.ByAsync(t, InsightDimensionEnum.Login, InsightCatalog.Tokens, InsightCatalog.UnpricedTokens)),
                    new InsightTableSpec("by_captain", "By captain", t => _Reader.ByAsync(t, InsightDimensionEnum.Captain, InsightCatalog.SeatTime, InsightCatalog.Tokens, InsightCatalog.FirstPassRate)),
                    new InsightTableSpec("by_gate", "What missions waited for", t => _Reader.PartsAsync(t, InsightCatalog.CapacityWait)),
                    new InsightTableSpec("tier_regret", "Slices first sent to a lower tier, by how they ended", TiersAsync)
                };
                default: return new List<InsightTableSpec>
                {
                    new InsightTableSpec("trend", "Cost and tokens over time", t => _Reader.TrendAsync(t, InsightCatalog.Cost, InsightCatalog.Tokens, InsightCatalog.UnpricedTokens)),
                    new InsightTableSpec("by_employee", "By employee", t => _Reader.ByAsync(t, InsightDimensionEnum.Employee, InsightCatalog.Cost, InsightCatalog.Tokens, InsightCatalog.UnpricedTokens, InsightCatalog.CoordinationShare)),
                    new InsightTableSpec("by_subtree", "By team", t => _Reader.BySubtreeAsync(t, InsightCatalog.Cost, InsightCatalog.Tokens, InsightCatalog.UnpricedTokens, InsightCatalog.CoordinationShare)),
                    new InsightTableSpec("by_executive", "By organization", t => _Reader.ByAsync(t, InsightDimensionEnum.Executive, InsightCatalog.Cost, InsightCatalog.Tokens, InsightCatalog.UnpricedTokens, InsightCatalog.CoordinationShare)),
                    new InsightTableSpec("by_lineage", "By lineage closed in the range", LineagesAsync),
                    new InsightTableSpec("by_login", "By login", t => _Reader.ByAsync(t, InsightDimensionEnum.Login, InsightCatalog.Cost, InsightCatalog.Tokens, InsightCatalog.UnpricedTokens)),
                    new InsightTableSpec("unpriced", "Models with no known price", t => _Reader.PartsAsync(t, InsightCatalog.UnpricedTokens))
                };
            }
        }

        #region Private-Methods

        private List<InsightTableSpec> People()
        {
            string[] card = new[]
            {
                InsightCatalog.MissionsFinished, InsightCatalog.FirstPassRate, InsightCatalog.ReworkRounds, InsightCatalog.FailureRate, InsightCatalog.FindingsReceived, InsightCatalog.FindingsRaised, InsightCatalog.ReviewerPrecision, InsightCatalog.Wakes, InsightCatalog.WakeYield,
                InsightCatalog.Escalations, InsightCatalog.AttentionActs, InsightCatalog.GuardTrips, InsightCatalog.SeatTime, InsightCatalog.Tokens, InsightCatalog.Cost
            };
            string[] work = new[] { InsightCatalog.MissionsFinished, InsightCatalog.FirstPassRate, InsightCatalog.ReworkRounds, InsightCatalog.FailureRate };
            List<InsightTableSpec> tables = new List<InsightTableSpec>
            {
                new InsightTableSpec("by_employee", "Scorecards", t => _Reader.ByAsync(t, InsightDimensionEnum.Employee, card)),
                new InsightTableSpec("trend", "First-pass rate over time", t => _Reader.TrendAsync(t, work)),
                new InsightTableSpec("by_duty", "By duty", t => _Reader.ByAsync(t, InsightDimensionEnum.Duty, work)),
                new InsightTableSpec("by_captain", "By captain", t => _Reader.ByAsync(t, InsightDimensionEnum.Captain, work))
            };
            if (_Reader.Filter.EmployeeId != null) tables.Add(new InsightTableSpec("by_revision", "By revision", RevisionsAsync));
            return tables;
        }

        private async Task RevisionsAsync(InsightTable table)
        {
            await _Reader.ByAsync(table, InsightDimensionEnum.Revision, InsightCatalog.MissionsFinished, InsightCatalog.FirstPassRate, InsightCatalog.ReworkRounds, InsightCatalog.FailureRate).ConfigureAwait(false);
            foreach (InsightRow row in table.Rows)
            {
                EmployeeRevision? revision = await _Database.EmployeeRevisions.ReadAsync(_Reader.Filter.TenantId, row.Key, _Token).ConfigureAwait(false);
                if (revision != null) row.Name = "Revision " + revision.Number.ToString(CultureInfo.InvariantCulture);
            }
        }

        // 168 cells: every hour of every day of the week, where the viewer lives.
        private async Task HeatmapAsync(InsightTable table)
        {
            InsightMeasure measure = InsightCatalog.Get(InsightCatalog.AttentionActs);
            table.Columns = new List<string> { measure.Definition.Id };
            table.Note = "Hours are those of " + InsightDays.NameOf(ViewerZone) + ".";
            string? reason = _Reader.WhyNot(measure, _Reader.From, _Reader.To);
            if (reason != null)
            {
                table.Note = reason;
                return;
            }

            long[] cells = new long[7 * 24];
            DurationSource source = new DurationSource(RollupSources.All(_Database.Insights.Sqlite).Single(s => s.Measure == InsightMeasures.Attention), "0");
            foreach (InsightSum minute in await _Database.Insights.EnumerateActMinutesAsync(source, _Reader.Filter, InsightDays.StartUtc(_Reader.From, _Reader.Zone), InsightDays.EndUtc(_Reader.To, _Reader.Zone), _Token).ConfigureAwait(false))
            {
                DateTime local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.ParseExact(minute.Key, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal), ViewerZone);
                cells[((int)local.DayOfWeek + 6) % 7 * 24 + local.Hour] += minute.Amount;
            }

            for (int day = 0; day < 7; day++)
            {
                for (int hour = 0; hour < 24; hour++)
                {
                    InsightRow row = new InsightRow { Key = hour.ToString("00", CultureInfo.InvariantCulture), Group = ((DayOfWeek)((day + 1) % 7)).ToString() };
                    row.Values[measure.Definition.Id] = InsightNumbers.Compute(measure.Definition, cells[day * 24 + hour], null);
                    table.Rows.Add(row);
                }
            }

            table.TotalRows = table.Rows.Count;
        }

        private async Task RetunesAsync(InsightTable table)
        {
            table.Columns = new List<string> { InsightCatalog.FirstPassRate };
            table.Note = "The first-pass rate is that of the revision itself within the range. GET /api/v1/employees/{id}/revisions/{n}/effect compares it with the revision before.";
            string? reason = _Reader.WhyNot(InsightCatalog.Get(InsightCatalog.RetunesApplied), _Reader.From, _Reader.To);
            if (reason != null)
            {
                table.Note = reason;
                return;
            }

            InsightMeasure measure = InsightCatalog.Get(InsightCatalog.FirstPassRate);
            List<InsightItem> retunes = await _Database.Insights.EnumerateRetunesAsync(_Reader.Filter, InsightDays.StartUtc(_Reader.From, _Reader.Zone), InsightDays.EndUtc(_Reader.To, _Reader.Zone), InsightsQuery.MaxLimit, _Token).ConfigureAwait(false);
            ILookup<string, InsightSum> rates = (await _Database.Insights.SumAsync(_Reader.Filter, measure.Needs().ToList(), false, InsightDimensionEnum.Revision, _Token).ConfigureAwait(false)).ToLookup(s => s.Key, StringComparer.Ordinal);
            foreach (InsightItem retune in retunes)
            {
                InsightRow row = new InsightRow { Key = retune.Id, Name = retune.Name, Group = retune.Group, Bucket = InsightDays.Text(InsightDays.Of(retune.AtUtc, _Reader.Zone)) };
                row.Values[InsightCatalog.FirstPassRate] = InsightNumbers.From(measure, new InsightTally(rates[retune.Id]));
                table.Rows.Add(row);
            }

            _Reader.Cut(table, null);
        }

        private async Task DirectionsAsync(InsightTable table)
        {
            table.Columns = new List<string> { InsightCatalog.RemoteLatency };
            Dictionary<string, InsightDurations> latency = await _Reader.SplitAsync(InsightCatalog.RemoteLatency).ConfigureAwait(false);
            foreach (string direction in new[] { "Inbound", "Outbound" })
            {
                InsightRow row = new InsightRow { Key = direction };
                row.Values[InsightCatalog.RemoteLatency] = _Reader.DurationOf(InsightCatalog.RemoteLatency, latency.GetValueOrDefault(direction));
                table.Rows.Add(row);
            }

            table.TotalRows = table.Rows.Count;
        }

        private async Task PeersAsync(InsightTable table)
        {
            InsightMeasure tasks = InsightCatalog.Get(InsightCatalog.RemoteTasks);
            table.Columns = new List<string> { InsightCatalog.RemoteTasks, InsightCatalog.RemoteLatency };
            string? reason = _Reader.WhyNot(tasks, _Reader.From, _Reader.To);
            if (reason != null)
            {
                table.Note = reason;
                return;
            }

            RollupSource rows = new RollupSource("", "agent_tasks x", "x.created_utc") { Duty = "x.duty", Login = "x.login_id", Vessel = "x.vessel_id", Revision = "x.revision_id", Where = "x.caller_kind = 'Peer' AND x.caller_peer_id IS NOT NULL" };
            Dictionary<string, InsightDurations> counts = await _Reader.SplitAsync(new DurationSource(rows, "0") { Split = "x.caller_peer_id" }).ConfigureAwait(false);
            RollupSource ended = new RollupSource("", "agent_tasks x", "x.completed_utc") { Duty = "x.duty", Login = "x.login_id", Vessel = "x.vessel_id", Revision = "x.revision_id", Where = rows.Where };
            Dictionary<string, InsightDurations> latency = await _Reader.SplitAsync(new DurationSource(ended, RollupSources.Milliseconds(_Database.Insights.Sqlite, "x.created_utc", "x.completed_utc")) { Split = "x.caller_peer_id" }).ConfigureAwait(false);
            foreach (string id in counts.Keys.Concat(latency.Keys).Distinct(StringComparer.Ordinal))
            {
                InsightRow row = new InsightRow { Key = id, Name = (await _Database.A2APeers.ReadAsync(id, _Token).ConfigureAwait(false))?.Name };
                row.Values[InsightCatalog.RemoteTasks] = InsightNumbers.Compute(tasks.Definition, counts.GetValueOrDefault(id)?.Count ?? 0, null);
                row.Values[InsightCatalog.RemoteLatency] = _Reader.DurationOf(InsightCatalog.RemoteLatency, latency.GetValueOrDefault(id));
                table.Rows.Add(row);
            }

            _Reader.Cut(table, InsightCatalog.RemoteTasks);
        }

        private async Task ReleasesAsync(InsightTable table)
        {
            table.Columns = new List<string> { InsightCatalog.ReleaseDuration, InsightCatalog.ReleaseDelay };
            string? reason = _Reader.WhyNot(InsightCatalog.Get(InsightCatalog.ReleaseDuration), _Reader.From, _Reader.To);
            if (reason != null)
            {
                table.Note = reason;
                return;
            }

            bool sqlite = _Database.Insights.Sqlite;
            DurationSource duration = DurationSources.ReleaseLead(sqlite);
            DurationSource delay = DurationSources.LandedToReleased(sqlite);
            bool delayed = _Reader.WhyNot(InsightCatalog.Get(InsightCatalog.ReleaseDelay), _Reader.From, _Reader.To) == null;
            Dictionary<string, InsightDurations> durations = await _Reader.SplitAsync(new DurationSource(duration.Rows, duration.Milliseconds) { Split = "x.release_id" }).ConfigureAwait(false);
            Dictionary<string, InsightDurations> delays = delayed ? await _Reader.SplitAsync(new DurationSource(delay.Rows, delay.Milliseconds) { Split = "q.release_id" }).ConfigureAwait(false) : new Dictionary<string, InsightDurations>();
            foreach (InsightItem release in await _Database.Insights.EnumerateReleasesAsync(_Reader.Filter, InsightDays.StartUtc(_Reader.From, _Reader.Zone), InsightDays.EndUtc(_Reader.To, _Reader.Zone), InsightsQuery.MaxLimit, _Token).ConfigureAwait(false))
            {
                InsightRow row = new InsightRow { Key = release.Id, Name = release.Name, Group = release.Group, Bucket = InsightDays.Text(InsightDays.Of(release.AtUtc, _Reader.Zone)) };
                row.Values[InsightCatalog.ReleaseDuration] = _Reader.DurationOf(InsightCatalog.ReleaseDuration, durations.GetValueOrDefault(release.Id));
                row.Values[InsightCatalog.ReleaseDelay] = _Reader.DurationOf(InsightCatalog.ReleaseDelay, delays.GetValueOrDefault(release.Id));
                table.Rows.Add(row);
            }

            _Reader.Cut(table, null);
        }

        // Where the five-hour and the weekly window of each login stand now, and when they run out at the rate so far.
        private async Task AllowanceAsync(InsightTable table)
        {
            table.Columns = new List<string> { InsightCatalog.AllowanceUsed, InsightCatalog.WindowResetsIn, InsightCatalog.WindowRunsOutIn };
            table.Note = "A reading of this moment. The range and the filters other than loginId do not change it.";
            HashSet<string>? used = null;
            if (_Scope.Kind != InsightScopeKindEnum.Tenant)
            {
                used = (await _Database.Insights.SumAsync(_Reader.Filter, new[] { InsightMeasures.Tokens }, false, InsightDimensionEnum.Login, _Token).ConfigureAwait(false)).Select(s => s.Key).ToHashSet(StringComparer.Ordinal);
                table.Note += " It lists the logins that your organization used in the range.";
            }

            DateTime now = DateTime.UtcNow;
            foreach (RuntimeLogin login in await _Database.RuntimeLogins.EnumerateAsync(_Reader.Filter.TenantId, _Token).ConfigureAwait(false))
            {
                if (!login.Active || (used != null && !used.Contains(login.Id)) || (_Reader.Filter.LoginId != null && _Reader.Filter.LoginId != login.Id)) continue;
                UsageSnapshotView? snapshot = await _Database.Budgets.ReadLoginSnapshotAsync(_Reader.Filter.TenantId, login.Id, _Token).ConfigureAwait(false);
                RuntimeLoginUsageSummary? usage = snapshot == null ? null : new RuntimeLoginUsageSummaryBuilder().Build(new[] { snapshot });
                table.Rows.Add(Window(login, FiveHours, usage?.FiveHourUsedPercent, usage?.FiveHourResetsUtc, TimeSpan.FromHours(5), now));
                table.Rows.Add(Window(login, Week, usage?.WeeklyUsedPercent, usage?.WeeklyResetsUtc, TimeSpan.FromDays(7), now));
            }

            _Reader.Cut(table, InsightCatalog.AllowanceUsed);
        }

        internal static InsightRow Window(RuntimeLogin login, string window, double? usedPercent, DateTime? resetsUtc, TimeSpan length, DateTime now)
        {
            InsightDefinition used = InsightCatalog.Get(InsightCatalog.AllowanceUsed).Definition;
            InsightDefinition resets = InsightCatalog.Get(InsightCatalog.WindowResetsIn).Definition;
            InsightDefinition runsOut = InsightCatalog.Get(InsightCatalog.WindowRunsOutIn).Definition;
            InsightRow row = new InsightRow { Key = login.Id, Name = login.Name, Group = window };
            if (usedPercent == null || (resetsUtc.HasValue && resetsUtc.Value <= now))
            {
                string reason = usedPercent == null ? "Armada has no reading of this window. Turn on usage capture for a captain of the login." : "The window started again and the login has not been read since.";
                row.Values[used.Id] = InsightNumbers.Unavailable(used, reason);
                row.Values[resets.Id] = InsightNumbers.Unavailable(resets, reason);
                row.Values[runsOut.Id] = InsightNumbers.Unavailable(runsOut, reason);
                return row;
            }

            double part = Math.Clamp(usedPercent.Value / 100, 0, 1);
            row.Values[used.Id] = new InsightValue { DefinitionId = used.Id, Unit = used.Unit, Value = part, Text = (part * 100).ToString("0", CultureInfo.InvariantCulture) + "%" };
            if (resetsUtc == null)
            {
                row.Values[resets.Id] = InsightNumbers.Unavailable(resets, "The provider does not say when the window starts again.");
                row.Values[runsOut.Id] = InsightNumbers.Unavailable(runsOut, "The provider does not say when the window starts again.");
                return row;
            }

            double left = (resetsUtc.Value - now).TotalMilliseconds;
            row.Values[resets.Id] = InsightNumbers.Compute(resets, (long)left, null);
            double elapsed = length.TotalMilliseconds - left;
            double until = part >= 1 ? 0 : part <= 0 || elapsed <= 0 ? Double.PositiveInfinity : elapsed * (1 - part) / part;
            if (until >= left)
            {
                row.Values[runsOut.Id] = InsightNumbers.Unavailable(runsOut, "At this rate the window starts again before it runs out.");
                return row;
            }

            row.Values[runsOut.Id] = InsightNumbers.Compute(runsOut, (long)until, null);
            row.Values[runsOut.Id].Estimated = true;
            return row;
        }

        // The part of a login is the part of the tokens recorded under it, which is all that can be shared out.
        private async Task ShareAsync(InsightTable table)
        {
            InsightDefinition definition = InsightCatalog.Get(InsightCatalog.AllowanceShare).Definition;
            table.Columns = new List<string> { definition.Id };
            table.Note = "An estimate: the tokens Armada recorded under the login, shared out by organization.";
            if (_Scope.Kind != InsightScopeKindEnum.Tenant)
            {
                table.Note = "Only a tenant administrator sees how a whole login was shared, because it tells what other organizations used.";
                return;
            }

            if (_Reader.Rolled.Count == 0)
            {
                table.Note = InsightsReader.NotRolled;
                return;
            }

            InsightRollupFilter all = new InsightRollupFilter { TenantId = _Reader.Filter.TenantId, FromDay = _Reader.Filter.FromDay, ToDay = _Reader.Filter.ToDay };
            Dictionary<string, long> totals = (await _Database.Insights.SumAsync(all, new[] { InsightMeasures.Tokens }, false, InsightDimensionEnum.Login, _Token).ConfigureAwait(false)).GroupBy(s => s.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Sum(s => s.Amount), StringComparer.Ordinal);
            Dictionary<string, string> names = await _Reader.NamesAsync().ConfigureAwait(false);
            foreach (KeyValuePair<string, long> login in totals.Where(t => t.Key.Length > 0 && (_Reader.Filter.LoginId == null || _Reader.Filter.LoginId == t.Key)).OrderByDescending(t => t.Value).ThenBy(t => t.Key, StringComparer.Ordinal).Take(20))
            {
                InsightRollupFilter one = _Reader.Filter.Copy();
                one.LoginId = login.Key;
                foreach (IGrouping<string, InsightSum> executive in (await _Database.Insights.SumAsync(one, new[] { InsightMeasures.Tokens }, false, InsightDimensionEnum.Executive, _Token).ConfigureAwait(false)).GroupBy(s => s.Key, StringComparer.Ordinal))
                {
                    InsightRow row = new InsightRow { Key = executive.Key, Name = names.GetValueOrDefault(executive.Key), Group = login.Key };
                    row.Values[definition.Id] = InsightNumbers.Compute(definition, executive.Sum(s => s.Amount), login.Value);
                    row.Values[definition.Id].Estimated = true;
                    table.Rows.Add(row);
                }
            }

            _Reader.Cut(table, null);
        }

        private async Task TiersAsync(InsightTable table)
        {
            await _Reader.PartsAsync(table, InsightCatalog.LowerTierSlices).ConfigureAwait(false);
            foreach (InsightRow row in table.Rows)
            {
                string[] parts = row.Key.Split(':');
                row.Group = parts[0];
                row.Key = parts[parts.Length - 1];
            }
        }

        private async Task LineagesAsync(InsightTable table)
        {
            string[] ids = new[] { InsightCatalog.Cost, InsightCatalog.Tokens, InsightCatalog.UnpricedTokens, InsightCatalog.CoordinationShare };
            table.Columns = ids.ToList();
            if (_Reader.Filter.Dimensions().Any(d => d != InsightDimensionEnum.Employee))
            {
                table.Note = "A lineage is not recorded by duty, captain, login or vessel.";
                return;
            }

            table.Note = "An employee filter keeps the lineages that were opened for it.";
            List<LineageSummary> lineages = await _Database.Insights.EnumerateSummariesAsync(_Reader.Filter, InsightDays.StartUtc(_Reader.From, _Reader.Zone), InsightDays.EndUtc(_Reader.To, _Reader.Zone), InsightsQuery.MaxLimit, _Token).ConfigureAwait(false);
            foreach (LineageSummary lineage in lineages)
            {
                InsightRow row = new InsightRow { Key = lineage.LineageId, Group = lineage.RootKind.ToString(), Name = _Reader.Tree.Find(lineage.RootEmployeeId)?.Name, Bucket = InsightDays.Text(InsightDays.Of(lineage.ClosedUtc, _Reader.Zone)) };
                InsightDefinition cost = InsightCatalog.Get(InsightCatalog.Cost).Definition;
                row.Values[InsightCatalog.Cost] = lineage.CostMicros == 0 && lineage.UnpricedTokens > 0 ? InsightNumbers.Unavailable(cost, InsightCatalog.NoPrice) : InsightNumbers.Compute(cost, lineage.CostMicros, null);
                row.Values[InsightCatalog.Cost].Estimated = true;
                row.Values[InsightCatalog.Tokens] = InsightNumbers.Compute(InsightCatalog.Get(InsightCatalog.Tokens).Definition, lineage.Tokens, null);
                row.Values[InsightCatalog.UnpricedTokens] = InsightNumbers.Compute(InsightCatalog.Get(InsightCatalog.UnpricedTokens).Definition, lineage.UnpricedTokens, null);
                row.Values[InsightCatalog.CoordinationShare] = InsightNumbers.Compute(InsightCatalog.Get(InsightCatalog.CoordinationShare).Definition, lineage.CoordinationTokens, lineage.Tokens);
                table.Rows.Add(row);
            }

            _Reader.Cut(table, InsightCatalog.Cost);
        }

        #endregion
    }
}
