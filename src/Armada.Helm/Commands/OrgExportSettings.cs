namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada org export</c>.
    /// </summary>
    public class OrgExportSettings : OutputSettings
    {
        /// <summary>
        /// Employee at the top of the subtree to write.
        /// </summary>
        [Description("Employee at the top, by ID or name; without one everyone you may see is written")]
        [CommandArgument(0, "[name]")]
        public string? Name { get; set; }

        /// <summary>
        /// File to write.
        /// </summary>
        [Description("Write the manifest to this file instead of the terminal")]
        [CommandOption("-o|--output <FILE>")]
        public string? Out { get; set; }

        /// <summary>
        /// Name written in the manifest.
        /// </summary>
        [Description("Name written in the manifest")]
        [CommandOption("--manifest-name <NAME>")]
        public string? ManifestName { get; set; }
    }
}
