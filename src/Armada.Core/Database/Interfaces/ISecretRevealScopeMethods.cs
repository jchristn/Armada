namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the secrets a personal token may reveal (AG-4.2).
    /// </summary>
    public interface ISecretRevealScopeMethods
    {
        /// <summary>
        /// The scope of one token.
        /// </summary>
        /// <param name="credentialId">Token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows.</returns>
        Task<List<SecretRevealScope>> EnumerateByCredentialAsync(string credentialId, CancellationToken token = default);

        /// <summary>
        /// The tokens that may reveal one secret.
        /// </summary>
        /// <param name="secretId">Secret.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows.</returns>
        Task<List<SecretRevealScope>> EnumerateBySecretAsync(string secretId, CancellationToken token = default);

        /// <summary>
        /// Every scope of a tenant, or of every tenant.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows.</returns>
        Task<List<SecretRevealScope>> EnumerateByTenantAsync(string? tenantId, CancellationToken token = default);

        /// <summary>
        /// Read one row.
        /// </summary>
        /// <param name="credentialId">Token.</param>
        /// <param name="secretId">Secret.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The row, or null.</returns>
        Task<SecretRevealScope?> ReadAsync(string credentialId, string secretId, CancellationToken token = default);

        /// <summary>
        /// Replace the whole scope of a token.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="credentialId">Token.</param>
        /// <param name="scopes">The new rows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task ReplaceAsync(string tenantId, string credentialId, List<SecretRevealScope> scopes, CancellationToken token = default);

        /// <summary>
        /// Record that a token revealed a secret.
        /// </summary>
        /// <param name="credentialId">Token.</param>
        /// <param name="secretId">Secret.</param>
        /// <param name="usedUtc">When.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task MarkUsedAsync(string credentialId, string secretId, DateTime usedUtc, CancellationToken token = default);
    }
}
