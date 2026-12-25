namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Reads secrets the Admiral stores (AG-8.2), in the tenant the value is for and no other. Stateless and thread safe.
    /// </summary>
    public sealed class StoredSecretProvider : ISecretProvider
    {
        #region Private-Members

        private readonly ISecretStore _Store;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="store">The vault.</param>
        /// <exception cref="ArgumentNullException">The store is null.</exception>
        public StoredSecretProvider(ISecretStore store)
        {
            _Store = store ?? throw new ArgumentNullException(nameof(store));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public bool Handles(SecretReference reference)
        {
            ArgumentNullException.ThrowIfNull(reference);
            return reference.Source == SecretSourceEnum.Stored && reference.HarborId == null;
        }

        /// <inheritdoc />
        public async Task<SecretResolution> CheckAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            Secret? secret = await FindAsync(reference, context, token).ConfigureAwait(false);
            if (secret == null || !secret.HasValue) return Missing(reference);
            // As ResolveAsync answers: a value another host holds is not one this Admiral can give.
            if (secret.Location != Secret.LocationAdmiral) return WrongHost(reference, secret);
            return SecretResolution.Present(reference);
        }

        /// <inheritdoc />
        public async Task<SecretResolution> ResolveAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            Secret? secret = await FindAsync(reference, context, token).ConfigureAwait(false);
            if (secret == null) return Missing(reference);
            if (secret.Location != Secret.LocationAdmiral) return WrongHost(reference, secret);
            try
            {
                string? value = await _Store.ReadValueAsync(secret, token).ConfigureAwait(false);
                return value != null ? SecretResolution.Resolved(reference, value, secret.ExpiresUtc)
                    : SecretResolution.Unavailable(reference, secret.HasValue ? SecretResolutionStateEnum.Failed : SecretResolutionStateEnum.NotFound, "Secret " + secret.Name + " has no value this Admiral can read. Write it again.");
            }
            catch (MasterKeyUnavailableException ex)
            {
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Failed, ex.Message);
            }
        }

        /// <inheritdoc />
        public Task<bool> ReleaseAsync(SecretResolution resolution, CancellationToken token = default)
        {
            return Task.FromResult(true);
        }

        #endregion

        #region Private-Methods

        private async Task<Secret?> FindAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(reference);
            ArgumentNullException.ThrowIfNull(context);
            string? key = reference.SecretId ?? reference.Name;
            return String.IsNullOrWhiteSpace(key) || String.IsNullOrEmpty(context.TenantId) ? null : await _Store.ReadAsync(context.TenantId, key, token).ConfigureAwait(false);
        }

        private static SecretResolution WrongHost(SecretReference reference, Secret secret)
        {
            return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.WrongHost, "Secret " + secret.Name + " is not stored in the Admiral.");
        }

        private static SecretResolution Missing(SecretReference reference)
        {
            return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.NotFound, "The vault has no secret " + (reference.Name ?? reference.SecretId) + " with a value in this tenant.");
        }

        #endregion
    }
}
