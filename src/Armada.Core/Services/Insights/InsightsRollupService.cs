namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Pricing;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Writes the Insights tables (AG-9.2): employee_daily_rollups, org_daily_rollups and lineage_summaries. A day is always
    /// written whole in one transaction, so a pass can be repeated and gives the same rows. Days are those of the tenant's
    /// time zone. A day keeps the chain of managers it was first rolled up with, so a later reorganization does not move
    /// last week's numbers.
    /// </summary>
    public sealed class InsightsRollupService
    {
        /// <summary>
        /// Days before today that are rolled up again once a day, because their work can still settle: a slice tiers up, a trial
        /// ends, a release takes a change along.
        /// </summary>
        public const int SettlingDays = 14;

        /// <summary>
        /// The most days a first pass goes back when the server keeps missions and events for ever.
        /// </summary>
        public const int MaxBackfillDays = 90;

        private const int _SummariesPerRead = 200;
        private readonly string _Header = "[InsightsRollupService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly LineageRetrospectiveService _Retrospectives;
        private readonly Func<DateTime> _UtcNow;
        private readonly SemaphoreSlim _Pass = new SemaphoreSlim(1, 1);
        private long _LastPassTicks = 0;
        private long _LastPassMs = 0;

        /// <summary>
        /// Prices of models, for the API-equivalent cost. Null prices nothing, and the tokens are then listed as unpriced.
        /// </summary>
        public Func<IUsageCostEstimator?> Pricing { get; set; } = () => null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="retrospectives">Retrospectives, whose counts the lineage summaries use.</param>
        /// <param name="utcNow">Clock; the system clock when null.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public InsightsRollupService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, LineageRetrospectiveService retrospectives, Func<DateTime>? utcNow = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Retrospectives = retrospectives ?? throw new ArgumentNullException(nameof(retrospectives));
            _UtcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <summary>
        /// Roll up every active tenant, one after the other. A tenant that fails is logged and does not stop the others.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Days written.</returns>
        public async Task<int> RunAsync(CancellationToken token = default)
        {
            Stopwatch clock = Stopwatch.StartNew();
            int written = 0;
            foreach (TenantMetadata tenant in await _Database.Tenants.EnumerateByStateAsync(TenantStateEnum.Active, token).ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    written += await RunTenantAsync(tenant, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + "rollup of tenant " + tenant.Id + " failed: " + ex.Message);
                }
            }

            Interlocked.Exchange(ref _LastPassMs, clock.ElapsedMilliseconds);
            Interlocked.Exchange(ref _LastPassTicks, _UtcNow().Ticks);
            try
            {
                foreach (InsightsRollupTable table in (await ReadStatusAsync(null, token).ConfigureAwait(false)).Tables) InsightsTelemetry.Behind(table.Table, table.LagSeconds);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "could not read how far the rollups are behind: " + ex.Message);
            }

            return written;
        }

        /// <summary>
        /// Roll up one tenant: the days that are missing, today, yesterday while it settles, and the days whose findings were
        /// answered since. Once a day the last <see cref="SettlingDays"/> days are rolled up again.
        /// </summary>
        /// <param name="tenant">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Days written.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenant is null.</exception>
        public async Task<int> RunTenantAsync(TenantMetadata tenant, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(tenant);
            await _Pass.WaitAsync(token).ConfigureAwait(false);
            try
            {
                DateTime now = _UtcNow();
                TimeZoneInfo zone = InsightDays.OrUtc(tenant.TimeZone);
                string name = InsightDays.NameOf(zone);
                DateOnly today = InsightDays.Of(now, zone);
                DateOnly first = await FirstDayAsync(tenant, zone, now, token).ConfigureAwait(false);
                await SummarizeAsync(tenant.Id, InsightDays.StartUtc(first, zone), token).ConfigureAwait(false);

                List<RolledDay> rolled = await _Database.Insights.EnumerateRolledDaysAsync(tenant.Id, InsightDays.Text(first), InsightDays.Text(today), token).ConfigureAwait(false);
                Dictionary<DateOnly, RolledDay> known = rolled.Where(d => d.TimeZone == name).ToDictionary(d => InsightDays.Read(d.Day));
                SortedSet<DateOnly> days = new SortedSet<DateOnly>(InsightDays.Range(first, today).Where(d => !known.ContainsKey(d))) { today };
                days.UnionWith(await PartlyCountedAsync(tenant, zone, now, token).ConfigureAwait(false));
                if (!known.ContainsKey(today)) days.UnionWith(InsightDays.Range(Later(first, today.AddDays(-SettlingDays)), today));
                if (rolled.Count > 0)
                {
                    foreach (DateTime created in await _Database.Insights.EnumerateChangedFindingsAsync(tenant.Id, rolled.Max(d => d.RolledUtc), InsightDays.StartUtc(first, zone), token).ConfigureAwait(false))
                        days.Add(InsightDays.Of(created, zone));
                }

                return await RollAsync(tenant.Id, days, zone, token).ConfigureAwait(false);
            }
            finally
            {
                _Pass.Release();
            }
        }

        /// <summary>
        /// Roll up a range of days again.
        /// </summary>
        /// <param name="tenant">Tenant.</param>
        /// <param name="from">First day, in the tenant's time zone.</param>
        /// <param name="to">Last day.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Days written.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenant is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the range is empty, in the future, or older than the rows it is counted from.</exception>
        public async Task<int> RollRangeAsync(TenantMetadata tenant, DateOnly from, DateOnly to, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(tenant);
            DateTime now = _UtcNow();
            TimeZoneInfo zone = InsightDays.OrUtc(tenant.TimeZone);
            DateOnly today = InsightDays.Of(now, zone);
            DateOnly first = await FirstDayAsync(tenant, zone, now, token).ConfigureAwait(false);
            if (from > to) throw new ArgumentException("The range ends before it begins.", nameof(from));
            if (to > today) throw new ArgumentException("The range ends after today, " + InsightDays.Text(today) + " in " + InsightDays.NameOf(zone) + ".", nameof(to));
            if (from < first) throw new ArgumentException("Days before " + InsightDays.Text(first) + " cannot be rolled up again, because the rows they were counted from are deleted or were never written. Their rollups stay as they are.", nameof(from));
            await _Pass.WaitAsync(token).ConfigureAwait(false);
            try
            {
                await SummarizeAsync(tenant.Id, InsightDays.StartUtc(from, zone), token).ConfigureAwait(false);
                return await RollAsync(tenant.Id, InsightDays.Range(from, to), zone, token).ConfigureAwait(false);
            }
            finally
            {
                _Pass.Release();
            }
        }

        /// <summary>
        /// How far the tables are behind.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for the whole server.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The state.</returns>
        public async Task<InsightsRollupStatus> ReadStatusAsync(string? tenantId, CancellationToken token = default)
        {
            DateTime now = _UtcNow();
            long ticks = Interlocked.Read(ref _LastPassTicks);
            InsightsRollupStatus status = new InsightsRollupStatus { LastPassUtc = ticks == 0 ? null : new DateTime(ticks, DateTimeKind.Utc), LastPassMs = ticks == 0 ? null : Interlocked.Read(ref _LastPassMs) };
            foreach (string table in new[] { EmployeeDailyRollupsSchema.Table, OrgDailyRollupsSchema.Table })
            {
                DateTime? latest = await _Database.Insights.ReadLatestRollupAsync(table, tenantId, token).ConfigureAwait(false);
                status.Tables.Add(new InsightsRollupTable { Table = table, RolledUtc = latest, LagSeconds = latest.HasValue ? Math.Max(0, (now - latest.Value).TotalSeconds) : null });
            }

            DateTime? oldest = await _Database.Insights.ReadOldestUnsummarizedAsync(now.AddDays(-SettlingDays), token).ConfigureAwait(false);
            status.Tables.Add(new InsightsRollupTable
            {
                Table = LineageSummariesSchema.Table, RolledUtc = await _Database.Insights.ReadLatestRollupAsync(LineageSummariesSchema.Table, tenantId, token).ConfigureAwait(false), LagSeconds = oldest.HasValue ? Math.Max(0, (now - oldest.Value).TotalSeconds) : 0
            });
            InsightsRollupTable? behind = status.Tables.FirstOrDefault(t => t.LagSeconds == null || t.LagSeconds > InsightsRollupStatus.LagLimitSeconds);
            status.Healthy = behind == null;
            if (behind != null)
            {
                status.Problem = behind.LagSeconds == null ? behind.Table + " was never written. The first pass runs a minute after the Admiral starts."
                    : behind.Table + " is " + ((long)(behind.LagSeconds.Value / 60)).ToString(CultureInfo.InvariantCulture) + " minutes behind. Look for InsightsRollupService in the Admiral's log.";
            }

            return status;
        }

        /// <summary>
        /// The first day whose rows are all still there.
        /// </summary>
        internal async Task<DateOnly> FirstDayAsync(TenantMetadata tenant, TimeZoneInfo zone, DateTime now, CancellationToken token)
        {
            TenantEntitlements? entitlements = await _Database.Tenants.ReadEntitlementsAsync(tenant.Id, token).ConfigureAwait(false);
            int kept = TenantRetentionPass.EffectiveDays(_Settings.DataRetentionDays, entitlements?.RetentionDays);
            kept = kept <= 0 ? MaxBackfillDays : Math.Min(kept, MaxBackfillDays);
            DateOnly today = InsightDays.Of(now, zone);
            DateOnly first = Later(today.AddDays(1 - kept), InsightDays.Of(tenant.CreatedUtc, zone));
            return first > today ? today : first;
        }

        // Days last counted before they were over, such as the day the Admiral stopped on. Counting one again needs its rows,
        // so a day behind the retention of the tenant stays as it is, however far the first pass reaches back.
        private async Task<List<DateOnly>> PartlyCountedAsync(TenantMetadata tenant, TimeZoneInfo zone, DateTime now, CancellationToken token)
        {
            TenantEntitlements? entitlements = await _Database.Tenants.ReadEntitlementsAsync(tenant.Id, token).ConfigureAwait(false);
            int kept = TenantRetentionPass.EffectiveDays(_Settings.DataRetentionDays, entitlements?.RetentionDays);
            DateOnly today = InsightDays.Of(now, zone);
            DateOnly from = InsightDays.Of(tenant.CreatedUtc, zone);
            if (kept > 0) from = Later(from, today.AddDays(1 - kept));
            string name = InsightDays.NameOf(zone);
            List<RolledDay> rolled = await _Database.Insights.EnumerateRolledDaysAsync(tenant.Id, InsightDays.Text(from), InsightDays.Text(today.AddDays(-1)), token).ConfigureAwait(false);
            return rolled.Where(d => d.TimeZone == name && d.RolledUtc < InsightDays.EndUtc(InsightDays.Read(d.Day), zone).AddHours(2)).Select(d => InsightDays.Read(d.Day)).ToList();
        }

        private static DateOnly Later(DateOnly a, DateOnly b)
        {
            return a > b ? a : b;
        }

        private async Task<int> RollAsync(string tenantId, IEnumerable<DateOnly> days, TimeZoneInfo zone, CancellationToken token)
        {
            OrganizationTree tree = new OrganizationTree(await _Database.Insights.EnumeratePlacesAsync(tenantId, token).ConfigureAwait(false));
            DateOnly today = InsightDays.Of(_UtcNow(), zone);
            int written = 0;
            Stopwatch clock = Stopwatch.StartNew();
            foreach (DateOnly day in days)
            {
                token.ThrowIfCancellationRequested();
                string text = InsightDays.Text(day);
                Dictionary<string, string> chains = day == today ? new Dictionary<string, string>(StringComparer.Ordinal) : await _Database.Insights.ReadChainsAsync(tenantId, text, token).ConfigureAwait(false);
                DayRollup rollup = new DayRollup(tree, chains);
                DateTime from = InsightDays.StartUtc(day, zone);
                DateTime to = InsightDays.EndUtc(day, zone);
                bool priced = await PriceAsync(await _Database.Insights.CollectUsageAsync(tenantId, from, to, token).ConfigureAwait(false), (usage, cost) => rollup.AddUsage(usage, cost), token).ConfigureAwait(false);
                DateTime rolledUtc = _UtcNow();
                if (!priced && day != today)
                {
                    // The prices are not loaded. An old day keeps the cost it was counted with; a recent one is counted without
                    // it and stamped as partly counted, so the next pass counts it again.
                    bool recent = day >= today.AddDays(-SettlingDays);
                    if (!recent && (await _Database.Insights.EnumerateRolledDaysAsync(tenantId, text, text, token).ConfigureAwait(false)).Count > 0) continue;
                    if (recent) rolledUtc = to;
                }

                foreach (RollupSource source in RollupSources.All(_Database.Insights.Sqlite))
                    rollup.Add(await _Database.Insights.CollectAsync(tenantId, source, from, to, Math.Max(1, _Settings.JudgeReworkRounds), token).ConfigureAwait(false));
                await _Database.Insights.ReplaceDayAsync(tenantId, text, InsightDays.NameOf(zone), rolledUtc, rollup.Employees(), rollup.Organizations(), token).ConfigureAwait(false);
                written++;
            }

            if (written > 0)
            {
                // Both daily tables are written by the same transactions.
                InsightsTelemetry.Rolled(EmployeeDailyRollupsSchema.Table, clock.Elapsed);
                InsightsTelemetry.Rolled(OrgDailyRollupsSchema.Table, clock.Elapsed);
            }

            return written;
        }

        // False when the prices are not loaded and at least one record needs them.
        private async Task<bool> PriceAsync(List<InsightUsageRow> rows, Action<InsightUsageRow, decimal?> priced, CancellationToken token)
        {
            IUsageCostEstimator? pricing = Pricing();
            if (pricing != null && rows.Count > 0) await pricing.PrepareAsync(rows.Select(r => r.Usage).ToList(), token).ConfigureAwait(false);
            bool loaded = true;
            foreach (InsightUsageRow row in rows)
            {
                TokenUsageRecord usage = row.Usage;
                decimal? reported = usage.ReportedCost >= 0 && String.Equals(usage.CostCurrency, "USD", StringComparison.Ordinal) ? (decimal)usage.ReportedCost.Value : null;
                RecordCostEstimate? estimate = reported.HasValue ? null : pricing?.Estimate(usage);
                if (pricing?.Enabled == true && estimate?.UnpricedReason == "CatalogUnavailable") loaded = false;
                priced(row, reported ?? estimate?.DisplayedCost);
            }

            return loaded;
        }

        private async Task SummarizeAsync(string tenantId, DateTime closedSinceUtc, CancellationToken token)
        {
            Stopwatch clock = Stopwatch.StartNew();
            int written = 0;
            while (true)
            {
                List<string> ids = await _Database.Insights.EnumerateLineagesToSummarizeAsync(tenantId, closedSinceUtc, _SummariesPerRead, token).ConfigureAwait(false);
                foreach (string id in ids)
                {
                    Lineage? lineage = await _Database.Lineages.ReadAsync(id, token).ConfigureAwait(false);
                    if (lineage == null || lineage.State != LineageStateEnum.Closed) continue;
                    await _Database.Insights.SaveSummaryAsync(await SummarizeAsync(lineage, token).ConfigureAwait(false), token).ConfigureAwait(false);
                    written++;
                }

                if (ids.Count < _SummariesPerRead) break;
            }

            if (written > 0) InsightsTelemetry.Rolled(LineageSummariesSchema.Table, clock.Elapsed);
        }

        /// <summary>
        /// Count what a lineage took. An open lineage is counted up to now.
        /// </summary>
        /// <param name="lineage">Lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The summary, not saved.</returns>
        /// <exception cref="ArgumentNullException">Thrown when lineage is null.</exception>
        public async Task<LineageSummary> SummarizeAsync(Lineage lineage, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(lineage);
            LineageRetrospective counted = await _Retrospectives.ReadAsync(lineage, token).ConfigureAwait(false);
            LineageSummary summary = new LineageSummary
            {
                TenantId = lineage.TenantId ?? Constants.DefaultTenantId,
                LineageId = lineage.Id,
                RootLineageId = lineage.RootLineageId,
                IsRoot = lineage.Id == lineage.RootLineageId,
                RootKind = lineage.RootKind,
                RootEmployeeId = lineage.RootEmployeeId,
                HighestHop = lineage.HighestHop,
                GreatestDepth = lineage.GreatestDepth,
                Turns = counted.Turns,
                Missions = counted.Missions,
                MissionsFailed = counted.MissionsFailed,
                ReworkRounds = counted.ReworkRounds,
                Findings = counted.Findings.Total,
                GuardTrips = counted.GuardTrips,
                HumanActs = counted.AttentionActs,
                Tokens = counted.Tokens,
                OpenedUtc = lineage.CreatedUtc,
                ClosedUtc = lineage.ClosedUtc ?? _UtcNow(),
                RolledUtc = _UtcNow()
            };
            if (lineage.RootEmployeeId != null)
            {
                Employee? root = await new OrganizationTreeService(_Database).ReadRootAsync(summary.TenantId, lineage.RootEmployeeId, token).ConfigureAwait(false);
                summary.ExecutiveId = root?.Id ?? lineage.RootEmployeeId;
            }

            await _Database.Insights.CountLineageAsync(summary, token).ConfigureAwait(false);
            decimal cost = 0;
            await PriceAsync(await _Database.Insights.CollectLineageUsageAsync(lineage.Id, summary.IsRoot, token).ConfigureAwait(false), (row, price) =>
            {
                if (row.Coordination) summary.CoordinationTokens += row.Usage.TotalTokens;
                if (price == null) summary.UnpricedTokens += row.Usage.TotalTokens;
                else cost += price.Value;
            }, token).ConfigureAwait(false);
            summary.CostMicros = (long)Math.Round(cost * 1000000m);
            if (lineage.ClosedByUserId != null) summary.Outcome = LineageOutcomeEnum.Stopped;
            else if (summary.Landed > 0) summary.Outcome = LineageOutcomeEnum.Landed;
            else if (summary.Missions == 0) summary.Outcome = LineageOutcomeEnum.Talked;
            else summary.Outcome = summary.MissionsFailed >= summary.Missions ? LineageOutcomeEnum.Failed : LineageOutcomeEnum.Finished;
            return summary;
        }
    }
}
