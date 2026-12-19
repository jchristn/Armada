namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for changing a registry.
    /// </summary>
    public class RegistryUpdateSettings : RegistryFieldSettings
    {
        /// <summary>
        /// Registry: its name or ID (reg_ prefix)
        /// </summary>
        [Description("Registry: its name or ID (reg_ prefix)")]
        [CommandArgument(0, "<REGISTRY>")]
        public string Registry { get; set; } = "";

        /// <summary>
        /// New name
        /// </summary>
        [Description("New name")]
        [CommandOption("--name <NAME>")]
        public string? Name { get; set; } = null;

        /// <summary>
        /// New address
        /// </summary>
        [Description("New address")]
        [CommandOption("--url <URL>")]
        public string? Url { get; set; } = null;

        /// <summary>
        /// Whether releases use it (true or false)
        /// </summary>
        [Description("Whether releases use it (true or false)")]
        [CommandOption("--enabled <BOOL>")]
        public bool? Enabled { get; set; } = null;
    }
}
