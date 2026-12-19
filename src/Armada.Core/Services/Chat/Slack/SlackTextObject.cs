namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A text in a block. Always plain: what an item says can neither mention anybody nor hide a link.
    /// </summary>
    internal sealed class SlackTextObject
    {
        /// <summary>plain_text.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = "plain_text";

        /// <summary>The text.</summary>
        [JsonPropertyName("text")]
        public string Text { get; set; } = "";

        internal static SlackTextObject Of(string text, int max)
        {
            return new SlackTextObject { Text = ChatText.Short(text, max) };
        }
    }
}
