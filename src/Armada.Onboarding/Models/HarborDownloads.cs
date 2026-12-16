namespace Armada.Onboarding.Models
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Harbor downloads from the latest release.
    /// </summary>
    public class HarborDownloads
    {
        /// <summary>
        /// Release version (tag without v).
        /// </summary>
        public string? Version { get; set; } = null;

        /// <summary>
        /// Release page (or the releases page when the listing failed).
        /// </summary>
        public string ReleaseUrl { get; set; } = "";

        /// <summary>
        /// Publish time.
        /// </summary>
        public DateTime? PublishedUtc { get; set; } = null;

        /// <summary>
        /// Harbor installers.
        /// </summary>
        public List<HarborAsset> Assets { get; set; } = new List<HarborAsset>();

        /// <summary>
        /// SHA256SUMS link.
        /// </summary>
        public string? ChecksumsUrl { get; set; } = null;

        /// <summary>
        /// When the listing was read from GitHub.
        /// </summary>
        public DateTime FetchedUtc { get; set; } = DateTime.UtcNow;
    }
}
