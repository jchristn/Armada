namespace Armada.Core.Database.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the records of manifest applies.
    /// </summary>
    public interface IManifestApplyMethods
    {
        /// <summary>
        /// Store an apply.
        /// </summary>
        /// <param name="apply">Apply.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The apply.</returns>
        Task<ManifestApply> CreateAsync(ManifestApply apply, CancellationToken token = default);

        /// <summary>
        /// Read an apply of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="id">Apply id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The apply, or null.</returns>
        Task<ManifestApply?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Store the status, steps, checklist, proposal and revert of an apply.
        /// </summary>
        /// <param name="apply">Apply.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Whether a row changed.</returns>
        Task<bool> UpdateAsync(ManifestApply apply, CancellationToken token = default);

        /// <summary>
        /// Read a page of the applies of a tenant.
        /// </summary>
        /// <param name="query">Paging, order and created-time filters.</param>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<ManifestApply>> EnumeratePageAsync(EnumerationQuery query, string tenantId, CancellationToken token = default);
    }
}
