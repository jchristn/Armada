namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Organization alerts, the same SQL for both providers. Thread safe.
    /// </summary>
    internal sealed class OrgAlertMethods : IOrgAlertMethods
    {
        private const string _Table = TraceAndOrgAlertsSchema.AlertsTable;
        private readonly BlackBoxSqlDialect _Sql;

        internal OrgAlertMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<OrgAlert> SaveAsync(OrgAlert alert, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(alert);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table
                + " (id, tenant_id, alert_key, rule, status, employee_id, executive_id, escalation_id, lineage_id, guard, numerator, denominator, previous_numerator, previous_denominator, raised_utc, resolved_utc, created_utc, last_update_utc) VALUES "
                + "(@id, @tenant_id, @alert_key, @rule, @status, @employee_id, @executive_id, @escalation_id, @lineage_id, @guard, @numerator, @denominator, @previous_numerator, @previous_denominator, @raised_utc, @resolved_utc, @created_utc, @last_update_utc) "
                + "ON CONFLICT (alert_key) DO UPDATE SET status = excluded.status, employee_id = excluded.employee_id, executive_id = excluded.executive_id, lineage_id = excluded.lineage_id, numerator = excluded.numerator, denominator = excluded.denominator, "
                + "previous_numerator = excluded.previous_numerator, previous_denominator = excluded.previous_denominator, raised_utc = excluded.raised_utc, resolved_utc = excluded.resolved_utc, last_update_utc = excluded.last_update_utc;", cmd =>
            {
                _Sql.Add(cmd, "@id", alert.Id);
                _Sql.Add(cmd, "@tenant_id", alert.TenantId);
                _Sql.Add(cmd, "@alert_key", alert.Key());
                _Sql.Add(cmd, "@rule", alert.Rule.ToString());
                _Sql.Add(cmd, "@status", alert.Status.ToString());
                _Sql.Add(cmd, "@employee_id", alert.EmployeeId);
                _Sql.Add(cmd, "@executive_id", alert.ExecutiveId);
                _Sql.Add(cmd, "@escalation_id", alert.EscalationId);
                _Sql.Add(cmd, "@lineage_id", alert.LineageId);
                _Sql.Add(cmd, "@guard", alert.Guard?.ToString());
                _Sql.Add(cmd, "@numerator", alert.Numerator);
                _Sql.Add(cmd, "@denominator", alert.Denominator);
                _Sql.Add(cmd, "@previous_numerator", alert.PreviousNumerator);
                _Sql.Add(cmd, "@previous_denominator", alert.PreviousDenominator);
                _Sql.AddDate(cmd, "@raised_utc", alert.RaisedUtc);
                _Sql.AddDate(cmd, "@resolved_utc", alert.ResolvedUtc);
                _Sql.AddDate(cmd, "@created_utc", alert.CreatedUtc);
                _Sql.AddDate(cmd, "@last_update_utc", alert.LastUpdateUtc);
            }, token), token).ConfigureAwait(false);
            return await ReadByKeyAsync(alert.Key(), token).ConfigureAwait(false) ?? alert;
        }

        /// <inheritdoc />
        public async Task<OrgAlert?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<OrgAlert?> ReadByKeyAsync(string key, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key));
            return (await _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE alert_key = @alert_key;", cmd => _Sql.Add(cmd, "@alert_key", key), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<OrgAlert>> EnumerateOpenAsync(string? tenantId, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE status = 'Open'" + (tenantId == null ? "" : " AND tenant_id = @tenant_id") + " ORDER BY raised_utc DESC, id DESC;", cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
            }, FromReader, token);
        }

        private OrgAlert FromReader(DbDataReader reader)
        {
            string? guard = BlackBoxSqlDialect.ReadString(reader["guard"]);
            return new OrgAlert
            {
                Id = reader["id"].ToString()!,
                TenantId = reader["tenant_id"].ToString()!,
                Rule = BlackBoxSqlDialect.ReadEnum(reader["rule"], OrgAlertRuleEnum.EscalationWaiting),
                Status = BlackBoxSqlDialect.ReadEnum(reader["status"], OrgAlertStatusEnum.Open),
                EmployeeId = BlackBoxSqlDialect.ReadString(reader["employee_id"]),
                ExecutiveId = BlackBoxSqlDialect.ReadString(reader["executive_id"]),
                EscalationId = BlackBoxSqlDialect.ReadString(reader["escalation_id"]),
                LineageId = BlackBoxSqlDialect.ReadString(reader["lineage_id"]),
                Guard = Enum.TryParse(guard, out GuardEnum parsed) ? parsed : null,
                Numerator = BlackBoxSqlDialect.ReadLong(reader["numerator"], 0),
                Denominator = BlackBoxSqlDialect.ReadLong(reader["denominator"], 0),
                PreviousNumerator = BlackBoxSqlDialect.ReadLong(reader["previous_numerator"], 0),
                PreviousDenominator = BlackBoxSqlDialect.ReadLong(reader["previous_denominator"], 0),
                RaisedUtc = _Sql.ReadDate(reader["raised_utc"]) ?? DateTime.UtcNow,
                ResolvedUtc = _Sql.ReadDate(reader["resolved_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
