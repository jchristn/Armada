namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for credentials.
    /// </summary>
    public interface ICredentialMethods
    {
        /// <summary>
        /// Create a credential.
        /// </summary>
        Task<Credential> CreateAsync(Credential credential, CancellationToken token = default);

        /// <summary>
        /// Read a credential by tenant and identifier (tenant-scoped).
        /// </summary>
        Task<Credential?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Read a credential by identifier only (admin, no tenant filter).
        /// </summary>
        Task<Credential?> ReadByIdAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read a credential by its value, which is hashed for the lookup (global lookup for auth).
        /// </summary>
        Task<Credential?> ReadByBearerTokenAsync(string bearerToken, CancellationToken token = default);

        /// <summary>
        /// Record that a credential was used. Changes nothing else.
        /// </summary>
        Task TouchAsync(string id, DateTime usedUtc, CancellationToken token = default);

        /// <summary>
        /// Delete the sessions that expired before a moment.
        /// </summary>
        Task<int> DeleteExpiredSessionsAsync(DateTime beforeUtc, CancellationToken token = default);

        /// <summary>
        /// Every credential whose value a 1.x release issued and that was not replaced since, for a tenant or (null) all.
        /// </summary>
        Task<List<Credential>> EnumerateIssuedBeforeUpgradeAsync(string? tenantId, CancellationToken token = default);

        /// <summary>
        /// Update a credential.
        /// </summary>
        Task<Credential> UpdateAsync(Credential credential, CancellationToken token = default);

        /// <summary>
        /// Every tenant's credentials in the order of their ids, a page at a time.
        /// </summary>
        /// <param name="afterId">The last id of the page before, or null for the first page.</param>
        /// <param name="limit">Most rows, 1 to 1,000.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The credentials.</returns>
        Task<List<Credential>> EnumerateAfterAsync(string? afterId, int limit, CancellationToken token = default);

        /// <summary>
        /// Replace the encrypted copy of a token, encrypted again under another key, when nobody wrote it in between.
        /// </summary>
        /// <param name="id">Credential.</param>
        /// <param name="expected">The encrypted copy that was read.</param>
        /// <param name="encrypted">The new encrypted copy of the same token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the row changed in between or is gone.</returns>
        Task<bool> ReplaceEncryptedTokenAsync(string id, string expected, string encrypted, CancellationToken token = default);

        /// <summary>
        /// Delete a credential by tenant and identifier.
        /// </summary>
        Task DeleteAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Enumerate all credentials in a tenant.
        /// </summary>
        Task<List<Credential>> EnumerateAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Enumerate credentials with pagination and filtering (tenant-scoped).
        /// </summary>
        Task<EnumerationResult<Credential>> EnumerateAsync(string tenantId, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Enumerate credentials with pagination and filtering across all tenants (admin, unscoped).
        /// </summary>
        Task<EnumerationResult<Credential>> EnumerateAsync(EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Enumerate credentials for a specific user in a tenant.
        /// </summary>
        Task<List<Credential>> EnumerateByUserAsync(string tenantId, string userId, CancellationToken token = default);

        /// <summary>
        /// Enumerate credentials for a specific user in a tenant with pagination and filtering.
        /// </summary>
        Task<EnumerationResult<Credential>> EnumerateByUserAsync(string tenantId, string userId, EnumerationQuery query, CancellationToken token = default);
    }
}
