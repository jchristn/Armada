namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What conversations.info answers with.
    /// </summary>
    internal sealed class SlackChannelAnswer
    {
        /// <summary>Whether it worked.</summary>
        [JsonPropertyName("ok")]
        public bool? Ok { get; set; } = null;

        /// <summary>Why not.</summary>
        [JsonPropertyName("error")]
        public string? Error { get; set; } = null;

        /// <summary>The channel.</summary>
        [JsonPropertyName("channel")]
        public SlackChannel? Channel { get; set; } = null;
    }
}
