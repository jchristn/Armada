namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Registries and the packages vessels publish to them (AG-8.9).
    /// </summary>
    public interface IRegistryMethods
    {
        /// <summary>
        /// Add a registry with its packages.
        /// </summary>
        /// <param name="registry">The registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored registry.</returns>
        Task<PackageRegistry> CreateAsync(PackageRegistry registry, CancellationToken token = default);

        /// <summary>
        /// Replace a registry and its packages.
        /// </summary>
        /// <param name="registry">The registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored registry.</returns>
        Task<PackageRegistry> UpdateAsync(PackageRegistry registry, CancellationToken token = default);

        /// <summary>
        /// Record what the registry said about its key, without touching anything else.
        /// </summary>
        /// <param name="id">The registry.</param>
        /// <param name="state">The state.</param>
        /// <param name="reason">Why it is suspect, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the registry exists.</returns>
        Task<bool> SetKeyStateAsync(string id, RegistryKeyStateEnum state, string? reason, CancellationToken token = default);

        /// <summary>
        /// Read a registry with its packages.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">The registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The registry, or null.</returns>
        Task<PackageRegistry?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Read a registry by its name.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="name">Its name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The registry, or null.</returns>
        Task<PackageRegistry?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default);

        /// <summary>
        /// Remove a registry with its packages.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">The registry.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was there.</returns>
        Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// The registries a vessel publishes to, each with only the packages of that vessel.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="vesselId">The vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The registries, by name.</returns>
        Task<List<PackageRegistry>> EnumerateForVesselAsync(string tenantId, string vesselId, CancellationToken token = default);

        /// <summary>
        /// The registries whose key has an expiry date.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every one.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The registries with their packages, soonest first.</returns>
        Task<List<PackageRegistry>> EnumerateWithExpiryAsync(string? tenantId, CancellationToken token = default);

        /// <summary>
        /// A page of registries with their packages.
        /// </summary>
        /// <param name="query">Page and created range.</param>
        /// <param name="tenantId">Tenant, or null for every one.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<PackageRegistry>> EnumerateAsync(EnumerationQuery query, string? tenantId, CancellationToken token = default);
    }
}
