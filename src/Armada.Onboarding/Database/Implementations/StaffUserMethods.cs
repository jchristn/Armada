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
    /// Staff users on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class StaffUserMethods : IStaffUserMethods
    {
        private const string _Table = "staff_users";
        private const string _Columns = "id, email, name, password_hash, role, active, created_utc, last_login_utc";
        private const string _InsertSql = "INSERT INTO staff_users (id, email, name, password_hash, role, active, created_utc, last_login_utc) VALUES (@id, @email, @name, @password_hash, @role, @active, @created_utc, @last_login_utc)";
        private const string _UpdateSql = "UPDATE staff_users SET email = @email, name = @name, password_hash = @password_hash, role = @role, active = @active, created_utc = @created_utc, last_login_utc = @last_login_utc WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public StaffUserMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<StaffUser> CreateAsync(StaffUser user, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(user);
            await _Runner.ExecuteAsync(_InsertSql, Params(user), token).ConfigureAwait(false);
            return user;
        }

        /// <inheritdoc />
        public async Task<bool> CreateIfAbsentAsync(StaffUser user, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(user);
            return await _Runner.ExecuteAsync(_InsertSql + " ON CONFLICT (email) DO NOTHING", Params(user), token).ConfigureAwait(false) > 0;
        }

        /// <inheritdoc />
        public Task<StaffUser?> ReadAsync(string id, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE id = @p", new Dictionary<string, object?> { { "p", id } }, Map, token);
        }

        /// <inheritdoc />
        public Task<StaffUser?> ReadByEmailAsync(string email, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE email = @p", new Dictionary<string, object?> { { "p", email } }, Map, token);
        }

        /// <inheritdoc />
        public Task<long> CountAsync(CancellationToken token = default)
        {
            return _Runner.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table, null, token);
        }

        /// <inheritdoc />
        public async Task<StaffUser> UpdateAsync(StaffUser user, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(user);
            await _Runner.ExecuteAsync(_UpdateSql, Params(user), token).ConfigureAwait(false);
            return user;
        }

        private static StaffUser Map(DbDataReader r)
        {
            return new StaffUser
            {
                Id = Row.Text(r, "id"),
                Email = Row.Text(r, "email"),
                Name = Row.TextOrNull(r, "name"),
                PasswordHash = Row.Text(r, "password_hash"),
                Role = Row.Text(r, "role"),
                Active = Row.Bool(r, "active"),
                CreatedUtc = Row.Time(r, "created_utc"),
                LastLoginUtc = Row.TimeOrNull(r, "last_login_utc")
            };
        }

        private static Dictionary<string, object?> Params(StaffUser x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "email", x.Email },
                { "name", x.Name },
                { "password_hash", x.PasswordHash },
                { "role", x.Role },
                { "active", x.Active },
                { "created_utc", x.CreatedUtc },
                { "last_login_utc", x.LastLoginUtc }
            };
        }
    }
}
