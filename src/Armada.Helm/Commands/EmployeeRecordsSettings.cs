namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for commands that list the records of one employee.
    /// </summary>
    public class EmployeeRecordsSettings : BaseSettings
    {
        /// <summary>
        /// Employee ID or name (for example Worker or Judge).
        /// </summary>
        [Description("Employee ID or name (for example Worker or Judge)")]
        [CommandArgument(0, "<name>")]
        public string Name { get; set; } = string.Empty;
    }
}
