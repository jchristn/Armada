namespace Armada.Onboarding.Database.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Database.Interfaces;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Accounts on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class AccountMethods : IAccountMethods
    {
        private const string _Table = "accounts";
        private const string _Columns = "id, tenant_id, tenant_name, admiral_id, owner_user_id, owner_email, plan_name, state, state_reason, staff_hold, created_utc, last_update_utc";
        private const string _InsertSql = "INSERT INTO accounts (id, tenant_id, tenant_name, admiral_id, owner_user_id, owner_email, plan_name, state, state_reason, staff_hold, created_utc, last_update_utc) VALUES (@id, @tenant_id, @tenant_name, @admiral_id, @owner_user_id, @owner_email, @plan_name, @state, @state_reason, @staff_hold, @created_utc, @last_update_utc)";
        private const string _UpdateSql = "UPDATE accounts SET tenant_id = @tenant_id, tenant_name = @tenant_name, admiral_id = @admiral_id, owner_user_id = @owner_user_id, owner_email = @owner_email, plan_name = @plan_name, state = @state, state_reason = @state_reason, staff_hold = @staff_hold, created_utc = @created_utc, last_update_utc = @last_update_utc WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public AccountMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<Account> CreateAsync(Account account, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            await _Runner.ExecuteAsync(_InsertSql, Params(account), token).ConfigureAwait(false);
            return account;
        }

        /// <inheritdoc />
        public Task<Account?> ReadAsync(string id, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE id = @id", new Dictionary<string, object?> { { "id", id } }, Map, token);
        }

        /// <inheritdoc />
        public Task<Account?> ReadByTenantAsync(string tenantId, string? admiralId, CancellationToken token = default)
        {
            string sql = "SELECT " + _Columns + " FROM " + _Table + " WHERE tenant_id = @tenant" + (admiralId != null ? " AND admiral_id = @admiral" : "") + " ORDER BY created_utc DESC";
            return _Runner.QueryFirstAsync(sql, new Dictionary<string, object?> { { "tenant", tenantId }, { "admiral", admiralId } }, Map, token);
        }

        /// <inheritdoc />
        public Task<List<Account>> ListByOwnerEmailAsync(string email, CancellationToken token = default)
        {
            return _Runner.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE owner_email = @email ORDER BY created_utc", new Dictionary<string, object?> { { "email", email } }, Map, token);
        }

        /// <inheritdoc />
        public async Task<Account> UpdateAsync(Account account, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(account);
            await _Runner.ExecuteAsync(_UpdateSql, Params(account), token).ConfigureAwait(false);
            return account;
        }

        /// <inheritdoc />
        public async Task<PagedResult<Account>> EnumerateAsync(string? search, int pageNumber, int pageSize, CancellationToken token = default)
        {
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 500);
            string where = "";
            Dictionary<string, object?> p = new Dictionary<string, object?>();
            if (!String.IsNullOrWhiteSpace(search))
            {
                where = " WHERE LOWER(tenant_name) LIKE @search OR LOWER(owner_email) LIKE @search OR tenant_id = @exact OR id = @exact";
                p["search"] = "%" + search.Trim().ToLowerInvariant() + "%";
                p["exact"] = search.Trim();
            }

            long total = await _Runner.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where, p, token).ConfigureAwait(false);
            p["limit"] = (long)pageSize;
            p["offset"] = (long)(pageNumber - 1) * pageSize;
            List<Account> rows = await _Runner.QueryAsync("SELECT " + _Columns + " FROM " + _Table + where + " ORDER BY created_utc DESC LIMIT @limit OFFSET @offset", p, Map, token).ConfigureAwait(false);
            return new PagedResult<Account> { PageNumber = pageNumber, PageSize = pageSize, TotalRecords = total, TotalPages = (int)((total + pageSize - 1) / pageSize), Objects = rows };
        }

        /// <inheritdoc />
        public Task<List<Account>> ListAllAsync(CancellationToken token = default)
        {
            return _Runner.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " ORDER BY created_utc", null, Map, token);
        }

        private static Account Map(DbDataReader r)
        {
            return new Account
            {
                Id = Row.Text(r, "id"),
                TenantId = Row.Text(r, "tenant_id"),
                TenantName = Row.Text(r, "tenant_name"),
                AdmiralId = Row.Text(r, "admiral_id"),
                OwnerUserId = Row.TextOrNull(r, "owner_user_id"),
                OwnerEmail = Row.Text(r, "owner_email"),
                PlanName = Row.Text(r, "plan_name"),
                State = Row.Enum(r, "state", AccountStateEnum.Active),
                StateReason = Row.TextOrNull(r, "state_reason"),
                StaffHold = Row.Bool(r, "staff_hold"),
                CreatedUtc = Row.Time(r, "created_utc"),
                LastUpdateUtc = Row.Time(r, "last_update_utc")
            };
        }

        private static Dictionary<string, object?> Params(Account x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "tenant_id", x.TenantId },
                { "tenant_name", x.TenantName },
                { "admiral_id", x.AdmiralId },
                { "owner_user_id", x.OwnerUserId },
                { "owner_email", x.OwnerEmail },
                { "plan_name", x.PlanName },
                { "state", x.State },
                { "state_reason", x.StateReason },
                { "staff_hold", x.StaffHold },
                { "created_utc", x.CreatedUtc },
                { "last_update_utc", x.LastUpdateUtc }
            };
        }
    }
}
