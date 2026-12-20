namespace Armada.Server.Mcp
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Carries a caller through Voltaic's claims and back. The one place that names the claims, so that a field of
    /// <see cref="AuthContext"/> that a rule reads cannot be lost on the way to a tool.
    /// </summary>
    public static class McpCallerClaims
    {
        #region Private-Members

        private const string _TenantId = "tenantId";
        private const string _UserId = "userId";
        private const string _IsAdmin = "isAdmin";
        private const string _IsTenantAdmin = "isTenantAdmin";
        private const string _AuthMethod = "authMethod";
        private const string _ConversationId = "conversationId";
        private const string _MissionId = "missionId";
        private const string _MissionCaptainId = "missionCaptainId";
        private const string _CredentialId = "credentialId";
        private const string _CredentialKind = "credentialKind";
        private const string _CredentialClient = "credentialClient";
        private const string _EmployeeId = "employeeId";
        private const string _RunTokenId = "runTokenId";
        private const string _TurnId = "turnId";
        private const string _LineageId = "lineageId";
        private const string _ElevatedUntilUtc = "elevatedUntilUtc";
        private const string _IsRelayed = "isRelayed";

        #endregion

        #region Public-Methods

        /// <summary>
        /// The claims of an authenticated MCP caller.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <returns>The claims.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        public static Dictionary<string, string> From(AuthContext auth)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            Dictionary<string, string> claims = new Dictionary<string, string>
            {
                [_TenantId] = auth.TenantId ?? String.Empty,
                [_UserId] = auth.UserId ?? String.Empty,
                [_IsAdmin] = auth.IsAdmin ? "true" : "false",
                [_IsTenantAdmin] = auth.IsTenantAdmin ? "true" : "false",
                [_AuthMethod] = auth.AuthMethod ?? "Mcp"
            };
            Add(claims, _ConversationId, auth.ConversationId);
            Add(claims, _MissionId, auth.MissionId);
            Add(claims, _MissionCaptainId, auth.MissionCaptainId);
            Add(claims, _CredentialId, auth.CredentialId);
            Add(claims, _CredentialKind, auth.CredentialKind?.ToString());
            Add(claims, _CredentialClient, auth.CredentialClient?.ToString());
            Add(claims, _EmployeeId, auth.EmployeeId);
            Add(claims, _RunTokenId, auth.RunTokenId);
            Add(claims, _TurnId, auth.TurnId);
            Add(claims, _LineageId, auth.LineageId);
            Add(claims, _ElevatedUntilUtc, auth.ElevatedUntilUtc?.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
            // A quick action or an approval sent through the remote-access Proxy stays relayed when its tool runs (O-26).
            if (auth.IsRelayed) claims[_IsRelayed] = "true";
            return claims;
        }

        /// <summary>
        /// The claims of a person whose approval or quick action runs a tool inside the Admiral. The tool runs as that person,
        /// with the kind of credential the person used, and never as the conversation that asked.
        /// </summary>
        /// <param name="approver">The person, or the harness token the person lent the approval to.</param>
        /// <param name="lineageId">Lineage the approved act belongs to, or null.</param>
        /// <returns>The claims.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the approver is null.</exception>
        public static Dictionary<string, string> ForApprover(AuthContext approver, string? lineageId = null)
        {
            Dictionary<string, string> claims = From(approver);
            claims.Remove(_ConversationId);
            claims.Remove(_MissionId);
            claims.Remove(_MissionCaptainId);
            claims[_AuthMethod] = "Conversation";
            Add(claims, _LineageId, lineageId);
            return claims;
        }

        /// <summary>
        /// The caller that claims describe.
        /// </summary>
        /// <param name="claims">Claims, or null.</param>
        /// <param name="principal">Principal of the call, or null.</param>
        /// <returns>The caller, or null when the claims name no user.</returns>
        public static AuthContext? Read(IReadOnlyDictionary<string, string>? claims, string? principal)
        {
            string? userId = Get(claims, _UserId);
            if (userId == null) return null;
            AuthContext auth = AuthContext.Authenticated(
                Get(claims, _TenantId) ?? Armada.Core.Constants.DefaultTenantId,
                userId,
                IsTrue(claims, _IsAdmin),
                IsTrue(claims, _IsTenantAdmin),
                Get(claims, _AuthMethod) ?? "Mcp",
                Get(claims, _CredentialId),
                principal);
            auth.ConversationId = Get(claims, _ConversationId);
            auth.MissionId = Get(claims, _MissionId);
            auth.MissionCaptainId = Get(claims, _MissionCaptainId);
            if (Enum.TryParse(Get(claims, _CredentialKind), out CredentialKindEnum kind)) auth.CredentialKind = kind;
            if (Enum.TryParse(Get(claims, _CredentialClient), out CredentialClientEnum client)) auth.CredentialClient = client;
            auth.EmployeeId = Get(claims, _EmployeeId);
            auth.RunTokenId = Get(claims, _RunTokenId);
            auth.TurnId = Get(claims, _TurnId);
            auth.LineageId = Get(claims, _LineageId);
            if (DateTime.TryParse(Get(claims, _ElevatedUntilUtc), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime until)) auth.ElevatedUntilUtc = until;
            auth.IsRelayed = IsTrue(claims, _IsRelayed);
            return auth;
        }

        #endregion

        #region Private-Methods

        private static void Add(Dictionary<string, string> claims, string name, string? value)
        {
            if (!String.IsNullOrEmpty(value)) claims[name] = value;
        }

        private static string? Get(IReadOnlyDictionary<string, string>? claims, string name)
        {
            return claims != null && claims.TryGetValue(name, out string? value) && !String.IsNullOrEmpty(value) ? value : null;
        }

        private static bool IsTrue(IReadOnlyDictionary<string, string>? claims, string name)
        {
            return String.Equals(Get(claims, name), "true", StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
