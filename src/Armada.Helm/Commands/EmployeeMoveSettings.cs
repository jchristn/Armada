namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the employee move command.
    /// </summary>
    public class EmployeeMoveSettings : EmployeeNameSettings
    {
        /// <summary>
        /// Employee ID or name of the new manager
        /// </summary>
        [Description("Employee ID or name of the new manager")]
        [CommandOption("--manager <NAME>")]
        public string? Manager { get; set; }

        /// <summary>
        /// Put it at the top of the tree, where it answers to you
        /// </summary>
        [Description("Make it a root that answers to you")]
        [CommandOption("--root")]
        public bool Root { get; set; }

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
