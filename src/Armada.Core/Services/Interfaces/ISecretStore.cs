namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The secret store, the first part of the vault (AG-4.1). Values are encrypted at rest under the installation's master
    /// key, and nothing this interface returns as a <see cref="Secret"/> carries one. Who may write or read is decided by the
    /// callers: a route writes only for a person, and the reveal route is the one place a value leaves for a caller. The Admiral's
    /// own uses (an outbound credential, a signing key, a webhook secret) read a value with <see cref="UseAsync"/>.
    /// </summary>
    public interface ISecretStore
    {
        /// <summary>
        /// Store a new secret.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="name">Name, unique in the tenant (see <see cref="Secret.IsValidName"/>).</param>
        /// <param name="kind">Kind.</param>
        /// <param name="value">Value.</param>
        /// <param name="description">Description, or null.</param>
        /// <param name="userId">The person who wrote it, or null when the Admiral did.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret, without its value.</returns>
        /// <exception cref="System.ArgumentException">A name, value or description is not accepted.</exception>
        /// <exception cref="DuplicateEntityException">The tenant has a secret of that name.</exception>
        /// <exception cref="Armada.Core.Security.MasterKeyUnavailableException">The master key cannot be read.</exception>
        Task<Secret> CreateAsync(string tenantId, string name, SecretKindEnum kind, string value, string? description, string? userId, CancellationToken token = default);

        /// <summary>
        /// Store a new secret that may live outside the Admiral's database (AG-8.1, AG-8.2).
        /// </summary>
        /// <param name="secret">The secret: tenant, name, kind, description, provider, Harbor, reference, lease and expiry.</param>
        /// <param name="value">Value, for a secret the Admiral stores. Null for any other: the Admiral never receives it.</param>
        /// <param name="userId">The person who wrote it, or null when the Admiral did.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret, without its value.</returns>
        /// <exception cref="System.ArgumentNullException">The secret is missing.</exception>
        /// <exception cref="System.ArgumentException">A part is not accepted, or a value was given where the Admiral holds none.</exception>
        /// <exception cref="DuplicateEntityException">The tenant has a secret of that name.</exception>
        /// <exception cref="Armada.Core.Security.MasterKeyUnavailableException">The master key cannot be read.</exception>
        Task<Secret> CreateAsync(Secret secret, string? value, string? userId, CancellationToken token = default);

        /// <summary>
        /// Change a secret. Replacing its value keeps who did it and when, and never the old value.
        /// </summary>
        /// <param name="secret">The secret as read.</param>
        /// <param name="change">What changes.</param>
        /// <param name="userId">The person who changed it, or null when the Admiral did.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret, without its value.</returns>
        /// <exception cref="System.ArgumentNullException">An argument is missing.</exception>
        /// <exception cref="System.ArgumentException">A part is not accepted, or a value was given where the Admiral holds none.</exception>
        /// <exception cref="DuplicateEntityException">The tenant has another secret of that name.</exception>
        /// <exception cref="Armada.Core.Security.MasterKeyUnavailableException">The master key cannot be read.</exception>
        Task<Secret> UpdateAsync(Secret secret, SecretChange change, string? userId, CancellationToken token = default);

        /// <summary>
        /// The endpoint or vessel a secret is the key of, for a person, or null. Such a secret is renamed and deleted only with it.
        /// </summary>
        /// <param name="secret">The secret as read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>For example "API key of model endpoint Local models", or null.</returns>
        /// <exception cref="System.ArgumentNullException">The secret is missing.</exception>
        Task<string?> FindOwnerAsync(Secret secret, CancellationToken token = default);

        /// <summary>
        /// Record that a Harbor wrote the value of a secret it holds. The value itself never comes here.
        /// </summary>
        /// <param name="secret">The secret as read.</param>
        /// <param name="valueSetUtc">When the value was written on the Harbor, in UTC.</param>
        /// <param name="expiresUtc">When it expires, or null.</param>
        /// <param name="userId">The person who wrote it, or null when the Harbor does not know.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when that write was already on record.</returns>
        /// <exception cref="System.ArgumentNullException">The secret is missing.</exception>
        /// <exception cref="System.ArgumentException">No Harbor holds the secret.</exception>
        Task<bool> RecordHeldAsync(Secret secret, System.DateTime valueSetUtc, System.DateTime? expiresUtc, string? userId, CancellationToken token = default);

        /// <summary>
        /// Change a secret: rename it, describe it, or replace its value. Null leaves a part as it is.
        /// </summary>
        /// <param name="secret">The secret as read.</param>
        /// <param name="name">New name, or null.</param>
        /// <param name="description">New description, or null.</param>
        /// <param name="value">New value, or null.</param>
        /// <param name="userId">The person who changed it, or null when the Admiral did.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret, without its value.</returns>
        /// <exception cref="System.ArgumentException">A name, value or description is not accepted.</exception>
        /// <exception cref="DuplicateEntityException">The tenant has another secret of that name.</exception>
        /// <exception cref="Armada.Core.Security.MasterKeyUnavailableException">The master key cannot be read.</exception>
        Task<Secret> UpdateAsync(Secret secret, string? name, string? description, string? value, string? userId, CancellationToken token = default);

        /// <summary>
        /// Read a secret of a tenant by its id or its name.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="idOrName">Id (sec_) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret, or null.</returns>
        Task<Secret?> ReadAsync(string tenantId, string idOrName, CancellationToken token = default);

        /// <summary>
        /// One page of the secrets of a tenant, or of every tenant.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="query">Paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page, without values.</returns>
        Task<EnumerationResult<Secret>> EnumerateAsync(string? tenantId, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Delete a secret and every reveal scope that names it.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when one was deleted.</returns>
        Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Read the value of a secret for the Admiral's own use. Never hand it to a caller: the reveal route does that.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="idOrName">Id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The value, or null when there is no such secret, it has no value, or the value was encrypted under another master key.</returns>
        /// <exception cref="Armada.Core.Security.MasterKeyUnavailableException">The master key cannot be read.</exception>
        Task<string?> UseAsync(string tenantId, string idOrName, CancellationToken token = default);

        /// <summary>
        /// Read the value of a secret already read.
        /// </summary>
        /// <param name="secret">Secret.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The value, or null when it has none or it was encrypted under another master key.</returns>
        /// <exception cref="Armada.Core.Security.MasterKeyUnavailableException">The master key cannot be read.</exception>
        Task<string?> ReadValueAsync(Secret secret, CancellationToken token = default);

        /// <summary>
        /// Find the peer credential a caller presented, by the hash of its value.
        /// </summary>
        /// <param name="value">The value presented.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The secret, or null.</returns>
        Task<Secret?> FindPeerCredentialAsync(string value, CancellationToken token = default);
    }
}
