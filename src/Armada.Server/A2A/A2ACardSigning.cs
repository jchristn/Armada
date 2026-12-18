namespace Armada.Server.A2A
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Voltaic.A2A;

    /// <summary>
    /// The keys that sign a tenant's Agent Cards (AG-4.6): one active ECDSA P-256 key per tenant, made the first time a card
    /// is signed, and a rotation that keeps the key before it in the key set for a2a.previousKeyDays so that a caller holding
    /// a card signed with it can still check it. The private half is a secret of the tenant in the vault (kind SigningKey),
    /// read only here, and deleted when the key retires. Thread safe.
    /// </summary>
    public sealed class A2ACardSigning
    {
        #region Public-Members

        /// <summary>
        /// Most keys a tenant's key set lists, newest first.
        /// </summary>
        public const int MaxValidKeys = 20;

        #endregion

        #region Private-Members

        private const string _Header = "[A2ACardSigning] ";
        private const string _SecretPrefix = "a2a-card-signing-key.";
        private readonly DatabaseDriver _Database;
        private readonly ISecretStore _Secrets;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly SemaphoreSlim _Lock = new SemaphoreSlim(1, 1);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="secrets">The vault, which holds the private keys.</param>
        /// <param name="settings">Settings, for a2a.previousKeyDays.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
        public A2ACardSigning(DatabaseDriver database, ISecretStore secrets, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The keys of a tenant that still check a signature: the active one and any previous one inside its period, newest
        /// first, at most <see cref="MaxValidKeys"/>. Retired keys and their private halves are never listed.
        /// </summary>
        /// <param name="tenantId">Tenant ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The keys.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId is null or empty.</exception>
        public async Task<List<A2ASigningKey>> ValidKeysAsync(string tenantId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            List<A2ASigningKey> keys = await _Database.A2A.EnumerateSigningKeysAsync(tenantId, token).ConfigureAwait(false);
            DateTime now = DateTime.UtcNow;
            List<A2ASigningKey> valid = new List<A2ASigningKey>();
            foreach (A2ASigningKey key in keys)
            {
                if (key.State == A2ASigningKeyStateEnum.Previous && key.ValidUntilUtc.HasValue && key.ValidUntilUtc.Value <= now)
                {
                    key.State = A2ASigningKeyStateEnum.Retired;
                    key.RetiredUtc = now;
                    await _Database.A2A.UpdateSigningKeyAsync(key, token).ConfigureAwait(false);
                    if (!String.IsNullOrEmpty(key.SecretId)) await _Secrets.DeleteAsync(tenantId, key.SecretId, token).ConfigureAwait(false);
                    continue;
                }

                if (key.State != A2ASigningKeyStateEnum.Retired && valid.Count < MaxValidKeys) valid.Add(key);
            }

            return valid;
        }

        /// <summary>
        /// The JSON Web Key Set of a tenant: the public halves of its valid keys.
        /// </summary>
        /// <param name="tenantId">Tenant ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The key set as JSON.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId is null or empty.</exception>
        public async Task<string> KeySetJsonAsync(string tenantId, CancellationToken token = default)
        {
            A2AJsonWebKeySet set = new A2AJsonWebKeySet();
            foreach (A2ASigningKey key in await ValidKeysAsync(tenantId, token).ConfigureAwait(false))
            {
                A2AJsonWebKeySet one = A2AJsonWebKeySet.Parse("{\"keys\":[" + key.PublicJwk + "]}");
                set.Keys.AddRange(one.Keys);
            }

            return set.ToJson();
        }

        /// <summary>
        /// Sign a card with the tenant's active key, made now if the tenant has none.
        /// </summary>
        /// <param name="tenantId">Tenant ID.</param>
        /// <param name="card">The finished card.</param>
        /// <param name="jwksUrl">The https address of the key set, or null when the Admiral is not served over https.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">Thrown when tenantId is null or empty, or card is null.</exception>
        public async Task SignAsync(string tenantId, Voltaic.A2A.AgentCard card, string? jwksUrl, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            ArgumentNullException.ThrowIfNull(card);
            A2ASigningKey key = await ActiveKeyAsync(tenantId, null, token).ConfigureAwait(false);
            string? pem = String.IsNullOrEmpty(key.SecretId) ? null : await _Secrets.UseAsync(tenantId, key.SecretId, token).ConfigureAwait(false);
            if (pem == null) throw new InvalidOperationException("The signing key " + key.Id + " cannot be read with this master key. Rotate the tenant's key.");
            using ECDsa ecdsa = ECDsa.Create();
            ecdsa.ImportFromPem(pem);
            A2ACardSigner signer = A2ACardSigner.FromEcdsa(key.Id, ecdsa, jwksUrl != null && jwksUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? jwksUrl : null);
            await signer.SignAsync(card, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Rotate a tenant's key: a new key signs from now on, and the one before it stays in the key set for
        /// a2a.previousKeyDays.
        /// </summary>
        /// <param name="tenantId">Tenant ID.</param>
        /// <param name="userId">The person who rotated it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The keys of the tenant after the rotation, newest first.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId is null or empty.</exception>
        public async Task<List<A2ASigningKey>> RotateAsync(string tenantId, string? userId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            await _Lock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                DateTime now = DateTime.UtcNow;
                foreach (A2ASigningKey key in await _Database.A2A.EnumerateSigningKeysAsync(tenantId, token).ConfigureAwait(false))
                {
                    if (key.State != A2ASigningKeyStateEnum.Active) continue;
                    key.State = A2ASigningKeyStateEnum.Previous;
                    key.ValidUntilUtc = now.AddDays(_Settings.A2A.PreviousKeyDays);
                    await _Database.A2A.UpdateSigningKeyAsync(key, token).ConfigureAwait(false);
                }

                A2ASigningKey made = await CreateAsync(tenantId, userId, token).ConfigureAwait(false);
                _Logging.Info(_Header + "rotated the card signing key of " + tenantId + " to " + made.Id);
            }
            finally
            {
                _Lock.Release();
            }

            return await ValidKeysAsync(tenantId, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task<A2ASigningKey> ActiveKeyAsync(string tenantId, string? userId, CancellationToken token)
        {
            A2ASigningKey? active = (await _Database.A2A.EnumerateSigningKeysAsync(tenantId, token).ConfigureAwait(false)).FirstOrDefault(k => k.State == A2ASigningKeyStateEnum.Active);
            if (active != null) return active;
            await _Lock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                active = (await _Database.A2A.EnumerateSigningKeysAsync(tenantId, token).ConfigureAwait(false)).FirstOrDefault(k => k.State == A2ASigningKeyStateEnum.Active);
                return active ?? await CreateAsync(tenantId, userId, token).ConfigureAwait(false);
            }
            finally
            {
                _Lock.Release();
            }
        }

        private async Task<A2ASigningKey> CreateAsync(string tenantId, string? userId, CancellationToken token)
        {
            using ECDsa ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            A2ASigningKey key = new A2ASigningKey
            {
                TenantId = tenantId,
                Algorithm = A2ASignatureAlgorithms.ES256,
                State = A2ASigningKeyStateEnum.Active,
                CreatedByUserId = userId
            };
            key.PublicJwk = System.Text.Json.JsonSerializer.Serialize(A2AJsonWebKey.FromEcdsa(key.Id, ecdsa), A2AJson.DefaultOptions);
            Secret secret = await _Secrets.CreateAsync(tenantId, _SecretPrefix + key.Id, SecretKindEnum.SigningKey, ecdsa.ExportPkcs8PrivateKeyPem(), "Signs the Agent Cards of this tenant (A2A).", userId, token).ConfigureAwait(false);
            key.SecretId = secret.Id;
            await _Database.A2A.CreateSigningKeyAsync(key, token).ConfigureAwait(false);
            return key;
        }

        #endregion
    }
}
