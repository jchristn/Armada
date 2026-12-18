namespace Armada.Core.Models
{
    /// <summary>
    /// One address of an Agent Card and the protocol binding it serves (A2A 1.0 AgentInterface).
    /// </summary>
    public class AgentCardInterface
    {
        /// <summary>
        /// Absolute URL.
        /// </summary>
        public string Url { get; set; } = "";

        /// <summary>
        /// JSONRPC or HTTP+JSON.
        /// </summary>
        public string ProtocolBinding { get; set; } = "JSONRPC";

        /// <summary>
        /// Version of A2A the address speaks.
        /// </summary>
        public string ProtocolVersion { get; set; } = "1.0";
    }
}
