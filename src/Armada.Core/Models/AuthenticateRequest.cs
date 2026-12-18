namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Request payload for authentication: an email and password, or a one-time sign-in code.
    /// </summary>
    public class AuthenticateRequest
    {
        #region Public-Members

        /// <summary>
        /// Tenant identifier.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Email address.
        /// </summary>
        public string? Email { get; set; } = null;

        /// <summary>
        /// Plaintext password.
        /// </summary>
        public string? Password { get; set; } = null;

        /// <summary>
        /// The language the client shows (for example <c>es</c>). It becomes the person's language when they have none; after
        /// that it is ignored. Without it the <c>Accept-Language</c> header is used.
        /// </summary>
        public string? Locale { get; set; } = null;

        /// <summary>
        /// One-time sign-in code, in place of the email and password.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// The client that signs in. The session records it. A client that does not say is treated as one that keeps its
        /// session on disk.
        /// </summary>
        public CredentialClientEnum? Client { get; set; } = null;

        /// <summary>
        /// A random secret of at least 32 characters that the client keeps where the device releases it only to its user.
        /// The session can later be elevated with it in place of the password. Only its hash is stored.
        /// </summary>
        public string? ElevationSecret { get; set; } = null;

        #endregion
    }
}
