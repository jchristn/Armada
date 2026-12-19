namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of armada artifact get.
    /// </summary>
    public class ArtifactGetSettings : OutputSettings
    {
        /// <summary>
        /// Artifact id.
        /// </summary>
        [Description("Artifact id (atf_ prefix)")]
        [CommandArgument(0, "<ID>")]
        public string Id { get; set; } = "";

        /// <summary>
        /// Where to write the bytes.
        /// </summary>
        [Description("File to write to, or - for standard output (default: the artifact's name in this directory)")]
        [CommandOption("-o|--output <FILE>")]
        public string? Output { get; set; } = null;

        /// <summary>
        /// Whether to replace an existing file.
        /// </summary>
        [Description("Replace the file if it exists")]
        [CommandOption("--force")]
        public bool Force { get; set; } = false;
    }
}
