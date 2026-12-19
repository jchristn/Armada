namespace Armada.Core.Services.Chat.Teams
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The keys that sign Microsoft's calls.
    /// </summary>
    internal sealed class TeamsKeys
    {
        /// <summary>Keys.</summary>
        [JsonPropertyName("keys")]
        public List<TeamsKey>? Keys { get; set; } = null;
    }
}
