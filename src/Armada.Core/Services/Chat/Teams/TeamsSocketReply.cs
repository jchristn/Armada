namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// Answers an envelope.
    /// </summary>
    internal sealed class TeamsSocketReply
    {
        /// <summary>1.</summary>
        [JsonPropertyName("protocolVersion")]
        public int? ProtocolVersion { get; set; } = null;

        /// <summary>The delivery.</summary>
        [JsonPropertyName("envelopeId")]
        public string? EnvelopeId { get; set; } = null;

        /// <summary>An HTTP status.</summary>
        [JsonPropertyName("status")]
        public int? Status { get; set; } = null;
    }
}
