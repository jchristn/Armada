namespace Armada.Runtimes
{
    using System;

    /// <summary>
    /// What one <see cref="AntigravityCompatibilityProbe"/> process produced.
    /// </summary>
    internal sealed class AntigravityProbeOutcome
    {
        public int ExitCode { get; set; } = 0;

        public string Stdout { get; set; } = String.Empty;

        public string Stderr { get; set; } = String.Empty;

        public bool TimedOut { get; set; } = false;

        public bool NotStarted { get; set; } = false;
    }
}
