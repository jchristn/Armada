namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the private networks a tenant's outbound requests may reach (AG-4.3).
    /// </summary>
    public interface IOutboundAllowedNetworkMethods
    {
        /// <summary>
        /// The entries of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Entries, by network.</returns>
        Task<List<OutboundAllowedNetwork>> EnumerateAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Replace the entries of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="networks">The new entries.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task ReplaceAsync(string tenantId, List<OutboundAllowedNetwork> networks, CancellationToken token = default);
    }
}
