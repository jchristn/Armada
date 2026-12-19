namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Where a list of Slack goes on.
    /// </summary>
    internal sealed class SlackListMetadata
    {
        /// <summary>What to ask the next page with. Empty on the last one.</summary>
        [JsonPropertyName("next_cursor")]
        public string? NextCursor { get; set; } = null;
    }
}
