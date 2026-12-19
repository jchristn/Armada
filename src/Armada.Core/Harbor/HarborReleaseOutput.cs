namespace Armada.Core.Harbor
{
    /// <summary>
    /// One command that a Harbor ran for a release.
    /// </summary>
    public class HarborReleaseOutput
    {
        /// <summary>The file or package it was for.</summary>
        public string Name { get; set; } = "";

        /// <summary>Exit code.</summary>
        public int ExitCode { get; set; } = 0;

        /// <summary>Standard output, redacted.</summary>
        public string StandardOutput { get; set; } = "";

        /// <summary>Standard error, redacted.</summary>
        public string StandardError { get; set; } = "";

        /// <summary>Whether it ran out of time.</summary>
        public bool TimedOut { get; set; } = false;
    }
}
