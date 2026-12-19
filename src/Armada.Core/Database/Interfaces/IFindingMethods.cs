namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for findings and their history.
    /// </summary>
    public interface IFindingMethods
    {
        /// <summary>
        /// Store a finding with the first step of its history, unless one with the same source key exists.
        /// </summary>
        /// <param name="finding">Finding.</param>
        /// <param name="entry">The first step.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when one with that source key was already stored.</returns>
        Task<bool> CreateAsync(Finding finding, FindingEvent entry, CancellationToken token = default);

        /// <summary>
        /// Read a finding.
        /// </summary>
        /// <param name="id">Finding id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding, or null.</returns>
        Task<Finding?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read the finding made from one entry of a report.
        /// </summary>
        /// <param name="sourceKey">Source key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding, or null.</returns>
        Task<Finding?> ReadBySourceKeyAsync(string sourceKey, CancellationToken token = default);

        /// <summary>
        /// One page of findings, newest first unless the query orders them otherwise.
        /// </summary>
        /// <param name="query">Paging.</param>
        /// <param name="filter">Who may see which rows. A viewer sees those of the lineages that run for them.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<Finding>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, FindingCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// The findings of a voyage, oldest first.
        /// </summary>
        /// <param name="voyageId">Voyage id.</param>
        /// <param name="unsettledOnly">Leave out the closed ones.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The findings.</returns>
        Task<List<Finding>> EnumerateByVoyageAsync(string voyageId, bool unsettledOnly, int limit, CancellationToken token = default);

        /// <summary>
        /// The findings of a lineage that are not closed, oldest first.
        /// </summary>
        /// <param name="lineageId">Lineage id.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The findings.</returns>
        Task<List<Finding>> EnumerateUnsettledByLineageAsync(string lineageId, int limit, CancellationToken token = default);

        /// <summary>
        /// Every finding of some lineages, oldest first.
        /// </summary>
        /// <param name="lineageIds">Lineages.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The findings.</returns>
        Task<List<Finding>> EnumerateByLineagesAsync(IReadOnlyList<string> lineageIds, CancellationToken token = default);

        /// <summary>
        /// The findings of a voyage whose dispute was decided, oldest first.
        /// </summary>
        /// <param name="voyageId">Voyage.</param>
        /// <param name="limit">Most findings.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The findings.</returns>
        Task<List<Finding>> EnumerateDecidedByVoyageAsync(string voyageId, int limit, CancellationToken token = default);

        /// <summary>
        /// Findings in dispute that no open dispute belongs to: it was never opened, or its decision was not carried out, because
        /// the Admiral stopped in between.
        /// </summary>
        /// <param name="limit">Most findings.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The findings.</returns>
        Task<List<Finding>> EnumerateStrandedDisputesAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// Delete the closed findings of a tenant, with their history and their disputes, that closed before a time.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="beforeUtc">Closed before then (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Findings deleted.</returns>
        Task<int> DeleteClosedAsync(string tenantId, DateTime beforeUtc, CancellationToken token = default);

        /// <summary>
        /// The findings that a planner's amendment run was started for.
        /// </summary>
        /// <param name="missionId">Id of the amendment run.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The findings.</returns>
        Task<List<Finding>> EnumerateByAmendmentAsync(string missionId, CancellationToken token = default);

        /// <summary>
        /// How many amendment runs a plan has had.
        /// </summary>
        /// <param name="plannerMissionId">Mission that made the plan.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountAmendmentsAsync(string plannerMissionId, CancellationToken token = default);

        /// <summary>
        /// How many findings an employee raised and how many turned out right.
        /// </summary>
        /// <param name="authorEmployeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The counts.</returns>
        Task<FindingTally> TallyAsync(string authorEmployeeId, CancellationToken token = default);

        /// <summary>
        /// Store a changed finding and the step that changed it, in one write.
        /// </summary>
        /// <param name="finding">Finding as it is now.</param>
        /// <param name="expected">State it must still have in the database.</param>
        /// <param name="entry">The step.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it was no longer in the expected state.</returns>
        Task<bool> TransitionAsync(Finding finding, FindingStateEnum expected, FindingEvent entry, CancellationToken token = default);

        /// <summary>
        /// The history of a finding, oldest first.
        /// </summary>
        /// <param name="findingId">Finding id.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The steps.</returns>
        Task<List<FindingEvent>> EnumerateEventsAsync(string findingId, int limit, CancellationToken token = default);
    }
}
