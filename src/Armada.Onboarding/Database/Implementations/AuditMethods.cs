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
    /// Audit log on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class AuditMethods : IAuditMethods
    {
        private const string _Table = "audit_log";
        private const string _Columns = "id, account_id, actor_type, actor_id, actor_email, action, detail, ip_address, created_utc";
        private const string _InsertSql = "INSERT INTO audit_log (id, account_id, actor_type, actor_id, actor_email, action, detail, ip_address, created_utc) VALUES (@id, @account_id, @actor_type, @actor_id, @actor_email, @action, @detail, @ip_address, @created_utc)";
        private const string _UpdateSql = "UPDATE audit_log SET account_id = @account_id, actor_type = @actor_type, actor_id = @actor_id, actor_email = @actor_email, action = @action, detail = @detail, ip_address = @ip_address, created_utc = @created_utc WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public AuditMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public Task CreateAsync(AuditEntry entry, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(entry);
            return _Runner.ExecuteAsync(_InsertSql, Params(entry), token);
        }

        /// <inheritdoc />
        public async Task<PagedResult<AuditEntry>> EnumerateAsync(string? accountId, int pageNumber, int pageSize, CancellationToken token = default)
        {
            pageNumber = Math.Max(1, pageNumber);
            pageSize = Math.Clamp(pageSize, 1, 500);
            string where = accountId != null ? " WHERE account_id = @account" : "";
            Dictionary<string, object?> p = new Dictionary<string, object?> { { "account", accountId } };
            long total = await _Runner.ScalarLongAsync("SELECT COUNT(*) FROM " + _Table + where, p, token).ConfigureAwait(false);
            p["limit"] = (long)pageSize;
            p["offset"] = (long)(pageNumber - 1) * pageSize;
            List<AuditEntry> rows = await _Runner.QueryAsync("SELECT " + _Columns + " FROM " + _Table + where + " ORDER BY created_utc DESC, id DESC LIMIT @limit OFFSET @offset", p, Map, token).ConfigureAwait(false);
            return new PagedResult<AuditEntry> { PageNumber = pageNumber, PageSize = pageSize, TotalRecords = total, TotalPages = (int)((total + pageSize - 1) / pageSize), Objects = rows };
        }

        private static AuditEntry Map(DbDataReader r)
        {
            return new AuditEntry
            {
                Id = Row.Text(r, "id"),
                AccountId = Row.TextOrNull(r, "account_id"),
                ActorType = Row.Text(r, "actor_type"),
                ActorId = Row.TextOrNull(r, "actor_id"),
                ActorEmail = Row.TextOrNull(r, "actor_email"),
                Action = Row.Text(r, "action"),
                Detail = Row.TextOrNull(r, "detail"),
                IpAddress = Row.TextOrNull(r, "ip_address"),
                CreatedUtc = Row.Time(r, "created_utc")
            };
        }

        private static Dictionary<string, object?> Params(AuditEntry x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "account_id", x.AccountId },
                { "actor_type", x.ActorType },
                { "actor_id", x.ActorId },
                { "actor_email", x.ActorEmail },
                { "action", x.Action },
                { "detail", x.Detail },
                { "ip_address", x.IpAddress },
                { "created_utc", x.CreatedUtc }
            };
        }
    }
}
