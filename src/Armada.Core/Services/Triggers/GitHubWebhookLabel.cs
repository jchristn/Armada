namespace Armada.Core.Services.Triggers
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A label of an issue or a pull request. Deserialized, never read as raw JSON.
    /// </summary>
    internal sealed class GitHubWebhookLabel
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }
}
