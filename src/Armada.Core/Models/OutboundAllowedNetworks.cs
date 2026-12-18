namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The private addresses a tenant's outbound requests may reach (AG-4.3).
    /// </summary>
    public class OutboundAllowedNetworks
    {
        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// True on a hosted Admiral, where the list is kept but never opens a private address.
        /// </summary>
        public bool IgnoredInHostedMode { get; set; } = false;

        /// <summary>
        /// The entries.
        /// </summary>
        [CollectionBound(OutboundAllowedNetworksRequest.MaxNetworks)]
        public List<OutboundAllowedNetwork> Networks { get; set; } = new List<OutboundAllowedNetwork>();
    }
}
