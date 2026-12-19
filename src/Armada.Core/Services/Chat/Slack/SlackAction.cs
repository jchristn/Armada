namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A button that was clicked.
    /// </summary>
    internal sealed class SlackAction
    {
        /// <summary>The value of the button. A button that opens an address has none.</summary>
        [JsonPropertyName("value")]
        public string? Value { get; set; } = null;

        /// <summary>When it was clicked, which also tells clicks apart.</summary>
        [JsonPropertyName("action_ts")]
        public string? ActionTs { get; set; } = null;
    }
}
