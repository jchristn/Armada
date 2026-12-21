namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for employee commands that take an employee name.
    /// </summary>
    public class EmployeeNameSettings : OutputSettings
    {
        /// <summary>
        /// Employee ID or name (for example Software Engineer or Code Reviewer).
        /// </summary>
        [Description("Employee ID or name (for example Software Engineer or Code Reviewer)")]
        [CommandArgument(0, "<name>")]
        public string Name { get; set; } = string.Empty;
    }
}
