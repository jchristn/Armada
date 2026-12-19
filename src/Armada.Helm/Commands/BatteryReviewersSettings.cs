namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for the battery reviewers command.
    /// </summary>
    public class BatteryReviewersSettings : OutputSettings
    {
        /// <summary>
        /// Employees to measure; none measures every employee that checks work.
        /// </summary>
        [Description("Employee name or ID, repeatable. Without it, every employee that checks work")]
        [CommandOption("--employee")]
        public string[] Employees { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Captains to measure on; none uses the captains the employees use.
        /// </summary>
        [Description("Captain name or ID, repeatable. Without it, the captains they use")]
        [CommandOption("--captain")]
        public string[] Captains { get; set; } = Array.Empty<string>();

        /// <summary>
        /// Runs of each change.
        /// </summary>
        [Description("Runs of each change, 1 to 10 (default 3). More give a surer result and use more")]
        [CommandOption("--runs")]
        public int? Runs { get; set; } = null;

        /// <summary>
        /// Show what runs and start nothing.
        /// </summary>
        [Description("Show what runs and roughly what it uses, and start nothing")]
        [CommandOption("--dry-run")]
        public bool DryRun { get; set; } = false;

        /// <summary>
        /// Start without the question.
        /// </summary>
        [Description("Start without asking")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
