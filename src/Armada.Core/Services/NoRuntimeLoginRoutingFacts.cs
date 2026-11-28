namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Default <see cref="IRuntimeLoginRoutingFacts"/>: reports no facts, so no login constrains routing (1.5.0 behavior).
    /// Stateless and thread safe.
    /// </summary>
    public sealed class NoRuntimeLoginRoutingFacts : IRuntimeLoginRoutingFacts
    {
        /// <summary>Shared instance.</summary>
        public static NoRuntimeLoginRoutingFacts Instance { get; } = new NoRuntimeLoginRoutingFacts();

        /// <inheritdoc />
        public Task<Dictionary<string, RuntimeLoginRoutingFact>> ReadAsync(string? tenantId, IReadOnlyCollection<string> loginIds, CancellationToken token = default)
        {
            if (loginIds == null) throw new ArgumentNullException(nameof(loginIds));
            return Task.FromResult(new Dictionary<string, RuntimeLoginRoutingFact>(StringComparer.Ordinal));
        }
    }
}
