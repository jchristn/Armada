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
    /// Freeze persistence, the same SQL for both providers.
    /// </summary>
    internal sealed class FreezeMethods : IFreezeMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        internal FreezeMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<Freeze> CreateAsync(Freeze freeze, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(freeze);
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => _Sql.ExecuteAsync(conn, tx, "INSERT INTO freezes (id, tenant_id, scope_kind, scope_id, reason, cancel_running, placed_by_kind, placed_by_user_id, placed_by_employee_id, guard, placed_from, created_utc, released_utc, released_by_user_id, released_from, release_reason, budget_id) "
                + "VALUES (@id, @tenant_id, @scope_kind, @scope_id, @reason, @cancel_running, @placed_by_kind, @placed_by_user_id, @placed_by_employee_id, @guard, @placed_from, @created_utc, @released_utc, @released_by_user_id, @released_from, @release_reason, @budget_id);", cmd =>
            {
                _Sql.Add(cmd, "@id", freeze.Id);
                _Sql.Add(cmd, "@tenant_id", freeze.TenantId);
                _Sql.Add(cmd, "@scope_kind", freeze.Scope.ToString());
                _Sql.Add(cmd, "@scope_id", freeze.ScopeId);
                _Sql.Add(cmd, "@reason", freeze.Reason);
                _Sql.Add(cmd, "@cancel_running", freeze.Cancel ? 1 : 0);
                _Sql.Add(cmd, "@placed_by_kind", freeze.PlacedBy.ToString());
                _Sql.Add(cmd, "@placed_by_user_id", freeze.PlacedByUserId);
                _Sql.Add(cmd, "@placed_by_employee_id", freeze.PlacedByEmployeeId);
                _Sql.Add(cmd, "@guard", freeze.Guard?.ToString());
                _Sql.Add(cmd, "@placed_from", freeze.PlacedFrom);
                _Sql.AddDate(cmd, "@created_utc", freeze.CreatedUtc);
                _Sql.AddDate(cmd, "@released_utc", freeze.ReleasedUtc);
                _Sql.Add(cmd, "@released_by_user_id", freeze.ReleasedByUserId);
                _Sql.Add(cmd, "@released_from", freeze.ReleasedFrom);
                _Sql.Add(cmd, "@release_reason", freeze.ReleaseReason);
                _Sql.Add(cmd, "@budget_id", freeze.BudgetId);
            }, token), token).ConfigureAwait(false);
            return freeze;
        }

        /// <inheritdoc />
        public async Task<Freeze?> ReadAsync(string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await _Sql.QueryAsync("SELECT * FROM freezes WHERE id = @id;", cmd => _Sql.Add(cmd, "@id", id), FromReader, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<Freeze>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, FreezeCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            ArgumentNullException.ThrowIfNull(filter);
            query.BindTo(filter, criteria);
            List<string> conditions = new List<string>();
            List<QueryParameter> parameters = new List<QueryParameter>();
            if (filter.RestrictTenant)
            {
                conditions.Add("(tenant_id = @tenant_id OR tenant_id IS NULL)");
                parameters.Add(new QueryParameter("@tenant_id", filter.TenantId));
            }
            if (criteria?.State != null) conditions.Add(criteria.State == FreezeStateEnum.Active ? "released_utc IS NULL" : "released_utc IS NOT NULL");
            if (criteria?.Scope != null)
            {
                conditions.Add("scope_kind = @scope_kind");
                parameters.Add(new QueryParameter("@scope_kind", criteria.Scope.Value.ToString()));
            }
            if (criteria?.ScopeId != null)
            {
                conditions.Add("scope_id = @scope_id");
                parameters.Add(new QueryParameter("@scope_id", criteria.ScopeId));
            }
            if (criteria?.PlacedBy != null)
            {
                conditions.Add("placed_by_kind = @placed_by_kind");
                parameters.Add(new QueryParameter("@placed_by_kind", criteria.PlacedBy.Value.ToString()));
            }
            ScopedEnumerationSqlQuery sql = ScopedEnumerationQueryBuilder.Build(query, new ScopedEnumerationFilter(), false, conditions);
            sql.Parameters.AddRange(parameters);
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM freezes" + sql.Where + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), token).ConfigureAwait(false);
            List<Freeze> page = await _Sql.QueryAsync("SELECT * FROM freezes" + sql.Where + sql.OrderBy + _Sql.Page(query.Offset, query.Limit) + ";", cmd => SqlParameterBinder.Bind(_Sql, cmd, sql.Parameters), FromReader, token).ConfigureAwait(false);
            return EnumerationResult<Freeze>.Create(query, page, total);
        }

        /// <inheritdoc />
        public Task<List<Freeze>> EnumerateActiveAsync(string? tenantId, CancellationToken token = default)
        {
            return _Sql.QueryAsync("SELECT * FROM freezes WHERE released_utc IS NULL" + (tenantId == null ? "" : " AND (tenant_id = @tenant_id OR tenant_id IS NULL)") + " ORDER BY created_utc, id;", cmd =>
            {
                if (tenantId != null) _Sql.Add(cmd, "@tenant_id", tenantId);
            }, FromReader, token);
        }

        /// <inheritdoc />
        public async Task<bool> ReleaseAsync(string id, string? userId, string? from, string? reason, DateTime releasedUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            int changed = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                changed = await _Sql.ExecuteAsync(conn, tx, "UPDATE freezes SET released_utc = @released_utc, released_by_user_id = @user_id, released_from = @released_from, release_reason = @reason WHERE id = @id AND released_utc IS NULL;", cmd =>
                {
                    _Sql.Add(cmd, "@id", id);
                    _Sql.Add(cmd, "@user_id", userId);
                    _Sql.Add(cmd, "@released_from", from);
                    _Sql.Add(cmd, "@reason", reason);
                    _Sql.AddDate(cmd, "@released_utc", releasedUtc);
                }, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return changed > 0;
        }

        /// <inheritdoc />
        public Task<long> CountGuardReleasesAsync(GuardEnum guard, string scopeId, DateTime sinceUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(scopeId)) throw new ArgumentNullException(nameof(scopeId));
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM freezes WHERE guard = @guard AND scope_id = @scope_id AND released_utc IS NOT NULL AND created_utc >= @since;", cmd =>
            {
                _Sql.Add(cmd, "@guard", guard.ToString());
                _Sql.Add(cmd, "@scope_id", scopeId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token);
        }

        /// <inheritdoc />
        public Task<long> CountBudgetReleasesAsync(string budgetId, DateTime sinceUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(budgetId)) throw new ArgumentNullException(nameof(budgetId));
            return _Sql.ScalarLongAsync("SELECT COUNT(*) FROM freezes WHERE budget_id = @budget_id AND released_utc IS NOT NULL AND created_utc >= @since;", cmd =>
            {
                _Sql.Add(cmd, "@budget_id", budgetId);
                _Sql.AddDate(cmd, "@since", sinceUtc);
            }, token);
        }

        private Freeze FromReader(DbDataReader reader)
        {
            return new Freeze
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                Scope = BlackBoxSqlDialect.ReadEnum(reader["scope_kind"], FreezeScopeEnum.Tenant),
                ScopeId = BlackBoxSqlDialect.ReadString(reader["scope_id"]),
                Reason = reader["reason"].ToString() ?? "",
                Cancel = BlackBoxSqlDialect.ReadBool(reader["cancel_running"], false),
                PlacedBy = BlackBoxSqlDialect.ReadEnum(reader["placed_by_kind"], FreezePlacerEnum.Person),
                PlacedByUserId = BlackBoxSqlDialect.ReadString(reader["placed_by_user_id"]),
                PlacedByEmployeeId = BlackBoxSqlDialect.ReadString(reader["placed_by_employee_id"]),
                Guard = BlackBoxSqlDialect.ReadNullableEnum<GuardEnum>(reader["guard"]),
                PlacedFrom = BlackBoxSqlDialect.ReadString(reader["placed_from"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.UtcNow,
                ReleasedUtc = _Sql.ReadDate(reader["released_utc"]),
                ReleasedByUserId = BlackBoxSqlDialect.ReadString(reader["released_by_user_id"]),
                ReleasedFrom = BlackBoxSqlDialect.ReadString(reader["released_from"]),
                ReleaseReason = BlackBoxSqlDialect.ReadString(reader["release_reason"]),
                BudgetId = BlackBoxSqlDialect.ReadString(reader["budget_id"])
            };
        }
    }
}
