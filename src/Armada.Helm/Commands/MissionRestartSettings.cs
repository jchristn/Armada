namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using System.Threading;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Settings for mission restart command.
    /// </summary>
    public class MissionRestartSettings : OutputSettings
    {
        /// <summary>
        /// Mission identifier or title.
        /// </summary>
        [Description("Mission ID or title")]
        [CommandArgument(0, "<mission>")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Optional new title for the restarted mission.
        /// </summary>
        [Description("New mission title")]
        [CommandOption("--title|-t <TITLE>")]
        public string? Title { get; set; }

        /// <summary>
        /// Optional new description for the restarted mission.
        /// </summary>
        [Description("New mission description/instructions")]
        [CommandOption("--description|-d <TEXT>")]
        public string? Description { get; set; }

        /// <summary>
        /// Optional new stage budget in minutes, for a stage held over its budget.
        /// </summary>
        [Description("New stage budget in minutes (1 to 1440) for a stage held over its budget")]
        [CommandOption("--stage-budget <MINUTES>")]
        public int? StageBudgetMinutes { get; set; }

        /// <summary>
        /// Optional captain to run the stage.
        /// </summary>
        [Description("Captain ID to run the stage (a strict pin)")]
        [CommandOption("--captain <CAPTAIN>")]
        public string? Captain { get; set; }

        /// <summary>
        /// Go ahead without asking.
        /// </summary>
        [Description("Do not ask (required without a terminal, and with --json)")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
