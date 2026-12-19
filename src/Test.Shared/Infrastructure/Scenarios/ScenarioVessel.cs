namespace Test.Shared.Infrastructure.Scenarios
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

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
        /// How its work lands. LocalMerge does not push, so work that builds on landed work needs MergeAndPush.
        /// </summary>
        public LandingModeEnum LandingMode { get; set; } = LandingModeEnum.LocalMerge;

        /// <summary>
        /// Folder of the organization with the files it starts with, instead of <see cref="Files"/>. Null for none.
        /// </summary>
        public string? FilesFrom { get; set; } = null;

        /// <summary>
        /// Repository on GitHub as owner/name, for one that is only posted to. Without it the vessel is a local repository that missions work in.
        /// </summary>
        public string? GitHub { get; set; } = null;
    }
}
