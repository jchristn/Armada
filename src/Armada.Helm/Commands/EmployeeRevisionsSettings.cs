namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the employee revisions command.
    /// </summary>
    public class EmployeeRevisionsSettings : EmployeeNameSettings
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
    }
}
