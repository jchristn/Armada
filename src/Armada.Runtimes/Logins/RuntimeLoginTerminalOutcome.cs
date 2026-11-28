namespace Armada.Runtimes.Logins
{
    /// <summary>
    /// What happened when a terminal was asked to run a login's sign-in command. Never carries a credential. Not thread
    /// safe.
    /// </summary>
    public class RuntimeLoginTerminalOutcome
    {
        /// <summary>
        /// Whether a terminal started.
        /// </summary>
        public bool Opened { get; set; } = false;

        /// <summary>
        /// Why no terminal started, as one sentence, or null.
        /// </summary>
        public string? Error { get; set; } = null;

        /// <summary>
        /// The sign-in command the terminal runs (or would have run), for the operator to copy.
        /// </summary>
        public string? Command { get; set; } = null;

        /// <summary>
        /// The folder the terminal starts in, or null.
        /// </summary>
        public string? WorkingDirectory { get; set; } = null;
    }
}
