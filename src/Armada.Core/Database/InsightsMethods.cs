namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Insights;

    /// <summary>
    /// Insights rows on both providers.
    /// </summary>
    internal sealed class InsightsMethods : IInsightsMethods
    {
        internal const string DayFormat = "yyyy-MM-dd";

        // The most rows one read returns. A range of a year over every employee stays far below it.
        private const int _MaxRows = 200000;
        private const int _InsertBatch = 50;
        private const string _KeyColumns = "executive_id, employee_id, duty, captain_id, login_id, vessel_id, revision_id";
        private static readonly string[] _SummaryCounts = new[]
        {
            "employees", "highest_hop", "greatest_depth", "turns", "missions", "missions_failed", "rework_rounds", "findings", "guard_trips", "human_acts", "acts_beyond_release", "landed", "tokens", "coordination_tokens", "cost_micros", "unpriced_tokens"
        };

        private static readonly string _SummaryColumns = "id, tenant_id, lineage_id, root_lineage_id, is_root, root_kind, executive_id, root_employee_id, outcome, " + String.Join(", ", _SummaryCounts) + ", opened_utc, closed_utc, rolled_utc";
        private readonly BlackBoxSqlDialect _Sql;

        public bool Sqlite => _Sql.Provider == "Sqlite";

        internal InsightsMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        #region Rollup

        public Task<List<OrganizationPlace>> EnumeratePlacesAsync(string tenantId, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT id, name, parent_employee_id, has_office, status, runtime_kind FROM employees WHERE tenant_id = @tenant ORDER BY id" + _Sql.Page(0, _MaxRows) + ";", cmd => _Sql.Add(cmd, "@tenant", tenantId), reader => new OrganizationPlace
            {
                Id = Text(reader, "id"),
                Name = Text(reader, "name"),
                ManagerId = BlackBoxSqlDialect.ReadString(reader["parent_employee_id"]),
                HasOffice = BlackBoxSqlDialect.ReadBool(reader["has_office"], false),
                Retired = Text(reader, "status") == EmployeeStatusEnum.Retired.ToString(),
                Remote = Text(reader, "runtime_kind") == EmployeeRuntimeKindEnum.Remote.ToString()
            }, token);
        }

        public Task<List<RollupRow>> CollectAsync(string tenantId, RollupSource source, DateTime fromUtc, DateTime toUtc, int reworkLimit, CancellationToken token = default)
        {
            return _Sql.QueryAsync(source.ToSql(), cmd =>
            {
                Window(cmd, tenantId, fromUtc, toUtc);
                if (source.ToSql().Contains("@limit", StringComparison.Ordinal)) _Sql.Add(cmd, "@limit", reworkLimit);
            }, reader =>
            {
                RollupRow row = ReadKey(reader);
                row.Measure = source.Measure;
                row.Breakdown = Text(reader, "breakdown");
                row.Amount = BlackBoxSqlDialect.ReadLong(reader["amount"], 0);
                return row;
            }, token);
        }

        public Task<List<InsightUsageRow>> CollectUsageAsync(string tenantId, DateTime fromUtc, DateTime toUtc, CancellationToken token = default)
        {
            return UsageAsync("tenant_id = @tenant AND created_utc >= @from AND created_utc < @to", cmd => Window(cmd, tenantId, fromUtc, toUtc), token);
        }

        public Task<List<InsightUsageRow>> CollectLineageUsageAsync(string lineageId, bool wholeRoot, CancellationToken token = default)
        {
            return UsageAsync("lineage_id IN " + Reach(wholeRoot), cmd => _Sql.Add(cmd, "@lineage", lineageId), token);
        }

        public async Task<Dictionary<string, string>> ReadChainsAsync(string tenantId, string day, CancellationToken token = default)
        {
            List<RollupRow> rows = await _Sql.QueryAsync("SELECT employee_id, MAX(manager_chain) AS chain FROM employee_daily_rollups WHERE tenant_id = @tenant AND day = @day AND manager_chain <> '' GROUP BY employee_id ORDER BY employee_id;", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@day", day);
            }, reader => new RollupRow { EmployeeId = Text(reader, "employee_id"), ManagerChain = Text(reader, "chain") }, token).ConfigureAwait(false);
            return rows.ToDictionary(r => r.EmployeeId, r => r.ManagerChain, StringComparer.Ordinal);
        }

        public Task ReplaceDayAsync(string tenantId, string day, string timeZone, DateTime rolledUtc, List<RollupRow> employees, List<RollupRow> organizations, CancellationToken token = default)
        {
            return _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                foreach (string table in new[] { EmployeeDailyRollupsSchema.Table, OrgDailyRollupsSchema.Table })
                {
                    await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + table + " WHERE tenant_id = @tenant AND day = @day;", cmd =>
                    {
                        _Sql.Add(cmd, "@tenant", tenantId);
                        _Sql.Add(cmd, "@day", day);
                    }, token).ConfigureAwait(false);
                }

                await InsertAsync(conn, tx, EmployeeDailyRollupsSchema.Table, tenantId, day, timeZone, rolledUtc, employees, true, token).ConfigureAwait(false);
                await InsertAsync(conn, tx, OrgDailyRollupsSchema.Table, tenantId, day, timeZone, rolledUtc, organizations, false, token).ConfigureAwait(false);
            }, token);
        }

        public Task<List<RolledDay>> EnumerateRolledDaysAsync(string tenantId, string fromDay, string toDay, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT day, time_zone, rolled_utc FROM org_daily_rollups WHERE tenant_id = @tenant AND measure = @measure AND day >= @from_day AND day <= @to_day ORDER BY day, id" + _Sql.Page(0, _MaxRows) + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@measure", InsightMeasures.DayRolled);
                _Sql.Add(cmd, "@from_day", fromDay);
                _Sql.Add(cmd, "@to_day", toDay);
            }, reader => new RolledDay { Day = Text(reader, "day"), TimeZone = Text(reader, "time_zone"), RolledUtc = _Sql.ReadDate(reader["rolled_utc"]) ?? DateTime.MinValue }, token);
        }

        public Task<List<DateTime>> EnumerateChangedFindingsAsync(string tenantId, DateTime sinceUtc, DateTime createdAfterUtc, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT created_utc FROM findings WHERE tenant_id = @tenant AND last_update_utc >= @since AND created_utc >= @after ORDER BY created_utc, id" + _Sql.Page(0, _MaxRows) + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
                _Sql.AddDate(cmd, "@after", createdAfterUtc);
            }, reader => _Sql.ReadDate(reader["created_utc"]) ?? createdAfterUtc, token);
        }

        public async Task<DateTime?> ReadLatestRollupAsync(string table, string? tenantId, CancellationToken token = default)
        {
            if (table != EmployeeDailyRollupsSchema.Table && table != OrgDailyRollupsSchema.Table && table != LineageSummariesSchema.Table) throw new ArgumentException("Not a rollup table: " + table, nameof(table));
            List<DateTime?> latest = await _Sql.QueryAsync("SELECT MAX(rolled_utc) AS latest FROM " + table + (tenantId == null ? "" : " WHERE tenant_id = @tenant") + ";", cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant", tenantId);
            }, reader => _Sql.ReadDate(reader["latest"]), token).ConfigureAwait(false);
            return latest.FirstOrDefault();
        }

        #endregion

        #region Reads

        public Task<List<InsightSum>> SumAsync(InsightRollupFilter filter, IReadOnlyList<string> measures, bool byDay, InsightDimensionEnum? by, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(filter);
            return SumAsync(filter, measures, byDay, by == null ? null : ColumnOf(by.Value), filter.OrganizationsOnly && (by == null || by == InsightDimensionEnum.Executive), token);
        }

        public Task<List<InsightSum>> SumByChainAsync(InsightRollupFilter filter, IReadOnlyList<string> measures, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(filter);
            return SumAsync(filter, measures, false, "manager_chain", false, token);
        }

        public Task<List<InsightDurations>> MeasureAsync(DurationSource source, InsightRollupFilter filter, DateTime fromUtc, DateTime toUtc, bool split, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(filter);
            string key = split && source.Split != null ? source.Split : "''";
            string rows = "SELECT " + key + " AS item, " + source.Milliseconds + " AS ms FROM " + source.Rows.From + WhereRows(source.Rows, filter);
            string ranked = "SELECT item, ms, ROW_NUMBER() OVER (PARTITION BY item ORDER BY ms) AS place, COUNT(*) OVER (PARTITION BY item) AS total FROM (" + rows + ") AS measured";
            return _Sql.QueryAsync("SELECT item, MAX(total) AS total, MIN(CASE WHEN place * 2 >= total THEN ms END) AS median, MIN(CASE WHEN place * 10 >= total * 9 THEN ms END) AS high FROM (" + ranked + ") AS ranked GROUP BY item ORDER BY item;",
                cmd => BindRows(cmd, filter, fromUtc, toUtc), reader => new InsightDurations
                {
                    Key = Text(reader, "item"),
                    Count = BlackBoxSqlDialect.ReadLong(reader["total"], 0),
                    MedianMs = BlackBoxSqlDialect.ReadLong(reader["median"], 0),
                    P90Ms = BlackBoxSqlDialect.ReadLong(reader["high"], 0)
                }, token);
        }

        public Task<List<InsightSum>> EnumerateActMinutesAsync(DurationSource source, InsightRollupFilter filter, DateTime fromUtc, DateTime toUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(source);
            ArgumentNullException.ThrowIfNull(filter);
            // The first sixteen characters of a stored time are its minute on both providers.
            string minute = "SUBSTR(CAST(" + source.Rows.Time + " AS TEXT), 1, 16)";
            return _Sql.QueryAsync("SELECT " + minute + " AS minute, COUNT(*) AS acts FROM " + source.Rows.From + WhereRows(source.Rows, filter) + " GROUP BY " + minute + " ORDER BY " + minute + _Sql.Page(0, _MaxRows) + ";",
                cmd => BindRows(cmd, filter, fromUtc, toUtc), reader => new InsightSum { Key = Text(reader, "minute").Replace('T', ' '), Amount = BlackBoxSqlDialect.ReadLong(reader["acts"], 0) }, token);
        }

        public Task<List<InsightItem>> EnumerateReleasesAsync(InsightRollupFilter filter, DateTime fromUtc, DateTime toUtc, int limit, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(filter);
            RollupSource rows = new RollupSource("", "release_runs x LEFT JOIN vessels v ON v.id = x.vessel_id", "x.completed_utc") { Executive = null, Vessel = "x.vessel_id", Where = "x.dry_run = 0 AND x.state IN ('Completed','Failed','Cancelled')" };
            return _Sql.QueryAsync("SELECT x.release_id AS id, v.name AS name, COALESCE(x.approved_version, x.proposed_version) AS version, x.state AS item, x.completed_utc AS at_utc FROM " + rows.From + WhereRows(rows, filter) + " ORDER BY x.completed_utc DESC, x.release_id DESC" + _Sql.Page(0, limit) + ";",
                cmd => BindRows(cmd, filter, fromUtc, toUtc), reader => new InsightItem { Id = Text(reader, "id"), Name = (Text(reader, "name") + " " + Text(reader, "version")).Trim(), Group = Text(reader, "item"), AtUtc = _Sql.ReadDate(reader["at_utc"]) ?? fromUtc }, token);
        }

        public Task<List<InsightItem>> EnumerateRetunesAsync(InsightRollupFilter filter, DateTime fromUtc, DateTime toUtc, int limit, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(filter);
            RollupSource rows = new RollupSource("", "employee_revisions x LEFT JOIN employees e ON e.id = x.employee_id", "x.created_utc") { Executive = null, Revision = "x.id", Where = "x.revision_number > 1 AND x.state <> 'Draft'" };
            return _Sql.QueryAsync("SELECT x.id AS id, x.employee_id AS item, e.name AS name, x.revision_number AS number, x.created_utc AS at_utc FROM " + rows.From + WhereRows(rows, filter) + " ORDER BY x.created_utc DESC, x.id DESC" + _Sql.Page(0, limit) + ";",
                cmd => BindRows(cmd, filter, fromUtc, toUtc), reader => new InsightItem { Id = Text(reader, "id"), Name = Text(reader, "name") + " r" + Text(reader, "number"), Group = Text(reader, "item"), AtUtc = _Sql.ReadDate(reader["at_utc"]) ?? fromUtc }, token);
        }

        public async Task<EnumerationResult<LineageTimelineEntry>> EnumerateTimelineAsync(string lineageId, bool wholeRoot, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            string reach = Reach(wholeRoot);
            string union = String.Join(" UNION ALL ", new[]
            {
                Entry("Turn", "x.kind", "x.state", "x.hop", "x.depth", "COALESCE(x.started_utc, x.created_utc)", "x.ended_utc", "turns", reach),
                Entry("Mission", "x.title", "x.status", "x.hop", "x.lineage_depth", "COALESCE(x.started_utc, x.created_utc)", "x.completed_utc", "missions", reach),
                Entry("Finding", "x.severity", "x.state", "NULL", "NULL", "x.created_utc", "x.closed_utc", "findings", reach, "x.author_employee_id"),
                Entry("Escalation", "x.level", "x.state", "NULL", "NULL", "x.created_utc", "x.answered_utc", "escalations", reach),
                Entry("Guard", "x.guard", "x.action", "NULL", "NULL", "x.created_utc", "x.created_utc", "guard_events", reach),
                Entry("HumanAct", "x.item_kind", "x.act", "NULL", "NULL", "x.created_utc", "x.created_utc", "attention_events", reach)
            });
            Action<DbCommand> bind = cmd => _Sql.Add(cmd, "@lineage", lineageId);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM (" + union + ") AS entries;", bind, token).ConfigureAwait(false);
            List<LineageTimelineEntry> rows = await _Sql.QueryAsync("SELECT entries.*, e.name AS employee_name FROM (" + union + ") AS entries LEFT JOIN employees e ON e.id = entries.employee_id ORDER BY entries.start_utc, entries.kind, entries.id" + _Sql.Page(query.Offset, query.Limit) + ";", bind, reader => new LineageTimelineEntry
            {
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], LineageTimelineKindEnum.Mission),
                Id = Text(reader, "id"),
                LineageId = Text(reader, "lineage_id"),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                EmployeeName = BlackBoxSqlDialect.ReadString(reader["employee_name"]),
                Label = Text(reader, "label"),
                State = Text(reader, "state"),
                Hop = BlackBoxSqlDialect.ReadNullableInt(reader["hop"]),
                Depth = BlackBoxSqlDialect.ReadNullableInt(reader["depth"]),
                StartUtc = _Sql.ReadDate(reader["start_utc"]) ?? DateTime.UtcNow,
                EndUtc = _Sql.ReadDate(reader["end_utc"])
            }, token).ConfigureAwait(false);
            return EnumerationResult<LineageTimelineEntry>.Create(query, rows, total);
        }

        #endregion

        #region Lineages

        public Task<List<string>> EnumerateLineagesToSummarizeAsync(string tenantId, DateTime closedSinceUtc, int limit, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT l.id FROM lineages l LEFT JOIN lineage_summaries s ON s.lineage_id = l.id WHERE l.tenant_id = @tenant AND l.state = 'Closed' AND l.closed_utc >= @since AND (s.id IS NULL OR s.closed_utc <> l.closed_utc) ORDER BY l.closed_utc, l.id" + _Sql.Page(0, limit) + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.AddDate(cmd, "@since", closedSinceUtc);
            }, reader => Text(reader, "id"), token);
        }

        public async Task<DateTime?> ReadOldestUnsummarizedAsync(DateTime closedSinceUtc, CancellationToken token = default)
        {
            return (await _Sql.QueryAsync("SELECT MIN(l.closed_utc) AS oldest FROM lineages l LEFT JOIN lineage_summaries s ON s.lineage_id = l.id WHERE l.state = 'Closed' AND l.tenant_id IS NOT NULL AND l.closed_utc >= @since AND (s.id IS NULL OR s.closed_utc <> l.closed_utc);",
                cmd => _Sql.AddDate(cmd, "@since", closedSinceUtc), reader => _Sql.ReadDate(reader["oldest"]), token).ConfigureAwait(false)).FirstOrDefault();
        }

        public async Task CountLineageAsync(LineageSummary summary, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(summary);
            string reach = Reach(summary.IsRoot);
            Action<DbCommand> bind = cmd => _Sql.Add(cmd, "@lineage", summary.LineageId);
            summary.ActsBeyondRelease = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM attention_events WHERE counts_as_attention = 1 AND NOT (item_kind = 'ReleaseApproval' AND act_class = 'Answer') AND lineage_id IN " + reach + ";", bind, token).ConfigureAwait(false);
            summary.Landed = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + RollupSources.LandedChange + " WHERE f.lineage_id IN " + reach + " AND " + String.Format(CultureInfo.InvariantCulture, RollupSources.LandedWhere, _Sql.False) + ";", bind, token).ConfigureAwait(false);
            // An executive that only answered took part too, and has no mission here.
            summary.Employees = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM (SELECT employee_id FROM missions WHERE employee_id IS NOT NULL AND lineage_id IN " + reach
                + " UNION SELECT employee_id FROM turns WHERE employee_id IS NOT NULL AND lineage_id IN " + reach + ") AS took_part;", bind, token).ConfigureAwait(false);
            if (!summary.IsRoot) return;
            summary.HighestHop = await _Sql.ScalarLongAsync("SELECT MAX(highest_hop) FROM lineages WHERE root_lineage_id = @lineage;", bind, token).ConfigureAwait(false);
            summary.GreatestDepth = await _Sql.ScalarLongAsync("SELECT MAX(greatest_depth) FROM lineages WHERE root_lineage_id = @lineage;", bind, token).ConfigureAwait(false);
        }

        public Task<long> CountRemoteTasksAsync(string tenantId, DateTime fromUtc, DateTime toUtc, CancellationToken token = default)
        {
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM agent_tasks x WHERE x.tenant_id = @tenant AND x.created_utc >= @from AND x.created_utc < @to AND " + RollupSources.RemoteTask + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.AddDate(cmd, "@from", fromUtc);
                _Sql.AddDate(cmd, "@to", toUtc);
            }, token);
        }

        public Task SaveSummaryAsync(LineageSummary summary, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(summary);
            string[] columns = _SummaryColumns.Split(", ");
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO lineage_summaries (" + _SummaryColumns + ") VALUES (" + String.Join(", ", columns.Select(c => "@" + c)) + ") ON CONFLICT (lineage_id) DO UPDATE SET "
                + String.Join(", ", columns.Skip(3).Select(c => c + " = excluded." + c)) + ";", cmd => Bind(cmd, summary), token), token);
        }

        public async Task<LineageSummary?> ReadSummaryAsync(string tenantId, string lineageId, CancellationToken token = default)
        {
            return (await _Sql.QueryAsync("SELECT * FROM lineage_summaries WHERE tenant_id = @tenant AND lineage_id = @lineage;", cmd =>
            {
                _Sql.Add(cmd, "@tenant", tenantId);
                _Sql.Add(cmd, "@lineage", lineageId);
            }, SummaryFromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        public Task<List<LineageSummary>> EnumerateSummariesAsync(InsightRollupFilter filter, DateTime fromUtc, DateTime toUtc, int limit, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(filter);
            RollupSource rows = new RollupSource("", "lineage_summaries x", "x.closed_utc") { Employee = "x.root_employee_id", Where = "x.is_root = 1" };
            return _Sql.QueryAsync("SELECT x.* FROM lineage_summaries x" + WhereRows(rows, filter) + " ORDER BY x.cost_micros DESC, x.tokens DESC, x.id" + _Sql.Page(0, limit) + ";", cmd => BindRows(cmd, filter, fromUtc, toUtc), SummaryFromReader, token);
        }

        public async Task<int> DeleteBeforeAsync(string? tenantId, DateTime beforeUtc, CancellationToken token = default)
        {
            int deleted = 0;
            string tenant = tenantId == null ? "" : " AND tenant_id = @tenant";
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                foreach (string table in new[] { EmployeeDailyRollupsSchema.Table, OrgDailyRollupsSchema.Table, LineageSummariesSchema.Table })
                {
                    bool summaries = table == LineageSummariesSchema.Table;
                    deleted += await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + table + " WHERE " + (summaries ? "closed_utc < @before" : "day < @day") + tenant + ";", cmd =>
                    {
                        if (summaries) _Sql.AddDate(cmd, "@before", beforeUtc);
                        else _Sql.Add(cmd, "@day", beforeUtc.ToString(DayFormat, CultureInfo.InvariantCulture));
                        if (tenantId != null) _Sql.Add(cmd, "@tenant", tenantId);
                    }, token).ConfigureAwait(false);
                }
            }, token).ConfigureAwait(false);
            return deleted;
        }

        #endregion

        #region Private-Methods

        private Task<List<InsightSum>> SumAsync(InsightRollupFilter filter, IReadOnlyList<string> measures, bool byDay, string? by, bool organizations, CancellationToken token)
        {
            List<string> keys = new List<string>();
            if (byDay) keys.Add("day");
            string key = by ?? "''";
            if (by != null) keys.Add(key);
            keys.Add("measure");
            keys.Add("breakdown");
            string group = String.Join(", ", keys);
            return _Sql.QueryAsync("SELECT " + (byDay ? "day" : "'' AS day") + ", " + key + " AS item, measure, breakdown, CAST(SUM(amount) AS BIGINT) AS amount, MAX(estimated) AS estimated FROM " + (organizations ? OrgDailyRollupsSchema.Table : EmployeeDailyRollupsSchema.Table)
                + " WHERE tenant_id = @tenant AND day >= @from_day AND day <= @to_day AND measure IN (" + String.Join(", ", measures.Select((m, i) => "@m" + Number(i))) + ")" + WhereRollup(filter) + " GROUP BY " + group + " ORDER BY " + group + _Sql.Page(0, _MaxRows) + ";", cmd =>
                {
                    BindRollup(cmd, filter);
                    for (int i = 0; i < measures.Count; i++) _Sql.Add(cmd, "@m" + Number(i), measures[i]);
                }, reader => new InsightSum
                {
                    Day = Text(reader, "day"),
                    Key = Text(reader, "item"),
                    Measure = Text(reader, "measure"),
                    Breakdown = Text(reader, "breakdown"),
                    Amount = BlackBoxSqlDialect.ReadLong(reader["amount"], 0),
                    Estimated = BlackBoxSqlDialect.ReadLong(reader["estimated"], 0) != 0
                }, token);
        }

        private Task<List<InsightUsageRow>> UsageAsync(string where, Action<DbCommand> bind, CancellationToken token)
        {
            string executive = RollupSources.AttributedExecutive("");
            string keys = _KeyColumns.Replace("executive_id", executive, StringComparison.Ordinal) + ", model, runtime, provider, cost_currency, estimated, source, CASE WHEN reported_cost IS NULL THEN 0 ELSE 1 END";
            return _Sql.QueryAsync("SELECT " + _KeyColumns.Replace("executive_id", executive + " AS executive_id", StringComparison.Ordinal) + ", model, runtime, provider, cost_currency, estimated, source, MIN(created_utc) AS first_utc, CAST(SUM(input_tokens) AS BIGINT) AS input_tokens, CAST(SUM(output_tokens) AS BIGINT) AS output_tokens, "
                + "CAST(SUM(cached_tokens) AS BIGINT) AS cached_tokens, CAST(SUM(total_tokens) AS BIGINT) AS total_tokens, SUM(reported_cost) AS reported_cost FROM token_usage WHERE " + where + " GROUP BY " + keys + " ORDER BY " + keys + _Sql.Page(0, _MaxRows) + ";", bind, reader =>
                {
                    RollupRow key = ReadKey(reader);
                    key.Estimated = BlackBoxSqlDialect.ReadBool(reader["estimated"], false);
                    return new InsightUsageRow
                    {
                        Key = key,
                        Coordination = !String.Equals(Text(reader, "source"), "mission", StringComparison.Ordinal),
                        Usage = new TokenUsageRecord
                        {
                            Model = Text(reader, "model"),
                            Runtime = BlackBoxSqlDialect.ReadString(reader["runtime"]),
                            Provider = BlackBoxSqlDialect.ReadString(reader["provider"]),
                            LoginId = BlackBoxSqlDialect.ReadString(reader["login_id"]),
                            CostCurrency = BlackBoxSqlDialect.ReadString(reader["cost_currency"]),
                            ReportedCost = reader["reported_cost"] is DBNull ? null : Convert.ToDouble(reader["reported_cost"], CultureInfo.InvariantCulture),
                            InputTokens = BlackBoxSqlDialect.ReadLong(reader["input_tokens"], 0),
                            OutputTokens = BlackBoxSqlDialect.ReadLong(reader["output_tokens"], 0),
                            CachedTokens = BlackBoxSqlDialect.ReadLong(reader["cached_tokens"], 0),
                            TotalTokens = BlackBoxSqlDialect.ReadLong(reader["total_tokens"], 0),
                            CreatedUtc = _Sql.ReadDate(reader["first_utc"]) ?? DateTime.UtcNow
                        }
                    };
                }, token);
        }

        private async Task InsertAsync(DbConnection conn, DbTransaction tx, string table, string tenantId, string day, string timeZone, DateTime rolledUtc, List<RollupRow> rows, bool employees, CancellationToken token)
        {
            string columns = employees ? "id, tenant_id, day, " + _KeyColumns + ", measure, breakdown, amount, estimated, manager_chain, time_zone, rolled_utc" : "id, tenant_id, day, executive_id, measure, breakdown, amount, estimated, time_zone, rolled_utc";
            for (int start = 0; start < rows.Count; start += _InsertBatch)
            {
                List<RollupRow> batch = rows.Skip(start).Take(_InsertBatch).ToList();
                string values = String.Join(", ", batch.Select((r, i) =>
                {
                    string n = Number(i);
                    return employees
                        ? "(@id" + n + ", @tenant, @day, @x" + n + ", @e" + n + ", @d" + n + ", @c" + n + ", @l" + n + ", @v" + n + ", @r" + n + ", @m" + n + ", @b" + n + ", @a" + n + ", @s" + n + ", @p" + n + ", @zone, @rolled)"
                        : "(@id" + n + ", @tenant, @day, @x" + n + ", @m" + n + ", @b" + n + ", @a" + n + ", @s" + n + ", @zone, @rolled)";
                }));
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + table + " (" + columns + ") VALUES " + values + ";", cmd =>
                {
                    _Sql.Add(cmd, "@tenant", tenantId);
                    _Sql.Add(cmd, "@day", day);
                    _Sql.Add(cmd, "@zone", timeZone);
                    _Sql.AddDate(cmd, "@rolled", rolledUtc);
                    for (int i = 0; i < batch.Count; i++)
                    {
                        RollupRow row = batch[i];
                        string n = Number(i);
                        _Sql.Add(cmd, "@id" + n, Constants.IdGenerator.GenerateKSortable(Constants.RollupIdPrefix, 24));
                        _Sql.Add(cmd, "@x" + n, row.ExecutiveId);
                        _Sql.Add(cmd, "@m" + n, row.Measure);
                        _Sql.Add(cmd, "@b" + n, row.Breakdown);
                        _Sql.Add(cmd, "@a" + n, row.Amount);
                        _Sql.Add(cmd, "@s" + n, row.Estimated ? 1 : 0);
                        if (!employees) continue;
                        _Sql.Add(cmd, "@e" + n, row.EmployeeId);
                        _Sql.Add(cmd, "@d" + n, row.Duty);
                        _Sql.Add(cmd, "@c" + n, row.CaptainId);
                        _Sql.Add(cmd, "@l" + n, row.LoginId);
                        _Sql.Add(cmd, "@v" + n, row.VesselId);
                        _Sql.Add(cmd, "@r" + n, row.RevisionId);
                        _Sql.Add(cmd, "@p" + n, row.ManagerChain);
                    }
                }, token).ConfigureAwait(false);
            }
        }

        private static string WhereRollup(InsightRollupFilter filter)
        {
            List<string> clauses = new List<string>();
            if (filter.SubtreeIds != null) clauses.Add(filter.SubtreeIds.Count == 0 ? "1 = 0" : "(" + String.Join(" OR ", filter.SubtreeIds.Select((s, i) => "manager_chain LIKE @ts" + Number(i) + " ESCAPE '!'")) + ")");
            if (filter.ExecutiveId != null) clauses.Add("executive_id = @executive");
            if (filter.SubtreeId != null) clauses.Add("manager_chain LIKE @subtree ESCAPE '!'");
            if (filter.EmployeeId != null) clauses.Add("employee_id = @employee");
            if (filter.Duty != null) clauses.Add("duty = @duty");
            if (filter.CaptainId != null) clauses.Add("captain_id = @captain");
            if (filter.LoginId != null) clauses.Add("login_id = @login");
            if (filter.VesselId != null) clauses.Add("vessel_id = @vessel");
            if (filter.RevisionId != null) clauses.Add("revision_id = @revision");
            return clauses.Count == 0 ? "" : " AND " + String.Join(" AND ", clauses);
        }

        private void BindRollup(DbCommand cmd, InsightRollupFilter filter)
        {
            _Sql.Add(cmd, "@tenant", filter.TenantId);
            _Sql.Add(cmd, "@from_day", filter.FromDay);
            _Sql.Add(cmd, "@to_day", filter.ToDay);
            for (int i = 0; i < (filter.SubtreeIds?.Count ?? 0); i++) _Sql.Add(cmd, "@ts" + Number(i), Below(filter.SubtreeIds![i]));
            if (filter.ExecutiveId != null) _Sql.Add(cmd, "@executive", filter.ExecutiveId);
            if (filter.SubtreeId != null) _Sql.Add(cmd, "@subtree", Below(filter.SubtreeId));
            if (filter.EmployeeId != null) _Sql.Add(cmd, "@employee", filter.EmployeeId);
            if (filter.Duty != null) _Sql.Add(cmd, "@duty", filter.Duty);
            if (filter.CaptainId != null) _Sql.Add(cmd, "@captain", filter.CaptainId);
            if (filter.LoginId != null) _Sql.Add(cmd, "@login", filter.LoginId);
            if (filter.VesselId != null) _Sql.Add(cmd, "@vessel", filter.VesselId);
            if (filter.RevisionId != null) _Sql.Add(cmd, "@revision", filter.RevisionId);
        }

        // The rows behind the rollups carry no chain, so the tree of the range is read from the rollups: an employee belongs to
        // an organization or a subtree when it did on a day of the range.
        private static string WhereRows(RollupSource rows, InsightRollupFilter filter)
        {
            string where = " WHERE " + rows.Tenant + " = @tenant AND " + rows.Time + " >= @from AND " + rows.Time + " < @to" + (rows.Where == null ? "" : " AND " + rows.Where);
            InsightRollupFilter tree = new InsightRollupFilter { SubtreeIds = filter.SubtreeIds, ExecutiveId = filter.ExecutiveId, SubtreeId = filter.SubtreeId };
            if (filter.ExecutiveId == InsightScopes.Direct)
            {
                where += " AND " + (rows.Executive ?? rows.Employee) + " IS NULL";
                tree.ExecutiveId = null;
            }

            string within = WhereRollup(tree);
            if (within.Length > 0) where += " AND " + rows.Employee + " IN (SELECT employee_id FROM employee_daily_rollups WHERE tenant_id = @tenant AND day >= @from_day AND day <= @to_day" + within + ")";
            if (filter.EmployeeId != null) where += " AND " + rows.Employee + " = @employee";
            if (filter.Duty != null) where += " AND " + rows.Duty + " = @duty";
            if (filter.CaptainId != null) where += " AND " + rows.Captain + " = @captain";
            if (filter.LoginId != null) where += " AND " + rows.Login + " = @login";
            if (filter.VesselId != null) where += " AND " + rows.Vessel + " = @vessel";
            if (filter.RevisionId != null) where += " AND " + rows.Revision + " = @revision";
            return where;
        }

        private void BindRows(DbCommand cmd, InsightRollupFilter filter, DateTime fromUtc, DateTime toUtc)
        {
            InsightRollupFilter bound = filter.Copy();
            if (bound.ExecutiveId == InsightScopes.Direct) bound.ExecutiveId = null;
            BindRollup(cmd, bound);
            _Sql.AddDate(cmd, "@from", fromUtc);
            _Sql.AddDate(cmd, "@to", toUtc);
        }

        private void Window(DbCommand cmd, string tenantId, DateTime fromUtc, DateTime toUtc)
        {
            _Sql.Add(cmd, "@tenant", tenantId);
            _Sql.AddDate(cmd, "@from", fromUtc);
            _Sql.AddDate(cmd, "@to", toUtc);
        }

        private void Bind(DbCommand cmd, LineageSummary s)
        {
            _Sql.Add(cmd, "@id", s.Id.Length == 0 ? Constants.IdGenerator.GenerateKSortable(Constants.RollupIdPrefix, 24) : s.Id);
            _Sql.Add(cmd, "@tenant_id", s.TenantId);
            _Sql.Add(cmd, "@lineage_id", s.LineageId);
            _Sql.Add(cmd, "@root_lineage_id", s.RootLineageId);
            _Sql.Add(cmd, "@is_root", s.IsRoot ? 1 : 0);
            _Sql.Add(cmd, "@root_kind", s.RootKind.ToString());
            _Sql.Add(cmd, "@executive_id", s.ExecutiveId);
            _Sql.Add(cmd, "@root_employee_id", s.RootEmployeeId);
            _Sql.Add(cmd, "@outcome", s.Outcome.ToString());
            long[] counts = new[] { s.Employees, s.HighestHop, s.GreatestDepth, s.Turns, s.Missions, s.MissionsFailed, s.ReworkRounds, s.Findings, s.GuardTrips, s.HumanActs, s.ActsBeyondRelease, s.Landed, s.Tokens, s.CoordinationTokens, s.CostMicros, s.UnpricedTokens };
            for (int i = 0; i < _SummaryCounts.Length; i++) _Sql.Add(cmd, "@" + _SummaryCounts[i], counts[i]);
            _Sql.AddDate(cmd, "@opened_utc", s.OpenedUtc);
            _Sql.AddDate(cmd, "@closed_utc", s.ClosedUtc);
            _Sql.AddDate(cmd, "@rolled_utc", s.RolledUtc);
        }

        private LineageSummary SummaryFromReader(DbDataReader reader)
        {
            return new LineageSummary
            {
                Id = Text(reader, "id"),
                TenantId = Text(reader, "tenant_id"),
                LineageId = Text(reader, "lineage_id"),
                RootLineageId = Text(reader, "root_lineage_id"),
                IsRoot = Count(reader, "is_root") != 0,
                RootKind = BlackBoxSqlDialect.ReadEnum(reader["root_kind"], LineageRootKindEnum.Person),
                ExecutiveId = BlackBoxSqlDialect.ReadString(reader["executive_id"]),
                RootEmployeeId = BlackBoxSqlDialect.ReadString(reader["root_employee_id"]),
                Outcome = BlackBoxSqlDialect.ReadEnum(reader["outcome"], LineageOutcomeEnum.Finished),
                Employees = Count(reader, "employees"),
                HighestHop = Count(reader, "highest_hop"),
                GreatestDepth = Count(reader, "greatest_depth"),
                Turns = Count(reader, "turns"),
                Missions = Count(reader, "missions"),
                MissionsFailed = Count(reader, "missions_failed"),
                ReworkRounds = Count(reader, "rework_rounds"),
                Findings = Count(reader, "findings"),
                GuardTrips = Count(reader, "guard_trips"),
                HumanActs = Count(reader, "human_acts"),
                ActsBeyondRelease = Count(reader, "acts_beyond_release"),
                Landed = Count(reader, "landed"),
                Tokens = Count(reader, "tokens"),
                CoordinationTokens = Count(reader, "coordination_tokens"),
                CostMicros = Count(reader, "cost_micros"),
                UnpricedTokens = Count(reader, "unpriced_tokens"),
                OpenedUtc = _Sql.ReadDate(reader["opened_utc"]) ?? DateTime.UtcNow,
                ClosedUtc = _Sql.ReadDate(reader["closed_utc"]) ?? DateTime.UtcNow,
                RolledUtc = _Sql.ReadDate(reader["rolled_utc"]) ?? DateTime.UtcNow
            };
        }

        private static RollupRow ReadKey(DbDataReader reader)
        {
            return new RollupRow
            {
                ExecutiveId = Text(reader, "executive_id"),
                EmployeeId = Text(reader, "employee_id"),
                Duty = Text(reader, "duty"),
                CaptainId = Text(reader, "captain_id"),
                LoginId = Text(reader, "login_id"),
                VesselId = Text(reader, "vessel_id"),
                RevisionId = Text(reader, "revision_id")
            };
        }

        private static string ColumnOf(InsightDimensionEnum dimension)
        {
            switch (dimension)
            {
                case InsightDimensionEnum.Executive: return "executive_id";
                case InsightDimensionEnum.Employee: return "employee_id";
                case InsightDimensionEnum.Duty: return "duty";
                case InsightDimensionEnum.Captain: return "captain_id";
                case InsightDimensionEnum.Login: return "login_id";
                case InsightDimensionEnum.Vessel: return "vessel_id";
                default: return "revision_id";
            }
        }

        private static string Entry(string kind, string label, string state, string hop, string depth, string start, string end, string table, string reach, string employee = "x.employee_id")
        {
            return "SELECT '" + kind + "' AS kind, x.id AS id, x.lineage_id AS lineage_id, " + employee + " AS employee_id, " + label + " AS label, " + state + " AS state, CAST(" + hop + " AS BIGINT) AS hop, CAST(" + depth + " AS BIGINT) AS depth, "
                + start + " AS start_utc, " + end + " AS end_utc FROM " + table + " x WHERE x.lineage_id IN " + reach;
        }

        private static string Reach(bool wholeRoot)
        {
            return wholeRoot ? "(SELECT id FROM lineages WHERE root_lineage_id = @lineage)" : "(@lineage)";
        }

        private static string Below(string employeeId)
        {
            return "%/" + BlackBoxSqlDialect.EscapeLike(employeeId) + "/%";
        }

        private static string Number(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static string Text(DbDataReader reader, string column)
        {
            return BlackBoxSqlDialect.ReadString(reader[column]) ?? "";
        }

        private static long Count(DbDataReader reader, string column)
        {
            return BlackBoxSqlDialect.ReadLong(reader[column], 0);
        }

        #endregion
    }
}
