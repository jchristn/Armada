namespace Armada.Core.Services.Triggers
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A workflow run in a GitHub delivery. Deserialized, never read as raw JSON.
    /// </summary>
    internal sealed class GitHubWebhookWorkflowRun
    {
        [JsonPropertyName("id")]
        public long Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; }

        [JsonPropertyName("conclusion")]
        public string? Conclusion { get; set; }

        [JsonPropertyName("head_branch")]
        public string? HeadBranch { get; set; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }
    }
}
