namespace Armada.Core.Services.Triggers
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// An issue or a pull request in a GitHub delivery. Deserialized, never read as raw JSON.
    /// </summary>
    internal sealed class GitHubWebhookItem
    {
        [JsonPropertyName("number")]
        public int Number { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }

        [JsonPropertyName("state")]
        public string? State { get; set; }

        [JsonPropertyName("labels")]
        public List<GitHubWebhookLabel>? Labels { get; set; }

        [JsonPropertyName("pull_request")]
        public GitHubWebhookLink? PullRequest { get; set; }

        [JsonPropertyName("user")]
        public GitHubWebhookUser? User { get; set; }
    }
}
