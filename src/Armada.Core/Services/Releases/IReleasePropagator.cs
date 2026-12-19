namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Opens update work in the repositories that depend on a released one (AG-8.16). The Propagate stage calls it once the
    /// release is published, confirmed and tagged.
    /// </summary>
    public interface IReleasePropagator
    {
        /// <summary>
        /// The repositories a release of a vessel would update. Changes nothing.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="vesselId">Vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The repositories.</returns>
        Task<List<ReleaseDependent>> PreviewAsync(string tenantId, string vesselId, CancellationToken token = default);

        /// <summary>
        /// Open the update work of a release. Called again after a restart, so a second call for one release changes nothing.
        /// </summary>
        /// <param name="run">The release, with its version and its packages.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was opened, for the record of the release.</returns>
        Task<string> PropagateAsync(ReleaseRun run, CancellationToken token = default);
    }
}
