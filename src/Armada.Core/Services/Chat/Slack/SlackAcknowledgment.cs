namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Tells Slack that an envelope arrived.
    /// </summary>
    internal sealed class SlackAcknowledgment
    {
        /// <summary>The envelope.</summary>
        [JsonPropertyName("envelope_id")]
        public string? EnvelopeId { get; set; } = null;
    }
}
