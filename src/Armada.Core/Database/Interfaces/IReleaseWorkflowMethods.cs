namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Releases that a workflow publishes (AG-8.20).
    /// </summary>
    public interface IReleaseWorkflowMethods
    {
        /// <summary>
        /// Store a release workflow before it is started, unless the release, or the vessel and version, already has one. True when it was stored.
        /// </summary>
        /// <param name="workflow">Release workflow.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<bool> TryClaimAsync(ReleaseWorkflow workflow, CancellationToken token = default);

        /// <summary>
        /// Store where it stands.
        /// </summary>
        /// <param name="workflow">Release workflow.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateAsync(ReleaseWorkflow workflow, CancellationToken token = default);

        /// <summary>
        /// The workflow of a release, or null.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="releaseId">Release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<ReleaseWorkflow?> ReadAsync(string tenantId, string releaseId, CancellationToken token = default);

        /// <summary>
        /// Those whose run has not finished, oldest first.
        /// </summary>
        /// <param name="limit">Most rows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<List<ReleaseWorkflow>> ListUnfinishedAsync(int limit, CancellationToken token = default);
    }
}
