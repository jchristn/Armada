namespace Armada.Core.Models
{
    /// <summary>
    /// A piece of a streamed A2A answer that an Admiral sends to the proxy, in order.
    /// </summary>
    public class RemoteTunnelA2AStreamPart
    {
        /// <summary>
        /// The id of the exchange, from the request.
        /// </summary>
        public string StreamId { get; set; } = "";

        /// <summary>
        /// The bytes, or null.
        /// </summary>
        public string? DataBase64 { get; set; } = null;

        /// <summary>
        /// Whether the answer ends here.
        /// </summary>
        public bool End { get; set; } = false;
    }
}
