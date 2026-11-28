namespace Armada.Core.Harbor
{
    using Armada.Core.Enums;

    /// <summary>
    /// Server-to-Harbor request for a login's sign-in guidance (wire type <c>runtimeLoginSignIn</c>): resolve the login's
    /// directory on the Harbor host (<c>&lt;ManagedRoot&gt;/&lt;LoginId&gt;</c> when it has none) and return the sign-in
    /// command for each shell of that host. Nothing is executed or written; a command for a directory that does not exist
    /// yet creates it owner-only when it runs. Answered by <see cref="HarborRuntimeLoginSignInResult"/>.
    /// </summary>
    public class HarborRuntimeLoginSignInRequest : HarborRuntimeLoginRequest
    {
        #region Public-Members

        /// <summary>
        /// The login's name (an email-shaped name becomes a browser hint where the harness accepts one).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// The login's mode.
        /// </summary>
        public RuntimeLoginModeEnum Mode { get; set; } = RuntimeLoginModeEnum.ConfigDirectory;

        /// <summary>
        /// The login's directory as the host wrote it, or null to assign one under <see cref="ManagedRoot"/>.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        /// <summary>
        /// Managed root as configured, expanded on the host, or null for the host's own default (the Admiral sends null while
        /// <c>RuntimeLogins.ManagedRoot</c> is the default, so each host uses the root under its own data directory).
        /// </summary>
        public string? ManagedRoot { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override HarborRuntimeLoginReply CreateReply()
        {
            return new HarborRuntimeLoginSignInResult { RequestId = RequestId, CorrelationId = CorrelationId };
        }

        #endregion
    }
}
