namespace Armada.Onboarding.GitHub
{
    using System.Text.Json.Serialization;

    /// <summary>
    /// A file attached to a GitHub release.
    /// </summary>
    public class GitHubAsset
    {
        /// <summary>
        /// File name.
        /// </summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        /// <summary>
        /// Download URL.
        /// </summary>
        [JsonPropertyName("browser_download_url")]
        public string? BrowserDownloadUrl { get; set; } = null;

        /// <summary>
        /// Size in bytes.
        /// </summary>
        [JsonPropertyName("size")]
        public long Size { get; set; } = 0;
    }
}
