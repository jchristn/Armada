namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Release pipelines (AG-8.10).
    /// </summary>
    public interface IReleaseRunMethods
    {
        /// <summary>
        /// Add the pipeline of a release.
        /// </summary>
        /// <param name="run">The pipeline.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored pipeline.</returns>
        Task<ReleaseRun> CreateAsync(ReleaseRun run, CancellationToken token = default);

        /// <summary>
        /// Replace the pipeline of a release with its packages.
        /// </summary>
        /// <param name="run">The pipeline.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored pipeline.</returns>
        Task<ReleaseRun> UpdateAsync(ReleaseRun run, CancellationToken token = default);

        /// <summary>
        /// Read the pipeline of a release with its packages.
        /// </summary>
        /// <param name="releaseId">The release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The pipeline, or null for a release that runs none.</returns>
        Task<ReleaseRun?> ReadAsync(string releaseId, CancellationToken token = default);

        /// <summary>
        /// The pipeline a stage mission belongs to.
        /// </summary>
        /// <param name="missionId">The Prepare, Verify or Publish mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The pipeline, or null.</returns>
        Task<ReleaseRun?> ReadByMissionAsync(string missionId, CancellationToken token = default);

        /// <summary>
        /// The pipelines that move and are due.
        /// </summary>
        /// <param name="now">The time.</param>
        /// <param name="limit">Most pipelines to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The pipelines with their packages, longest unchanged first.</returns>
        Task<List<ReleaseRun>> EnumerateDueAsync(DateTime now, int limit, CancellationToken token = default);

        /// <summary>
        /// The pipelines that wait for a person or failed.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every one.</param>
        /// <param name="limit">Most pipelines to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The pipelines with their packages, newest first.</returns>
        Task<List<ReleaseRun>> EnumerateWaitingAsync(string? tenantId, int limit, CancellationToken token = default);

        /// <summary>
        /// The pipelines of a vessel that have not ended.
        /// </summary>
        /// <param name="vesselId">The vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The pipelines with their packages.</returns>
        Task<List<ReleaseRun>> EnumerateOpenForVesselAsync(string vesselId, CancellationToken token = default);
    }
}
