namespace Armada.Onboarding.Database.Implementations
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Database.Interfaces;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Account users on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class AccountUserMethods : IAccountUserMethods
    {
        private const string _Table = "account_users";
        private const string _Columns = "tenant_id, user_id, email, account_id, last_seen_utc";
        private const string _InsertSql = "INSERT INTO account_users (tenant_id, user_id, email, account_id, last_seen_utc) VALUES (@tenant_id, @user_id, @email, @account_id, @last_seen_utc)";
        private const string _UpdateSql = "UPDATE account_users SET user_id = @user_id, email = @email, account_id = @account_id, last_seen_utc = @last_seen_utc WHERE tenant_id = @tenant_id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public AccountUserMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public Task UpsertAsync(AccountUser user, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(user);
            string sql = _InsertSql + " ON CONFLICT (tenant_id, user_id) DO UPDATE SET email = @email, account_id = @account_id, last_seen_utc = @last_seen_utc";
            return _Runner.ExecuteAsync(sql, Params(user), token);
        }

        /// <inheritdoc />
        public Task<List<AccountUser>> ListByEmailAsync(string email, CancellationToken token = default)
        {
            return _Runner.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE email = @email ORDER BY last_seen_utc DESC", new Dictionary<string, object?> { { "email", email } }, Map, token);
        }

        /// <inheritdoc />
        public Task<AccountUser?> ReadAsync(string tenantId, string email, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE tenant_id = @tenant AND email = @email", new Dictionary<string, object?> { { "tenant", tenantId }, { "email", email } }, Map, token);
        }

        /// <inheritdoc />
        public Task DeleteByTenantAsync(string tenantId, CancellationToken token = default)
        {
            return _Runner.ExecuteAsync("DELETE FROM " + _Table + " WHERE tenant_id = @tenant", new Dictionary<string, object?> { { "tenant", tenantId } }, token);
        }

        private static AccountUser Map(DbDataReader r)
        {
            return new AccountUser
            {
                TenantId = Row.Text(r, "tenant_id"),
                UserId = Row.Text(r, "user_id"),
                Email = Row.Text(r, "email"),
                AccountId = Row.TextOrNull(r, "account_id"),
                LastSeenUtc = Row.Time(r, "last_seen_utc")
            };
        }

        private static Dictionary<string, object?> Params(AccountUser x)
        {
            return new Dictionary<string, object?>
            {
                { "tenant_id", x.TenantId },
                { "user_id", x.UserId },
                { "email", x.Email },
                { "account_id", x.AccountId },
                { "last_seen_utc", x.LastSeenUtc }
            };
        }
    }
}
