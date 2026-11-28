namespace Armada.Runtimes.Logins
{
    /// <summary>
    /// What one status command did: its exit code and bounded output, or that it could not start or ran past its deadline.
    /// The output can name an account; it is parsed and then dropped, never logged or returned whole. Not thread safe.
    /// </summary>
    public sealed class RuntimeLoginCommandOutcome
    {
        /// <summary>
        /// Exit code, or -1 when the command did not finish.
        /// </summary>
        public int ExitCode { get; set; } = -1;

        /// <summary>
        /// Standard output, bounded.
        /// </summary>
        public string Stdout { get; set; } = "";

        /// <summary>
        /// Standard error, bounded.
        /// </summary>
        public string Stderr { get; set; } = "";

        /// <summary>
        /// Whether the executable could not be started (not installed or not runnable on this host).
        /// </summary>
        public bool NotStarted { get; set; } = false;

        /// <summary>
        /// Whether the command was stopped at its deadline.
        /// </summary>
        public bool TimedOut { get; set; } = false;
    }
}
