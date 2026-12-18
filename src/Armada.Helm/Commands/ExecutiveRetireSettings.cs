namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada executive retire</c>.
    /// </summary>
    public class ExecutiveRetireSettings : EmployeeNameSettings
    {
        /// <summary>
        /// Employee that takes over the direct reports.
        /// </summary>
        [Description("Employee ID or name that takes over its direct reports")]
        [CommandOption("--successor <EMPLOYEE>")]
        public string? Successor { get; set; }
    }
}
