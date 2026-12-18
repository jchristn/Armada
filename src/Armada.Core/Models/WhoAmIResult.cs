namespace Armada.Core.Models
{
    /// <summary>
    /// Result of GET /api/v1/whoami.
    /// </summary>
    public class WhoAmIResult
    {
        #region Public-Members

        /// <summary>
        /// Tenant metadata.
        /// </summary>
        public TenantMetadata? Tenant { get; set; } = null;

        /// <summary>
        /// User information (password redacted).
        /// </summary>
        public UserMaster? User { get; set; } = null;

        /// <summary>
        /// True when the account has no password yet, after a sign-in with a one-time code. The session can do nothing else
        /// until it sets one (PUT /api/v1/account/password).
        /// </summary>
        public bool PasswordChangeRequired { get; set; } = false;

        #endregion
    }
}
