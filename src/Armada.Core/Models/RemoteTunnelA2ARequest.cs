namespace Armada.Core.Models
{
    /// <summary>
    /// One A2A request of an outside caller, relayed by the proxy to an Admiral through the tunnel.
    /// </summary>
    public class RemoteTunnelA2ARequest : RemoteTunnelHttpRelayRequest
    {
        /// <summary>
        /// The proxy's id of the exchange. Pieces of a streamed answer carry it.
        /// </summary>
        public string StreamId { get; set; } = "";
    }
}
