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
    /// Employee envelopes, the same SQL for both providers.
    /// </summary>
    internal sealed class EmployeeEnvelopeMethods : IEmployeeEnvelopeMethods
    {
        private const string _Table = EmployeeEnvelopesSchema.Table;
        private readonly BlackBoxSqlDialect _Sql;

        internal EmployeeEnvelopeMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<EmployeeEnvelope> UpsertAsync(EmployeeEnvelope envelope, string scopeKey, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(envelope);
            if (String.IsNullOrEmpty(scopeKey)) throw new ArgumentNullException(nameof(scopeKey));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO " + _Table
                + " (employee_id, scope_key, tenant_id, duty, tier, " + SliceTargetColumns.Names + ", max_files, max_steps, max_context_tokens, capabilities, source, reason, set_by_user_id, set_by_employee_id, created_utc, last_update_utc) "
                + "VALUES (@employee_id, @scope_key, @tenant_id, @duty, @tier, " + SliceTargetColumns.Parameters + ", @max_files, @max_steps, @max_context_tokens, @capabilities, @source, @reason, @user_id, @set_employee_id, @created_utc, @last_update_utc) "
                + "ON CONFLICT (employee_id, scope_key) DO UPDATE SET duty = @duty, tier = @tier, " + SliceTargetColumns.Updates
                + ", max_files = @max_files, max_steps = @max_steps, max_context_tokens = @max_context_tokens, capabilities = @capabilities, source = @source, reason = @reason, "
                + "set_by_user_id = @user_id, set_by_employee_id = @set_employee_id, last_update_utc = @last_update_utc;", cmd =>
            {
                _Sql.Add(cmd, "@employee_id", envelope.EmployeeId);
                _Sql.Add(cmd, "@scope_key", scopeKey);
                _Sql.Add(cmd, "@tenant_id", envelope.TenantId ?? Constants.DefaultTenantId);
                _Sql.Add(cmd, "@duty", envelope.Duty?.ToString());
                _Sql.Add(cmd, "@tier", envelope.Tier?.ToString());
                SliceTargetColumns.Add(_Sql, cmd, envelope.CaptainTarget);
                _Sql.Add(cmd, "@max_files", envelope.MaxFiles);
                _Sql.Add(cmd, "@max_steps", envelope.MaxSteps);
                _Sql.Add(cmd, "@max_context_tokens", envelope.MaxContextTokens);
                _Sql.Add(cmd, "@capabilities", envelope.Capabilities.Count == 0 ? null : String.Join(",", envelope.Capabilities));
                _Sql.Add(cmd, "@source", envelope.Source.ToString());
                _Sql.Add(cmd, "@reason", envelope.Reason);
                _Sql.Add(cmd, "@user_id", envelope.SetByUserId);
                _Sql.Add(cmd, "@set_employee_id", envelope.SetByEmployeeId);
                _Sql.AddDate(cmd, "@created_utc", envelope.CreatedUtc);
                _Sql.AddDate(cmd, "@last_update_utc", envelope.LastUpdateUtc);
            }, token), token).ConfigureAwait(false);
            return envelope;
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string employeeId, string scopeKey, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            if (String.IsNullOrEmpty(scopeKey)) throw new ArgumentNullException(nameof(scopeKey));
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM " + _Table + " WHERE employee_id = @employee_id AND scope_key = @scope_key;", cmd =>
                {
                    _Sql.Add(cmd, "@employee_id", employeeId);
                    _Sql.Add(cmd, "@scope_key", scopeKey);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return deleted > 0;
        }

        /// <inheritdoc />
        public Task<List<EmployeeEnvelope>> EnumerateByEmployeeAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id AND employee_id = @employee_id ORDER BY created_utc, scope_key;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@employee_id", employeeId);
            }, FromReader, token);
        }

        /// <inheritdoc />
        public Task<List<EmployeeEnvelope>> EnumerateByTenantAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.QueryAsync("SELECT * FROM " + _Table + " WHERE tenant_id = @tenant_id ORDER BY employee_id, created_utc, scope_key;",
                cmd => _Sql.Add(cmd, "@tenant_id", tenantId), FromReader, token);
        }

        private EmployeeEnvelope FromReader(DbDataReader reader)
        {
            string? capabilities = BlackBoxSqlDialect.ReadString(reader["capabilities"]);
            return new EmployeeEnvelope
            {
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                EmployeeId = reader["employee_id"].ToString()!,
                Duty = BlackBoxSqlDialect.ReadNullableEnum<DutyEnum>(reader["duty"]),
                Tier = BlackBoxSqlDialect.ReadNullableEnum<CaptainTierEnum>(reader["tier"]),
                CaptainTarget = SliceTargetColumns.Read(reader),
                MaxFiles = BlackBoxSqlDialect.ReadNullableInt(reader["max_files"]),
                MaxSteps = BlackBoxSqlDialect.ReadNullableInt(reader["max_steps"]),
                MaxContextTokens = BlackBoxSqlDialect.ReadNullableInt(reader["max_context_tokens"]),
                Capabilities = String.IsNullOrEmpty(capabilities) ? new List<string>() : capabilities.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
                Source = BlackBoxSqlDialect.ReadEnum(reader["source"], EnvelopeSourceEnum.Configured),
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                SetByUserId = BlackBoxSqlDialect.ReadString(reader["set_by_user_id"]),
                SetByEmployeeId = BlackBoxSqlDialect.ReadString(reader["set_by_employee_id"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
