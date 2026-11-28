namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Resolves the runtime login a captain runs as at launch. Every launch site asks this before it starts a captain
    /// process, so the harness is pointed at the login's config directory (or its API key) on the login's host.
    /// Implementations must be thread safe.
    /// </summary>
    public interface IRuntimeLoginResolver
    {
        /// <summary>
        /// Resolve the login a captain is bound to.
        /// </summary>
        /// <param name="captain">The captain about to launch.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login, or null when the captain has no login and runs as the host default (1.5.0 behavior).</returns>
        /// <exception cref="ArgumentNullException">captain is null.</exception>
        /// <exception cref="RuntimeLoginUnavailableException">The captain names a login that cannot be used (missing,
        /// inactive, or for another runtime or host).</exception>
        Task<RuntimeLogin?> ResolveAsync(Captain captain, CancellationToken token = default);
    }
}
