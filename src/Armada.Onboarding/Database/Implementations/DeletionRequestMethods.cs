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
    /// Deletion requests on SQLite or PostgreSQL. Thread-safe.
    /// </summary>
    public class DeletionRequestMethods : IDeletionRequestMethods
    {
        private const string _Table = "deletion_requests";
        private const string _Columns = "id, account_id, tenant_id, requested_by, requested_utc, purge_after_utc, cancelled, cancelled_utc, completed, completed_utc, receipt, attempts, last_error";
        private const string _InsertSql = "INSERT INTO deletion_requests (id, account_id, tenant_id, requested_by, requested_utc, purge_after_utc, cancelled, cancelled_utc, completed, completed_utc, receipt, attempts, last_error) VALUES (@id, @account_id, @tenant_id, @requested_by, @requested_utc, @purge_after_utc, @cancelled, @cancelled_utc, @completed, @completed_utc, @receipt, @attempts, @last_error)";
        private const string _UpdateSql = "UPDATE deletion_requests SET account_id = @account_id, tenant_id = @tenant_id, requested_by = @requested_by, requested_utc = @requested_utc, purge_after_utc = @purge_after_utc, cancelled = @cancelled, cancelled_utc = @cancelled_utc, completed = @completed, completed_utc = @completed_utc, receipt = @receipt, attempts = @attempts, last_error = @last_error WHERE id = @id";
        private readonly SqlRunner _Runner;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="runner">SQL runner.</param>
        /// <exception cref="ArgumentNullException">The runner is null.</exception>
        public DeletionRequestMethods(SqlRunner runner)
        {
            _Runner = runner ?? throw new ArgumentNullException(nameof(runner));
        }

        /// <inheritdoc />
        public async Task<DeletionRequest> CreateAsync(DeletionRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            await _Runner.ExecuteAsync(_InsertSql, Params(request), token).ConfigureAwait(false);
            return request;
        }

        /// <inheritdoc />
        public Task<DeletionRequest?> ReadLatestByAccountAsync(string accountId, CancellationToken token = default)
        {
            return _Runner.QueryFirstAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE account_id = @account ORDER BY requested_utc DESC", new Dictionary<string, object?> { { "account", accountId } }, Map, token);
        }

        /// <inheritdoc />
        public async Task<DeletionRequest> UpdateAsync(DeletionRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            await _Runner.ExecuteAsync(_UpdateSql, Params(request), token).ConfigureAwait(false);
            return request;
        }

        /// <inheritdoc />
        public Task<List<DeletionRequest>> ListDueAsync(DateTime now, CancellationToken token = default)
        {
            return _Runner.QueryAsync("SELECT " + _Columns + " FROM " + _Table + " WHERE cancelled = 0 AND completed = 0 AND purge_after_utc <= @now ORDER BY purge_after_utc", new Dictionary<string, object?> { { "now", now } }, Map, token);
        }

        private static DeletionRequest Map(DbDataReader r)
        {
            return new DeletionRequest
            {
                Id = Row.Text(r, "id"),
                AccountId = Row.Text(r, "account_id"),
                TenantId = Row.Text(r, "tenant_id"),
                RequestedBy = Row.Text(r, "requested_by"),
                RequestedUtc = Row.Time(r, "requested_utc"),
                PurgeAfterUtc = Row.Time(r, "purge_after_utc"),
                Cancelled = Row.Bool(r, "cancelled"),
                CancelledUtc = Row.TimeOrNull(r, "cancelled_utc"),
                Completed = Row.Bool(r, "completed"),
                CompletedUtc = Row.TimeOrNull(r, "completed_utc"),
                Receipt = Row.TextOrNull(r, "receipt"),
                Attempts = (int)Row.Long(r, "attempts"),
                LastError = Row.TextOrNull(r, "last_error")
            };
        }

        private static Dictionary<string, object?> Params(DeletionRequest x)
        {
            return new Dictionary<string, object?>
            {
                { "id", x.Id },
                { "account_id", x.AccountId },
                { "tenant_id", x.TenantId },
                { "requested_by", x.RequestedBy },
                { "requested_utc", x.RequestedUtc },
                { "purge_after_utc", x.PurgeAfterUtc },
                { "cancelled", x.Cancelled },
                { "cancelled_utc", x.CancelledUtc },
                { "completed", x.Completed },
                { "completed_utc", x.CompletedUtc },
                { "receipt", x.Receipt },
                { "attempts", x.Attempts },
                { "last_error", x.LastError }
            };
        }
    }
}
