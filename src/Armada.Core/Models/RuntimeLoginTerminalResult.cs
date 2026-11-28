namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Outcome of <c>POST /api/v1/runtime-logins/{id}/open-terminal</c> (MCP <c>open_runtime_login_terminal</c>): whether a
    /// terminal running the login's sign-in command started on the login's host, and the command for the operator to run
    /// by hand when it did not. Never carries a credential.
    /// </summary>
    public class RuntimeLoginTerminalResult
    {
        /// <summary>
        /// Runtime login identifier.
        /// </summary>
        public string LoginId { get; set; } = "";

        /// <summary>
        /// Harbor that hosts the login, or null for the Admiral host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Platform of the login's host.
        /// </summary>
        public HostPlatformEnum HostPlatform { get; set; } = HostPlatformEnum.Unknown;

        /// <summary>
        /// Whether a terminal started on the host's desktop. When false, <see cref="Message"/> says why.
        /// </summary>
        public bool Opened { get; set; } = false;

        /// <summary>
        /// Why no terminal started, as one sentence, or null when one did.
        /// </summary>
        public string? Message { get; set; } = null;

        /// <summary>
        /// The sign-in command the terminal runs (or would have run), or null when the host could not build one.
        /// </summary>
        public string? Command { get; set; } = null;

        /// <summary>
        /// The folder the terminal starts in, in the host's form, or null.
        /// </summary>
        public string? WorkingDirectory { get; set; } = null;
    }
}
