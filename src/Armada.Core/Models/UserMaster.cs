namespace Armada.Core.Models
{
    using System.Security.Cryptography;
    using System.Text;

    /// <summary>
    /// Represents a user in the multi-tenant system.
    /// </summary>
    public class UserMaster
    {
        #region Public-Members

        /// <summary>
        /// Unique identifier (prefix: usr_).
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
        /// User email address.
        /// </summary>
        public string Email
        {
            get => _Email;
            set
            {
                if (string.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Email));
                _Email = value;
            }
        }

        /// <summary>
        /// Stored in place of a password hash for an account that was never given a password. Nothing matches it.
        /// </summary>
        public const string PasswordNeverSet = "!unset";

        /// <summary>
        /// Stored in place of a password hash when the upgrade to 2.0 took the well-known default password away. Nothing
        /// matches it.
        /// </summary>
        public const string PasswordDisabled = "!disabled";

        /// <summary>
        /// Stored password hash. On input (API requests, new objects) this may be the lowercase hex SHA-256 of the
        /// password; the database layer stores it salted and stretched (<see cref="Armada.Core.Services.PasswordHasher"/>,
        /// format <c>pbkdf2-sha256$iterations$salt$hash</c>). Legacy rows may still hold an unsalted SHA-256 hex value
        /// until the next successful login or Admiral start upgrades them. Never returned by the API (redacted).
        /// </summary>
        public string PasswordSha256
        {
            get => _PasswordSha256;
            set
            {
                if (string.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(PasswordSha256));
                _PasswordSha256 = value;
            }
        }

        /// <summary>
        /// User's first name.
        /// </summary>
        public string? FirstName { get; set; } = null;

        /// <summary>
        /// User's last name.
        /// </summary>
        public string? LastName { get; set; } = null;

        /// <summary>
        /// The person's language (a locale the catalog ships, for example <c>es</c>), or null when none was recorded. Set from
        /// the first client they sign in with. What an employee writes for them is in this language; null means English.
        /// </summary>
        public string? Locale { get; set; } = null;

        /// <summary>
        /// Whether the user has admin privileges.
        /// </summary>
        public bool IsAdmin { get; set; } = false;

        /// <summary>
        /// Whether the user has tenant-scoped admin privileges.
        /// </summary>
        public bool IsTenantAdmin { get; set; } = false;

        /// <summary>
        /// Whether the user is protected from direct deletion.
        /// </summary>
        public bool IsProtected { get; set; } = false;

        /// <summary>
        /// Whether the user is active.
        /// </summary>
        public bool Active { get; set; } = true;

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

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.UserIdPrefix, 24);
        private string _TenantId = Constants.DefaultTenantId;
        private string _Email = Constants.DefaultUserEmail;
        private string _PasswordSha256 = PasswordNeverSet;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public UserMaster()
        {
        }

        /// <summary>
        /// Instantiate with tenant, email, and password.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="email">Email address.</param>
        /// <param name="password">Plaintext password (will be hashed).</param>
        public UserMaster(string tenantId, string email, string password)
        {
            TenantId = tenantId;
            Email = email;
            PasswordSha256 = ComputePasswordHash(password);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Compute SHA256 hash of a plaintext password.
        /// </summary>
        /// <param name="plainText">Plaintext password.</param>
        /// <returns>Hex-encoded SHA256 hash (lowercase).</returns>
        public static string ComputePasswordHash(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) throw new ArgumentNullException(nameof(plainText));
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainText));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        /// <summary>
        /// Verify a plaintext password against this user's stored hash (salted PBKDF2 or legacy SHA-256), in constant time.
        /// </summary>
        /// <param name="plainText">Plaintext password to verify.</param>
        /// <returns>True if the password matches.</returns>
        public bool VerifyPassword(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return false;
            return Armada.Core.Services.PasswordHasher.Verify(plainText, PasswordSha256);
        }

        /// <summary>
        /// Whether the account has a password. Without one it can be entered only with a one-time sign-in code, and its
        /// person chooses a password then.
        /// </summary>
        /// <returns>True when it has one.</returns>
        public bool HasPassword()
        {
            return !Armada.Core.Services.PasswordHasher.IsNoPassword(PasswordSha256);
        }

        /// <summary>
        /// Whether this is a seeded admin account (email <see cref="Constants.DefaultUserEmail"/>) that still uses the
        /// well-known default password <see cref="Constants.DefaultUserPassword"/>.
        /// </summary>
        /// <returns>True when the default password is still in use.</returns>
        public bool UsesDefaultPassword()
        {
            if (!String.Equals(Email, Constants.DefaultUserEmail, StringComparison.OrdinalIgnoreCase)) return false;
            return Armada.Core.Services.PasswordHasher.MatchesDefaultPassword(PasswordSha256);
        }

        /// <summary>
        /// Return a copy of the user with the password redacted.
        /// </summary>
        /// <param name="user">User to redact.</param>
        /// <returns>Redacted copy.</returns>
        public static UserMaster Redact(UserMaster user)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));
            return new UserMaster
            {
                Id = user.Id,
                TenantId = user.TenantId,
                Email = user.Email,
                PasswordSha256 = "********",
                FirstName = user.FirstName,
                LastName = user.LastName,
                Locale = user.Locale,
                IsAdmin = user.IsAdmin,
                IsTenantAdmin = user.IsTenantAdmin,
                IsProtected = user.IsProtected,
                Active = user.Active,
                CreatedUtc = user.CreatedUtc,
                LastUpdateUtc = user.LastUpdateUtc
            };
        }

        #endregion
    }
}
