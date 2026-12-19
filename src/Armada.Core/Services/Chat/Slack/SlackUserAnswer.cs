namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What users.info answers with.
    /// </summary>
    internal sealed class SlackUserAnswer
    {
        /// <summary>Whether it worked.</summary>
        [JsonPropertyName("ok")]
        public bool? Ok { get; set; } = null;

        /// <summary>Why not.</summary>
        [JsonPropertyName("error")]
        public string? Error { get; set; } = null;

        /// <summary>The account.</summary>
        [JsonPropertyName("user")]
        public SlackUser? User { get; set; } = null;
    }
}
