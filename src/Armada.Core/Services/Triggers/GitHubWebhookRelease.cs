namespace Armada.Core.Services.Triggers
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A release in a GitHub delivery. Deserialized, never read as raw JSON.
    /// </summary>
    internal sealed class GitHubWebhookRelease
    {
        [JsonPropertyName("tag_name")]
        public string? TagName { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }
    }
}
