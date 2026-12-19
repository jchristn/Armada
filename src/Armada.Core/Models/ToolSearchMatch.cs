namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// One tool found with find_tools.
    /// </summary>
    public sealed class ToolSearchMatch
    {
        /// <summary>Tool name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = String.Empty;

        /// <summary>The call to make, complete but for the values in angle brackets.</summary>
        [JsonPropertyName("howToCall")]
        public string HowToCall { get; set; } = String.Empty;

        /// <summary>What it does.</summary>
        [JsonPropertyName("description")]
        public string? Description { get; set; } = null;

        /// <summary>Its arguments, or null when a search by its exact name gives them.</summary>
        [JsonPropertyName("inputSchema")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public object? InputSchema { get; set; } = null;
    }
}
