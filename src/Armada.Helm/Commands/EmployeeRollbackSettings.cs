namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the employee rollback command.
    /// </summary>
    public class EmployeeRollbackSettings : EmployeeNameSettings
    {
        /// <summary>
        /// Revision whose definition is restored.
        /// </summary>
        [Description("Number of the revision to restore (see: armada employee revisions)")]
        [CommandArgument(1, "<number>")]
        public int Number { get; set; }

        /// <summary>
        /// Why the employee is rolled back.
        /// </summary>
        [Description("Why, kept on the new revision")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }

        /// <summary>
        /// Records that support the rollback.
        /// </summary>
        [Description("ID of a record that supports it, for example a mission; repeat for more")]
        [CommandOption("--evidence <ID>")]
        public string[]? Evidence { get; set; }
    }
}
