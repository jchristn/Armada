namespace Armada.Core.Services.Chat.Slack
{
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
    }
}
