namespace Armada.Core.Services.Publishing
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// What the manifests of one repository say: the packages it publishes and the ones it uses (AG-8.16).
    /// </summary>
    public class PackageManifest
    {
        /// <summary>
        /// Packages it publishes.
        /// </summary>
        public List<FleetPackage> Packages { get; set; } = new List<FleetPackage>();

        /// <summary>
        /// Packages it uses.
        /// </summary>
        public List<FleetDependency> Dependencies { get; set; } = new List<FleetDependency>();

        /// <summary>
        /// Manifests that could not be read, each with the reason.
        /// </summary>
        public List<string> Problems { get; set; } = new List<string>();
    }
}
