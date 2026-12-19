namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Services;

    /// <summary>
    /// What a search with find_tools returns.
    /// </summary>
    public sealed class ToolSearchResult
    {
        /// <summary>Matches in all.</summary>
        [JsonPropertyName("total")]
        public int Total { get; set; } = 0;

        /// <summary>Matches passed over.</summary>
        [JsonPropertyName("offset")]
        public int Offset { get; set; } = 0;

        /// <summary>Offset of the next page, or null on the last.</summary>
        [JsonPropertyName("nextOffset")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? NextOffset { get; set; } = null;

        /// <summary>The matches, best first.</summary>
        [JsonPropertyName("tools")]
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<ToolSearchMatch> Tools { get; set; } = new List<ToolSearchMatch>();

        /// <summary>Every name, for a search with *.</summary>
        [JsonPropertyName("names")]
        [CollectionBound(CollectionLimits.MaxLinkedIds)]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? Names { get; set; } = null;

        /// <summary>What to do next.</summary>
        [JsonPropertyName("message")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Message { get; set; } = null;
    }
}
