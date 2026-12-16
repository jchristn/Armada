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
    /// One-time tokens on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class OneTimeTokenMethods : IOneTimeTokenMethods
    {
        private const string _Table = "one_time_tokens";
        private const string _Columns = "id, purpose, token_hash, tenant_id, user_id, email, new_email, expires_utc, used_utc, created_utc";
        private const string _InsertSql = "INSERT INTO one_time_tokens (id, purpose, token_hash, tenant_id, user_id, email, new_email, expires_utc, used_utc, created_utc) VALUES (@id, @purpose, @token_hash, @tenant_id, @user_id, @email, @new_email, @expires_utc, @used_utc, @created_utc)";
        private const string _UpdateSql = "UPDATE one_time_tokens SET purpose = @purpose, token_hash = @token_hash, tenant_id = @tenant_id, user_id = @user_id, email = @email, new_email = @new_email, expires_utc = @expires_utc, used_utc = @used_utc, created_utc = @created_utc WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public OneTimeTokenMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<OneTimeToken> CreateAsync(OneTimeToken item, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            await _Runner.ExecuteAsync(_InsertSql, Params(item), token).ConfigureAwait(false);
            return item;
        }

        /// <inheritdoc />
        public Task<OneTimeToken?> ReadByTokenHashAsync(string tokenHash, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE token_hash = @p", new Dictionary<string, object?> { { "p", tokenHash } }, Map, token);
        }

        /// <inheritdoc />
        public async Task<bool> TryUseAsync(string id, DateTime now, CancellationToken token = default)
        {
            string sql = "UPDATE " + _Table + " SET used_utc = @now WHERE id = @id AND used_utc IS NULL AND expires_utc > @now";
            return await _Runner.ExecuteAsync(sql, new Dictionary<string, object?> { { "id", id }, { "now", now } }, token).ConfigureAwait(false) == 1;
        }

        private static OneTimeToken Map(DbDataReader r)
        {
            return new OneTimeToken
            {
                Id = Row.Text(r, "id"),
                Purpose = Row.Enum(r, "purpose", OneTimeTokenPurposeEnum.PasswordReset),
                TokenHash = Row.Text(r, "token_hash"),
                TenantId = Row.Text(r, "tenant_id"),
                UserId = Row.Text(r, "user_id"),
                Email = Row.Text(r, "email"),
                NewEmail = Row.TextOrNull(r, "new_email"),
                ExpiresUtc = Row.Time(r, "expires_utc"),
                UsedUtc = Row.TimeOrNull(r, "used_utc"),
                CreatedUtc = Row.Time(r, "created_utc")
            };
        }

        private static Dictionary<string, object?> Params(OneTimeToken x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "purpose", x.Purpose },
                { "token_hash", x.TokenHash },
                { "tenant_id", x.TenantId },
                { "user_id", x.UserId },
                { "email", x.Email },
                { "new_email", x.NewEmail },
                { "expires_utc", x.ExpiresUtc },
                { "used_utc", x.UsedUtc },
                { "created_utc", x.CreatedUtc }
            };
        }
    }
}
