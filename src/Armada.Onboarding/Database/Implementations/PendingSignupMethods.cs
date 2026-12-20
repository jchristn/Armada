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
    /// Pending sign-ups on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class PendingSignupMethods : IPendingSignupMethods
    {
        private const string _Table = "pending_signups";
        private const string _Columns = "id, email, first_name, last_name, tenant_name, password_encrypted, code_id, code_redeemed, plan_name, verification_token_hash, expires_utc, idempotency_key, attempts, status, last_error, verified_utc, claim_utc, account_id, ip_address, created_utc, last_update_utc";
        private const string _InsertSql = "INSERT INTO pending_signups (id, email, first_name, last_name, tenant_name, password_encrypted, code_id, code_redeemed, plan_name, verification_token_hash, expires_utc, idempotency_key, attempts, status, last_error, verified_utc, claim_utc, account_id, ip_address, created_utc, last_update_utc) VALUES (@id, @email, @first_name, @last_name, @tenant_name, @password_encrypted, @code_id, @code_redeemed, @plan_name, @verification_token_hash, @expires_utc, @idempotency_key, @attempts, @status, @last_error, @verified_utc, @claim_utc, @account_id, @ip_address, @created_utc, @last_update_utc)";
        private const string _UpdateSql = "UPDATE pending_signups SET email = @email, first_name = @first_name, last_name = @last_name, tenant_name = @tenant_name, password_encrypted = @password_encrypted, code_id = @code_id, code_redeemed = @code_redeemed, plan_name = @plan_name, verification_token_hash = @verification_token_hash, expires_utc = @expires_utc, idempotency_key = @idempotency_key, attempts = @attempts, status = @status, last_error = @last_error, verified_utc = @verified_utc, claim_utc = @claim_utc, account_id = @account_id, ip_address = @ip_address, created_utc = @created_utc, last_update_utc = @last_update_utc WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public PendingSignupMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<PendingSignup> CreateAsync(PendingSignup signup, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(signup);
            await _Runner.ExecuteAsync(_InsertSql, Params(signup), token).ConfigureAwait(false);
            return signup;
        }

        /// <inheritdoc />
        public Task<PendingSignup?> ReadAsync(string id, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE id = @id", new Dictionary<string, object?> { { "id", id } }, Map, token);
        }

        /// <inheritdoc />
        public Task<PendingSignup?> ReadByTokenHashAsync(string tokenHash, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE verification_token_hash = @hash", new Dictionary<string, object?> { { "hash", tokenHash } }, Map, token);
        }

        /// <inheritdoc />
        public Task<PendingSignup?> ReadLatestOpenByEmailAsync(string email, CancellationToken token = default)
        {
            Dictionary<string, object?> p = new Dictionary<string, object?> { { "email", email }, { "status", PendingSignupStatusEnum.Pending } };
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE email = @email AND status = @status AND verified_utc IS NULL ORDER BY created_utc DESC", p, Map, token);
        }

        /// <inheritdoc />
        public async Task<PendingSignup> UpdateAsync(PendingSignup signup, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(signup);
            await _Runner.ExecuteAsync(_UpdateSql, Params(signup), token).ConfigureAwait(false);
            return signup;
        }

        /// <inheritdoc />
        public async Task<bool> TryRenewLinkAsync(string id, string tokenHash, DateTime expiresUtc, DateTime now, CancellationToken token = default)
        {
            Dictionary<string, object?> p = new Dictionary<string, object?>
            {
                { "id", id }, { "hash", tokenHash }, { "expires", expiresUtc }, { "now", now }, { "pending", PendingSignupStatusEnum.Pending }
            };
            string sql = "UPDATE " + _Table + " SET verification_token_hash = @hash, expires_utc = @expires, last_update_utc = @now WHERE id = @id AND status = @pending AND verified_utc IS NULL";
            return await _Runner.ExecuteAsync(sql, p, token).ConfigureAwait(false) == 1;
        }

        /// <inheritdoc />
        public async Task<bool> SetVerifiedAsync(string id, DateTime now, CancellationToken token = default)
        {
            Dictionary<string, object?> p = new Dictionary<string, object?> { { "id", id }, { "now", now } };
            return await _Runner.ExecuteAsync("UPDATE " + _Table + " SET verified_utc = @now, last_update_utc = @now WHERE id = @id AND verified_utc IS NULL", p, token).ConfigureAwait(false) == 1;
        }

        /// <inheritdoc />
        public async Task<bool> TryClaimAsync(string id, DateTime now, DateTime staleBefore, CancellationToken token = default)
        {
            Dictionary<string, object?> p = new Dictionary<string, object?>
            {
                { "id", id }, { "now", now }, { "stale", staleBefore },
                { "provisioning", PendingSignupStatusEnum.Provisioning }, { "pending", PendingSignupStatusEnum.Pending }
            };
            string sql = "UPDATE " + _Table + " SET status = @provisioning, claim_utc = @now, last_update_utc = @now WHERE id = @id AND (status = @pending OR (status = @provisioning AND (claim_utc IS NULL OR claim_utc < @stale)))";
            return await _Runner.ExecuteAsync(sql, p, token).ConfigureAwait(false) == 1;
        }

        /// <inheritdoc />
        public Task<List<PendingSignup>> ListRetryableAsync(int maxAttempts, DateTime staleBefore, CancellationToken token = default)
        {
            Dictionary<string, object?> p = new Dictionary<string, object?>
            {
                { "max", (long)maxAttempts }, { "stale", staleBefore },
                { "provisioning", PendingSignupStatusEnum.Provisioning }, { "pending", PendingSignupStatusEnum.Pending }
            };
            string sql = "SELECT " + _Columns + " FROM " + _Table + " WHERE verified_utc IS NOT NULL AND attempts < @max AND (status = @pending OR (status = @provisioning AND (claim_utc IS NULL OR claim_utc < @stale))) ORDER BY created_utc";
            return _Runner.QueryAsync(sql, p, Map, token);
        }

        /// <inheritdoc />
        public Task<int> SupersedeOpenAsync(string email, string exceptId, CancellationToken token = default)
        {
            Dictionary<string, object?> p = new Dictionary<string, object?>
            {
                { "email", email }, { "except", exceptId }, { "pending", PendingSignupStatusEnum.Pending }, { "superseded", PendingSignupStatusEnum.Superseded }
            };
            return _Runner.ExecuteAsync("UPDATE " + _Table + " SET status = @superseded, verification_token_hash = NULL, password_encrypted = NULL WHERE email = @email AND id <> @except AND status = @pending AND verified_utc IS NULL", p, token);
        }

        private static PendingSignup Map(DbDataReader r)
        {
            return new PendingSignup
            {
                Id = Row.Text(r, "id"),
                Email = Row.Text(r, "email"),
                FirstName = Row.TextOrNull(r, "first_name"),
                LastName = Row.TextOrNull(r, "last_name"),
                TenantName = Row.Text(r, "tenant_name"),
                PasswordEncrypted = Row.TextOrNull(r, "password_encrypted"),
                CodeId = Row.TextOrNull(r, "code_id"),
                CodeRedeemed = Row.Bool(r, "code_redeemed"),
                PlanName = Row.Text(r, "plan_name"),
                VerificationTokenHash = Row.TextOrNull(r, "verification_token_hash"),
                ExpiresUtc = Row.Time(r, "expires_utc"),
                IdempotencyKey = Row.Text(r, "idempotency_key"),
                Attempts = (int)Row.Long(r, "attempts"),
                Status = Row.Enum(r, "status", PendingSignupStatusEnum.Pending),
                LastError = Row.TextOrNull(r, "last_error"),
                VerifiedUtc = Row.TimeOrNull(r, "verified_utc"),
                ClaimUtc = Row.TimeOrNull(r, "claim_utc"),
                AccountId = Row.TextOrNull(r, "account_id"),
                IpAddress = Row.TextOrNull(r, "ip_address"),
                CreatedUtc = Row.Time(r, "created_utc"),
                LastUpdateUtc = Row.Time(r, "last_update_utc")
            };
        }

        private static Dictionary<string, object?> Params(PendingSignup x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "email", x.Email },
                { "first_name", x.FirstName },
                { "last_name", x.LastName },
                { "tenant_name", x.TenantName },
                { "password_encrypted", x.PasswordEncrypted },
                { "code_id", x.CodeId },
                { "code_redeemed", x.CodeRedeemed },
                { "plan_name", x.PlanName },
                { "verification_token_hash", x.VerificationTokenHash },
                { "expires_utc", x.ExpiresUtc },
                { "idempotency_key", x.IdempotencyKey },
                { "attempts", x.Attempts },
                { "status", x.Status },
                { "last_error", x.LastError },
                { "verified_utc", x.VerifiedUtc },
                { "claim_utc", x.ClaimUtc },
                { "account_id", x.AccountId },
                { "ip_address", x.IpAddress },
                { "created_utc", x.CreatedUtc },
                { "last_update_utc", x.LastUpdateUtc }
            };
        }
    }
}
