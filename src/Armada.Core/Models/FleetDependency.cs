namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One use of a package by a vessel. With <see cref="PublisherVesselId"/> set, another vessel of the tenant publishes that package (AG-8.16).
    /// </summary>
    public class FleetDependency
    {
        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The vessel that uses the package.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// Name of that vessel, when it was read with the row.
        /// </summary>
        public string? VesselName { get; set; } = null;

        /// <summary>
        /// Where the package comes from.
        /// </summary>
        public PackageEcosystemEnum Ecosystem { get; set; } = PackageEcosystemEnum.NuGet;

        /// <summary>
        /// Name as it is written in the manifest.
        /// </summary>
        public string PackageName { get; set; } = "";

        /// <summary>
        /// The version or range the manifest asks for, or null when it names none.
        /// </summary>
        public string? VersionSpec { get; set; } = null;

        /// <summary>
        /// The file that names it, from the root of the repository.
        /// </summary>
        public string ManifestPath { get; set; } = "";

        /// <summary>
        /// The vessel that publishes the package, or null when no vessel of the tenant does.
        /// </summary>
        public string? PublisherVesselId { get; set; } = null;

        /// <summary>
        /// Name of that vessel.
        /// </summary>
        public string? PublisherVesselName { get; set; } = null;

        /// <summary>
        /// Whether the two vessels depend on each other, directly or through others. A propagation leaves such a vessel for a person.
        /// </summary>
        public bool InCycle { get; set; } = false;

        /// <summary>
        /// When the manifest was read.
        /// </summary>
        public DateTime ScannedUtc { get; set; } = DateTime.UtcNow;
    }
}
