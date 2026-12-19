namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for guard events.
    /// </summary>
    public interface IGuardEventMethods
    {
        /// <summary>
        /// Store a trip.
        /// </summary>
        /// <param name="guardEvent">Trip.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trip.</returns>
        Task<GuardEvent> CreateAsync(GuardEvent guardEvent, CancellationToken token = default);

        /// <summary>
        /// Read a page.
        /// </summary>
        /// <param name="query">Paging, order and created-time filters.</param>
        /// <param name="filter">Caller visibility.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<GuardEvent>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, GuardEventCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// Whether a guard tripped for an organization since a time.
        /// </summary>
        /// <param name="guard">The guard.</param>
        /// <param name="employeeId">Executive of the organization.</param>
        /// <param name="sinceUtc">Start of the period.</param>
        /// <param name="subject">Only trips about this subject, or null for any.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it did.</returns>
        Task<bool> ExistsSinceAsync(GuardEnum guard, string? employeeId, DateTime sinceUtc, string? subject = null, CancellationToken token = default);

        /// <summary>
        /// The newest missions and turns of a lineage, oldest first, for the chain of a trip.
        /// </summary>
        /// <param name="lineageId">Lineage id.</param>
        /// <param name="limit">Most acts to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The acts.</returns>
        Task<List<GuardAct>> ReadActsAsync(string lineageId, int limit, CancellationToken token = default);
    }
}
