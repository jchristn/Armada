namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada employee stage-time</c>.
    /// </summary>
    public class EmployeeStageTimeSettings : StageTimeFlagSettings
    {
        /// <summary>
        /// Employee name (for example Worker or Judge).
        /// </summary>
        [Description("Employee name (for example Worker or Judge)")]
        [CommandArgument(0, "<name>")]
        public string Name { get; set; } = string.Empty;
    }
}
