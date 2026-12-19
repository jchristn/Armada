namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// How a vessel is released (AG-8.10, AG-8.11): its tag, its smoke command and where its version is written.
    /// </summary>
    public class VesselReleaseSettings
    {
        /// <summary>
        /// The vessel.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// How a tag is made from a version.
        /// </summary>
        public string TagPattern { get; set; } = "v{version}";

        /// <summary>
        /// Command that Confirm runs in the directory the package was installed into, with <c>{version}</c>.
        /// </summary>
        public string? SmokeCommand { get; set; } = null;

        /// <summary>
        /// Changelog that Verify reads, relative to the repository.
        /// </summary>
        public string? ChangelogPath { get; set; } = null;

        /// <summary>
        /// Whether a mission outside a release that changes a version location is stopped.
        /// </summary>
        public bool GuardVersions { get; set; } = true;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Where the version is written.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<VersionLocation> Locations { get; set; } = new List<VersionLocation>();
    }
}
