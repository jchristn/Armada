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
    /// Sign-up codes on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class SignupCodeMethods : ISignupCodeMethods
    {
        private const string _Table = "signup_codes";
        private const string _Columns = "id, code_hash, label, plan_name, max_uses, uses, expires_utc, active, created_utc, created_by";
        private const string _InsertSql = "INSERT INTO signup_codes (id, code_hash, label, plan_name, max_uses, uses, expires_utc, active, created_utc, created_by) VALUES (@id, @code_hash, @label, @plan_name, @max_uses, @uses, @expires_utc, @active, @created_utc, @created_by)";
        private const string _UpdateSql = "UPDATE signup_codes SET code_hash = @code_hash, label = @label, plan_name = @plan_name, max_uses = @max_uses, uses = @uses, expires_utc = @expires_utc, active = @active, created_utc = @created_utc, created_by = @created_by WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public SignupCodeMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<SignupCode> CreateAsync(SignupCode code, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(code);
            await _Runner.ExecuteAsync(_InsertSql, Params(code), token).ConfigureAwait(false);
            return code;
        }

        /// <inheritdoc />
        public Task<SignupCode?> ReadAsync(string id, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE id = @id", new Dictionary<string, object?> { { "id", id } }, Map, token);
        }

        /// <inheritdoc />
        public Task<SignupCode?> ReadByHashAsync(string codeHash, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE code_hash = @hash", new Dictionary<string, object?> { { "hash", codeHash } }, Map, token);
        }

        /// <inheritdoc />
        public Task<List<SignupCode>> ListAsync(CancellationToken token = default)
        {
            return _Runner.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " ORDER BY created_utc DESC", null, Map, token);
        }

        /// <inheritdoc />
        public async Task<bool> DeactivateAsync(string id, CancellationToken token = default)
        {
            return await _Runner.ExecuteAsync("UPDATE " + _Table + " SET active = 0 WHERE id = @id", new Dictionary<string, object?> { { "id", id } }, token).ConfigureAwait(false) > 0;
        }

        /// <inheritdoc />
        public async Task<bool> TryRedeemAsync(string id, DateTime now, CancellationToken token = default)
        {
            // One conditional UPDATE: concurrent redemptions race in the database, and exactly MaxUses of them see a row.
            string sql = "UPDATE " + _Table + " SET uses = uses + 1 WHERE id = @id AND active = 1 AND (max_uses IS NULL OR uses < max_uses) AND (expires_utc IS NULL OR expires_utc > @now)";
            return await _Runner.ExecuteAsync(sql, new Dictionary<string, object?> { { "id", id }, { "now", now } }, token).ConfigureAwait(false) == 1;
        }

        private static SignupCode Map(DbDataReader r)
        {
            return new SignupCode
            {
                Id = Row.Text(r, "id"),
                CodeHash = Row.Text(r, "code_hash"),
                Label = Row.TextOrNull(r, "label"),
                PlanName = Row.TextOrNull(r, "plan_name"),
                MaxUses = Row.IntOrNull(r, "max_uses"),
                Uses = (int)Row.Long(r, "uses"),
                ExpiresUtc = Row.TimeOrNull(r, "expires_utc"),
                Active = Row.Bool(r, "active"),
                CreatedUtc = Row.Time(r, "created_utc"),
                CreatedBy = Row.TextOrNull(r, "created_by")
            };
        }

        private static Dictionary<string, object?> Params(SignupCode x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "code_hash", x.CodeHash },
                { "label", x.Label },
                { "plan_name", x.PlanName },
                { "max_uses", x.MaxUses },
                { "uses", x.Uses },
                { "expires_utc", x.ExpiresUtc },
                { "active", x.Active },
                { "created_utc", x.CreatedUtc },
                { "created_by", x.CreatedBy }
            };
        }
    }
}
