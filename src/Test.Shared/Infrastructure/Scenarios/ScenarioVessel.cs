namespace Test.Shared.Infrastructure.Scenarios
{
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
        /// Repository on GitHub as owner/name, for one that is only posted to. Without it the vessel is a local repository that missions work in.
        /// </summary>
        public string? GitHub { get; set; } = null;
    }
}
