namespace Test.Shared.Infrastructure.Scenarios
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// What is true when a scenario is over.
    /// </summary>
    public sealed class ScenarioEnd
    {
        /// <summary>
        /// Employees of the manifest that had nothing to do in it. Every other one has run.
        /// </summary>
        public List<string> Idle { get; set; } = new List<string>();

        /// <summary>
        /// Missions that completed, by employee.
        /// </summary>
        public Dictionary<string, int> Missions { get; set; } = new Dictionary<string, int>();

        /// <summary>
        /// Wakes that ended, by outcome.
        /// </summary>
        public Dictionary<string, int> Wakes { get; set; } = new Dictionary<string, int>();

        /// <summary>
        /// Runtimes whose captains did a part of the work.
        /// </summary>
        public List<AgentRuntimeEnum> Runtimes { get; set; } = new List<AgentRuntimeEnum>();

        /// <summary>
        /// Titles of the reports that were filed.
        /// </summary>
        public List<string> Reports { get; set; } = new List<string>();

        /// <summary>
        /// What is left in Needs You, by kind.
        /// </summary>
        public Dictionary<string, int> NeedsYou { get; set; } = new Dictionary<string, int>();

        /// <summary>
        /// Comments that were posted on GitHub.
        /// </summary>
        public int Posts { get; set; } = 0;

        /// <summary>
        /// Vessels that were made during the scenario.
        /// </summary>
        public List<string> NewVessels { get; set; } = new List<string>();

        /// <summary>
        /// Versions that were published, as package version.
        /// </summary>
        public List<string> Published { get; set; } = new List<string>();
    }
}
