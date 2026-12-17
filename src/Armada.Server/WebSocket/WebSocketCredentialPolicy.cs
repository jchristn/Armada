namespace Armada.Server.WebSocket
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// Which credentials may open the dashboard socket and which may run the commands that have no route. This is the one
    /// place to tighten when personal tokens exist (AG-2.5): a socket then takes a session or a personal token.
    /// </summary>
    public static class WebSocketCredentialPolicy
    {
        #region Public-Methods

        /// <summary>
        /// Whether a credential may open the socket and keep it. Run, mission and Ask thread tokens may not: they belong to
        /// an agent's MCP connection.
        /// </summary>
        /// <param name="auth">Identity the credential resolved to.</param>
        /// <returns>True when it may.</returns>
        public static bool MayConnect(AuthContext? auth)
        {
            // AG-2.5: "Bearer" is a credential of 1.x, which plays the role of a personal token until those exist. Replace
            // it and "ApiKey" here by the personal token's method.
            return auth != null
                && auth.IsAuthenticated
                && !String.IsNullOrEmpty(auth.UserId)
                && String.IsNullOrEmpty(auth.AskThreadId)
                && String.IsNullOrEmpty(auth.MissionId);
        }

        /// <summary>
        /// Whether a caller may run a command that has no route (backup and restore): a global administrator with a session.
        /// </summary>
        /// <param name="auth">Identity.</param>
        /// <returns>True when it may.</returns>
        public static bool MayRunWithoutRoute(AuthContext? auth)
        {
            // AG-2.5: drop "ApiKey", the installation's own key of 1.x, which counts as a session of its operator until then.
            return MayConnect(auth) && auth!.IsAdmin && (auth.AuthMethod == "Session" || auth.AuthMethod == "ApiKey");
        }

        /// <summary>
        /// Whether a socket must close because its credential no longer gives what the socket was opened with: another tenant
        /// or user, or a role that was taken away.
        /// </summary>
        /// <param name="before">Identity the socket holds.</param>
        /// <param name="now">Identity the credential resolves to now.</param>
        /// <returns>True when the socket must close.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="before"/> is null.</exception>
        public static bool MustClose(AuthContext before, AuthContext? now)
        {
            if (before == null) throw new ArgumentNullException(nameof(before));
            if (!MayConnect(now)) return true;
            return !String.Equals(before.TenantId, now!.TenantId, StringComparison.Ordinal)
                || !String.Equals(before.UserId, now.UserId, StringComparison.Ordinal)
                || (before.IsAdmin && !now.IsAdmin)
                || (before.IsTenantAdmin && !now.IsTenantAdmin);
        }

        #endregion
    }
}
