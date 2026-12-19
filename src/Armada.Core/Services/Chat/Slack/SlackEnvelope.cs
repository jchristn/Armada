namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What Slack sends over a socket: an event in an envelope, or a word about the connection itself.
    /// </summary>
    internal sealed class SlackEnvelope
    {
        /// <summary>hello, disconnect, events_api, interactive or slash_commands.</summary>
        [JsonPropertyName("type")]
        public string? Type { get; set; } = null;

        /// <summary>What is acknowledged.</summary>
        [JsonPropertyName("envelope_id")]
        public string? EnvelopeId { get; set; } = null;

        /// <summary>Why Slack closes the connection.</summary>
        [JsonPropertyName("reason")]
        public string? Reason { get; set; } = null;

        /// <summary>The event.</summary>
        [JsonPropertyName("payload")]
        public SlackPayload? Payload { get; set; } = null;
    }
}
