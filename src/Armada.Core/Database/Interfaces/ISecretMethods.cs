namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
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
        /// <param name="change">The write of its value, for the history, or null when it has none here.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret.</returns>
        Task<Secret> CreateAsync(Secret secret, SecretValueChange? change, CancellationToken token = default);

        /// <summary>
        /// Store a changed secret: name, description and where it lives. Its value columns are written only with a change.
        /// </summary>
        /// <param name="secret">Secret.</param>
        /// <param name="change">The write of its value, for the history, or null when the value stays as it is stored.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret.</returns>
        Task<Secret> UpdateAsync(Secret secret, SecretValueChange? change, CancellationToken token = default);

        /// <summary>
        /// Record when a secret was last revealed.
        /// </summary>
        /// <param name="id">ID.</param>
        /// <param name="revealedUtc">When, in UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task MarkRevealedAsync(string id, DateTime revealedUtc, CancellationToken token = default);

        /// <summary>
        /// Record how close a secret's expiry was when it was last announced.
        /// </summary>
        /// <param name="id">ID.</param>
        /// <param name="stage">Stage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task MarkExpiryStageAsync(string id, SecretExpiryStageEnum stage, CancellationToken token = default);

        /// <summary>
        /// Replace the stored form of a value, encrypted again under another key, when nobody wrote it in between.
        /// </summary>
        /// <param name="id">ID.</param>
        /// <param name="expected">The stored form that was read.</param>
        /// <param name="encrypted">The new stored form of the same value.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the row changed in between or is gone.</returns>
        Task<bool> ReplaceEncryptedAsync(string id, string expected, string encrypted, CancellationToken token = default);

        /// <summary>
        /// Every tenant's secrets in the order of their ids, a page at a time.
        /// </summary>
        /// <param name="afterId">The last id of the page before, or null for the first page.</param>
        /// <param name="limit">Most rows, 1 to 1,000.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secrets.</returns>
        Task<List<Secret>> EnumerateAfterAsync(string? afterId, int limit, CancellationToken token = default);

        /// <summary>
        /// The secrets of a tenant that are on one Harbor's host.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="harborId">Harbor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secrets, by name.</returns>
        Task<List<Secret>> EnumerateByHarborAsync(string tenantId, string harborId, CancellationToken token = default);

        /// <summary>
        /// Every tenant's secrets that expire before a time, soonest first, at most 1,000.
        /// </summary>
        /// <param name="beforeUtc">The time, in UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secrets.</returns>
        Task<List<Secret>> EnumerateExpiringAsync(DateTime beforeUtc, CancellationToken token = default);

        /// <summary>
        /// How many secrets a tenant has.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// When and by whom a secret's value was written, newest first.
        /// </summary>
        /// <param name="secretId">Secret.</param>
        /// <param name="limit">Most rows, 1 to 1,000.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The history, without values.</returns>
        Task<List<SecretValueChange>> ReadChangesAsync(string secretId, int limit, CancellationToken token = default);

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
