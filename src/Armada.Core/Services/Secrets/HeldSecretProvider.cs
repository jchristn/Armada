namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Resolves the secrets a Harbor holds, on that Harbor (AG-8.2, AG-8.33). Stateless and thread safe.
    /// </summary>
    public sealed class HeldSecretProvider : ISecretProvider
    {
        #region Private-Members

        private readonly HostSecretStore _Store;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="store">The Harbor's store.</param>
        /// <exception cref="ArgumentNullException">The store is missing.</exception>
        public HeldSecretProvider(HostSecretStore store)
        {
            _Store = store ?? throw new ArgumentNullException(nameof(store));
        }

        /// <summary>
        /// Everything a Harbor resolves: what it holds, its own variables and files, the outside secret managers and leases.
        /// </summary>
        /// <param name="harborId">The Harbor.</param>
        /// <param name="store">Its store.</param>
        /// <param name="protectedDirectories">Directories no reference may read.</param>
        /// <param name="send">Sends a lease's HTTP requests.</param>
        /// <returns>The providers.</returns>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public static SecretProviderSet ForHarbor(string harborId, HostSecretStore store, IEnumerable<string> protectedDirectories, Func<string?, HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            HostSecretProvider host = new HostSecretProvider(protectedDirectories);
            return new SecretProviderSet(harborId, new ISecretProvider[] { new HeldSecretProvider(store), host, new ExternalSecretProvider(), new LeasedSecretProvider(host, send) });
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public bool Handles(SecretReference reference)
        {
            ArgumentNullException.ThrowIfNull(reference);
            return reference.Source == SecretSourceEnum.Stored && reference.HarborId != null;
        }

        /// <inheritdoc />
        public async Task<SecretResolution> CheckAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            string? key = KeyOf(reference, context);
            try
            {
                return key != null && await _Store.HasAsync(key, token).ConfigureAwait(false) ? SecretResolution.Present(reference) : Missing(reference);
            }
            catch (IOException ex)
            {
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Failed, ex.Message);
            }
        }

        /// <inheritdoc />
        public async Task<SecretResolution> ResolveAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            string? key = KeyOf(reference, context);
            if (key == null) return Missing(reference);
            try
            {
                string? value = await _Store.UseAsync(key, token).ConfigureAwait(false);
                return value != null ? SecretResolution.Resolved(reference, value) : Missing(reference);
            }
            catch (Exception ex) when (ex is IOException || ex is MasterKeyUnavailableException)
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

        private static string? KeyOf(SecretReference reference, SecretResolutionContext context)
        {
            ArgumentNullException.ThrowIfNull(reference);
            ArgumentNullException.ThrowIfNull(context);
            string? key = reference.SecretId ?? reference.Name;
            return String.IsNullOrWhiteSpace(key) ? null : key;
        }

        private static SecretResolution Missing(SecretReference reference)
        {
            return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.NotFound, "This computer holds no value for secret " + (reference.Name ?? reference.SecretId) + ". Enter it in the Harbor app under Secrets.");
        }

        #endregion
    }
}
