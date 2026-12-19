namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The names in a Slack profile.
    /// </summary>
    internal sealed class SlackProfile
    {
        /// <summary>The name a person chose to be shown.</summary>
        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; } = null;

        /// <summary>The full name.</summary>
        [JsonPropertyName("real_name")]
        public string? RealName { get; set; } = null;
    }
}
