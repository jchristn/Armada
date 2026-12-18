namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the employee restore command.
    /// </summary>
    public class EmployeeRestoreSettings : EmployeeNameSettings
    {
        /// <summary>
        /// Employee ID or name of the manager it returns under; by default its old one
        /// </summary>
        [Description("Employee ID or name of the manager it returns under; by default its old one")]
        [CommandOption("--manager <NAME>")]
        public string? Manager { get; set; }

        /// <summary>
        /// Why, kept on the record
        /// </summary>
        [Description("Why, kept on the record")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }
    }
}
