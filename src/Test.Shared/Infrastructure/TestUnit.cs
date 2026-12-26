namespace Test.Shared.Infrastructure
{
    /// <summary>
    /// What one test process takes at a time from a run that several processes share: a suite, or one part of a long suite.
    /// </summary>
    public sealed class TestUnit
    {
        /// <summary>
        /// Identifier of the suite.
        /// </summary>
        public string SuiteId { get; set; } = "";

        /// <summary>
        /// Which part of the suite, from 1.
        /// </summary>
        public int Part { get; set; } = 1;

        /// <summary>
        /// How many parts the suite has. 1 is the whole suite.
        /// </summary>
        public int Parts { get; set; } = 1;

        /// <inheritdoc />
        public override string ToString()
        {
            return Parts == 1 ? SuiteId : SuiteId + " (part " + Part + " of " + Parts + ")";
        }
    }
}
