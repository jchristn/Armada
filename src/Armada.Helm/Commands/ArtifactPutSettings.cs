namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of armada artifact put.
    /// </summary>
    public class ArtifactPutSettings : OutputSettings
    {
        /// <summary>
        /// File to store.
        /// </summary>
        [Description("File to store, or - for standard input (then give --name)")]
        [CommandArgument(0, "<FILE>")]
        public string File { get; set; } = "";

        /// <summary>
        /// Name of the artifact.
        /// </summary>
        [Description("Name of the artifact (default: the file's name)")]
        [CommandOption("--name <NAME>")]
        public string? Name { get; set; } = null;

        /// <summary>
        /// Media type.
        /// </summary>
        [Description("Media type (default: from the name)")]
        [CommandOption("--media-type <TYPE>")]
        public string? MediaType { get; set; } = null;

        /// <summary>
        /// Mission it belongs to.
        /// </summary>
        [Description("Mission it belongs to (msn_ prefix)")]
        [CommandOption("--mission <ID>")]
        public string? Mission { get; set; } = null;

        /// <summary>
        /// Days to keep it.
        /// </summary>
        [Description("Days to keep it (default: until it is deleted)")]
        [CommandOption("--retention-days <DAYS>")]
        public int? RetentionDays { get; set; } = null;
    }
}
