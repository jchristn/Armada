namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of armada release audit.
    /// </summary>
    public class ReleaseAuditSettings : OutputSettings
    {
        /// <summary>
        /// Release.
        /// </summary>
        [Description("Release ID (rel_ prefix)")]
        [CommandArgument(0, "<release>")]
        public string Release { get; set; } = "";

        /// <summary>
        /// File the record is written to as JSON.
        /// </summary>
        [Description("Write the record to this file as JSON")]
        [CommandOption("-o|--output <FILE>")]
        public string? Output { get; set; } = null;
    }
}
