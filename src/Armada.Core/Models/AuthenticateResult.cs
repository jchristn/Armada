namespace Armada.Core.Models
{
    /// <summary>
    /// Result of an authentication attempt.
    /// </summary>
    public class AuthenticateResult
    {
        #region Public-Members

        /// <summary>
        /// Whether authentication was successful.
        /// </summary>
        public bool Success { get; set; } = false;

        /// <summary>
        /// Encrypted session token (returned on successful email/password authentication).
        /// </summary>
        public string? Token { get; set; } = null;

        /// <summary>
        /// Session token expiration timestamp in UTC.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// True when the authenticated user must change the default password before using the API with this session.
        /// </summary>
        public bool PasswordChangeRequired { get; set; } = false;

        /// <summary>
        /// On a <c>403</c> sign-in (1.8.0): the password was right but the account's tenant is <c>Suspended</c> or
        /// <c>PendingDeletion</c>. Null otherwise.
        /// </summary>
        public Armada.Core.Enums.TenantStateEnum? AccountState { get; set; } = null;

        /// <summary>
        /// With <see cref="AccountState"/>: the reason the operator gave, if any.
        /// </summary>
        public string? StateReason { get; set; } = null;

        /// <summary>
        /// With <see cref="AccountState"/>: the hosted account portal (<c>PortalUrl</c> setting) where the owner can
        /// resolve it, or null when none is configured.
        /// </summary>
        public string? PortalUrl { get; set; } = null;

        #endregion
    }
}
