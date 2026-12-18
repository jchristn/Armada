namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A credential a caller proves itself with: a person's session, a personal token, a harness token, a Harbor's
    /// credential or the provisioning credential of a hosted Admiral. It is found by the hash of its value. The value is in
    /// the answer that creates it and nowhere else.
    /// </summary>
    public class Credential
    {
        #region Public-Members

        /// <summary>
        /// Unique identifier (prefix: crd_).
        /// </summary>
        public string Id
        {
            get => _Id;
            set
            {
                if (string.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Id));
                _Id = value;
            }
        }

        /// <summary>
        /// Tenant identifier.
        /// </summary>
        public string TenantId
        {
            get => _TenantId;
            set
            {
                if (string.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(TenantId));
                _TenantId = value;
            }
        }

        /// <summary>
        /// User identifier.
        /// </summary>
        public string UserId
        {
            get => _UserId;
            set
            {
                if (string.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(UserId));
                _UserId = value;
            }
        }

        /// <summary>
        /// Friendly name for this credential.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// What the credential is for. The server sets it from the route that creates the credential and ignores it in a
        /// request.
        /// </summary>
        public CredentialKindEnum Kind { get; set; } = CredentialKindEnum.Personal;

        /// <summary>
        /// What the credential is limited to, by kind: the Harbor id of a Harbor credential. Null for the others.
        /// </summary>
        public string? Scope { get; set; } = null;

        /// <summary>
        /// When the credential stops working, in UTC. Null for one that does not expire.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// The client that opened a session. Null for the other kinds.
        /// </summary>
        public CredentialClientEnum? Client { get; set; } = null;

        /// <summary>
        /// The value of the credential. Present only in the answer that creates or replaces it, and masked everywhere else.
        /// </summary>
        public string? BearerToken { get; set; } = null;

        /// <summary>
        /// SHA-256 of the value, in hexadecimal. Never serialized.
        /// </summary>
        [JsonIgnore]
        public string? TokenHash { get; set; } = null;

        /// <summary>
        /// The value encrypted under the installation's master key, or null for a session. Never serialized.
        /// </summary>
        [JsonIgnore]
        public string? EncryptedToken { get; set; } = null;

        /// <summary>
        /// SHA-256 of the secret the client of a session registered at sign-in, to prove later that its person is present.
        /// Never serialized.
        /// </summary>
        [JsonIgnore]
        public string? ElevationSecretHash { get; set; } = null;

        /// <summary>
        /// Whether the value was issued by a 1.x release, whose backups hold it in the clear.
        /// </summary>
        public bool IssuedBeforeUpgrade { get; set; } = false;

        /// <summary>
        /// Whether the credential is active.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// Whether the credential is protected from direct deletion.
        /// </summary>
        public bool IsProtected { get; set; } = false;

        /// <summary>
        /// When the credential was last used, in UTC, to within a few minutes. Null when it was not.
        /// </summary>
        public DateTime? LastUsedUtc { get; set; } = null;

        /// <summary>
        /// Creation timestamp in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last update timestamp in UTC.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Private-Members

        private const string _Mask = "********";
        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.CredentialIdPrefix, 24);
        private string _TenantId = Constants.DefaultTenantId;
        private string _UserId = Constants.DefaultUserId;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public Credential()
        {
        }

        /// <summary>
        /// Instantiate with tenant and user, and a new random value.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="userId">User identifier.</param>
        public Credential(string tenantId, string userId)
        {
            TenantId = tenantId;
            UserId = userId;
            BearerToken = CredentialTokens.Create(Kind);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Return a copy of the credential without its value, for every answer but the one that creates it.
        /// </summary>
        /// <param name="credential">Credential.</param>
        /// <returns>Redacted copy.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="credential"/> is null.</exception>
        public static Credential Redact(Credential credential)
        {
            if (credential == null) throw new ArgumentNullException(nameof(credential));
            return new Credential
            {
                Id = credential.Id,
                TenantId = credential.TenantId,
                UserId = credential.UserId,
                Name = credential.Name,
                Kind = credential.Kind,
                Scope = credential.Scope,
                ExpiresUtc = credential.ExpiresUtc,
                Client = credential.Client,
                BearerToken = _Mask,
                IssuedBeforeUpgrade = credential.IssuedBeforeUpgrade,
                Active = credential.Active,
                IsProtected = credential.IsProtected,
                LastUsedUtc = credential.LastUsedUtc,
                CreatedUtc = credential.CreatedUtc,
                LastUpdateUtc = credential.LastUpdateUtc
            };
        }

        /// <summary>
        /// Whether the credential works at a moment: it is active and not expired.
        /// </summary>
        /// <param name="nowUtc">The moment, in UTC.</param>
        /// <returns>True when it does.</returns>
        public bool IsUsable(DateTime nowUtc)
        {
            return Active && (ExpiresUtc == null || ExpiresUtc.Value > nowUtc);
        }

        #endregion
    }
}
