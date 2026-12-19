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
        /// The token of the session.
        /// </summary>
        public string? Token { get; set; } = null;

        /// <summary>
        /// Session token expiration timestamp in UTC.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// True when the account has no password yet, after a sign-in with a one-time code. Set one before anything else.
        /// </summary>
        public bool PasswordChangeRequired { get; set; } = false;

        /// <summary>
        /// True on the first sign-in with the password that the Admiral made for itself (2.0.0). The file that held it is
        /// gone now, so a client offers to choose another one while the person still has it.
        /// </summary>
        public bool GeneratedPassword { get; set; } = false;

        /// <summary>
        /// On a <c>403</c> sign-in (2.0.0): the password was right but the account's tenant is <c>Suspended</c> or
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
