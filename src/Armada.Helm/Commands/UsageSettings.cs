namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada usage</c>.
    /// </summary>
    public class UsageSettings : InsightsRangeSettings
    {
        /// <summary>
        /// What to add up: employee, subtree, executive, lineage or login (default employee).
        /// </summary>
        [Description("What to add up: employee, subtree, executive, lineage or login (default employee)")]
        [CommandOption("--by <WHAT>")]
        public string? By { get; set; }

        /// <summary>
        /// Rows, 1 to 500 (default 20; every row with --json).
        /// </summary>
        [Description("Rows, 1 to 500 (default 20; every row with --json)")]
        [CommandOption("--limit <N>")]
        public int? Limit { get; set; }

        /// <summary>
        /// Write every row as CSV to this file.
        /// </summary>
        [Description("Write every row as CSV to this file")]
        [CommandOption("--csv <FILE>")]
        public string? Csv { get; set; }
    }
}
