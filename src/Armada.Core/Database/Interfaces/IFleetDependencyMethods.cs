namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The packages vessels publish and use (AG-8.16).
    /// </summary>
    public interface IFleetDependencyMethods
    {
        /// <summary>
        /// Replace everything known of one vessel with what its manifests say now.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="vesselId">Vessel.</param>
        /// <param name="packages">What it publishes.</param>
        /// <param name="dependencies">What it uses.</param>
        /// <param name="scannedUtc">When the manifests were read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task ReplaceForVesselAsync(string tenantId, string vesselId, IReadOnlyCollection<FleetPackage> packages, IReadOnlyCollection<FleetDependency> dependencies, DateTime scannedUtc, CancellationToken token = default);

        /// <summary>
        /// The packages a vessel publishes.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="vesselId">Vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<List<FleetPackage>> ListPackagesAsync(string tenantId, string vesselId, CancellationToken token = default);

        /// <summary>
        /// Every use, in a tenant, of a package that another vessel of the tenant publishes, with both names.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<List<FleetDependency>> ListInternalAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// One page of the uses in which the user or the publisher belongs to a fleet. VesselId narrows it to one vessel.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="fleetId">Fleet.</param>
        /// <param name="query">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<EnumerationResult<FleetDependency>> EnumerateByFleetAsync(string tenantId, string fleetId, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// When the manifests of a vessel were last read, or null.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant where the method allows it.</param>
        /// <param name="vesselId">Vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<DateTime?> ReadScannedAsync(string tenantId, string vesselId, CancellationToken token = default);
    }
}
