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
    /// Portal sessions on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class SessionMethods : ISessionMethods
    {
        private const string _Table = "sessions";
        private const string _Columns = "id, token_hash, kind, user_id, tenant_id, tenant_name, email, first_name, last_name, is_tenant_admin, account_id, admiral_id, admiral_token, restricted, state_reason, staff_user_id, csrf_token, ip_address, created_utc, last_seen_utc, expires_utc";
        private const string _InsertSql = "INSERT INTO sessions (id, token_hash, kind, user_id, tenant_id, tenant_name, email, first_name, last_name, is_tenant_admin, account_id, admiral_id, admiral_token, restricted, state_reason, staff_user_id, csrf_token, ip_address, created_utc, last_seen_utc, expires_utc) VALUES (@id, @token_hash, @kind, @user_id, @tenant_id, @tenant_name, @email, @first_name, @last_name, @is_tenant_admin, @account_id, @admiral_id, @admiral_token, @restricted, @state_reason, @staff_user_id, @csrf_token, @ip_address, @created_utc, @last_seen_utc, @expires_utc)";
        private const string _UpdateSql = "UPDATE sessions SET token_hash = @token_hash, kind = @kind, user_id = @user_id, tenant_id = @tenant_id, tenant_name = @tenant_name, email = @email, first_name = @first_name, last_name = @last_name, is_tenant_admin = @is_tenant_admin, account_id = @account_id, admiral_id = @admiral_id, admiral_token = @admiral_token, restricted = @restricted, state_reason = @state_reason, staff_user_id = @staff_user_id, csrf_token = @csrf_token, ip_address = @ip_address, created_utc = @created_utc, last_seen_utc = @last_seen_utc, expires_utc = @expires_utc WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public SessionMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<PortalSession> CreateAsync(PortalSession session, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            await _Runner.ExecuteAsync(_InsertSql, Params(session), token).ConfigureAwait(false);
            return session;
        }

        /// <inheritdoc />
        public Task<PortalSession?> ReadByTokenHashAsync(string tokenHash, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE token_hash = @p", new Dictionary<string, object?> { { "p", tokenHash } }, Map, token);
        }

        /// <inheritdoc />
        public async Task<PortalSession> UpdateAsync(PortalSession session, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            await _Runner.ExecuteAsync(_UpdateSql, Params(session), token).ConfigureAwait(false);
            return session;
        }

        /// <inheritdoc />
        public Task DeleteAsync(string id, CancellationToken token = default)
        {
            return _Runner.ExecuteAsync("DELETE FROM " + _Table + " WHERE id = @id", new Dictionary<string, object?> { { "id", id } }, token);
        }

        /// <inheritdoc />
        public Task<int> DeleteByUserAsync(string tenantId, string userId, CancellationToken token = default)
        {
            return _Runner.ExecuteAsync("DELETE FROM " + _Table + " WHERE tenant_id = @tenant AND user_id = @user", new Dictionary<string, object?> { { "tenant", tenantId }, { "user", userId } }, token);
        }

        /// <inheritdoc />
        public Task<int> DeleteByTenantAsync(string tenantId, CancellationToken token = default)
        {
            return _Runner.ExecuteAsync("DELETE FROM " + _Table + " WHERE tenant_id = @tenant", new Dictionary<string, object?> { { "tenant", tenantId } }, token);
        }

        /// <inheritdoc />
        public Task<int> RestrictByTenantAsync(string tenantId, CancellationToken token = default)
        {
            return _Runner.ExecuteAsync("UPDATE " + _Table + " SET restricted = 1, admiral_token = NULL WHERE tenant_id = @tenant AND kind = 'User'", new Dictionary<string, object?> { { "tenant", tenantId } }, token);
        }

        /// <inheritdoc />
        public Task<int> DeleteExpiredAsync(DateTime now, CancellationToken token = default)
        {
            return _Runner.ExecuteAsync("DELETE FROM " + _Table + " WHERE expires_utc <= @now", new Dictionary<string, object?> { { "now", now } }, token);
        }

        private static PortalSession Map(DbDataReader r)
        {
            return new PortalSession
            {
                Id = Row.Text(r, "id"),
                TokenHash = Row.Text(r, "token_hash"),
                Kind = Row.Enum(r, "kind", SessionKindEnum.User),
                UserId = Row.TextOrNull(r, "user_id"),
                TenantId = Row.TextOrNull(r, "tenant_id"),
                TenantName = Row.TextOrNull(r, "tenant_name"),
                Email = Row.TextOrNull(r, "email"),
                FirstName = Row.TextOrNull(r, "first_name"),
                LastName = Row.TextOrNull(r, "last_name"),
                IsTenantAdmin = Row.Bool(r, "is_tenant_admin"),
                AccountId = Row.TextOrNull(r, "account_id"),
                AdmiralId = Row.TextOrNull(r, "admiral_id"),
                AdmiralTokenEncrypted = Row.TextOrNull(r, "admiral_token"),
                Restricted = Row.Bool(r, "restricted"),
                StateReason = Row.TextOrNull(r, "state_reason"),
                StaffUserId = Row.TextOrNull(r, "staff_user_id"),
                CsrfToken = Row.Text(r, "csrf_token"),
                IpAddress = Row.TextOrNull(r, "ip_address"),
                CreatedUtc = Row.Time(r, "created_utc"),
                LastSeenUtc = Row.Time(r, "last_seen_utc"),
                ExpiresUtc = Row.Time(r, "expires_utc")
            };
        }

        private static Dictionary<string, object?> Params(PortalSession x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "token_hash", x.TokenHash },
                { "kind", x.Kind },
                { "user_id", x.UserId },
                { "tenant_id", x.TenantId },
                { "tenant_name", x.TenantName },
                { "email", x.Email },
                { "first_name", x.FirstName },
                { "last_name", x.LastName },
                { "is_tenant_admin", x.IsTenantAdmin },
                { "account_id", x.AccountId },
                { "admiral_id", x.AdmiralId },
                { "admiral_token", x.AdmiralTokenEncrypted },
                { "restricted", x.Restricted },
                { "state_reason", x.StateReason },
                { "staff_user_id", x.StaffUserId },
                { "csrf_token", x.CsrfToken },
                { "ip_address", x.IpAddress },
                { "created_utc", x.CreatedUtc },
                { "last_seen_utc", x.LastSeenUtc },
                { "expires_utc", x.ExpiresUtc }
            };
        }
    }
}
