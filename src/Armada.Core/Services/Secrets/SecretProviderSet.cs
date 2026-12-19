namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The providers of one host behind one <see cref="ISecretProvider"/> (AG-8.2). A reference that names another host is
    /// refused here, so no provider has to check it. Thread safe.
    /// </summary>
    public sealed class SecretProviderSet : ISecretProvider
    {
        #region Private-Members

        private readonly string? _HarborId;
        private readonly IReadOnlyList<ISecretProvider> _Providers;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="harborId">The Harbor this host is, or null for the Admiral's own host.</param>
        /// <param name="providers">Providers, asked in order.</param>
        /// <exception cref="ArgumentNullException">The providers are null.</exception>
        public SecretProviderSet(string? harborId, IEnumerable<ISecretProvider> providers)
        {
            ArgumentNullException.ThrowIfNull(providers);
            _HarborId = String.IsNullOrWhiteSpace(harborId) ? null : harborId.Trim();
            _Providers = providers.ToList();
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public bool Handles(SecretReference reference)
        {
            ArgumentNullException.ThrowIfNull(reference);
            return IsHere(reference) && Find(reference) != null;
        }

        /// <inheritdoc />
        public Task<SecretResolution> CheckAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(reference);
            ArgumentNullException.ThrowIfNull(context);
            SecretResolution? refused = Refuse(reference);
            return VaultTelemetry.TrackAsync("check", reference, () => refused != null ? Task.FromResult(refused) : Find(reference)!.CheckAsync(reference, context, token));
        }

        /// <inheritdoc />
        public Task<SecretResolution> ResolveAsync(SecretReference reference, SecretResolutionContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(reference);
            ArgumentNullException.ThrowIfNull(context);
            SecretResolution? refused = Refuse(reference);
            return VaultTelemetry.TrackAsync("resolve", reference, () => refused != null ? Task.FromResult(refused) : Find(reference)!.ResolveAsync(reference, context, token));
        }

        /// <inheritdoc />
        public Task<bool> ReleaseAsync(SecretResolution resolution, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(resolution);
            ISecretProvider? provider = Find(resolution.Reference);
            return provider == null ? Task.FromResult(true) : provider.ReleaseAsync(resolution, token);
        }

        #endregion

        #region Private-Methods

        private bool IsHere(SecretReference reference)
        {
            return String.Equals(reference.HarborId, _HarborId, StringComparison.Ordinal);
        }

        private ISecretProvider? Find(SecretReference reference)
        {
            return _Providers.FirstOrDefault(p => p.Handles(reference));
        }

        private SecretResolution? Refuse(SecretReference reference)
        {
            if (!IsHere(reference))
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.WrongHost, "The value is " + (reference.HarborId == null ? "on the Admiral's host" : "on Harbor " + reference.HarborId) + " and cannot be read here.");
            if (Find(reference) == null)
                return SecretResolution.Unavailable(reference, SecretResolutionStateEnum.Invalid, "This host resolves no " + reference.Provider + " reference.");
            return null;
        }

        #endregion
    }
}
