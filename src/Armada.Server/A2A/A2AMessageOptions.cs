namespace Armada.Server.A2A
{
    using System.Text.Json.Serialization;
    using Armada.Core.Models;

    /// <summary>
    /// What a caller may say about its request in the metadata of its message: a vessel to work in, which makes the request
    /// work, a title, and the hop count of a chain of agents.
    /// </summary>
    internal sealed class A2AMessageOptions
    {
        [JsonPropertyName("vesselId")]
        public string? VesselId { get; set; } = null;

        [JsonPropertyName("title")]
        public string? Title { get; set; } = null;

        [JsonPropertyName("hop")]
        public int? Hop { get; set; } = null;

        /// <summary>
        /// What another Admiral says about the chain the request belongs to. Its hop counts before <see cref="Hop"/>.
        /// </summary>
        [JsonPropertyName(ChainMetadata.Key)]
        public ChainMetadata? Chain { get; set; } = null;
    }
}
