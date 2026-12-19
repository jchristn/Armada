namespace Armada.Core.Services.Chat.Slack
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The outer part of an event.
    /// </summary>
    internal sealed class SlackPayload
    {
        /// <summary>event_callback.</summary>
        [JsonPropertyName("type")]
        public string? Type { get; set; } = null;

        /// <summary>Workspace.</summary>
        [JsonPropertyName("team_id")]
        public string? TeamId { get; set; } = null;

        /// <summary>The event.</summary>
        [JsonPropertyName("event")]
        public SlackEvent? Event { get; set; } = null;

        /// <summary>Who clicked.</summary>
        [JsonPropertyName("user")]
        public SlackReference? User { get; set; } = null;

        /// <summary>Where.</summary>
        [JsonPropertyName("channel")]
        public SlackReference? Channel { get; set; } = null;

        /// <summary>The message with the button.</summary>
        [JsonPropertyName("message")]
        public SlackEvent? Message { get; set; } = null;

        /// <summary>What was clicked.</summary>
        [JsonPropertyName("actions")]
        public List<SlackAction>? Actions { get; set; } = null;
    }
}
