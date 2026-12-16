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
    /// Invitations on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class InvitationMethods : IInvitationMethods
    {
        private const string _Table = "invitations";
        private const string _Columns = "id, account_id, tenant_id, email, first_name, last_name, is_tenant_admin, token_hash, created_by, created_utc, expires_utc, accepted_utc, revoked_utc";
        private const string _InsertSql = "INSERT INTO invitations (id, account_id, tenant_id, email, first_name, last_name, is_tenant_admin, token_hash, created_by, created_utc, expires_utc, accepted_utc, revoked_utc) VALUES (@id, @account_id, @tenant_id, @email, @first_name, @last_name, @is_tenant_admin, @token_hash, @created_by, @created_utc, @expires_utc, @accepted_utc, @revoked_utc)";
        private const string _UpdateSql = "UPDATE invitations SET account_id = @account_id, tenant_id = @tenant_id, email = @email, first_name = @first_name, last_name = @last_name, is_tenant_admin = @is_tenant_admin, token_hash = @token_hash, created_by = @created_by, created_utc = @created_utc, expires_utc = @expires_utc, accepted_utc = @accepted_utc, revoked_utc = @revoked_utc WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public InvitationMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<Invitation> CreateAsync(Invitation invitation, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(invitation);
            await _Runner.ExecuteAsync(_InsertSql, Params(invitation), token).ConfigureAwait(false);
            return invitation;
        }

        /// <inheritdoc />
        public Task<Invitation?> ReadAsync(string id, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE id = @p", new Dictionary<string, object?> { { "p", id } }, Map, token);
        }

        /// <inheritdoc />
        public Task<Invitation?> ReadByTokenHashAsync(string tokenHash, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE token_hash = @p", new Dictionary<string, object?> { { "p", tokenHash } }, Map, token);
        }

        /// <inheritdoc />
        public Task<List<Invitation>> ListByAccountAsync(string accountId, CancellationToken token = default)
        {
            return _Runner.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE account_id = @account AND revoked_utc IS NULL ORDER BY created_utc DESC", new Dictionary<string, object?> { { "account", accountId } }, Map, token);
        }

        /// <inheritdoc />
        public async Task<bool> TryAcceptAsync(string id, DateTime now, CancellationToken token = default)
        {
            string sql = "UPDATE " + _Table + " SET accepted_utc = @now WHERE id = @id AND accepted_utc IS NULL AND revoked_utc IS NULL AND expires_utc > @now";
            return await _Runner.ExecuteAsync(sql, new Dictionary<string, object?> { { "id", id }, { "now", now } }, token).ConfigureAwait(false) == 1;
        }

        /// <inheritdoc />
        public async Task<Invitation> UpdateAsync(Invitation invitation, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(invitation);
            await _Runner.ExecuteAsync(_UpdateSql, Params(invitation), token).ConfigureAwait(false);
            return invitation;
        }

        private static Invitation Map(DbDataReader r)
        {
            return new Invitation
            {
                Id = Row.Text(r, "id"),
                AccountId = Row.Text(r, "account_id"),
                TenantId = Row.Text(r, "tenant_id"),
                Email = Row.Text(r, "email"),
                FirstName = Row.TextOrNull(r, "first_name"),
                LastName = Row.TextOrNull(r, "last_name"),
                IsTenantAdmin = Row.Bool(r, "is_tenant_admin"),
                TokenHash = Row.Text(r, "token_hash"),
                CreatedBy = Row.TextOrNull(r, "created_by"),
                CreatedUtc = Row.Time(r, "created_utc"),
                ExpiresUtc = Row.Time(r, "expires_utc"),
                AcceptedUtc = Row.TimeOrNull(r, "accepted_utc"),
                RevokedUtc = Row.TimeOrNull(r, "revoked_utc")
            };
        }

        private static Dictionary<string, object?> Params(Invitation x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "account_id", x.AccountId },
                { "tenant_id", x.TenantId },
                { "email", x.Email },
                { "first_name", x.FirstName },
                { "last_name", x.LastName },
                { "is_tenant_admin", x.IsTenantAdmin },
                { "token_hash", x.TokenHash },
                { "created_by", x.CreatedBy },
                { "created_utc", x.CreatedUtc },
                { "expires_utc", x.ExpiresUtc },
                { "accepted_utc", x.AcceptedUtc },
                { "revoked_utc", x.RevokedUtc }
            };
        }
    }
}
