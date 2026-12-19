namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The deliveries of secrets to runs (AG-8.5).
    /// </summary>
    public interface ISecretUseMethods
    {
        /// <summary>
        /// Record a delivery.
        /// </summary>
        /// <param name="use">Delivery.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The record.</returns>
        Task<SecretUse> CreateAsync(SecretUse use, CancellationToken token = default);

        /// <summary>
        /// One page of deliveries.
        /// </summary>
        /// <param name="query">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<SecretUse>> EnumerateAsync(SecretUseQuery query, CancellationToken token = default);

        /// <summary>
        /// The deliveries whose run had not ended, or ended after a moment. The redactor learns their values again when the Admiral starts.
        /// </summary>
        /// <param name="sinceUtc">Moment, in UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The deliveries, newest first, at most 1000.</returns>
        Task<List<SecretUse>> ListRecentAsync(DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// The secrets that the runs of some work were given: the newest delivery of each.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="vesselId">Every run on this vessel, or null.</param>
        /// <param name="missionIds">Every run of these missions.</param>
        /// <param name="lineageIds">Every run of these lineages.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One delivery for each secret.</returns>
        Task<List<SecretUse>> ListOfWorkAsync(string tenantId, string? vesselId, IReadOnlyCollection<string> missionIds, IReadOnlyCollection<string> lineageIds, CancellationToken token = default);

        /// <summary>
        /// Record that the run that had them ended.
        /// </summary>
        /// <param name="runId">The mission or the check run.</param>
        /// <param name="nowUtc">When, in UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task EndAsync(string runId, DateTime nowUtc, CancellationToken token = default);
    }
}
