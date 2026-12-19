namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings of the views of <c>armada insights</c>.
    /// </summary>
    public class InsightsViewSettings : InsightsRangeSettings
    {
        /// <summary>
        /// How trends are cut: day, week or month.
        /// </summary>
        [Description("How trends are cut: day, week or month")]
        [CommandOption("--bucket <BUCKET>")]
        public string? Bucket { get; set; }

        /// <summary>
        /// Only this table of the view.
        /// </summary>
        [Description("Only this table of the view")]
        [CommandOption("--table <TABLE>")]
        public string? Table { get; set; }

        /// <summary>
        /// Only this executive (ID or name); direct is the work with none.
        /// </summary>
        [Description("Only this executive (ID or name); direct is the work with none")]
        [CommandOption("--executive <EXECUTIVE>")]
        public string? Executive { get; set; }

        /// <summary>
        /// Only this employee and everyone below it (ID or name).
        /// </summary>
        [Description("Only this employee and everyone below it (ID or name)")]
        [CommandOption("--subtree <EMPLOYEE>")]
        public string? Subtree { get; set; }

        /// <summary>
        /// Only this employee (ID or name).
        /// </summary>
        [Description("Only this employee (ID or name)")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string? Employee { get; set; }

        /// <summary>
        /// Only this duty.
        /// </summary>
        [Description("Only this duty")]
        [CommandOption("--duty <DUTY>")]
        public string? Duty { get; set; }

        /// <summary>
        /// Only this captain (ID).
        /// </summary>
        [Description("Only this captain (ID)")]
        [CommandOption("--captain <ID>")]
        public string? Captain { get; set; }

        /// <summary>
        /// Only this runtime login (ID).
        /// </summary>
        [Description("Only this runtime login (ID)")]
        [CommandOption("--login <ID>")]
        public string? Login { get; set; }

        /// <summary>
        /// Only this vessel (ID).
        /// </summary>
        [Description("Only this vessel (ID)")]
        [CommandOption("--vessel <ID>")]
        public string? Vessel { get; set; }

        /// <summary>
        /// Rows per table, 1 to 500 (default 20; every row with --json).
        /// </summary>
        [Description("Rows per table, 1 to 500 (default 20; every row with --json)")]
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
