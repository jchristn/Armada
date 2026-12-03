namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;

    /// <summary>
    /// One slice of a <see cref="ParallelSliceScenario"/>: the file its Worker writes, what it declares it owns and reads.
    /// </summary>
    public sealed class ParallelSliceSpec
    {
        /// <summary>Short key, for example A.</summary>
        public string Key { get; set; } = "";

        /// <summary>File the slice Worker writes, relative to the repository root.</summary>
        public string FilePath { get; set; } = "";

        /// <summary>Text the slice Worker writes.</summary>
        public string Content { get; set; } = "";

        /// <summary>Paths the slice declares it owns.</summary>
        public List<string> OwnedPaths { get; set; } = new List<string>();

        /// <summary>Paths the slice declares it reads.</summary>
        public List<string> ReadsPaths { get; set; } = new List<string>();

        /// <summary>
        /// The marker the slice's description carries, unique to the scenario.
        /// </summary>
        /// <param name="token">Scenario token.</param>
        /// <returns>The marker.</returns>
        public string Marker(string token)
        {
            return "[" + token + "-SLICE-" + Key + "]";
        }
    }
}
