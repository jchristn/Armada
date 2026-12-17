namespace Armada.Onboarding.GitHub
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    /// <summary>
    /// The parts of a GitHub release the downloads page uses.
    /// </summary>
    public class GitHubRelease
    {
        /// <summary>
        /// Tag, for example v2.0.0.
        /// </summary>
        [JsonPropertyName("tag_name")]
        public string? TagName { get; set; } = null;

        /// <summary>
        /// Release page.
        /// </summary>
        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; } = null;

        /// <summary>
        /// When published.
        /// </summary>
        [JsonPropertyName("published_at")]
        public DateTime? PublishedAt { get; set; } = null;

        /// <summary>
        /// Files.
        /// </summary>
        [JsonPropertyName("assets")]
        public List<GitHubAsset> Assets { get; set; } = new List<GitHubAsset>();
    }
}
