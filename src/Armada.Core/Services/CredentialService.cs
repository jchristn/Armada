namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;

    /// <summary>
    /// Creates, replaces and reveals credentials (AG-2.6, AG-2.8). The kind comes from the caller of this class, which is a
    /// route, and never from a request. Who may do what is decided before. Thread safe.
    /// </summary>
    public sealed class CredentialService
    {
        #region Public-Members

        /// <summary>
        /// Shortest secret a client may register for elevation, and shortest ARMADA_ENROLLMENT_CODE.
        /// </summary>
        public const int MinimumSecretLength = 32;

        /// <summary>
        /// How long an enrollment code works, in hours, when its creator does not say.
        /// </summary>
        public const int DefaultEnrollmentHours = 24;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ISecretProtector _Secrets;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="secrets">Encrypts the copies that can be revealed.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public CredentialService(DatabaseDriver database, ISecretProtector secrets)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Open a session for a person who has just proved who they are.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">User.</param>
        /// <param name="client">Client that signs in, or null when it did not say.</param>
        /// <param name="elevationSecret">Secret the client registers for later elevation, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The session, with its value in <see cref="Credential.BearerToken"/>.</returns>
        /// <exception cref="ArgumentNullException">The tenant or user is missing.</exception>
        /// <exception cref="ArgumentException">The elevation secret is too short.</exception>
        public async Task<Credential> OpenSessionAsync(string tenantId, string userId, CredentialClientEnum? client, string? elevationSecret = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (!String.IsNullOrEmpty(elevationSecret) && elevationSecret.Length < MinimumSecretLength)
                throw new ArgumentException("ElevationSecret must have at least " + MinimumSecretLength + " characters.", nameof(elevationSecret));

            DateTime now = DateTime.UtcNow;
            await _Database.Credentials.DeleteExpiredSessionsAsync(now, token).ConfigureAwait(false);
            CredentialClientEnum named = client ?? CredentialClientEnum.Unknown;
            bool stored = named == CredentialClientEnum.Cli || named == CredentialClientEnum.Tui;
            Credential session = new Credential
            {
                TenantId = tenantId,
                UserId = userId,
                Name = "Session (" + named + ")",
                Kind = CredentialKindEnum.Session,
                Client = named,
                BearerToken = CredentialTokens.Create(CredentialKindEnum.Session),
                ElevationSecretHash = String.IsNullOrEmpty(elevationSecret) ? null : CredentialTokens.Hash(elevationSecret),
                ExpiresUtc = stored ? now.AddDays(Constants.StoredSessionLifetimeDays) : now.AddHours(Constants.SessionTokenLifetimeHours)
            };
            return await _Database.Credentials.CreateAsync(session, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Create a token that can be revealed later.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="userId">Owner.</param>
        /// <param name="kind">Kind; not a session.</param>
        /// <param name="name">Name, or null.</param>
        /// <param name="scope">Harbor id for a Harbor credential, otherwise null.</param>
        /// <param name="expiresUtc">Expiry, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The credential, with its value in <see cref="Credential.BearerToken"/>.</returns>
        /// <exception cref="ArgumentNullException">The tenant or user is missing.</exception>
        /// <exception cref="ArgumentException">The kind, scope or expiry does not fit.</exception>
        public async Task<Credential> CreateAsync(string tenantId, string userId, CredentialKindEnum kind, string? name, string? scope = null, DateTime? expiresUtc = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            Validate(kind, scope, expiresUtc);
            Credential credential = new Credential
            {
                TenantId = tenantId,
                UserId = userId,
                Name = String.IsNullOrWhiteSpace(name) ? null : name.Trim(),
                Kind = kind,
                Scope = kind == CredentialKindEnum.Harbor ? scope!.Trim() : null,
                ExpiresUtc = expiresUtc?.ToUniversalTime()
            };
            await SetValueAsync(credential, token).ConfigureAwait(false);
            return await _Database.Credentials.CreateAsync(credential, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Replace the value of a token. The old one stops working at once.
        /// </summary>
        /// <param name="credential">Credential as read from the database; not a session.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The credential, with its new value in <see cref="Credential.BearerToken"/>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="credential"/> is null.</exception>
        /// <exception cref="ArgumentException">The credential is a session.</exception>
        public async Task<Credential> RotateAsync(Credential credential, CancellationToken token = default)
        {
            if (credential == null) throw new ArgumentNullException(nameof(credential));
            if (credential.Kind == CredentialKindEnum.Session) throw new ArgumentException("A session is not replaced. Sign in again.", nameof(credential));
            await SetValueAsync(credential, token).ConfigureAwait(false);
            credential.IssuedBeforeUpgrade = false;
            return await _Database.Credentials.UpdateAsync(credential, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Replace every token a 1.x release issued. The new values are read through reveal.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The credentials whose values changed, without the values.</returns>
        public async Task<CredentialRotation> RotateIssuedBeforeUpgradeAsync(string? tenantId, CancellationToken token = default)
        {
            CredentialRotation rotation = new CredentialRotation();
            foreach (Credential credential in await _Database.Credentials.EnumerateIssuedBeforeUpgradeAsync(tenantId, token).ConfigureAwait(false))
            {
                if (rotation.Rotated.Count >= CollectionLimits.MaxRequestItems) rotation.Remaining++;
                else rotation.Rotated.Add(Credential.Redact(await RotateAsync(credential, token).ConfigureAwait(false)));
            }

            return rotation;
        }

        /// <summary>
        /// Read the value of a stored token back.
        /// </summary>
        /// <param name="credential">Credential as read from the database.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The value, or null when the Admiral holds no copy it can read.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="credential"/> is null.</exception>
        /// <exception cref="MasterKeyUnavailableException">The master key cannot be read.</exception>
        public async Task<string?> RevealAsync(Credential credential, CancellationToken token = default)
        {
            if (credential == null) throw new ArgumentNullException(nameof(credential));
            if (credential.Kind == CredentialKindEnum.Session || String.IsNullOrEmpty(credential.EncryptedToken)) return null;
            string? value = await _Secrets.RevealAsync(CredentialHashStep.Purpose, credential.Id, credential.EncryptedToken, token).ConfigureAwait(false);
            return value != null && String.Equals(CredentialTokens.Hash(value), credential.TokenHash, StringComparison.Ordinal) ? value : null;
        }

        /// <summary>
        /// Create a code that a machine nobody signs in to by hand exchanges once for a token.
        /// </summary>
        /// <param name="tenantId">Tenant of the owner.</param>
        /// <param name="userId">Owner of the token.</param>
        /// <param name="createdByUserId">Who creates the code.</param>
        /// <param name="kind">Kind of token: Personal or Harbor.</param>
        /// <param name="scope">Harbor id for a Harbor credential.</param>
        /// <param name="name">Name of the token, or null.</param>
        /// <param name="expiresUtc">When the code stops working, or null for <see cref="DefaultEnrollmentHours"/> from now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The code, in <see cref="OneTimeCode.Code"/>.</returns>
        /// <exception cref="ArgumentNullException">The tenant or owner is missing.</exception>
        /// <exception cref="ArgumentException">The kind, scope or expiry does not fit.</exception>
        public async Task<OneTimeCode> CreateEnrollmentCodeAsync(string tenantId, string userId, string? createdByUserId, CredentialKindEnum kind, string? scope, string? name, DateTime? expiresUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(userId)) throw new ArgumentNullException(nameof(userId));
            if (kind != CredentialKindEnum.Personal && kind != CredentialKindEnum.Harbor) throw new ArgumentException("An enrollment code yields a personal token or a Harbor credential.", nameof(kind));
            Validate(kind, scope, expiresUtc);
            string value = CredentialTokens.CreateCode();
            OneTimeCode code = new OneTimeCode
            {
                TenantId = tenantId,
                UserId = userId,
                Kind = OneTimeCodeKindEnum.Enrollment,
                CredentialKind = kind,
                Scope = kind == CredentialKindEnum.Harbor ? scope!.Trim() : null,
                Name = String.IsNullOrWhiteSpace(name) ? null : name.Trim(),
                CodeHash = CredentialTokens.HashCode(value),
                CreatedByUserId = createdByUserId,
                ExpiresUtc = expiresUtc?.ToUniversalTime() ?? DateTime.UtcNow.AddHours(DefaultEnrollmentHours)
            };
            await _Database.OneTimeCodes.CreateAsync(code, token).ConfigureAwait(false);
            code.Code = value;
            return code;
        }

        /// <summary>
        /// Exchange an enrollment code for the token it stands for. A code works once.
        /// </summary>
        /// <param name="code">Code.</param>
        /// <param name="name">Name of the token, or null for the one its creator gave.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The credential with its value, or null when the code is not accepted.</returns>
        public async Task<Credential?> EnrollAsync(string? code, string? name, CancellationToken token = default)
        {
            OneTimeCode? redeemed = await RedeemAsync(code, OneTimeCodeKindEnum.Enrollment, token).ConfigureAwait(false);
            if (redeemed == null) return null;
            return await CreateAsync(redeemed.TenantId, redeemed.UserId, redeemed.CredentialKind, String.IsNullOrWhiteSpace(name) ? redeemed.Name ?? "Enrolled" : name, redeemed.Scope, null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Use a one-time code. Its user and tenant must still be allowed in.
        /// </summary>
        /// <param name="code">Code.</param>
        /// <param name="kind">Kind expected.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The code, or null when it is not accepted.</returns>
        public async Task<OneTimeCode?> RedeemAsync(string? code, OneTimeCodeKindEnum kind, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(code)) return null;
            string hash = CredentialTokens.HashCode(code);
            OneTimeCode? found = await _Database.OneTimeCodes.ReadByHashAsync(hash, token).ConfigureAwait(false);
            if (found == null || found.Kind != kind) return null;
            UserMaster? user = await _Database.Users.ReadByIdAsync(found.UserId, token).ConfigureAwait(false);
            TenantMetadata? tenant = await _Database.Tenants.ReadAsync(found.TenantId, token).ConfigureAwait(false);
            if (user == null || !user.Active || tenant == null || !tenant.AllowsAccess) return null;
            return await _Database.OneTimeCodes.RedeemAsync(hash, kind, DateTime.UtcNow, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private static void Validate(CredentialKindEnum kind, string? scope, DateTime? expiresUtc)
        {
            if (kind == CredentialKindEnum.Session) throw new ArgumentException("A session is opened by signing in.", nameof(kind));
            if (kind == CredentialKindEnum.Harbor && String.IsNullOrWhiteSpace(scope)) throw new ArgumentException("A Harbor credential names its Harbor.", nameof(scope));
            if (kind != CredentialKindEnum.Harbor && !String.IsNullOrWhiteSpace(scope)) throw new ArgumentException("Only a Harbor credential names a Harbor.", nameof(scope));
            if (expiresUtc != null && expiresUtc.Value.ToUniversalTime() <= DateTime.UtcNow) throw new ArgumentException("ExpiresUtc must be in the future.", nameof(expiresUtc));
        }

        private async Task SetValueAsync(Credential credential, CancellationToken token)
        {
            string value = CredentialTokens.Create(credential.Kind);
            credential.EncryptedToken = await _Secrets.ProtectAsync(CredentialHashStep.Purpose, credential.Id, value, token).ConfigureAwait(false);
            credential.TokenHash = CredentialTokens.Hash(value);
            credential.BearerToken = value;
        }

        #endregion
    }
}
