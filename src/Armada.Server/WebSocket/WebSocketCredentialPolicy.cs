namespace Armada.Server.WebSocket
{
    using System;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Which credentials may open the dashboard socket and which may run the commands that have no route.
    /// </summary>
    public static class WebSocketCredentialPolicy
    {
        #region Public-Methods

        /// <summary>
        /// Whether a credential may open the socket and keep it: a session or a personal token. A run, harness, Harbor or
        /// provisioning credential may not.
        /// </summary>
        /// <param name="auth">Identity the credential resolved to.</param>
        /// <returns>True when it may.</returns>
        public static bool MayConnect(AuthContext? auth)
        {
            return auth != null
                && auth.IsAuthenticated
                && !String.IsNullOrEmpty(auth.UserId)
                && CredentialSurface.AllowsSocket(auth)
                && String.IsNullOrEmpty(auth.RunTokenId);
        }

        /// <summary>
        /// Whether a caller may run a command that has no route (backup and restore): a global administrator with a session.
        /// </summary>
        /// <param name="auth">Identity.</param>
        /// <returns>True when it may.</returns>
        public static bool MayRunWithoutRoute(AuthContext? auth)
        {
            return MayConnect(auth) && auth!.IsAdmin && auth.CredentialKind == CredentialKindEnum.Session;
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
