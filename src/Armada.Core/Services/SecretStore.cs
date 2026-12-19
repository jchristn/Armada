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
    using Armada.Core.Services.Secrets;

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

        /// <summary>
        /// Called after a secret's value, name or existence changed, so that the Admiral stops using what it read before. Null
        /// calls nothing.
        /// </summary>
        public Func<Secret, CancellationToken, Task>? OnChanged { get; set; } = null;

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
        public Task<Secret> CreateAsync(string tenantId, string name, SecretKindEnum kind, string value, string? description, string? userId, CancellationToken token = default)
        {
            return CreateAsync(new Secret { TenantId = tenantId, Name = name, Kind = kind, Description = description }, value, userId, token);
        }

        /// <inheritdoc />
        public async Task<Secret> CreateAsync(Secret secret, string? value, string? userId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(secret);
            if (String.IsNullOrEmpty(secret.TenantId)) throw new ArgumentException("A secret belongs to a tenant.", nameof(secret));
            secret.Name = SecretRules.CheckName(secret.Name);
            secret.Description = SecretRules.CheckDescription(secret.Description);
            Normalize(secret);
            SecretRules.CheckReference(secret);
            bool here = secret.Location == Secret.LocationAdmiral;
            if (here) SecretRules.CheckValue(value);
            else if (!String.IsNullOrEmpty(value)) throw new ArgumentException(NoValueHere(secret), nameof(value));
            secret.CreatedByUserId = userId;
            secret.HasValue = secret.Location != Secret.LocationHarbor;
            secret.ValueSetUtc = null;
            secret.ValueSetByUserId = null;
            secret.ExpiryStage = SecretExpiryStageEnum.None;
            if (await _Database.VaultSecrets.ReadByNameAsync(secret.TenantId, secret.Name, token).ConfigureAwait(false) != null) throw Duplicate(secret.Name);
            if (here) await SetValueAsync(secret, value!, userId, token).ConfigureAwait(false);
            await _Database.VaultSecrets.CreateAsync(secret, here ? ChangeOf(secret) : null, token).ConfigureAwait(false);
            await ChangedAsync(secret, token).ConfigureAwait(false);
            return secret;
        }

        /// <inheritdoc />
        public Task<Secret> UpdateAsync(Secret secret, string? name, string? description, string? value, string? userId, CancellationToken token = default)
        {
            return UpdateAsync(secret, new SecretChange { Name = name, Description = description, Value = value }, userId, token);
        }

        /// <inheritdoc />
        public async Task<Secret> UpdateAsync(Secret secret, SecretChange change, string? userId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(secret);
            ArgumentNullException.ThrowIfNull(change);
            if (change.Name != null)
            {
                string checkedName = SecretRules.CheckName(change.Name);
                if (!String.Equals(checkedName, secret.Name, StringComparison.Ordinal))
                {
                    Secret? other = await _Database.VaultSecrets.ReadByNameAsync(secret.TenantId, checkedName, token).ConfigureAwait(false);
                    if (other != null && other.Id != secret.Id) throw Duplicate(checkedName);
                    secret.Name = checkedName;
                }
            }

            if (change.Description != null) secret.Description = SecretRules.CheckDescription(change.Description);
            if (change.ReferenceKey != null) secret.ReferenceKey = change.ReferenceKey;
            if (change.ReferenceField != null) secret.ReferenceField = change.ReferenceField;
            if (change.Lease != null) secret.Lease = change.Lease;
            Normalize(secret);
            SecretRules.CheckReference(secret);
            if (change.Value != null)
            {
                if (secret.Location != Secret.LocationAdmiral) throw new ArgumentException(NoValueHere(secret), nameof(change));
                SecretRules.CheckValue(change.Value);
                await SetValueAsync(secret, change.Value, userId, token).ConfigureAwait(false);
                secret.ExpiresUtc = null;
            }

            if (change.RemoveExpiry) secret.ExpiresUtc = null;
            if (change.ExpiresUtc != null) secret.ExpiresUtc = change.ExpiresUtc;
            if (change.Value != null || change.RemoveExpiry || change.ExpiresUtc != null) secret.ExpiryStage = SecretExpiryStageEnum.None;
            await _Database.VaultSecrets.UpdateAsync(secret, change.Value == null ? null : ChangeOf(secret), token).ConfigureAwait(false);
            await ChangedAsync(secret, token).ConfigureAwait(false);
            return secret;
        }

        /// <inheritdoc />
        public Task<string?> FindOwnerAsync(Secret secret, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(secret);
            return EntitySecrets.FindOwnerAsync(_Database, secret, token);
        }

        /// <inheritdoc />
        public async Task<bool> RecordHeldAsync(Secret secret, DateTime valueSetUtc, DateTime? expiresUtc, string? userId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(secret);
            if (secret.Location != Secret.LocationHarbor) throw new ArgumentException("Only a secret that a Harbor holds is reported by one.", nameof(secret));
            if (secret.ValueSetUtc != null && valueSetUtc <= secret.ValueSetUtc.Value.AddMilliseconds(1)) return false;
            secret.ValueSetUtc = valueSetUtc;
            secret.ValueSetByUserId = userId;
            secret.HasValue = true;
            secret.ExpiresUtc = expiresUtc;
            secret.ExpiryStage = SecretExpiryStageEnum.None;
            await _Database.VaultSecrets.UpdateAsync(secret, ChangeOf(secret), token).ConfigureAwait(false);
            return true;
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
        public async Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            Secret? secret = await _Database.VaultSecrets.ReadAsync(tenantId, id, token).ConfigureAwait(false);
            if (secret == null || !await _Database.VaultSecrets.DeleteAsync(tenantId, id, token).ConfigureAwait(false)) return false;
            secret.EncryptedValue = null;
            secret.HasValue = false;
            await ChangedAsync(secret, token).ConfigureAwait(false);
            return true;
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
            secret.ValuePreview = secret.Kind == SecretKindEnum.SigningKey || secret.Kind == SecretKindEnum.KeyPair || secret.Kind == SecretKindEnum.File ? null : Secret.PreviewOf(value);
            secret.LookupHash = secret.Kind == SecretKindEnum.PeerCredential ? CredentialTokens.Hash(value) : null;
            secret.ValueSetByUserId = userId;
            secret.ValueSetUtc = DateTime.UtcNow;
        }

        private async Task ChangedAsync(Secret secret, CancellationToken token)
        {
            if (OnChanged != null) await OnChanged(secret, token).ConfigureAwait(false);
        }

        private static SecretValueChange ChangeOf(Secret secret)
        {
            return new SecretValueChange { SetByUserId = secret.ValueSetByUserId, HarborId = secret.HarborId, SetUtc = secret.ValueSetUtc ?? DateTime.UtcNow };
        }

        private static DuplicateEntityException Duplicate(string name)
        {
            return new DuplicateEntityException("Secret", "name", name, "A secret named " + name + " already exists in this tenant.");
        }

        private static string NoValueHere(Secret secret)
        {
            return secret.Location == Secret.LocationHarbor
                ? "The Admiral takes no value for a secret that a Harbor holds. Enter it on that computer: in the Harbor app under Secrets, or with armada-harbor --set-secret " + secret.Name + "."
                : "A secret from the provider " + secret.Provider + " has no value here. Change the value at its source.";
        }

        private static void Normalize(Secret secret)
        {
            secret.HarborId = Trimmed(secret.HarborId);
            secret.ReferenceKey = Trimmed(secret.ReferenceKey);
            secret.ReferenceField = Trimmed(secret.ReferenceField);
            if (secret.Lease == null && SecretReference.SourceOf(secret.Provider) == SecretSourceEnum.Leased) secret.Lease = new SecretLeaseOptions();
        }

        private static string? Trimmed(string? text)
        {
            return String.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        #endregion
    }
}
