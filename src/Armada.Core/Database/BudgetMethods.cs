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

    /// <summary>
    /// Budgets and what they count, the same SQL for both providers.
    /// </summary>
    internal sealed class BudgetMethods : IBudgetMethods
    {
        private const decimal _Micros = 1000000m;
        private readonly BlackBoxSqlDialect _Sql;

        internal BudgetMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Budget> CreateAsync(Budget budget, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(budget);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO budgets (id, tenant_id, scope_kind, scope_id, measure, login_id, period, limit_micros, action, reason, set_by_user_id, warned_utc, created_utc, last_update_utc) "
                + "VALUES (@id, @tenant_id, @scope_kind, @scope_id, @measure, @login_id, @period, @limit_micros, @action, @reason, @set_by_user_id, @warned_utc, @created_utc, @last_update_utc);", cmd =>
            {
                _Sql.Add(cmd, "@id", budget.Id);
                _Sql.Add(cmd, "@tenant_id", budget.TenantId);
                _Sql.Add(cmd, "@scope_kind", budget.Scope.ToString());
                _Sql.Add(cmd, "@scope_id", budget.ScopeId ?? "");
                _Sql.Add(cmd, "@measure", budget.Measure.ToString());
                _Sql.Add(cmd, "@login_id", budget.LoginId ?? "");
                _Sql.Add(cmd, "@period", budget.Period.ToString());
                _Sql.Add(cmd, "@limit_micros", ToMicros(budget.Limit));
                _Sql.Add(cmd, "@action", budget.Action.ToString());
                _Sql.Add(cmd, "@reason", budget.Reason);
                _Sql.Add(cmd, "@set_by_user_id", budget.SetByUserId);
                _Sql.AddDate(cmd, "@warned_utc", budget.WarnedUtc);
                _Sql.AddDate(cmd, "@created_utc", budget.CreatedUtc);
                _Sql.AddDate(cmd, "@last_update_utc", budget.LastUpdateUtc);
            }, token), token).ConfigureAwait(false);
            return budget;
        }

        /// <inheritdoc />
        public Task<bool> UpdateAsync(Budget budget, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(budget);
            return ChangeAsync("UPDATE budgets SET limit_micros = @limit_micros, reason = @reason, set_by_user_id = @set_by_user_id, warned_utc = NULL, last_update_utc = @now WHERE id = @id;", cmd =>
            {
                _Sql.Add(cmd, "@id", budget.Id);
                _Sql.Add(cmd, "@limit_micros", ToMicros(budget.Limit));
                _Sql.Add(cmd, "@reason", budget.Reason);
                _Sql.Add(cmd, "@set_by_user_id", budget.SetByUserId);
                _Sql.AddDate(cmd, "@now", budget.LastUpdateUtc);
            }, token);
        }

        /// <inheritdoc />
        public async Task<Budget?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM budgets WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<bool> DeleteAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return ChangeAsync("DELETE FROM budgets WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), token);
        }

        /// <inheritdoc />
        public Task<List<Budget>> EnumerateAsync(string? tenantId, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT * FROM budgets" + (tenantId == null ? "" : " WHERE tenant_id = @tenant_id") + " ORDER BY created_utc DESC, id DESC;", cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
            }, FromReader, token);
        }

        /// <inheritdoc />
        public Task<bool> TryMarkWarnedAsync(string id, DateTime periodStartUtc, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return ChangeAsync("UPDATE budgets SET warned_utc = @now WHERE id = @id AND (warned_utc IS NULL OR warned_utc < @since);", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.AddDate(cmd, "@now", nowUtc);
                _Sql.AddDate(cmd, "@since", periodStartUtc);
            }, token);
        }

        /// <inheritdoc />
        public Task<long> SumTokensAsync(BudgetUsageFilter filter, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(filter);
            return _Sql.ScalarLongAsync("SELECT CAST(COALESCE(SUM(total_tokens), 0) AS BIGINT) FROM token_usage" + Where(filter) + ";", cmd => Bind(cmd, filter), token);
        }

        /// <inheritdoc />
        public Task<List<BudgetUsageRow>> EnumerateUsageAsync(BudgetUsageFilter filter, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(filter);
            // The first ten characters of a stored time are its day on both providers.
            const string day = "SUBSTR(CAST(created_utc AS TEXT), 1, 10)";
            const string keys = "model, runtime, provider, login_id, cost_currency, " + day + ", CASE WHEN reported_cost IS NULL THEN 0 ELSE 1 END";
            return _Sql.QueryAsync("SELECT model, runtime, provider, login_id, cost_currency, " + day + " AS day, COUNT(*) AS records, "
                + "CAST(SUM(input_tokens) AS BIGINT) AS input_tokens, CAST(SUM(output_tokens) AS BIGINT) AS output_tokens, CAST(SUM(cached_tokens) AS BIGINT) AS cached_tokens, CAST(SUM(total_tokens) AS BIGINT) AS total_tokens, SUM(reported_cost) AS reported_cost "
                + "FROM token_usage" + Where(filter) + " GROUP BY " + keys + ";", cmd => Bind(cmd, filter), reader => new BudgetUsageRow
                {
                    Records = BlackBoxSqlDialect.ReadLong(reader["records"], 0),
                    Usage = new TokenUsageRecord
                    {
                        TenantId = filter.TenantId,
                        Model = reader["model"].ToString() ?? "",
                        Runtime = BlackBoxSqlDialect.ReadString(reader["runtime"]),
                        Provider = BlackBoxSqlDialect.ReadString(reader["provider"]),
                        LoginId = BlackBoxSqlDialect.ReadString(reader["login_id"]),
                        CostCurrency = BlackBoxSqlDialect.ReadString(reader["cost_currency"]),
                        ReportedCost = reader["reported_cost"] is DBNull ? null : Convert.ToDouble(reader["reported_cost"], CultureInfo.InvariantCulture),
                        InputTokens = BlackBoxSqlDialect.ReadLong(reader["input_tokens"], 0),
                        OutputTokens = BlackBoxSqlDialect.ReadLong(reader["output_tokens"], 0),
                        CachedTokens = BlackBoxSqlDialect.ReadLong(reader["cached_tokens"], 0),
                        TotalTokens = BlackBoxSqlDialect.ReadLong(reader["total_tokens"], 0),
                        CreatedUtc = DateTime.ParseExact(reader["day"].ToString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal)
                    }
                }, token);
        }

        /// <inheritdoc />
        public async Task<UsageSnapshotView?> ReadLoginSnapshotAsync(string tenantId, string loginId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(loginId)) throw new ArgumentNullException(nameof(loginId));
            return (await _Sql.QueryAsync("SELECT * FROM usage_snapshots WHERE tenant_id = @tenant_id AND login_id = @login_id AND status = @status ORDER BY captured_utc DESC, id DESC" + _Sql.Page(0, 1) + ";", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@login_id", loginId);
                _Sql.Add(cmd, "@status", UsageSnapshotStatusEnum.Ok.ToString());
            }, reader => new UsageSnapshotView
            {
                Id = reader["id"].ToString(),
                TenantId = tenantId,
                LoginId = loginId,
                Status = UsageSnapshotStatusEnum.Ok,
                CapturedUtc = _Sql.ReadDate(reader["captured_utc"]) ?? DateTime.MinValue,
                ObservedUtc = _Sql.ReadDate(reader["captured_utc"]),
                Windows = UsageWindowsJson.Deserialize(BlackBoxSqlDialect.ReadString(reader["windows_json"]))
            }, token).ConfigureAwait(false)).FirstOrDefault();
        }

        private static long ToMicros(decimal value)
        {
            return (long)Math.Round(value * _Micros);
        }

        private static string Where(BudgetUsageFilter filter)
        {
            List<string> conditions = new List<string> { "tenant_id = @tenant_id" };
            if (filter.EmployeeIds != null)
            {
                string named = filter.EmployeeIds.Count == 0 ? "1 = 0" : "employee_id IN (" + String.Join(", ", filter.EmployeeIds.Select((id, i) => "@employee" + i)) + ")";
                conditions.Add(filter.ExecutiveId == null ? named : "(" + named + " OR executive_id = @executive_id)");
            }

            if (filter.RootLineageId != null) conditions.Add("lineage_id IN (SELECT id FROM lineages WHERE root_lineage_id = @root)");
            if (filter.LoginId != null) conditions.Add("login_id = @login_id");
            if (filter.FromUtc != null) conditions.Add("created_utc >= @from_utc");
            return " WHERE " + String.Join(" AND ", conditions);
        }

        private void Bind(DbCommand cmd, BudgetUsageFilter filter)
        {
            _Sql.Add(cmd, "@tenant_id", filter.TenantId);
            if (filter.EmployeeIds != null)
            {
                for (int i = 0; i < filter.EmployeeIds.Count; i++) _Sql.Add(cmd, "@employee" + i, filter.EmployeeIds[i]);
                if (filter.ExecutiveId != null) _Sql.Add(cmd, "@executive_id", filter.ExecutiveId);
            }

            if (filter.RootLineageId != null) _Sql.Add(cmd, "@root", filter.RootLineageId);
            if (filter.LoginId != null) _Sql.Add(cmd, "@login_id", filter.LoginId);
            if (filter.FromUtc != null) _Sql.AddDate(cmd, "@from_utc", filter.FromUtc);
        }

        private async Task<bool> ChangeAsync(string sql, Action<DbCommand> bind, CancellationToken token)
        {
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, sql, bind, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed > 0;
        }

        private Budget FromReader(DbDataReader reader)
        {
            string scopeId = reader["scope_id"].ToString() ?? "";
            string loginId = reader["login_id"].ToString() ?? "";
            return new Budget
            {
                Id = reader["id"].ToString()!,
                TenantId = reader["tenant_id"].ToString()!,
                Scope = BlackBoxSqlDialect.ReadEnum(reader["scope_kind"], BudgetScopeEnum.Employee),
                ScopeId = scopeId.Length == 0 ? null : scopeId,
                Measure = BlackBoxSqlDialect.ReadEnum(reader["measure"], BudgetMeasureEnum.Tokens),
                LoginId = loginId.Length == 0 ? null : loginId,
                Period = BlackBoxSqlDialect.ReadEnum(reader["period"], BudgetPeriodEnum.Month),
                Limit = BlackBoxSqlDialect.ReadLong(reader["limit_micros"], 0) / _Micros,
                Action = BlackBoxSqlDialect.ReadEnum(reader["action"], BudgetActionEnum.Warn),
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                SetByUserId = BlackBoxSqlDialect.ReadString(reader["set_by_user_id"]),
                WarnedUtc = _Sql.ReadDate(reader["warned_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                LastUpdateUtc = _Sql.ReadDate(reader["last_update_utc"]) ?? DateTime.UtcNow
            };
        }
    }
}
