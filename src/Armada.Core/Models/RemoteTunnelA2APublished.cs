namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The Agent Cards an Admiral publishes, for the portal of the proxy that relays to it (AG-4.31).
    /// </summary>
    public class RemoteTunnelA2APublished
    {
        /// <summary>
        /// Whether A2A is on.
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// a2a.publicBaseUrl, or null.
        /// </summary>
        public string? PublicBaseUrl { get; set; } = null;

        /// <summary>
        /// Whether a2a.publicBaseUrl is set and is another address than the one the proxy gives the Admiral.
        /// </summary>
        public bool AddressMismatch { get; set; } = false;

        /// <summary>
        /// Public cards, by name, the first hundred.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "A2APublishedReader sends at most 100")]
        public List<RemoteTunnelA2ACard> Cards { get; set; } = new List<RemoteTunnelA2ACard>();

        /// <summary>
        /// Every public card, listed or not.
        /// </summary>
        public int PublicCount { get; set; } = 0;

        /// <summary>
        /// Cards only callers with a credential of the tenant see. They are counted and not named.
        /// </summary>
        public int TenantCount { get; set; } = 0;
    }
}
