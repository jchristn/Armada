namespace Armada.Helm.Commands
{
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Exit codes of the <c>armada runtime-login</c> commands (UT-13), the same for every subcommand and documented in
    /// RUNTIME_LOGINS.md.
    /// </summary>
    public static class RuntimeLoginExitCodes
    {
        #region Public-Members

        /// <summary>
        /// The command did what it was asked.
        /// </summary>
        public const int Success = 0;

        /// <summary>
        /// The command did not act: an invalid option, no login with that ID or name, a confirmation that was declined
        /// or could not be asked (no terminal and no <c>--yes</c>), or a request the Admiral refused (its message is on
        /// standard error).
        /// </summary>
        public const int Failed = 1;

        /// <summary>
        /// The Admiral could not be reached, or it rejected the credential (<see cref="HelmErrorHandler.TargetErrorExitCode"/>).
        /// </summary>
        public const int TargetError = HelmErrorHandler.TargetErrorExitCode;

        /// <summary>
        /// <c>verify</c> checked the login, and it is not signed in.
        /// </summary>
        public const int NotSignedIn = 3;

        #endregion
    }
}
