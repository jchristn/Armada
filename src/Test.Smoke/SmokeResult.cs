namespace Test.Smoke
{
    using System.Collections.Generic;

    /// <summary>
    /// What a smoke worker reports about one unit.
    /// </summary>
    public sealed class SmokeResult
    {
        /// <summary>
        /// Exit code of the runner: 0 when every case passed.
        /// </summary>
        public int ExitCode { get; set; } = -1;

        /// <summary>
        /// Number of cases the unit holds.
        /// </summary>
        public int Cases { get; set; } = 0;

        /// <summary>
        /// How long the unit took, in milliseconds.
        /// </summary>
        public long DurationMs { get; set; } = 0;

        /// <summary>
        /// Why cases failed.
        /// </summary>
        public List<string> Reasons { get; set; } = new List<string>();
    }
}
