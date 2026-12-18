namespace Armada.Core.Services.Triggers
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A GitHub account. Deserialized, never read as raw JSON.
    /// </summary>
    internal sealed class GitHubWebhookUser
    {
        [JsonPropertyName("login")]
        public string? Login { get; set; }
    }
}
