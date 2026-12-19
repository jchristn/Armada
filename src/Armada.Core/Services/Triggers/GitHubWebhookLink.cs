namespace Armada.Core.Services.Triggers
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// The link GitHub sets on an issue that is a pull request. Deserialized, never read as raw JSON.
    /// </summary>
    internal sealed class GitHubWebhookLink
    {
        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }
    }
}
