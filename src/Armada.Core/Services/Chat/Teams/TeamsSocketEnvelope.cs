namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// An activity on a socket.
    /// </summary>
    internal sealed class TeamsSocketEnvelope
    {
        /// <summary>1.</summary>
        [JsonPropertyName("protocolVersion")]
        public int? ProtocolVersion { get; set; } = null;

        /// <summary>invoke or activity.</summary>
        [JsonPropertyName("type")]
        public string? Type { get; set; } = null;

        /// <summary>This delivery.</summary>
        [JsonPropertyName("envelopeId")]
        public string? EnvelopeId { get; set; } = null;

        /// <summary>The activity.</summary>
        [JsonPropertyName("payload")]
        public TeamsActivity? Payload { get; set; } = null;
    }
}
