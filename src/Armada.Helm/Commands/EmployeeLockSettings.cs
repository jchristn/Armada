namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the employee lock and unlock commands.
    /// </summary>
    public class EmployeeLockSettings : EmployeeNameSettings
    {
        /// <summary>
        /// Field to lock or unlock, for example Ladder; repeat for more; all when absent
        /// </summary>
        [Description("Field to lock or unlock, for example Ladder; repeat for more; all when absent")]
        [CommandOption("--field <FIELD>")]
        public string[]? Field { get; set; }

        /// <summary>
        /// Why, kept on the record
        /// </summary>
        [Description("Why, kept on the record")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }
    }
}
