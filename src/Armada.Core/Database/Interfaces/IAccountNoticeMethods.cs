namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the notices of accounts changed from outside their tenant.
    /// </summary>
    public interface IAccountNoticeMethods
    {
        /// <summary>
        /// Store a notice.
        /// </summary>
        /// <param name="notice">Notice.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored notice.</returns>
        Task<AccountNotice> CreateAsync(AccountNotice notice, CancellationToken token = default);

        /// <summary>
        /// Read a notice.
        /// </summary>
        /// <param name="id">Notice id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The notice, or null.</returns>
        Task<AccountNotice?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Remove a notice whose change was not made after all.
        /// </summary>
        /// <param name="id">Notice id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task DeleteAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Record that the emails were sent. The first time stays.
        /// </summary>
        /// <param name="id">Notice id.</param>
        /// <param name="sentUtc">When.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task MarkSentAsync(string id, DateTime sentUtc, CancellationToken token = default);

        /// <summary>
        /// The notice that holds an account back the longest.
        /// </summary>
        /// <param name="userId">User.</param>
        /// <param name="nowUtc">Now (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The notice, or null when nothing holds the account.</returns>
        Task<AccountNotice?> ReadHoldAsync(string userId, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// List notices, newest first unless the query says otherwise.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="userId">Only those of this account, or null for all.</param>
        /// <param name="unsentOnly">Only those whose emails were not sent.</param>
        /// <param name="query">Paging, order and creation time filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        Task<EnumerationResult<AccountNotice>> EnumerateAsync(string? tenantId, string? userId, bool unsentOnly, EnumerationQuery query, CancellationToken token = default);
    }
}
