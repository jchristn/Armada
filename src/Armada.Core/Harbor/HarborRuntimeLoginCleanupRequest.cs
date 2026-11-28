namespace Armada.Core.Harbor
{
    using Armada.Core.Enums;

    /// <summary>
    /// Server-to-Harbor request (wire type <c>runtimeLoginCleanup</c>, protocol 1.0, additive) sent after a runtime login
    /// hosted on that Harbor is deleted: remove what the login left on the host outside its directory, today the scoped
    /// macOS Keychain item of a Claude Code login. The default login and the directory itself are never touched. Sent only
    /// to a Harbor that advertises <see cref="HarborCapabilityFlags.RuntimeLogins"/>; the Harbor answers with a
    /// <see cref="HarborRuntimeLoginCleanupResult"/>.
    /// </summary>
    public class HarborRuntimeLoginCleanupRequest : HarborMessage
    {
        #region Public-Members

        /// <summary>
        /// Request identifier that correlates the result.
        /// </summary>
        public string RequestId { get; set; } = string.Empty;

        /// <summary>
        /// The deleted login (rlg_ prefix).
        /// </summary>
        public string LoginId { get; set; } = string.Empty;

        /// <summary>
        /// The login's runtime name (an <see cref="AgentRuntimeEnum"/> value name).
        /// </summary>
        public string Runtime { get; set; } = string.Empty;

        /// <summary>
        /// The login's mode name (a <see cref="RuntimeLoginModeEnum"/> value name).
        /// </summary>
        public string Mode { get; set; } = string.Empty;

        /// <summary>
        /// The login directory as written on the Harbor host, or null.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        #endregion
    }
}
