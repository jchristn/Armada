namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for a command that names one report.
    /// </summary>
    public class ReportIdSettings : OutputSettings
    {
        /// <summary>
        /// Report id.
        /// </summary>
        [Description("Report ID (rpt_ prefix)")]
        [CommandArgument(0, "<id>")]
        public string Id { get; set; } = string.Empty;
    }
}
