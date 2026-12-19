namespace Armada.Core.Services.Triggers
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The repository of a GitHub delivery. Deserialized, never read as raw JSON.
    /// </summary>
    internal sealed class GitHubWebhookRepository
    {
        [JsonPropertyName("full_name")]
        public string? FullName { get; set; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }
    }
}
