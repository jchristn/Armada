namespace Armada.Runtimes.Usage
{
    /// <summary>HTTP status of a bounded usage endpoint read, so a caller can tell a rejected token (401) from other failures.</summary>
    internal sealed class UsageEndpointReply
    {
        /// <summary>HTTP status code of the answer, or 0 when no answer arrived.</summary>
        public int StatusCode { get; set; } = 0;
    }
}
