namespace Armada.Core.Services.Triggers
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A comment on an issue or a pull request. Deserialized, never read as raw JSON.
    /// </summary>
    internal sealed class GitHubWebhookComment
    {
        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }

        [JsonPropertyName("user")]
        public GitHubWebhookUser? User { get; set; }
    }
}
