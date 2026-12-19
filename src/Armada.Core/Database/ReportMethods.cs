namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Reports and briefs, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class ReportMethods : IReportMethods
    {
        private const string _Table = ReportsSchema.ReportsTable;
        private const string _Columns = "id, tenant_id, employee_id, kind, health, audience, title, body, metrics_json, issues_json, decisions_json, locale, lineage_id, turn_id, wake_id, period_start_utc, created_utc";
        private readonly BlackBoxSqlDialect _Sql;

        internal ReportMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Report> CreateAsync(Report report, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(report);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table + " (" + _Columns + ") VALUES "
                + "(@id, @tenant_id, @employee_id, @kind, @health, @audience, @title, @body, @metrics, @issues, @decisions, @locale, @lineage_id, @turn_id, @wake_id, @period_start, @created_utc);", cmd =>
                {
                    _Sql.Add(cmd, "@id", report.Id);
                    _Sql.Add(cmd, "@tenant_id", report.TenantId);
                    _Sql.Add(cmd, "@employee_id", report.EmployeeId);
                    _Sql.Add(cmd, "@kind", report.Kind.ToString());
                    _Sql.Add(cmd, "@health", report.Health.ToString());
                    _Sql.Add(cmd, "@audience", report.Audience.ToString());
                    _Sql.Add(cmd, "@title", report.Title);
                    _Sql.Add(cmd, "@body", report.Body);
                    _Sql.Add(cmd, "@metrics", report.Metrics.Count == 0 ? null : JsonSerializer.Serialize(report.Metrics));
                    _Sql.Add(cmd, "@issues", report.Issues.Count == 0 ? null : JsonSerializer.Serialize(report.Issues));
                    _Sql.Add(cmd, "@decisions", report.Decisions.Count == 0 ? null : JsonSerializer.Serialize(report.Decisions));
                    _Sql.Add(cmd, "@locale", report.Locale);
                    _Sql.Add(cmd, "@lineage_id", report.LineageId);
                    _Sql.Add(cmd, "@turn_id", report.TurnId);
                    _Sql.Add(cmd, "@wake_id", report.WakeId);
                    _Sql.AddDate(cmd, "@period_start", report.PeriodStartUtc);
                    _Sql.AddDate(cmd, "@created_utc", report.CreatedUtc);
                }, token), token).ConfigureAwait(false);
            return report;
        }

        /// <inheritdoc />
        public async Task<Report?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return (await _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), Map, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Report>> EnumerateAsync(ReportCriteria criteria, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(criteria);
            ArgumentNullException.ThrowIfNull(query);
            if (criteria.EmployeeIds != null && criteria.EmployeeIds.Count == 0) return EnumerationResult<Report>.Create(query, new List<Report>(), 0);
            List<string> conditions = new List<string>();
            if (criteria.TenantId != null) conditions.Add("tenant_id = @tenant_id");
            if (criteria.Kind.HasValue) conditions.Add("kind = @kind");
            if (criteria.Health.HasValue) conditions.Add("health = @health");
            if (criteria.EmployeeIds != null) conditions.Add("employee_id IN (" + String.Join(", ", criteria.EmployeeIds.Select((e, i) => "@e" + i)) + ")");
            if (criteria.OwnerAudienceEmployeeIds != null)
                conditions.Add(criteria.OwnerAudienceEmployeeIds.Count == 0 ? "audience <> 'Owner'" : "(audience <> 'Owner' OR employee_id IN (" + String.Join(", ", criteria.OwnerAudienceEmployeeIds.Select((e, i) => "@o" + i)) + "))");
            if (criteria.NotBeforeUtc.HasValue) conditions.Add("created_utc >= @not_before");
            if (query.CreatedAfter.HasValue) conditions.Add("created_utc > @created_after");
            if (query.CreatedBefore.HasValue) conditions.Add("created_utc < @created_before");
            string where = conditions.Count > 0 ? " WHERE " + String.Join(" AND ", conditions) : "";
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            Action<DbCommand> bind = cmd =>
            {
                if (criteria.TenantId != null) _Sql.Add(cmd, "@tenant_id", criteria.TenantId);
                if (criteria.Kind.HasValue) _Sql.Add(cmd, "@kind", criteria.Kind.Value.ToString());
                if (criteria.Health.HasValue) _Sql.Add(cmd, "@health", criteria.Health.Value.ToString());
                if (criteria.EmployeeIds != null)
                    for (int i = 0; i < criteria.EmployeeIds.Count; i++) _Sql.Add(cmd, "@e" + i, criteria.EmployeeIds[i]);
                if (criteria.OwnerAudienceEmployeeIds != null)
                    for (int i = 0; i < criteria.OwnerAudienceEmployeeIds.Count; i++) _Sql.Add(cmd, "@o" + i, criteria.OwnerAudienceEmployeeIds[i]);
                if (criteria.NotBeforeUtc.HasValue) _Sql.AddDate(cmd, "@not_before", criteria.NotBeforeUtc);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where + ";", bind, token).ConfigureAwait(false);
            List<Report> page = await _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + where + " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit) + ";", bind, Map, token).ConfigureAwait(false);
            return EnumerationResult<Report>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<Report?> ReadLatestAsync(string employeeId, ReportKindEnum? kind, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) return null;
            return (await _Sql.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE employee_id = @employee" + (kind.HasValue ? " AND kind = @kind" : "") + " ORDER BY created_utc DESC, id DESC" + _Sql.Page(0, 1) + ";", cmd =>
            {
                _Sql.Add(cmd, "@employee", employeeId);
                if (kind.HasValue) _Sql.Add(cmd, "@kind", kind.Value.ToString());
            }, Map, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<int> DeleteBeforeAsync(DateTime beforeUtc, CancellationToken token = default)
        {
            int deleted = 0;
            await _Sql.WriteAsync(async (conn, tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE created_utc < @before;", cmd => _Sql.AddDate(cmd, "@before", beforeUtc), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted;
        }

        private Report Map(DbDataReader reader)
        {
            return new Report
            {
                Id = BlackBoxSqlDialect.ReadString(reader["id"])!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]) ?? String.Empty,
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]) ?? String.Empty,
                Kind = BlackBoxSqlDialect.ReadEnum(reader["kind"], ReportKindEnum.Status),
                Health = BlackBoxSqlDialect.ReadEnum(reader["health"], ReportHealthEnum.Unknown),
                Audience = BlackBoxSqlDialect.ReadEnum(reader["audience"], ReportAudienceEnum.Manager),
                Title = BlackBoxSqlDialect.ReadString(reader["title"]) ?? String.Empty,
                Body = BlackBoxSqlDialect.ReadString(reader["body"]),
                Metrics = ReadList<ReportMetric>(reader["metrics_json"]),
                Issues = ReadList<string>(reader["issues_json"]),
                Decisions = ReadList<string>(reader["decisions_json"]),
                Locale = BlackBoxSqlDialect.ReadString(reader["locale"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                TurnId = BlackBoxSqlDialect.ReadString(reader["turn_id"]),
                WakeId = BlackBoxSqlDialect.ReadString(reader["wake_id"]),
                PeriodStartUtc = _Sql.ReadDate(reader["period_start_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue
            };
        }

        private static List<T> ReadList<T>(object? value)
        {
            string? text = BlackBoxSqlDialect.ReadString(value);
            if (String.IsNullOrEmpty(text)) return new List<T>();
            try
            {
                return JsonSerializer.Deserialize<List<T>>(text) ?? new List<T>();
            }
            catch (JsonException)
            {
                return new List<T>();
            }
        }
    }
}
