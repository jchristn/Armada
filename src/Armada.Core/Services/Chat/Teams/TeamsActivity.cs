namespace Armada.Core.Services.Chat.Teams
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// An activity of Teams: what arrived, or what Armada posts.
    /// </summary>
    internal sealed class TeamsActivity
    {
        /// <summary>message, messageUpdate, messageDelete, invoke and others.</summary>
        [JsonPropertyName("type")]
        public string? Type { get; set; } = null;

        /// <summary>Id of the message.</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; } = null;

        /// <summary>Where its answers go.</summary>
        [JsonPropertyName("serviceUrl")]
        public string? ServiceUrl { get; set; } = null;

        /// <summary>msteams.</summary>
        [JsonPropertyName("channelId")]
        public string? ChannelId { get; set; } = null;

        /// <summary>Who wrote it.</summary>
        [JsonPropertyName("from")]
        public TeamsAccount? From { get; set; } = null;

        /// <summary>The bot.</summary>
        [JsonPropertyName("recipient")]
        public TeamsAccount? Recipient { get; set; } = null;

        /// <summary>Where.</summary>
        [JsonPropertyName("conversation")]
        public TeamsConversation? Conversation { get; set; } = null;

        /// <summary>Text.</summary>
        [JsonPropertyName("text")]
        public string? Text { get; set; } = null;

        /// <summary>markdown or plain.</summary>
        [JsonPropertyName("textFormat")]
        public string? TextFormat { get; set; } = null;

        /// <summary>Mentions and others.</summary>
        [JsonPropertyName("entities")]
        public List<TeamsEntity>? Entities { get; set; } = null;

        /// <summary>Files, and the text as HTML.</summary>
        [JsonPropertyName("attachments")]
        public List<TeamsAttachment>? Attachments { get; set; } = null;

        /// <summary>What only Teams says.</summary>
        [JsonPropertyName("channelData")]
        public TeamsChannelData? ChannelData { get; set; } = null;

        /// <summary>What a button of a card sends back. Other senders put other things here.</summary>
        [JsonPropertyName("value")]
        public object? Value { get; set; } = null;

        /// <summary>What a notification says of a card.</summary>
        [JsonPropertyName("summary")]
        public string? Summary { get; set; } = null;
    }
}
