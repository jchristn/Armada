namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database.BlackBox;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Guard limit and exchange counter persistence, the same SQL for both providers.
    /// </summary>
    internal sealed class GuardLimitMethods : IGuardLimitMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        internal GuardLimitMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public Task SetAsync(GuardLimit limit, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(limit);
            return _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO guard_limits (id, scope_id, setting, tenant_id, scope_kind, enabled, limit_value, set_by_user_id, set_utc) "
                + "VALUES (@id, @scope_id, @setting, @tenant_id, @scope_kind, @enabled, @limit_value, @set_by_user_id, @set_utc) "
                + "ON CONFLICT (id) DO UPDATE SET enabled = excluded.enabled, limit_value = excluded.limit_value, set_by_user_id = excluded.set_by_user_id, set_utc = excluded.set_utc;", cmd =>
            {
                _Sql.Add(cmd, "@id", limit.ScopeId + ":" + limit.Setting);
                _Sql.Add(cmd, "@scope_id", limit.ScopeId);
                _Sql.Add(cmd, "@setting", limit.Setting);
                _Sql.Add(cmd, "@tenant_id", limit.TenantId);
                _Sql.Add(cmd, "@scope_kind", limit.Scope.ToString());
                _Sql.Add(cmd, "@enabled", limit.Enabled ? 1 : 0);
                _Sql.Add(cmd, "@limit_value", limit.Limit);
                _Sql.Add(cmd, "@set_by_user_id", limit.SetByUserId);
                _Sql.AddDate(cmd, "@set_utc", limit.SetUtc);
            }, token), token);
        }

        /// <inheritdoc />
        public async Task<bool> DeleteAsync(string scopeId, string setting, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(scopeId)) throw new ArgumentNullException(nameof(scopeId));
            if (String.IsNullOrEmpty(setting)) throw new ArgumentNullException(nameof(setting));
            int deleted = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) => deleted = await _Sql.ExecuteAsync(conn, tx, "DELETE FROM guard_limits WHERE scope_id = @scope_id AND setting = @setting;", cmd =>
            {
                _Sql.Add(cmd, "@scope_id", scopeId);
                _Sql.Add(cmd, "@setting", setting);
            }, token).ConfigureAwait(false), token).ConfigureAwait(false);
            return deleted > 0;
        }

        /// <inheritdoc />
        public Task<List<GuardLimit>> EnumerateAsync(string tenantId, string? lineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            return _Sql.QueryAsync("SELECT * FROM guard_limits WHERE tenant_id = @tenant_id AND (scope_kind <> 'Lineage' OR scope_id = @lineage_id) ORDER BY scope_kind DESC, scope_id, setting;", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@lineage_id", lineageId ?? "");
            }, FromReader, token);
        }

        /// <inheritdoc />
        public Task<List<GuardLimit>> EnumerateForLineageAsync(string lineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(lineageId)) throw new ArgumentNullException(nameof(lineageId));
            return _Sql.QueryAsync("SELECT * FROM guard_limits WHERE scope_id = @scope_id AND scope_kind = 'Lineage';", cmd => _Sql.Add(cmd, "@scope_id", lineageId), FromReader, token);
        }

        /// <inheritdoc />
        public async Task<long?> LowestAsync(IReadOnlyList<string> settings, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (settings.Count == 0) return null;
            List<string> names = new List<string>();
            for (int i = 0; i < settings.Count; i++) names.Add("@s" + i);
            long lowest = await _Sql.ScalarLongAsync("SELECT COALESCE(MIN(limit_value), 0) FROM guard_limits WHERE enabled = 1 AND setting IN (" + String.Join(", ", names) + ");", cmd =>
            {
                for (int i = 0; i < settings.Count; i++) _Sql.Add(cmd, "@s" + i, settings[i]);
            }, token).ConfigureAwait(false);
            return lowest == 0 ? null : lowest;
        }

        /// <inheritdoc />
        public async Task<long> CountExchangeAsync(string? tenantId, GuardEnum guard, string subject, string pair, string? lineageId, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(subject)) throw new ArgumentNullException(nameof(subject));
            if (String.IsNullOrEmpty(pair)) throw new ArgumentNullException(nameof(pair));
            string id = Key(tenantId, guard.ToString(), subject, pair);
            long count = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "INSERT INTO guard_counters (id, tenant_id, guard, subject_key, lineage_id, count_value, updated_utc) VALUES (@id, @tenant_id, @guard, @subject_key, @lineage_id, 1, @now) "
                    + "ON CONFLICT (id) DO UPDATE SET count_value = guard_counters.count_value + 1, updated_utc = excluded.updated_utc;", cmd =>
                {
                    _Sql.Add(cmd, "@id", id);
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.Add(cmd, "@guard", guard.ToString());
                    _Sql.Add(cmd, "@subject_key", Key(tenantId, subject));
                    _Sql.Add(cmd, "@lineage_id", lineageId);
                    _Sql.AddDate(cmd, "@now", nowUtc);
                }, token).ConfigureAwait(false);
                count = await _Sql.ScalarLongAsync(conn, tx, "SELECT count_value FROM guard_counters WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return count;
        }

        /// <inheritdoc />
        public Task<bool> RecordStateAsync(string? tenantId, string subject, string state, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(subject)) throw new ArgumentNullException(nameof(subject));
            return RecordAsync(tenantId, "subject", subject, state, nowUtc, "subject_key = @scope", Key(tenantId, subject), token);
        }

        /// <inheritdoc />
        public Task<bool> RecordLineageStateAsync(string? tenantId, string lineageId, string state, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(lineageId)) throw new ArgumentNullException(nameof(lineageId));
            return RecordAsync(tenantId, "lineage", lineageId, state, nowUtc, "lineage_id = @scope", lineageId, token);
        }

        /// <inheritdoc />
        public Task DeleteStaleAsync(DateTime beforeUtc, CancellationToken token = default)
        {
            return _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM guard_counters WHERE updated_utc < @before;", cmd => _Sql.AddDate(cmd, "@before", beforeUtc), token).ConfigureAwait(false);
                await _Sql.ExecuteAsync(conn, tx, "DELETE FROM guard_subject_states WHERE created_utc < @before;", cmd => _Sql.AddDate(cmd, "@before", beforeUtc), token).ConfigureAwait(false);
            }, token);
        }

        private async Task<bool> RecordAsync(string? tenantId, string kind, string scope, string state, DateTime nowUtc, string condition, string scopeKey, CancellationToken token)
        {
            if (String.IsNullOrEmpty(state)) throw new ArgumentNullException(nameof(state));
            int added = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                added = await _Sql.ExecuteAsync(conn, tx, "INSERT INTO guard_subject_states (id, tenant_id, created_utc) VALUES (@id, @tenant_id, @now) ON CONFLICT (id) DO NOTHING;", cmd =>
                {
                    _Sql.Add(cmd, "@id", Key(tenantId, kind, scope, state));
                    _Sql.Add(cmd, "@tenant_id", tenantId);
                    _Sql.AddDate(cmd, "@now", nowUtc);
                }, token).ConfigureAwait(false);
                if (added > 0) await _Sql.ExecuteAsync(conn, tx, "DELETE FROM guard_counters WHERE " + condition + ";", cmd => _Sql.Add(cmd, "@scope", scopeKey), token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return added > 0;
        }

        // A subject may be any text, so the key is a hash of fixed length. The separator keeps two parts from reading as one.
        private static string Key(string? tenantId, params string[] parts)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes((tenantId ?? "") + "\n" + String.Join("\n", parts))));
        }

        private GuardLimit FromReader(DbDataReader reader)
        {
            return new GuardLimit
            {
                ScopeId = reader["scope_id"].ToString()!,
                Setting = reader["setting"].ToString()!,
                TenantId = reader["tenant_id"].ToString()!,
                Scope = BlackBoxSqlDialect.ReadEnum(reader["scope_kind"], GuardLimitScopeEnum.Tenant),
                Enabled = BlackBoxSqlDialect.ReadBool(reader["enabled"], true),
                Limit = BlackBoxSqlDialect.ReadLong(reader["limit_value"], 1),
                SetByUserId = BlackBoxSqlDialect.ReadString(reader["set_by_user_id"]),
                SetUtc = _Sql.ReadDate(reader["set_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
