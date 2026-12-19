namespace Armada.Core.Services.Chat.Teams
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What only Teams says about an activity.
    /// </summary>
    internal sealed class TeamsChannelData
    {
        /// <summary>Tenant.</summary>
        [JsonPropertyName("tenant")]
        public TeamsReference? Tenant { get; set; } = null;

        /// <summary>Channel.</summary>
        [JsonPropertyName("channel")]
        public TeamsReference? Channel { get; set; } = null;

        /// <summary>Chat.</summary>
        [JsonPropertyName("chat")]
        public TeamsReference? Chat { get; set; } = null;

        /// <summary>First message of the thread.</summary>
        [JsonPropertyName("replyChain")]
        public TeamsReference? ReplyChain { get; set; } = null;

        /// <summary>editMessage, softDeleteMessage and others.</summary>
        [JsonPropertyName("eventType")]
        public string? EventType { get; set; } = null;
    }
}
