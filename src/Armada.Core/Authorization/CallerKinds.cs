namespace Armada.Core.Authorization
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What kind of caller an <see cref="AuthContext"/> is. The one place that decides who counts as a person: a session that
    /// was signed in to, and no token.
    /// </summary>
    public static class CallerKinds
    {
        #region Public-Methods

        /// <summary>
        /// The kind of a caller.
        /// </summary>
        /// <param name="auth">Caller, or null.</param>
        /// <returns>The kind. A caller that nothing identifies is Personal, which may do no person-only act.</returns>
        public static AuthorityCallerEnum Of(AuthContext? auth)
        {
            if (auth == null) return AuthorityCallerEnum.Personal;
            if (IsRun(auth)) return AuthorityCallerEnum.Employee;
            switch (auth.CredentialKind)
            {
                case CredentialKindEnum.Session: return AuthorityCallerEnum.Person;
                case CredentialKindEnum.Harness: return AuthorityCallerEnum.Harness;
                case CredentialKindEnum.Harbor: return AuthorityCallerEnum.Harbor;
                case CredentialKindEnum.Provisioning: return AuthorityCallerEnum.Provisioning;
                default: return AuthorityCallerEnum.Personal;
            }
        }

        /// <summary>
        /// Whether a caller is the run of an employee: a mission or a turn.
        /// </summary>
        /// <param name="auth">Caller, or null.</param>
        /// <returns>True for a run.</returns>
        public static bool IsRun(AuthContext? auth)
        {
            return auth != null
                && (!String.IsNullOrEmpty(auth.EmployeeId) || !String.IsNullOrEmpty(auth.RunTokenId)
                    || !String.IsNullOrEmpty(auth.TurnId) || !String.IsNullOrEmpty(auth.MissionId) || !String.IsNullOrEmpty(auth.ConversationId));
        }

        /// <summary>
        /// Whether a caller is a session that a person signed in to.
        /// </summary>
        /// <param name="auth">Caller, or null.</param>
        /// <returns>True for a person.</returns>
        public static bool IsPerson(AuthContext? auth)
        {
            return auth != null && auth.IsAuthenticated && Of(auth) == AuthorityCallerEnum.Person;
        }

        /// <summary>
        /// Whether the session's elevation is fresh.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="nowUtc">Now (UTC).</param>
        /// <returns>True when it is fresh.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        public static bool IsElevated(AuthContext auth, DateTime nowUtc)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            return auth.ElevatedUntilUtc.HasValue && auth.ElevatedUntilUtc.Value > nowUtc;
        }

        /// <summary>
        /// Whether the client of a session keeps it on disk, where another program can read it. Every act of a person then needs
        /// an elevation. A client that did not say counts as one that does.
        /// </summary>
        /// <param name="client">Client, or null.</param>
        /// <returns>True for the CLI, the terminal UI and an unknown client.</returns>
        public static bool KeepsSessionOnDisk(CredentialClientEnum? client)
        {
            return client == null || client == CredentialClientEnum.Unknown || client == CredentialClientEnum.Cli || client == CredentialClientEnum.Tui;
        }

        #endregion
    }
}
