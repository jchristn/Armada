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
    /// Authority items on both providers. The SQL is shared and the dialect supplies the rest. Thread safe.
    /// </summary>
    public sealed class AuthorityItemMethods : IAuthorityItemMethods
    {
        private readonly BlackBoxSqlDialect _Sql;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="sql">Provider dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        public AuthorityItemMethods(BlackBoxSqlDialect sql)
        {
            _Sql = sql ?? throw new ArgumentNullException(nameof(sql));
        }

        /// <inheritdoc />
        public async Task<AuthorityItem> CreateAsync(AuthorityItem item, CancellationToken token = default)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (String.IsNullOrEmpty(item.TenantId)) throw new ArgumentException("An authority item needs a tenant.", nameof(item));
            if (String.IsNullOrEmpty(item.EmployeeId)) throw new ArgumentException("An authority item needs an employee.", nameof(item));
            await _Sql.WriteAsync((DbConnection conn, DbTransaction tx) => InsertAsync(_Sql, conn, tx, item, token), token).ConfigureAwait(false);
            return item;
        }

        internal static async Task InsertAsync(BlackBoxSqlDialect sql, DbConnection conn, DbTransaction tx, AuthorityItem item, CancellationToken token)
        {
            await sql.ExecuteAsync(conn, tx,
                "INSERT INTO employee_authority_items (id, tenant_id, employee_id, kind, delegable, parallel_limit, headcount_limit, depth_limit, retune_limit, retune_period_hours, trial_required, after_untrusted, rate_per_hour, granted_by_user_id, granted_by_employee_id, source_item_id, reason, expires_utc, revoked_utc, revoked_by_user_id, stopped_notice_utc, created_utc) "
                + "VALUES (@id, @tenant_id, @employee_id, @kind, @delegable, @parallel_limit, @headcount_limit, @depth_limit, @retune_limit, @retune_period_hours, @trial_required, @after_untrusted, @rate_per_hour, @granted_by_user_id, @granted_by_employee_id, @source_item_id, @reason, @expires_utc, NULL, NULL, NULL, @created_utc);", cmd =>
                {
                    sql.Add(cmd, "@id", item.Id);
                    sql.Add(cmd, "@tenant_id", item.TenantId);
                    sql.Add(cmd, "@employee_id", item.EmployeeId);
                    sql.Add(cmd, "@kind", item.Kind.ToString());
                    sql.Add(cmd, "@delegable", item.Delegable ? 1 : 0);
                    sql.Add(cmd, "@parallel_limit", item.ParallelLimit);
                    sql.Add(cmd, "@headcount_limit", item.HeadcountLimit);
                    sql.Add(cmd, "@depth_limit", item.DepthLimit);
                    sql.Add(cmd, "@retune_limit", item.RetuneLimit);
                    sql.Add(cmd, "@retune_period_hours", item.RetunePeriodHours);
                    sql.Add(cmd, "@trial_required", item.TrialRequired ? 1 : 0);
                    sql.Add(cmd, "@after_untrusted", item.AfterUntrusted ? 1 : 0);
                    sql.Add(cmd, "@rate_per_hour", item.RatePerHour);
                    sql.Add(cmd, "@granted_by_user_id", item.GrantedByUserId);
                    sql.Add(cmd, "@granted_by_employee_id", item.GrantedByEmployeeId);
                    sql.Add(cmd, "@source_item_id", item.SourceItemId);
                    sql.Add(cmd, "@reason", item.Reason);
                    sql.AddDate(cmd, "@expires_utc", item.ExpiresUtc);
                    sql.AddDate(cmd, "@created_utc", item.CreatedUtc);
                }, token).ConfigureAwait(false);
            foreach (AuthorityScope scope in item.Scopes)
            {
                await sql.ExecuteAsync(conn, tx, "INSERT INTO employee_authority_scopes (item_id, scope_kind, scope_value, tenant_id) VALUES (@item_id, @scope_kind, @scope_value, @tenant_id);", cmd =>
                {
                    sql.Add(cmd, "@item_id", item.Id);
                    sql.Add(cmd, "@scope_kind", scope.Kind.ToString());
                    sql.Add(cmd, "@scope_value", scope.Value);
                    sql.Add(cmd, "@tenant_id", item.TenantId);
                }, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        public async Task<AuthorityItem?> ReadAsync(string tenantId, string id, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return (await QueryAsync("id = @id AND tenant_id = @tenant_id", "", cmd =>
            {
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, token).ConfigureAwait(false)).FirstOrDefault();
        }

        /// <inheritdoc />
        public Task<List<AuthorityItem>> EnumerateHeldAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return QueryAsync("tenant_id = @tenant_id AND employee_id = @employee_id AND revoked_utc IS NULL", " ORDER BY created_utc, id", cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@employee_id", employeeId);
            }, token);
        }

        /// <inheritdoc />
        public Task<List<AuthorityItem>> EnumerateByGrantorAsync(string userId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            return QueryAsync("granted_by_user_id = @user_id AND revoked_utc IS NULL", " ORDER BY created_utc, id", cmd => _Sql.Add(cmd, "@user_id", userId), token);
        }

        /// <inheritdoc />
        public async Task<EnumerationResult<AuthorityItem>> EnumerateAsync(string tenantId, string employeeId, EnumerationQuery query, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            if (query == null) throw new ArgumentNullException(nameof(query));
            query.BindTo(tenantId, employeeId);
            string where = "tenant_id = @tenant_id AND employee_id = @employee_id";
            if (query.CreatedAfter.HasValue) where += " AND created_utc > @created_after";
            if (query.CreatedBefore.HasValue) where += " AND created_utc < @created_before";
            Action<DbCommand> bind = cmd =>
            {
                _Sql.Add(cmd, "@tenant_id", tenantId);
                _Sql.Add(cmd, "@employee_id", employeeId);
                if (query.CreatedAfter.HasValue) _Sql.AddDate(cmd, "@created_after", query.CreatedAfter);
                if (query.CreatedBefore.HasValue) _Sql.AddDate(cmd, "@created_before", query.CreatedBefore);
            };
            long total = await _Sql.ScalarLongAsync("SELECT COUNT(*) FROM employee_authority_items WHERE " + where + ";", bind, token).ConfigureAwait(false);
            string direction = query.Order == EnumerationOrderEnum.CreatedAscending ? "ASC" : "DESC";
            List<AuthorityItem> page = await QueryAsync(where, " ORDER BY created_utc " + direction + ", id " + direction + _Sql.Page(query.Offset, query.Limit), bind, token).ConfigureAwait(false);
            return EnumerationResult<AuthorityItem>.Create(query, page, total);
        }

        /// <inheritdoc />
        public async Task<bool> RevokeAsync(string tenantId, string id, string? userId, DateTime revokedUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return await UpdateOneAsync("UPDATE employee_authority_items SET revoked_utc = @now, revoked_by_user_id = @user_id WHERE id = @id AND tenant_id = @tenant_id AND revoked_utc IS NULL;", cmd =>
            {
                _Sql.AddDate(cmd, "@now", revokedUtc);
                _Sql.Add(cmd, "@user_id", userId);
                _Sql.Add(cmd, "@id", id);
                _Sql.Add(cmd, "@tenant_id", tenantId);
            }, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<bool> MarkStoppedNoticeAsync(string id, DateTime noticeUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return UpdateOneAsync("UPDATE employee_authority_items SET stopped_notice_utc = @now WHERE id = @id AND stopped_notice_utc IS NULL;", cmd =>
            {
                _Sql.AddDate(cmd, "@now", noticeUtc);
                _Sql.Add(cmd, "@id", id);
            }, token);
        }

        private async Task<bool> UpdateOneAsync(string sql, Action<DbCommand> bind, CancellationToken token)
        {
            int rows = 0;
            await _Sql.WriteAsync(async (DbConnection conn, DbTransaction tx) =>
            {
                rows = await _Sql.ExecuteAsync(conn, tx, sql, bind, token).ConfigureAwait(false);
            }, token).ConfigureAwait(false);
            return rows > 0;
        }

        // The items and their scopes are read in two statements. An item is never written again but for its revocation, and
        // its scopes never change, so the two cannot disagree.
        private async Task<List<AuthorityItem>> QueryAsync(string where, string tail, Action<DbCommand> bind, CancellationToken token)
        {
            List<AuthorityItem> items = await _Sql.QueryAsync("SELECT * FROM employee_authority_items WHERE " + where + tail + ";", bind, FromReader, token).ConfigureAwait(false);
            if (items.Count == 0) return items;
            Dictionary<string, AuthorityItem> byId = items.ToDictionary(i => i.Id, StringComparer.Ordinal);
            string names = String.Join(", ", items.Select((AuthorityItem item, int index) => "@item" + index));
            await _Sql.QueryAsync("SELECT item_id, scope_kind, scope_value FROM employee_authority_scopes WHERE item_id IN (" + names + ") ORDER BY scope_kind, scope_value;", cmd =>
            {
                for (int i = 0; i < items.Count; i++) _Sql.Add(cmd, "@item" + i, items[i].Id);
            }, reader =>
            {
                AuthorityScope scope = new AuthorityScope(Enum.Parse<AuthorityScopeKindEnum>(reader["scope_kind"].ToString()!), reader["scope_value"].ToString()!);
                byId[reader["item_id"].ToString()!].Scopes.Add(scope);
                return scope;
            }, token).ConfigureAwait(false);
            return items;
        }

        private AuthorityItem FromReader(DbDataReader reader)
        {
            return new AuthorityItem
            {
                Id = reader["id"].ToString()!,
                TenantId = BlackBoxSqlDialect.ReadString(reader["tenant_id"]),
                EmployeeId = reader["employee_id"].ToString()!,
                Kind = Enum.Parse<AuthorityKindEnum>(reader["kind"].ToString()!),
                Delegable = BlackBoxSqlDialect.ReadBool(reader["delegable"], false),
                ParallelLimit = BlackBoxSqlDialect.ReadNullableInt(reader["parallel_limit"]),
                HeadcountLimit = BlackBoxSqlDialect.ReadNullableInt(reader["headcount_limit"]),
                DepthLimit = BlackBoxSqlDialect.ReadNullableInt(reader["depth_limit"]),
                RetuneLimit = BlackBoxSqlDialect.ReadNullableInt(reader["retune_limit"]),
                RetunePeriodHours = BlackBoxSqlDialect.ReadNullableInt(reader["retune_period_hours"]),
                TrialRequired = BlackBoxSqlDialect.ReadBool(reader["trial_required"], false),
                AfterUntrusted = BlackBoxSqlDialect.ReadBool(reader["after_untrusted"], false),
                RatePerHour = BlackBoxSqlDialect.ReadNullableInt(reader["rate_per_hour"]),
                GrantedByUserId = BlackBoxSqlDialect.ReadString(reader["granted_by_user_id"]),
                GrantedByEmployeeId = BlackBoxSqlDialect.ReadString(reader["granted_by_employee_id"]),
                SourceItemId = BlackBoxSqlDialect.ReadString(reader["source_item_id"]),
                Reason = BlackBoxSqlDialect.ReadString(reader["reason"]),
                ExpiresUtc = _Sql.ReadDate(reader["expires_utc"]),
                RevokedUtc = _Sql.ReadDate(reader["revoked_utc"]),
                RevokedByUserId = BlackBoxSqlDialect.ReadString(reader["revoked_by_user_id"]),
                StoppedNoticeUtc = _Sql.ReadDate(reader["stopped_notice_utc"]),
                CreatedUtc = _Sql.ReadDate(reader["created_utc"]) ?? DateTime.MinValue
            };
        }
    }
}
