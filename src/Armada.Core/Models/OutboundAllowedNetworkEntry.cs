namespace Armada.Core.Models
{
    /// <summary>
    /// One entry of <see cref="OutboundAllowedNetworksRequest"/>.
    /// </summary>
    public class OutboundAllowedNetworkEntry
    {
        /// <summary>
        /// An address or a CIDR range.
        /// </summary>
        public string Network { get; set; } = "";

        /// <summary>
        /// Why it is allowed, or null.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
