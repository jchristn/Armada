namespace Armada.Core.Harbor
{
    using Armada.Core.Enums;

    /// <summary>
    /// Server-to-Harbor request to open a terminal on the Harbor's desktop that runs a login's sign-in command (wire type
    /// <c>runtimeLoginOpenTerminal</c>), added in 1.6.0 additively and sent only to a Harbor that advertises
    /// <see cref="HarborCapabilityFlags.RuntimeLoginTerminal"/>. The Harbor creates the login's directory owner-only when it
    /// is missing, as a sign-in does, and starts the terminal; the operator finishes the sign-in there. Answered by
    /// <see cref="HarborRuntimeLoginOpenTerminalResult"/>. Carries no credential.
    /// </summary>
    public class HarborRuntimeLoginOpenTerminalRequest : HarborRuntimeLoginRequest
    {
        #region Public-Members

        /// <summary>
        /// The login's name (an email-shaped name becomes a browser hint where the harness accepts one).
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// The login's mode. ApiKey logins need no sign-in and are refused by the host.
        /// </summary>
        public RuntimeLoginModeEnum Mode { get; set; } = RuntimeLoginModeEnum.ConfigDirectory;

        /// <summary>
        /// The login's directory as the host wrote it, or null for a host default login.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override HarborRuntimeLoginReply CreateReply()
        {
            return new HarborRuntimeLoginOpenTerminalResult { RequestId = RequestId, CorrelationId = CorrelationId };
        }

        #endregion
    }
}
