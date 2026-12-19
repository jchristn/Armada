namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The names of an account in Slack. Each may be missing or empty.
    /// </summary>
    internal sealed class SlackUser
    {
        /// <summary>The old user name.</summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; } = null;

        /// <summary>The full name.</summary>
        [JsonPropertyName("real_name")]
        public string? RealName { get; set; } = null;

        /// <summary>The profile.</summary>
        [JsonPropertyName("profile")]
        public SlackProfile? Profile { get; set; } = null;
    }
}
