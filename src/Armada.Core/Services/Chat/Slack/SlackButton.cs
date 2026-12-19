namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A button.
    /// </summary>
    internal sealed class SlackButton
    {
        /// <summary>button.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = "button";

        /// <summary>What it says.</summary>
        [JsonPropertyName("text")]
        public SlackTextObject? Text { get; set; } = null;

        /// <summary>Its name within the block.</summary>
        [JsonPropertyName("action_id")]
        public string? ActionId { get; set; } = null;

        /// <summary>What it sends back.</summary>
        [JsonPropertyName("value")]
        public string? Value { get; set; } = null;

        /// <summary>What it opens.</summary>
        [JsonPropertyName("url")]
        public string? Url { get; set; } = null;
    }
}
