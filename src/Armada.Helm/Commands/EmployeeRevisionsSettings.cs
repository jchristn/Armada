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
    }
}
