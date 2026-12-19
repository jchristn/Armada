namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for lineages, the people they run for and their counters.
    /// </summary>
    public interface ILineageMethods
    {
        /// <summary>
        /// Store a lineage with its people.
        /// </summary>
        /// <param name="lineage">Lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lineage.</returns>
        Task<Lineage> CreateAsync(Lineage lineage, CancellationToken token = default);

        /// <summary>
        /// Read a lineage with its people.
        /// </summary>
        /// <param name="id">Lineage id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lineage, or null.</returns>
        Task<Lineage?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// The newest lineage that is not closed and was started by the given thing.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="rootKind">What started it.</param>
        /// <param name="rootReference">Id of what started it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lineage, or null.</returns>
        Task<Lineage?> FindOpenAsync(string? tenantId, LineageRootKindEnum rootKind, string rootReference, CancellationToken token = default);

        /// <summary>
        /// Read a page. A filter restricted to a viewer returns the lineages that run for that person.
        /// </summary>
        /// <param name="query">Paging, order and created-time filters.</param>
        /// <param name="filter">Caller visibility.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<Lineage>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, LineageCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// Store the trace context of a lineage that has none.
        /// </summary>
        /// <param name="id">Lineage id.</param>
        /// <param name="traceParent">W3C traceparent of the root span.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The context that is stored, which is another one when somebody was first.</returns>
        Task<string> SetTraceParentAsync(string id, string traceParent, CancellationToken token = default);

        /// <summary>
        /// Add a person the lineage runs for. Adding one twice does nothing.
        /// </summary>
        /// <param name="id">Lineage id.</param>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="userId">User id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task AddUserAsync(string id, string? tenantId, string userId, CancellationToken token = default);

        /// <summary>
        /// Count new work, and open the lineage again when it was closed.
        /// </summary>
        /// <param name="id">Lineage id.</param>
        /// <param name="missions">Missions added.</param>
        /// <param name="turns">Turns added.</param>
        /// <param name="hop">Highest hop of the new work.</param>
        /// <param name="depth">Greatest depth of the new work.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task AddWorkAsync(string id, int missions, int turns, int hop, int depth, CancellationToken token = default);

        /// <summary>
        /// Add up the counters of every lineage under a root.
        /// </summary>
        /// <param name="rootLineageId">Root lineage id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The totals.</returns>
        Task<LineageTotals> ReadTotalsAsync(string rootLineageId, CancellationToken token = default);

        /// <summary>
        /// Close an open lineage.
        /// </summary>
        /// <param name="id">Lineage id.</param>
        /// <param name="userId">The person who closes it, or null when its work finished.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was open.</returns>
        Task<bool> CloseAsync(string id, string? userId, CancellationToken token = default);

        /// <summary>
        /// Whether a lineage has an unfinished mission or voyage, or opened a lineage that is not closed.
        /// </summary>
        /// <param name="id">Lineage id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it has.</returns>
        Task<bool> HasUnfinishedWorkAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Mark every open lineage under a root as frozen, or every frozen one as open.
        /// </summary>
        /// <param name="rootLineageId">Root lineage id.</param>
        /// <param name="frozen">Whether a freeze holds them.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Ids of the lineages that changed.</returns>
        Task<List<string>> SetFrozenAsync(string rootLineageId, bool frozen, CancellationToken token = default);

        /// <summary>
        /// Open lineages with no unfinished mission or voyage and no lineage of their own that is still open.
        /// </summary>
        /// <param name="quietSinceUtc">Only those that got no work since.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Lineages.</returns>
        Task<List<Lineage>> EnumerateFinishedAsync(DateTime quietSinceUtc, int limit, CancellationToken token = default);

        /// <summary>
        /// Open the closed lineages that have an unfinished mission again, as after a restart of a failed mission.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Ids of the lineages opened.</returns>
        Task<List<string>> ReopenUnfinishedAsync(CancellationToken token = default);

        /// <summary>
        /// Open root lineages, oldest first, that run under an executive or in which an employee handed work on.
        /// </summary>
        /// <param name="createdBeforeUtc">Only those opened before.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Lineages.</returns>
        Task<List<Lineage>> EnumerateRootsAsync(DateTime createdBeforeUtc, int limit, CancellationToken token = default);

        /// <summary>
        /// Ids of the lineages that are not closed under a root, or under any of the given executives.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="rootLineageId">Root lineage id, or null.</param>
        /// <param name="rootEmployeeIds">Executives, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Lineage ids.</returns>
        Task<List<string>> EnumerateIdsAsync(string? tenantId, string? rootLineageId, List<string>? rootEmployeeIds, CancellationToken token = default);

        /// <summary>
        /// Every lineage under a root, the root and closed ones included.
        /// </summary>
        /// <param name="rootLineageId">The root.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The ids.</returns>
        /// <exception cref="ArgumentNullException">rootLineageId is null or empty.</exception>
        Task<List<string>> EnumerateIdsUnderRootAsync(string rootLineageId, CancellationToken token = default);

        /// <summary>
        /// Lineages that an organization opened by itself.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="rootEmployeeId">Executive of the organization.</param>
        /// <param name="sinceUtc">Start of the period.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Count.</returns>
        Task<long> CountOpenedAsync(string? tenantId, string rootEmployeeId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// Missions created in an organization.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="rootEmployeeId">Executive of the organization.</param>
        /// <param name="sinceUtc">Start of the period.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Count.</returns>
        Task<long> CountMissionsAsync(string? tenantId, string rootEmployeeId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// Fill in the titles of lineages from their first missions.
        /// </summary>
        /// <param name="lineages">Lineages to name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">Thrown when lineages is null.</exception>
        Task ReadTitlesAsync(IReadOnlyCollection<Lineage> lineages, CancellationToken token = default);

        /// <summary>
        /// The newest missions of a lineage.
        /// </summary>
        /// <param name="id">Lineage id.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Missions.</returns>
        Task<List<LineageMission>> EnumerateMissionsAsync(string id, int limit, CancellationToken token = default);

        /// <summary>
        /// The missions of a lineage that have not reached a final status.
        /// </summary>
        /// <param name="id">Lineage id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Mission ids.</returns>
        Task<List<string>> EnumerateUnfinishedMissionsAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Cancel the voyages of a lineage that have not finished.
        /// </summary>
        /// <param name="id">Lineage id.</param>
        /// <param name="nowUtc">Time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many changed.</returns>
        Task<int> CancelVoyagesAsync(string id, DateTime nowUtc, CancellationToken token = default);
    }
}
