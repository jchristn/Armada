namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the org tree command.
    /// </summary>
    public class OrgTreeSettings : BaseSettings
    {
        /// <summary>
        /// Employee at the top, or null for every tree.
        /// </summary>
        [Description("Employee at the top, by ID or name; without one every tree is shown")]
        [CommandArgument(0, "[name]")]
        public string? Name { get; set; }

        /// <summary>
        /// Whether retired employees are shown.
        /// </summary>
        [Description("Show retired employees too")]
        [CommandOption("--include-retired")]
        public bool IncludeRetired { get; set; } = false;
    }
}
