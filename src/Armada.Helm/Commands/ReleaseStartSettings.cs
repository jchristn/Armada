namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for starting a release.
    /// </summary>
    public class ReleaseStartSettings : OutputSettings
    {
        /// <summary>
        /// Vessel: its name or ID
        /// </summary>
        [Description("Vessel: its name or ID")]
        [CommandArgument(0, "<VESSEL>")]
        public string Vessel { get; set; } = "";

        /// <summary>
        /// Employee that publishes: its ID (emp_ prefix)
        /// </summary>
        [Description("Employee that publishes: its ID (emp_ prefix)")]
        [CommandOption("--employee <ID>")]
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Title of the release
        /// </summary>
        [Description("Title of the release")]
        [CommandOption("--title <TEXT>")]
        public string? Title { get; set; } = null;

        /// <summary>
        /// Say what the release would do, and start nothing
        /// </summary>
        [Description("Say what the release would do, and start nothing")]
        [CommandOption("--dry-run")]
        public bool DryRun { get; set; } = false;
    }
}
