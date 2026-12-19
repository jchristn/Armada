namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Reads the approval of a release (AG-8.11). The release approvals implement it. While nothing does, no release has an
    /// approval, and what needs one is refused.
    /// </summary>
    public interface IReleaseApprovalReader
    {
        /// <summary>
        /// The approval that stands for a release: given by a person and not stale.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="releaseId">Release (rel_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approval, or null.</returns>
        Task<ReleaseApprovalFacts?> FindAsync(string tenantId, string releaseId, CancellationToken token = default);
    }
}
