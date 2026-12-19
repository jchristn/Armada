namespace Armada.Core.Services.Chat.Slack
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// What conversations.list answers with.
    /// </summary>
    internal sealed class SlackChannelListAnswer
    {
        /// <summary>Whether it worked.</summary>
        [JsonPropertyName("ok")]
        public bool? Ok { get; set; } = null;

        /// <summary>Why not.</summary>
        [JsonPropertyName("error")]
        public string? Error { get; set; } = null;

        /// <summary>The channels of this page.</summary>
        [JsonPropertyName("channels")]
        public List<SlackChannel>? Channels { get; set; } = null;

        /// <summary>Where the next page starts.</summary>
        [JsonPropertyName("response_metadata")]
        public SlackListMetadata? Metadata { get; set; } = null;
    }
}
