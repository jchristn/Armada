namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for stage outcomes (stage_outcomes): one row per stage attempt.
    /// </summary>
    public interface IStageOutcomeMethods
    {
        /// <summary>
        /// Create an outcome.
        /// </summary>
        /// <param name="outcome">Outcome.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created outcome.</returns>
        Task<StageOutcome> CreateAsync(StageOutcome outcome, CancellationToken token = default);

        /// <summary>
        /// Read an outcome by id (any tenant).
        /// </summary>
        /// <param name="id">Outcome identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The outcome, or null.</returns>
        Task<StageOutcome?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Update every field of an outcome except its identifier, tenant and creation time; sets LastUpdateUtc.
        /// </summary>
        /// <param name="outcome">Outcome with updated fields.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated outcome.</returns>
        Task<StageOutcome> UpdateAsync(StageOutcome outcome, CancellationToken token = default);

        /// <summary>
        /// Delete an outcome.
        /// </summary>
        /// <param name="id">Outcome identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a row was deleted.</returns>
        Task<bool> DeleteAsync(string id, CancellationToken token = default);

        /// <summary>
        /// List one page of outcomes, newest (EndedUtc) first, with the total count of matching rows.
        /// </summary>
        /// <param name="query">Filters and paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<StageOutcome>> EnumerateAsync(StageOutcomeQuery query, CancellationToken token = default);

        /// <summary>
        /// Count the outcomes recorded for a mission (used to number attempts).
        /// </summary>
        /// <param name="missionId">Mission identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<int> CountByMissionAsync(string missionId, CancellationToken token = default);

        /// <summary>
        /// The most recent first-response times, newest first, for a captain or a model endpoint (R17-4.7).
        /// </summary>
        /// <param name="captainId">Captain, or null to read by endpoint.</param>
        /// <param name="modelEndpointId">Model endpoint, used when captainId is null.</param>
        /// <param name="limit">Most samples to read (1 to 1,000).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>First-response times in milliseconds.</returns>
        Task<List<long>> ReadRecentFirstResponsesAsync(string? captainId, string? modelEndpointId, int limit, CancellationToken token = default);

        /// <summary>
        /// The most recent completed stage durations for every captain and employee (R17-5.17): at most limit per captain and
        /// employee, newest first, leaving out evaluation runs and attempts that did not complete.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="limit">Most samples per captain and employee (1 to 1,000).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The samples.</returns>
        Task<List<StageDurationSample>> ReadRecentStageDurationsAsync(string? tenantId, int limit, CancellationToken token = default);

        /// <summary>
        /// Delete every outcome of a mission (when the mission is purged).
        /// </summary>
        /// <param name="missionId">Mission identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of rows deleted.</returns>
        Task<int> DeleteByMissionAsync(string missionId, CancellationToken token = default);
    }
}
