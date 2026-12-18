namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The secret store over the Admiral's database (AG-4.1). A value is encrypted with <see cref="ISecretProtector"/> under
    /// the purpose <c>secret</c> and bound to the secret's id, so a copy moved to another row does not decrypt. A peer's
    /// credential is also stored as a SHA-256 hash, as tokens are (AG-2.6), so that it is found by the value presented.
    /// Thread safe.
    /// </summary>
    public sealed class SecretStore : ISecretStore
    {
        #region Public-Members

        /// <summary>
        /// Purpose of the encrypted values (<see cref="ISecretProtector"/>).
        /// </summary>
        public const string Purpose = "secret";

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ISecretProtector _Protector;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="protector">Encrypts values under the master key.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public SecretStore(DatabaseDriver database, ISecretProtector protector)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Protector = protector ?? throw new ArgumentNullException(nameof(protector));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<Secret> CreateAsync(string tenantId, string name, SecretKindEnum kind, string value, string? description, string? userId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            string checkedName = CheckName(name);
            CheckValue(value);
            Secret secret = new Secret
            {
                TenantId = tenantId,
                Name = checkedName,
                Kind = kind,
                Description = CheckDescription(description),
                CreatedByUserId = userId
            };
            if (await _Database.VaultSecrets.ReadByNameAsync(tenantId, checkedName, token).ConfigureAwait(false) != null)
                throw new DuplicateEntityException("Secret", "name", checkedName, "A secret named " + checkedName + " already exists in this tenant.");
            await SetValueAsync(secret, value, userId, token).ConfigureAwait(false);
            await _Database.VaultSecrets.CreateAsync(secret, token).ConfigureAwait(false);
            return secret;
        }

        /// <inheritdoc />
        public async Task<Secret> UpdateAsync(Secret secret, string? name, string? description, string? value, string? userId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(secret);
            if (name != null)
            {
                string checkedName = CheckName(name);
                if (!String.Equals(checkedName, secret.Name, StringComparison.Ordinal))
                {
                    Secret? other = await _Database.VaultSecrets.ReadByNameAsync(secret.TenantId, checkedName, token).ConfigureAwait(false);
                    if (other != null && other.Id != secret.Id) throw new DuplicateEntityException("Secret", "name", checkedName, "A secret named " + checkedName + " already exists in this tenant.");
                    secret.Name = checkedName;
                }
            }

            if (description != null) secret.Description = CheckDescription(description);
            if (value != null)
            {
                CheckValue(value);
                await SetValueAsync(secret, value, userId, token).ConfigureAwait(false);
            }

            return await _Database.VaultSecrets.UpdateAsync(secret, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<Secret?> ReadAsync(string tenantId, string idOrName, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrWhiteSpace(idOrName)) return null;
            string key = idOrName.Trim();
            return key.StartsWith(Constants.SecretIdPrefix, StringComparison.Ordinal)
                ? await _Database.VaultSecrets.ReadAsync(tenantId, key, token).ConfigureAwait(false)
                : await _Database.VaultSecrets.ReadByNameAsync(tenantId, key, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<EnumerationResult<Secret>> EnumerateAsync(string? tenantId, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            return _Database.VaultSecrets.EnumerateAsync(query, tenantId, token);
        }

        /// <inheritdoc />
        public Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            return _Database.VaultSecrets.DeleteAsync(tenantId, id, token);
        }

        /// <inheritdoc />
        public async Task<string?> UseAsync(string tenantId, string idOrName, CancellationToken token = default)
        {
            Secret? secret = await ReadAsync(tenantId, idOrName, token).ConfigureAwait(false);
            return secret == null ? null : await ReadValueAsync(secret, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<string?> ReadValueAsync(Secret secret, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(secret);
            if (String.IsNullOrEmpty(secret.EncryptedValue)) return null;
            return await _Protector.RevealAsync(Purpose, secret.Id, secret.EncryptedValue, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<Secret?> FindPeerCredentialAsync(string value, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(value)) return null;
            List<Secret> found = await _Database.VaultSecrets.ReadByLookupHashAsync(CredentialTokens.Hash(value), token).ConfigureAwait(false);
            return found.FirstOrDefault(s => s.Kind == SecretKindEnum.PeerCredential);
        }

        #endregion

        #region Private-Methods

        private async Task SetValueAsync(Secret secret, string value, string? userId, CancellationToken token)
        {
            secret.EncryptedValue = await _Protector.ProtectAsync(Purpose, secret.Id, value, token).ConfigureAwait(false);
            secret.HasValue = true;
            secret.ValuePreview = secret.Kind == SecretKindEnum.SigningKey ? null : Secret.PreviewOf(value);
            secret.LookupHash = secret.Kind == SecretKindEnum.PeerCredential ? CredentialTokens.Hash(value) : null;
            secret.ValueSetByUserId = userId;
            secret.ValueSetUtc = DateTime.UtcNow;
        }

        private static string CheckName(string? name)
        {
            string trimmed = (name ?? String.Empty).Trim();
            if (!Secret.IsValidName(trimmed))
                throw new ArgumentException("Name is required: at most " + Secret.MaxNameLength + " letters, digits, dots, dashes and underscores, not starting with " + Constants.SecretIdPrefix + ".", nameof(name));
            return trimmed;
        }

        private static void CheckValue(string? value)
        {
            if (String.IsNullOrEmpty(value)) throw new ArgumentException("Value is required.", nameof(value));
            if (value.Length > Secret.MaxValueLength) throw new ArgumentException("Value has at most " + Secret.MaxValueLength + " characters.", nameof(value));
        }

        private static string? CheckDescription(string? description)
        {
            string? trimmed = String.IsNullOrWhiteSpace(description) ? null : description.Trim();
            if (trimmed != null && trimmed.Length > Secret.MaxDescriptionLength) throw new ArgumentException("Description has at most " + Secret.MaxDescriptionLength + " characters.", nameof(description));
            return trimmed;
        }

        #endregion
    }
}
