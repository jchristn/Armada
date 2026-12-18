namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Represents the authenticated identity context for a request.
    /// Populated by the authentication service and passed to handlers.
    /// </summary>
    public class AuthContext
    {
        #region Public-Members

        /// <summary>
        /// Whether the request is authenticated.
        /// </summary>
        public bool IsAuthenticated { get; set; } = false;

        /// <summary>
        /// Tenant identifier of the authenticated user.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// User identifier of the authenticated user.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Whether the authenticated user has admin privileges.
        /// </summary>
        public bool IsAdmin { get; set; } = false;

        /// <summary>
        /// Whether the authenticated user has tenant-scoped admin privileges.
        /// </summary>
        public bool IsTenantAdmin { get; set; } = false;

        /// <summary>
        /// Authentication method used: "Bearer" for a token, "Session" for a person's session, "Run" for a run token, or null.
        /// </summary>
        public string? AuthMethod { get; set; } = null;

        /// <summary>
        /// Set only on a failed email and password sign-in whose password was right but whose tenant is not Active
        /// (2.0.0): the tenant's state, so the sign-in route can say the account is suspended instead of "wrong
        /// password". Null otherwise.
        /// </summary>
        public TenantStateEnum? BlockedTenantState { get; set; } = null;

        /// <summary>
        /// The blocked tenant's StateReason, with <see cref="BlockedTenantState"/>.
        /// </summary>
        public string? BlockedTenantReason { get; set; } = null;

        /// <summary>
        /// Credential identifier used for bearer-token authentication when available.
        /// </summary>
        public string? CredentialId { get; set; } = null;

        /// <summary>
        /// Human-readable principal label for diagnostics and request history.
        /// </summary>
        public string? PrincipalDisplay { get; set; } = null;

        /// <summary>
        /// Set only on an unauthenticated context: the error code of a run token that was refused (RunEnded, Frozen), or
        /// null when the request carried no run token of this server.
        /// </summary>
        public string? RefusalCode { get; set; } = null;

        /// <summary>
        /// The refusal in one sentence, with <see cref="RefusalCode"/>.
        /// </summary>
        public string? RefusalMessage { get; set; } = null;

        /// <summary>
        /// Conversation (ath_) the run token's turn belongs to, or null. Tool calls made with it go through the
        /// conversation's approval gate. Run tokens are accepted by the MCP server only.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Mission (msn_) the run token belongs to, or null. The token works only while the mission is assigned to or
        /// running on the captain it was minted for, and is accepted by the MCP server only.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Captain a mission's run token was minted for, or null.
        /// </summary>
        public string? MissionCaptainId { get; set; } = null;

        /// <summary>
        /// True when the user has no password, because they signed in with a one-time code. Advisory: authenticate and whoami
        /// report it so a client can ask for a password.
        /// </summary>
        public bool PasswordChangeRequired { get; set; } = false;

        /// <summary>
        /// Kind of the credential the call was made with, or null when it carried none (or a run token).
        /// </summary>
        public CredentialKindEnum? CredentialKind { get; set; } = null;

        /// <summary>
        /// What the credential is limited to: the Harbor id of a Harbor credential. Null for the others.
        /// </summary>
        public string? CredentialScope { get; set; } = null;

        /// <summary>
        /// The client that opened the session, or null when the call was not made with a session.
        /// </summary>
        public CredentialClientEnum? CredentialClient { get; set; } = null;

        /// <summary>
        /// When the session or token ends (UTC), or null.
        /// </summary>
        public DateTime? CredentialExpiresUtc { get; set; } = null;

        /// <summary>
        /// Employee the call acts as, when it was made with a run token. Null for a person.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Run token (rtk_) the call was made with, or null.
        /// </summary>
        public string? RunTokenId { get; set; } = null;

        /// <summary>
        /// Turn (trn_) the run token belongs to, or null. A mission run sets <see cref="MissionId"/> instead.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// Lineage (lin_) the run belongs to, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// When the session's elevation ends (UTC), or null when it has none that is fresh.
        /// </summary>
        public DateTime? ElevatedUntilUtc { get; set; } = null;

        /// <summary>
        /// True when the call arrived through the Proxy's relay. The acts <see cref="RelayedRoutePolicy"/> blocks are refused to it
        /// on every path that reaches them, not only on their own routes.
        /// </summary>
        public bool IsRelayed { get; set; } = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate (unauthenticated by default).
        /// </summary>
        public AuthContext()
        {
        }

        /// <summary>
        /// Create an authenticated context.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="userId">User identifier.</param>
        /// <param name="isAdmin">Admin flag.</param>
        /// <param name="isTenantAdmin">Tenant admin flag.</param>
        /// <param name="authMethod">Authentication method.</param>
        /// <param name="credentialId">Optional credential identifier.</param>
        /// <param name="principalDisplay">Optional principal display name.</param>
        /// <returns>Authenticated AuthContext.</returns>
        public static AuthContext Authenticated(
            string tenantId,
            string userId,
            bool isAdmin,
            bool isTenantAdmin,
            string authMethod,
            string? credentialId = null,
            string? principalDisplay = null)
        {
            return new AuthContext
            {
                IsAuthenticated = true,
                TenantId = tenantId,
                UserId = userId,
                IsAdmin = isAdmin,
                IsTenantAdmin = isTenantAdmin,
                AuthMethod = authMethod,
                CredentialId = credentialId,
                PrincipalDisplay = principalDisplay
            };
        }

        #endregion
    }
}
