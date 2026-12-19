namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Resolves secret references on the host it runs on (AG-8.2): the Admiral's, or a Harbor's. One implementation answers for
    /// each <see cref="Armada.Core.Enums.SecretSourceEnum"/>, and <see cref="Armada.Core.Services.Secrets.SecretProviderSet"/> is the
    /// one callers use, which picks the right one. Whether a run may have the value is decided before this is asked: a provider
    /// knows nothing of grants. Implementations are thread safe, return a failure instead of throwing for anything a provider
    /// can answer, and never log a value.
    /// </summary>
    public interface ISecretProvider
    {
        /// <summary>
        /// Whether this provider answers for a reference.
        /// </summary>
        /// <param name="reference">Reference.</param>
        /// <returns>True when it does.</returns>
        bool Handles(SecretReference reference);

        /// <summary>
        /// Whether the value exists on this host, without handing it out. A lease is not minted: only what it needs is checked.
        /// </summary>
        /// <param name="reference">Reference.</param>
        /// <param name="context">For whom.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer. Its value is always null.</returns>
        Task<SecretResolution> CheckAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default);

        /// <summary>
        /// The value. A lease is minted for the run the context names.
        /// </summary>
        /// <param name="reference">Reference.</param>
        /// <param name="context">For whom.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The value, or why there is none.</returns>
        Task<SecretResolution> ResolveAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default);

        /// <summary>
        /// Give a resolved value back when the run ends. Revokes a lease where its issuer allows, and does nothing for any
        /// other value.
        /// </summary>
        /// <param name="resolution">What <see cref="ResolveAsync"/> returned.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when a lease should have been revoked and was not; it then ends at its expiry.</returns>
        Task<bool> ReleaseAsync(SecretResolution resolution, CancellationToken token = default);
    }
}
