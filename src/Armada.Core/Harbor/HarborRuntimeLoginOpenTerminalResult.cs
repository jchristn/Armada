namespace Armada.Core.Harbor
{
    /// <summary>
    /// Harbor-to-server reply to a <see cref="HarborRuntimeLoginOpenTerminalRequest"/> (wire type
    /// <c>runtimeLoginOpenTerminalResult</c>). <see cref="HarborRuntimeLoginReply.Success"/> means the host handled the
    /// request; <see cref="Opened"/> says whether a terminal actually started. Carries no credential.
    /// </summary>
    public class HarborRuntimeLoginOpenTerminalResult : HarborRuntimeLoginReply
    {
        #region Public-Members

        /// <summary>
        /// Whether a terminal started on the host's desktop.
        /// </summary>
        public bool Opened { get; set; } = false;

        /// <summary>
        /// Why no terminal started (for example no desktop session or no terminal program), as one sentence, or null.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// The sign-in command the terminal runs (or would have run), for the operator to copy, or null.
        /// </summary>
        public string? Command { get; set; } = null;

        /// <summary>
        /// The folder the terminal starts in, in the host's form, or null.
        /// </summary>
        public string? WorkingDirectory { get; set; } = null;

        #endregion
    }
}
