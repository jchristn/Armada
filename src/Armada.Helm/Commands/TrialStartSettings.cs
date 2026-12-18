namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the trial start command.
    /// </summary>
    public class TrialStartSettings : EmployeeNameSettings
    {
        /// <summary>
        /// Number of the draft revision to try
        /// </summary>
        [Description("Number of the draft revision to try")]
        [CommandArgument(1, "<revision>")]
        public int Revision { get; set; }

        /// <summary>
        /// Replay finished missions read only instead of taking a share of real ones
        /// </summary>
        [Description("Replay finished missions read only instead of taking a share of real ones")]
        [CommandOption("--shadow")]
        public bool Shadow { get; set; }

        /// <summary>
        /// Share of real missions, 1 to 100 (default 20)
        /// </summary>
        [Description("Share of real missions, 1 to 100 (default 20)")]
        [CommandOption("--share <PERCENT>")]
        public int? Share { get; set; }

        /// <summary>
        /// Missions in the window, or replays for a shadow run
        /// </summary>
        [Description("Missions in the window, or replays for a shadow run")]
        [CommandOption("--missions <COUNT>")]
        public int? Missions { get; set; }

        /// <summary>
        /// Why, kept on the record
        /// </summary>
        [Description("Why, kept on the record")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }
    }
}
