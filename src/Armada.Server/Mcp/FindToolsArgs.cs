namespace Armada.Server.Mcp
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The arguments of a search with find_tools.
    /// </summary>
    public sealed class FindToolsArgs
    {
        /// <summary>A tool name, some words, or *.</summary>
        [JsonPropertyName("query")]
        public string? Query { get; set; } = null;

        /// <summary>Matches to pass over.</summary>
        [JsonPropertyName("offset")]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
        public int? Offset { get; set; } = null;
    }
}
