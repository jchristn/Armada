namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada mission assignment</c>.
    /// </summary>
    public class MissionAssignmentSettings : OutputSettings
    {
        /// <summary>
        /// Mission ID.
        /// </summary>
        [Description("Mission ID")]
        [CommandArgument(0, "<mission>")]
        public string Mission { get; set; } = string.Empty;
    }
}
