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
    /// Admirals on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class AdmiralMethods : IAdmiralMethods
    {
        private const string _Table = "admirals";
        private const string _Columns = "id, name, base_url, region, credential_reference, accepting_signups, created_utc";
        private const string _InsertSql = "INSERT INTO admirals (id, name, base_url, region, credential_reference, accepting_signups, created_utc) VALUES (@id, @name, @base_url, @region, @credential_reference, @accepting_signups, @created_utc)";
        private const string _UpdateSql = "UPDATE admirals SET name = @name, base_url = @base_url, region = @region, credential_reference = @credential_reference, accepting_signups = @accepting_signups, created_utc = @created_utc WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public AdmiralMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public Task UpsertAsync(AdmiralRecord admiral, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(admiral);
            string sql = _InsertSql + " ON CONFLICT (id) DO UPDATE SET name = @name, base_url = @base_url, region = @region, credential_reference = @credential_reference, accepting_signups = @accepting_signups";
            return _Runner.ExecuteAsync(sql, Params(admiral), token);
        }

        /// <inheritdoc />
        public Task<List<AdmiralRecord>> ListAsync(CancellationToken token = default)
        {
            return _Runner.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " ORDER BY id", null, Map, token);
        }

        private static AdmiralRecord Map(DbDataReader r)
        {
            return new AdmiralRecord
            {
                Id = Row.Text(r, "id"),
                Name = Row.Text(r, "name"),
                BaseUrl = Row.Text(r, "base_url"),
                Region = Row.TextOrNull(r, "region"),
                CredentialReference = Row.Text(r, "credential_reference"),
                AcceptingSignups = Row.Bool(r, "accepting_signups"),
                CreatedUtc = Row.Time(r, "created_utc")
            };
        }

        private static Dictionary<string, object?> Params(AdmiralRecord x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "name", x.Name },
                { "base_url", x.BaseUrl },
                { "region", x.Region },
                { "credential_reference", x.CredentialReference },
                { "accepting_signups", x.AcceptingSignups },
                { "created_utc", x.CreatedUtc }
            };
        }
    }
}
