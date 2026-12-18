namespace Armada.Core.Services.Remote
{
    /// <summary>
    /// One place an agent is reached, from its Agent Card.
    /// </summary>
    public class RemoteCardInterface
    {
        /// <summary>
        /// URL.
        /// </summary>
        public string? Url { get; set; } = null;

        /// <summary>
        /// JSONRPC, HTTP+JSON or GRPC.
        /// </summary>
        public string? ProtocolBinding { get; set; } = null;
    }
}
