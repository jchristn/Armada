namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Escalations and their history (AG-7.7).
    /// </summary>
    public interface IEscalationMethods
    {
        /// <summary>
        /// Create an escalation with its first step.
        /// </summary>
        /// <param name="escalation">Escalation.</param>
        /// <param name="step">First step.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The escalation.</returns>
        Task<Escalation> CreateAsync(Escalation escalation, EscalationStep step, CancellationToken token = default);

        /// <summary>
        /// Read one.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The record, or null.</returns>
        Task<Escalation?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read one page, newest first.
        /// </summary>
        /// <param name="query">Paging.</param>
        /// <param name="filter">What the caller may see.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<Escalation>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, EscalationCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// Those that are open, the longest held first.
        /// </summary>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The records.</returns>
        Task<List<Escalation>> EnumerateOpenAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// Save a change, but only while the escalation is open and still held by the one expected.
        /// </summary>
        /// <param name="escalation">Escalation with its new values.</param>
        /// <param name="expectedHolderEmployeeId">The employee it waited for, or null for a person.</param>
        /// <param name="step">What happened.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was saved.</returns>
        Task<bool> TryUpdateAsync(Escalation escalation, string? expectedHolderEmployeeId, EscalationStep step, CancellationToken token = default);

        /// <summary>
        /// The history of an escalation, oldest first.
        /// </summary>
        /// <param name="escalationId">Escalation id.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The steps.</returns>
        Task<List<EscalationStep>> EnumerateStepsAsync(string escalationId, int limit, CancellationToken token = default);

        /// <summary>
        /// The escalations in which one employee asked the same question in one lineage (or, with no lineage, one mission), newest first.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="raisedByEmployeeId">Employee.</param>
        /// <param name="lineageId">Lineage, or null.</param>
        /// <param name="missionId">Mission, or null.</param>
        /// <param name="questionKey">Question key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The escalations, at most 100.</returns>
        Task<List<Escalation>> EnumerateSameAsync(string? tenantId, string? raisedByEmployeeId, string? lineageId, string? missionId, string questionKey, CancellationToken token = default);

        /// <summary>
        /// The escalations a mission raised, newest first.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The escalations, at most 100.</returns>
        Task<List<Escalation>> EnumerateByMissionAsync(string missionId, CancellationToken token = default);

        /// <summary>
        /// How many escalations there were in some lineages.
        /// </summary>
        /// <param name="lineageIds">Lineages.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountByLineagesAsync(IReadOnlyList<string> lineageIds, CancellationToken token = default);
    }
}
