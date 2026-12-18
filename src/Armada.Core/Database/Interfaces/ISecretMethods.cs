namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for secrets in the vault (AG-4.1). Rows hold the encrypted value only.
    /// </summary>
    public interface ISecretMethods
    {
        /// <summary>
        /// Store a secret.
        /// </summary>
        /// <param name="secret">Secret, with its encrypted value.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret.</returns>
        Task<Secret> CreateAsync(Secret secret, CancellationToken token = default);

        /// <summary>
        /// Store a changed secret: name, description, the value columns and when it was last revealed.
        /// </summary>
        /// <param name="secret">Secret.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret.</returns>
        Task<Secret> UpdateAsync(Secret secret, CancellationToken token = default);

        /// <summary>
        /// Read a secret of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret, or null.</returns>
        Task<Secret?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Read a secret by its ID in any tenant.
        /// </summary>
        /// <param name="id">ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret, or null.</returns>
        Task<Secret?> ReadByIdAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read a secret of a tenant by its name.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="name">Name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret, or null.</returns>
        Task<Secret?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default);

        /// <summary>
        /// Read the secrets whose lookup hash is this one.
        /// </summary>
        /// <param name="lookupHash">Hash of a value.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secrets.</returns>
        Task<List<Secret>> ReadByLookupHashAsync(string lookupHash, CancellationToken token = default);

        /// <summary>
        /// Delete a secret and the reveal scopes that name it.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when one was deleted.</returns>
        Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// One page of secrets.
        /// </summary>
        /// <param name="query">Paging, order and dates.</param>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<Secret>> EnumerateAsync(EnumerationQuery query, string? tenantId, CancellationToken token = default);
    }
}
