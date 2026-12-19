namespace Test.Shared.Infrastructure.Scenarios
{
    using System.Collections.Generic;

    /// <summary>
    /// A repository of a scenario.
    /// </summary>
    public sealed class ScenarioVessel
    {
        /// <summary>
        /// Name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Its fleet, by name.
        /// </summary>
        public string Fleet { get; set; } = "";

        /// <summary>
        /// Files committed before the scenario starts, by path.
        /// </summary>
        public Dictionary<string, string> Files { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Repository on GitHub as owner/name, for one that is only posted to. Without it the vessel is a local repository that missions work in.
        /// </summary>
        public string? GitHub { get; set; } = null;
    }
}
