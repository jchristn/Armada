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
    /// Support messages on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class SupportMessageMethods : ISupportMessageMethods
    {
        private const string _Table = "support_messages";
        private const string _Columns = "id, case_id, author, from_staff, internal, body, created_utc";
        private const string _InsertSql = "INSERT INTO support_messages (id, case_id, author, from_staff, internal, body, created_utc) VALUES (@id, @case_id, @author, @from_staff, @internal, @body, @created_utc)";
        private const string _UpdateSql = "UPDATE support_messages SET case_id = @case_id, author = @author, from_staff = @from_staff, internal = @internal, body = @body, created_utc = @created_utc WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public SupportMessageMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<SupportMessage> CreateAsync(SupportMessage message, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(message);
            await _Runner.ExecuteAsync(_InsertSql, Params(message), token).ConfigureAwait(false);
            return message;
        }

        /// <inheritdoc />
        public Task<List<SupportMessage>> ListByCaseAsync(string caseId, bool includeInternal, CancellationToken token = default)
        {
            string sql = "SELECT " + _Columns + " FROM " + _Table + " WHERE case_id = @case" + (includeInternal ? "" : " AND internal = 0") + " ORDER BY created_utc, id";
            return _Runner.QueryAsync(sql, new Dictionary<string, object?> { { "case", caseId } }, Map, token);
        }

        private static SupportMessage Map(DbDataReader r)
        {
            return new SupportMessage
            {
                Id = Row.Text(r, "id"),
                CaseId = Row.Text(r, "case_id"),
                Author = Row.Text(r, "author"),
                FromStaff = Row.Bool(r, "from_staff"),
                Internal = Row.Bool(r, "internal"),
                Body = Row.Text(r, "body"),
                CreatedUtc = Row.Time(r, "created_utc")
            };
        }

        private static Dictionary<string, object?> Params(SupportMessage x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "case_id", x.CaseId },
                { "author", x.Author },
                { "from_staff", x.FromStaff },
                { "internal", x.Internal },
                { "body", x.Body },
                { "created_utc", x.CreatedUtc }
            };
        }
    }
}
