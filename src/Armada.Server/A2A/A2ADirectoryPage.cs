namespace Armada.Server.A2A
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using VoltaicCard = Voltaic.A2A.AgentCard;

    /// <summary>
    /// A page of the A2A directory of a tenant (<c>GET /a2a/{tenant}</c>): the cards of the employees the caller may see.
    /// </summary>
    public sealed class A2ADirectoryPage
    {
        /// <summary>
        /// The cards on this page, by handle.
        /// </summary>
        [JsonPropertyName("agents")]
        public List<VoltaicCard> Agents { get; set; } = new List<VoltaicCard>();

        /// <summary>
        /// The token of the next page, empty on the last.
        /// </summary>
        [JsonPropertyName("continuationToken")]
        public string ContinuationToken { get; set; } = "";

        /// <summary>
        /// How many cards the caller may see in all.
        /// </summary>
        [JsonPropertyName("totalSize")]
        public int TotalSize { get; set; } = 0;
    }
}
