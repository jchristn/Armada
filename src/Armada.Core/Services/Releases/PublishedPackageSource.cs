namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Publishing;

    /// <summary>
    /// The packages a vessel publishes according to the registries, for the dependency map of the fleet (AG-8.16).
    /// </summary>
    public sealed class PublishedPackageSource : IPublishedPackageSource
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        public PublishedPackageSource(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <inheritdoc />
        public async Task<List<FleetPackage>> ListAsync(Vessel vessel, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(vessel);
            string tenantId = String.IsNullOrEmpty(vessel.TenantId) ? Constants.DefaultTenantId : vessel.TenantId;
            List<FleetPackage> packages = new List<FleetPackage>();
            foreach (PackageRegistry registry in await _Database.Registries.EnumerateForVesselAsync(tenantId, vessel.Id, token).ConfigureAwait(false))
            {
                PackageEcosystemEnum? ecosystem = EcosystemOf(registry.Kind);
                if (ecosystem == null || !registry.Enabled) continue;
                foreach (RegistryPackage package in registry.Packages.Where(p => p.VesselId == vessel.Id))
                    packages.Add(new FleetPackage { TenantId = tenantId, VesselId = vessel.Id, Ecosystem = ecosystem.Value, Name = package.Package });
            }

            return packages;
        }

        // Null for a kind nothing depends on by name: files of a GitHub release and editor extensions.
        internal static PackageEcosystemEnum? EcosystemOf(RegistryKindEnum kind)
        {
            switch (kind)
            {
                case RegistryKindEnum.NuGet: return PackageEcosystemEnum.NuGet;
                case RegistryKindEnum.Npm: return PackageEcosystemEnum.Npm;
                case RegistryKindEnum.PyPi: return PackageEcosystemEnum.PyPi;
                case RegistryKindEnum.Oci: return PackageEcosystemEnum.ContainerImage;
                default: return null;
            }
        }
    }
}
