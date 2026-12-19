namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for a one-time wake.
    /// </summary>
    public class WakeScheduleSettings : BaseSettings
    {
        /// <summary>
        /// The employee.
        /// </summary>
        [Description("The employee to wake (ID or name)")]
        [CommandArgument(0, "<employee>")]
        public string Employee { get; set; } = "";

        /// <summary>
        /// What to do then.
        /// </summary>
        [Description("What to look at or do then")]
        [CommandArgument(1, "<note>")]
        public string Note { get; set; } = "";

        /// <summary>
        /// The delay.
        /// </summary>
        [Description("How long from now, for example 30m, 2h or 3d")]
        [CommandOption("--after <DURATION>")]
        public string? After { get; set; }

        /// <summary>
        /// The time.
        /// </summary>
        [Description("The time, for example \"2027-01-04 09:00\"; this computer's time unless it has an offset")]
        [CommandOption("--at <TIME>")]
        public string? At { get; set; }
    }
}
