namespace Armada.Core.Services.Chat.Slack
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A message event, or the message inside a change.
    /// </summary>
    internal sealed class SlackEvent
    {
        /// <summary>message or app_mention.</summary>
        [JsonPropertyName("type")]
        public string? Type { get; set; } = null;

        /// <summary>What kind of message event.</summary>
        [JsonPropertyName("subtype")]
        public string? Subtype { get; set; } = null;

        /// <summary>Who wrote it.</summary>
        [JsonPropertyName("user")]
        public string? User { get; set; } = null;

        /// <summary>The app that wrote it.</summary>
        [JsonPropertyName("bot_id")]
        public string? BotId { get; set; } = null;

        /// <summary>Text in the markup of Slack.</summary>
        [JsonPropertyName("text")]
        public string? Text { get; set; } = null;

        /// <summary>Id of the message.</summary>
        [JsonPropertyName("ts")]
        public string? Ts { get; set; } = null;

        /// <summary>Id of the first message of the thread.</summary>
        [JsonPropertyName("thread_ts")]
        public string? ThreadTs { get; set; } = null;

        /// <summary>Channel.</summary>
        [JsonPropertyName("channel")]
        public string? Channel { get; set; } = null;

        /// <summary>channel, group, im or mpim.</summary>
        [JsonPropertyName("channel_type")]
        public string? ChannelType { get; set; } = null;

        /// <summary>The message that was deleted.</summary>
        [JsonPropertyName("deleted_ts")]
        public string? DeletedTs { get; set; } = null;

        /// <summary>The message after a change.</summary>
        [JsonPropertyName("message")]
        public SlackEvent? Message { get; set; } = null;

        /// <summary>Files.</summary>
        [JsonPropertyName("files")]
        public List<SlackFile>? Files { get; set; } = null;
    }
}
