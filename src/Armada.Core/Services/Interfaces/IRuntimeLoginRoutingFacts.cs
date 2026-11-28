namespace Armada.Core.Services.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Supplies the runtime login facts captain routing needs (status, cooldown, active missions against the login's
    /// limit, API-key mode and spend). The default, <see cref="Armada.Core.Services.NoRuntimeLoginRoutingFacts"/>,
    /// reports no constraint, so routing with no logins behaves exactly as in 1.5.0. Implementations must be thread safe;
    /// routing calls them once per dispatch evaluation.
    /// </summary>
    public interface IRuntimeLoginRoutingFacts
    {
        /// <summary>
        /// Read the facts for the given logins. A login missing from the result imposes no constraint.
        /// </summary>
        /// <param name="tenantId">Tenant whose logins are read, or null for the default scope.</param>
        /// <param name="loginIds">Distinct login identifiers (rlg_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Facts keyed by login identifier (ordinal).</returns>
        /// <exception cref="System.ArgumentNullException">The login identifier list is null.</exception>
        Task<Dictionary<string, RuntimeLoginRoutingFact>> ReadAsync(string? tenantId, IReadOnlyCollection<string> loginIds, CancellationToken token = default);
    }
}
