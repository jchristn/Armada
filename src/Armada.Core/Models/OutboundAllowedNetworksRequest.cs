namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Body of PUT /api/v1/outbound/allowed-networks: the whole list of a tenant. An empty list allows no private address.
    /// </summary>
    public class OutboundAllowedNetworksRequest
    {
        /// <summary>
        /// Most entries of one tenant.
        /// </summary>
        public const int MaxNetworks = 100;

        /// <summary>
        /// The entries; an empty list allows none. Required: a request without it, or with its name misspelled, is refused
        /// instead of emptying the list.
        /// </summary>
        [CollectionBound(MaxNetworks)]
        public List<OutboundAllowedNetworkEntry>? Networks { get; set; } = null;
    }
}
