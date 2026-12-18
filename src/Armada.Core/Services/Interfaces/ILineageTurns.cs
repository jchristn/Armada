namespace Armada.Core.Services.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// What lineages and guards need to know of stored turns. Whoever stores turns implements it.
    /// </summary>
    public interface ILineageTurns
    {
        /// <summary>
        /// Where a turn stands in its lineage.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The position, or null when the turn is unknown or has no lineage.</returns>
        Task<LineagePosition?> FindPositionAsync(string turnId, CancellationToken token = default);

        /// <summary>
        /// Turns created in the organization of an executive.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="rootEmployeeId">The executive.</param>
        /// <param name="sinceUtc">Start of the period.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Count.</returns>
        Task<long> CountAsync(string? tenantId, string rootEmployeeId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// Which of the given lineages have a turn that has not ended, or something else that is still open.
        /// </summary>
        /// <param name="lineageIds">Lineage ids.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The ids of those that must stay open.</returns>
        Task<HashSet<string>> FindOpenAsync(List<string> lineageIds, CancellationToken token = default);
    }
}
