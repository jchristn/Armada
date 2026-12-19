namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Disputes over findings (AG-7.6).
    /// </summary>
    public interface IDisputeMethods
    {
        /// <summary>
        /// Create a dispute.
        /// </summary>
        /// <param name="dispute">Dispute.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dispute.</returns>
        Task<Dispute> CreateAsync(Dispute dispute, CancellationToken token = default);

        /// <summary>
        /// Read one.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The record, or null.</returns>
        Task<Dispute?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read one page, newest first.
        /// </summary>
        /// <param name="query">Paging.</param>
        /// <param name="filter">What the caller may see.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<Dispute>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, DisputeCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// Those that are open, the longest held first.
        /// </summary>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The records.</returns>
        Task<List<Dispute>> EnumerateOpenAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// Save a change, but only while the dispute is open and still held by the one expected.
        /// </summary>
        /// <param name="dispute">Dispute with its new values.</param>
        /// <param name="expectedHolderEmployeeId">The employee it waited for, or null for a person.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was saved.</returns>
        Task<bool> TryUpdateAsync(Dispute dispute, string? expectedHolderEmployeeId, CancellationToken token = default);

        /// <summary>
        /// The decided dispute over the same finding in the same lineage.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="lineageId">Lineage, or null.</param>
        /// <param name="findingKey">What makes it the same finding.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dispute, or null.</returns>
        Task<Dispute?> FindDecidedAsync(string? tenantId, string? lineageId, string findingKey, CancellationToken token = default);

        /// <summary>
        /// How many disputes there were in some lineages.
        /// </summary>
        /// <param name="lineageIds">Lineages.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountByLineagesAsync(IReadOnlyList<string> lineageIds, CancellationToken token = default);
    }
}
