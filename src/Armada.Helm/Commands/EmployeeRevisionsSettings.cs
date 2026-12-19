namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the employee revisions command.
    /// </summary>
    public class EmployeeRevisionsSettings : EmployeeRecordsSettings
    {
        /// <summary>
        /// One revision to read, or null to list them.
        /// </summary>
        [Description("Read this revision instead of listing them")]
        [CommandOption("--number <N>")]
        public int? Number { get; set; }

        /// <summary>
        /// Whether to show what a revision changed from the one before it.
        /// </summary>
        [Description("Show what a revision (--number, or the newest) changed from the one before it")]
        [CommandOption("--diff")]
        public bool Diff { get; set; } = false;

        /// <summary>
        /// Whether to compare the work under a revision with the work under the one before it.
        /// </summary>
        [Description("Compare the work under a revision (--number, or the newest) with the work under the one before it")]
        [CommandOption("--effect")]
        public bool Effect { get; set; } = false;

        /// <summary>
        /// Revision to compare with, or null for the last one before it that did work.
        /// </summary>
        [Description("With --effect: compare with this revision instead")]
        [CommandOption("--against <N>")]
        public int? Against { get; set; }
    }
}
