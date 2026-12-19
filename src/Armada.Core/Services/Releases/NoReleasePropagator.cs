namespace Armada.Core.Services.Releases
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// A propagator for an Admiral that knows of no dependents.
    /// </summary>
    public sealed class NoReleasePropagator : IReleasePropagator
    {
        /// <inheritdoc />
        public Task<List<ReleaseDependent>> PreviewAsync(string tenantId, string vesselId, CancellationToken token = default)
        {
            return Task.FromResult(new List<ReleaseDependent>());
        }

        /// <inheritdoc />
        public Task<string> PropagateAsync(ReleaseRun run, CancellationToken token = default)
        {
            return Task.FromResult("No repository is known to depend on this one.");
        }
    }
}
