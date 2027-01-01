namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for mission retry-landing command.
    /// </summary>
    public class MissionRetryLandingSettings : OutputSettings
    {
        /// <summary>
        /// Mission identifier or title.
        /// </summary>
        [Description("Mission ID or title")]
        [CommandArgument(0, "<mission>")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
