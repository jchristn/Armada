namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Resolver that never resolves a login, so every captain launches with its host default login exactly as in 1.5.0.
    /// The default until a persistence-backed resolver is configured. Thread safe.
    /// </summary>
    public sealed class NullRuntimeLoginResolver : IRuntimeLoginResolver
    {
        /// <summary>
        /// Shared instance.
        /// </summary>
        public static NullRuntimeLoginResolver Instance { get; } = new NullRuntimeLoginResolver();

        /// <summary>
        /// Always null.
        /// </summary>
        /// <param name="captain">The captain about to launch.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Null.</returns>
        /// <exception cref="ArgumentNullException">captain is null.</exception>
        public Task<RuntimeLogin?> ResolveAsync(Captain captain, CancellationToken token = default)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            return Task.FromResult<RuntimeLogin?>(null);
        }
    }
}
