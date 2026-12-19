namespace Armada.Core.Services.Chat.Slack
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A message for chat.postMessage and chat.update.
    /// </summary>
    internal sealed class SlackPost
    {
        /// <summary>Channel.</summary>
        [JsonPropertyName("channel")]
        public string? Channel { get; set; } = null;

        /// <summary>Text in the markup of Slack.</summary>
        [JsonPropertyName("text")]
        public string? Text { get; set; } = null;

        /// <summary>Thread.</summary>
        [JsonPropertyName("thread_ts")]
        public string? ThreadTs { get; set; } = null;

        /// <summary>The message to change.</summary>
        [JsonPropertyName("ts")]
        public string? Ts { get; set; } = null;

        /// <summary>The name it is shown under.</summary>
        [JsonPropertyName("username")]
        public string? Username { get; set; } = null;

        /// <summary>Its picture.</summary>
        [JsonPropertyName("icon_emoji")]
        public string? IconEmoji { get; set; } = null;

        /// <summary>Whether links get a preview.</summary>
        [JsonPropertyName("unfurl_links")]
        public bool? UnfurlLinks { get; set; } = null;

        /// <summary>Whether media get a preview.</summary>
        [JsonPropertyName("unfurl_media")]
        public bool? UnfurlMedia { get; set; } = null;

        /// <summary>The parts of a card, shown in place of the text.</summary>
        [JsonPropertyName("blocks")]
        public List<SlackBlock>? Blocks { get; set; } = null;
    }
}
