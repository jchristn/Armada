namespace Test.Shared.Infrastructure.Scenarios
{
    using System.Collections.Generic;

    /// <summary>
    /// The scripted scenario of a reference organization: what the Admiral holds before it starts, and what happens, step by step.
    /// </summary>
    public sealed class OrganizationScenario
    {
        /// <summary>
        /// What happens, in a sentence or two.
        /// </summary>
        public string Story { get; set; } = "";

        /// <summary>
        /// Other reference organizations that run on the same Admiral, applied first.
        /// </summary>
        public List<string> Beside { get; set; } = new List<string>();

        /// <summary>
        /// Fleets a person made, by the names the manifest uses.
        /// </summary>
        public List<string> Fleets { get; set; } = new List<string>();

        /// <summary>
        /// Repositories a person registered.
        /// </summary>
        public List<ScenarioVessel> Vessels { get; set; } = new List<ScenarioVessel>();

        /// <summary>
        /// Captains a person added.
        /// </summary>
        public List<ScenarioCaptain> Captains { get; set; } = new List<ScenarioCaptain>();

        /// <summary>
        /// Runtime logins a person made, by name. They have no sign-in: the captains are scripted.
        /// </summary>
        public List<string> Logins { get; set; } = new List<string>();

        /// <summary>
        /// Skills a person wrote. The text is a line that names the skill.
        /// </summary>
        public List<string> Skills { get; set; } = new List<string>();

        /// <summary>
        /// Whether the repositories that are started in the scenario are kept in a local folder, whatever the account.
        /// </summary>
        public bool LocalRepositories { get; set; } = false;

        /// <summary>
        /// The steps, in order.
        /// </summary>
        public List<ScenarioStep> Steps { get; set; } = new List<ScenarioStep>();

        /// <summary>
        /// What is true at the end.
        /// </summary>
        public ScenarioEnd End { get; set; } = new ScenarioEnd();
    }
}
