namespace Armada.Core.Services.Chat.Slack
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// What every method of Slack answers with.
    /// </summary>
    internal sealed class SlackAnswer
    {
        /// <summary>What the token may do, from the header of the answer.</summary>
        [JsonIgnore]
        public string? Scopes { get; set; } = null;

        /// <summary>Whether it worked.</summary>
        [JsonPropertyName("ok")]
        public bool? Ok { get; set; } = null;

        /// <summary>Why not.</summary>
        [JsonPropertyName("error")]
        public string? Error { get; set; } = null;

        /// <summary>apps.connections.open: where to connect.</summary>
        [JsonPropertyName("url")]
        public string? Url { get; set; } = null;

        /// <summary>chat.postMessage: id of the message.</summary>
        [JsonPropertyName("ts")]
        public string? Ts { get; set; } = null;

        /// <summary>auth.test: name of the workspace.</summary>
        [JsonPropertyName("team")]
        public string? Team { get; set; } = null;

        /// <summary>auth.test: workspace.</summary>
        [JsonPropertyName("team_id")]
        public string? TeamId { get; set; } = null;

        /// <summary>auth.test: the account of the app.</summary>
        [JsonPropertyName("user_id")]
        public string? UserId { get; set; } = null;

        /// <summary>auth.test: the app as an author.</summary>
        [JsonPropertyName("bot_id")]
        public string? BotId { get; set; } = null;
    }
}
