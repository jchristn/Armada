namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// What a scan of the manifests of a fleet found (AG-8.16).
    /// </summary>
    public class FleetDependencyScanResult
    {
        /// <summary>
        /// The fleet, or null when the whole tenant was scanned.
        /// </summary>
        public string? FleetId { get; set; } = null;

        /// <summary>
        /// Vessels whose manifests were read.
        /// </summary>
        public int Scanned { get; set; } = 0;

        /// <summary>
        /// Packages those vessels publish.
        /// </summary>
        public int Packages { get; set; } = 0;

        /// <summary>
        /// Uses of packages that other vessels of the tenant publish.
        /// </summary>
        public int Dependencies { get; set; } = 0;

        /// <summary>
        /// Vessels that could not be read, each with the reason. What was known about them before is kept.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "FleetDependencyService names no more than this")]
        public List<string> Unread { get; set; } = new List<string>();
    }
}
