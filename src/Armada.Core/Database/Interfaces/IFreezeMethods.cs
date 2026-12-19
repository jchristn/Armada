namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for freezes.
    /// </summary>
    public interface IFreezeMethods
    {
        /// <summary>
        /// Store a freeze.
        /// </summary>
        /// <param name="freeze">Freeze.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The freeze.</returns>
        Task<Freeze> CreateAsync(Freeze freeze, CancellationToken token = default);

        /// <summary>
        /// Read a freeze.
        /// </summary>
        /// <param name="id">Freeze id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The freeze, or null.</returns>
        Task<Freeze?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read a page. A tenant sees its own freezes and those of the server.
        /// </summary>
        /// <param name="query">Paging, order and created-time filters.</param>
        /// <param name="filter">Caller visibility.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<Freeze>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, FreezeCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// The freezes that hold something now, oldest first.
        /// </summary>
        /// <param name="tenantId">Tenant whose freezes and those of the server are returned, or null for every one.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Freezes.</returns>
        Task<List<Freeze>> EnumerateActiveAsync(string? tenantId, CancellationToken token = default);

        /// <summary>
        /// Release a freeze that still holds.
        /// </summary>
        /// <param name="id">Freeze id.</param>
        /// <param name="userId">The person who releases it.</param>
        /// <param name="from">Client it is released from.</param>
        /// <param name="reason">Why.</param>
        /// <param name="releasedUtc">When (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it held until now.</returns>
        Task<bool> ReleaseAsync(string id, string? userId, string? from, string? reason, DateTime releasedUtc, CancellationToken token = default);

        /// <summary>
        /// How often a person released a freeze that a guard placed on a scope.
        /// </summary>
        /// <param name="guard">The guard.</param>
        /// <param name="scopeId">Lineage or employee that was frozen.</param>
        /// <param name="sinceUtc">Only freezes placed since.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Count.</returns>
        Task<long> CountGuardReleasesAsync(GuardEnum guard, string scopeId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// How many freezes of one budget people released since a time.
        /// </summary>
        /// <param name="budgetId">Budget id.</param>
        /// <param name="sinceUtc">Counted from here, by when the freeze was placed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        /// <exception cref="ArgumentNullException">budgetId is empty.</exception>
        Task<long> CountBudgetReleasesAsync(string budgetId, DateTime sinceUtc, CancellationToken token = default);
    }
}
