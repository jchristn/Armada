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
    /// Support cases on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class SupportCaseMethods : ISupportCaseMethods
    {
        private const string _Table = "support_cases";
        private const string _Columns = "id, account_id, tenant_id, user_id, user_email, category, subject, description, status, assigned_to, diagnostics, created_utc, last_update_utc";
        private const string _InsertSql = "INSERT INTO support_cases (id, account_id, tenant_id, user_id, user_email, category, subject, description, status, assigned_to, diagnostics, created_utc, last_update_utc) VALUES (@id, @account_id, @tenant_id, @user_id, @user_email, @category, @subject, @description, @status, @assigned_to, @diagnostics, @created_utc, @last_update_utc)";
        private const string _UpdateSql = "UPDATE support_cases SET account_id = @account_id, tenant_id = @tenant_id, user_id = @user_id, user_email = @user_email, category = @category, subject = @subject, description = @description, status = @status, assigned_to = @assigned_to, diagnostics = @diagnostics, created_utc = @created_utc, last_update_utc = @last_update_utc WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public SupportCaseMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<SupportCase> CreateAsync(SupportCase supportCase, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(supportCase);
            await _Runner.ExecuteAsync(_InsertSql, Params(supportCase), token).ConfigureAwait(false);
            return supportCase;
        }

        /// <inheritdoc />
        public Task<SupportCase?> ReadAsync(string id, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE id = @p", new Dictionary<string, object?> { { "p", id } }, Map, token);
        }

        /// <inheritdoc />
        public async Task<SupportCase> UpdateAsync(SupportCase supportCase, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(supportCase);
            await _Runner.ExecuteAsync(_UpdateSql, Params(supportCase), token).ConfigureAwait(false);
            return supportCase;
        }

        /// <inheritdoc />
        public Task<List<SupportCase>> ListAsync(string? tenantId, string? userId, SupportCaseStatusEnum? status, CancellationToken token = default)
        {
            List<string> where = new List<string>();
            Dictionary<string, object?> p = new Dictionary<string, object?>();
            if (tenantId != null) { where.Add("tenant_id = @tenant"); p["tenant"] = tenantId; }
            if (userId != null) { where.Add("user_id = @user"); p["user"] = userId; }
            if (status != null) { where.Add("status = @status"); p["status"] = status.Value; }
            string sql = "SELECT " + _Columns + " FROM " + _Table + (where.Count > 0 ? " WHERE " + String.Join(" AND ", where) : "") + " ORDER BY last_update_utc DESC";
            return _Runner.QueryAsync(sql, p, Map, token);
        }

        private static SupportCase Map(DbDataReader r)
        {
            return new SupportCase
            {
                Id = Row.Text(r, "id"),
                AccountId = Row.TextOrNull(r, "account_id"),
                TenantId = Row.TextOrNull(r, "tenant_id"),
                UserId = Row.TextOrNull(r, "user_id"),
                UserEmail = Row.Text(r, "user_email"),
                Category = Row.Enum(r, "category", SupportCaseCategoryEnum.Other),
                Subject = Row.Text(r, "subject"),
                Description = Row.TextOrNull(r, "description"),
                Status = Row.Enum(r, "status", SupportCaseStatusEnum.Open),
                AssignedTo = Row.TextOrNull(r, "assigned_to"),
                Diagnostics = Row.TextOrNull(r, "diagnostics"),
                CreatedUtc = Row.Time(r, "created_utc"),
                LastUpdateUtc = Row.Time(r, "last_update_utc")
            };
        }

        private static Dictionary<string, object?> Params(SupportCase x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "account_id", x.AccountId },
                { "tenant_id", x.TenantId },
                { "user_id", x.UserId },
                { "user_email", x.UserEmail },
                { "category", x.Category },
                { "subject", x.Subject },
                { "description", x.Description },
                { "status", x.Status },
                { "assigned_to", x.AssignedTo },
                { "diagnostics", x.Diagnostics },
                { "created_utc", x.CreatedUtc },
                { "last_update_utc", x.LastUpdateUtc }
            };
        }
    }
}
