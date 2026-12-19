namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A package that a vessel publishes, as its manifests say, or as a registry entry of the vessel says (AG-8.16).
    /// </summary>
    public class FleetPackage
    {
        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The vessel that publishes it.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// Where it comes from.
        /// </summary>
        public PackageEcosystemEnum Ecosystem { get; set; } = PackageEcosystemEnum.NuGet;

        /// <summary>
        /// Name as it is written in the manifest.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Version in the manifest, or null.
        /// </summary>
        public string? Version { get; set; } = null;

        /// <summary>
        /// The file that names it, from the root of the repository.
        /// </summary>
        public string ManifestPath { get; set; } = "";

        /// <summary>
        /// When the manifest was read.
        /// </summary>
        public DateTime ScannedUtc { get; set; } = DateTime.UtcNow;
    }
}
