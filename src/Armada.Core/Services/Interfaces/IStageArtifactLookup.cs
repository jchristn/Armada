namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Says whether an artifact exists, for the ArtifactPresent output check (AG-6.13). The artifacts of AG-6.9 provide it;
    /// without one the check is left out.
    /// </summary>
    public interface IStageArtifactLookup
    {
        /// <summary>
        /// Whether an artifact exists in a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="artifactId">Artifact id (atf_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it exists.</returns>
        Task<bool> ExistsAsync(string? tenantId, string artifactId, CancellationToken token = default);
    }
}
