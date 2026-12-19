namespace Armada.Core.Services.Chat.Slack
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// A part of a message: header, section, context or actions.
    /// </summary>
    internal sealed class SlackBlock
    {
        /// <summary>What it is.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = "section";

        /// <summary>Its text.</summary>
        [JsonPropertyName("text")]
        public SlackTextObject? Text { get; set; } = null;

        /// <summary>The buttons of actions.</summary>
        [JsonPropertyName("elements")]
        public List<SlackButton>? Elements { get; set; } = null;
    }
}
