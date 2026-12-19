namespace Armada.Helm.Infrastructure
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Voltaic.A2A;

    /// <summary>
    /// One page of an Admiral's A2A directory, as <c>GET /a2a/{tenant}</c> sends it.
    /// </summary>
    public sealed class A2ADirectoryListing
    {
        /// <summary>
        /// The cards on the page.
        /// </summary>
        [JsonPropertyName("agents")]
        public List<AgentCard> Agents { get; set; } = new List<AgentCard>();

        /// <summary>
        /// The token of the next page, empty on the last.
        /// </summary>
        [JsonPropertyName("continuationToken")]
        public string ContinuationToken { get; set; } = "";

        /// <summary>
        /// How many cards there are.
        /// </summary>
        [JsonPropertyName("totalSize")]
        public int TotalSize { get; set; } = 0;
    }
}
