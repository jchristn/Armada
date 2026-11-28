namespace Armada.Core.Harbor
{
    using Armada.Core.Enums;

    /// <summary>
    /// Server-to-Harbor request to verify one runtime login on the Harbor host (wire type <c>runtimeLoginProbe</c>): run the
    /// harness's own status command with the login's environment, or check the login's files, and report what was observed.
    /// Answered by <see cref="HarborRuntimeLoginProbeResult"/>.
    /// </summary>
    public class HarborRuntimeLoginProbeRequest : HarborRuntimeLoginRequest
    {
        #region Public-Members

        /// <summary>
        /// The login's mode.
        /// </summary>
        public RuntimeLoginModeEnum Mode { get; set; } = RuntimeLoginModeEnum.ConfigDirectory;

        /// <summary>
        /// The login's directory as the Harbor host wrote it, or null for a host default login.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        /// <summary>
        /// Whether the login's last launch failed to authenticate (an API-key login then reports signed out).
        /// </summary>
        public bool LastLaunchAuthFailed { get; set; } = false;

        /// <summary>
        /// Deadline in seconds for the status command, or 0 for the host's default.
        /// </summary>
        public int TimeoutSeconds { get; set; } = 0;

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override HarborRuntimeLoginReply CreateReply()
        {
            return new HarborRuntimeLoginProbeResult { RequestId = RequestId, CorrelationId = CorrelationId };
        }

        #endregion
    }
}
