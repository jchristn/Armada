namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the employee retire command.
    /// </summary>
    public class EmployeeRetireSettings : EmployeeNameSettings
    {
        /// <summary>
        /// Employee ID or name that takes the direct reports; by default the manager
        /// </summary>
        [Description("Employee ID or name that takes the direct reports; by default the manager")]
        [CommandOption("--successor <NAME>")]
        public string? Successor { get; set; }

        /// <summary>
        /// Why, kept on the record
        /// </summary>
        [Description("Why, kept on the record")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }

        /// <summary>
        /// Show what it would do, and change nothing
        /// </summary>
        [Description("Show what it would do, and change nothing")]
        [CommandOption("--dry-run")]
        public bool DryRun { get; set; }

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Go ahead without asking first")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
