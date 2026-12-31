namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada vessel overlap-preview</c>.
    /// </summary>
    public class VesselOverlapPreviewSettings : BriefInputSettings
    {
        /// <summary>
        /// Vessel name or id.
        /// </summary>
        [Description("Vessel name or ID")]
        [CommandArgument(0, "<vessel>")]
        public string Vessel { get; set; } = string.Empty;

        /// <summary>
        /// Mission to leave out of the comparison.
        /// </summary>
        [Description("Leave this mission out of the comparison (msn_ ID, for a mission being edited)")]
        [CommandOption("--exclude-mission <MISSION>")]
        public string? ExcludeMission { get; set; }

        /// <summary>
        /// Mission mode.
        /// </summary>
        [Description("Mode the mission would have: Implementation (default), Audit or Research")]
        [CommandOption("--mode <MODE>")]
        public string? Mode { get; set; }

        /// <summary>
        /// Files the mission may change.
        /// </summary>
        [Description("Path the mission may change (repeatable)")]
        [CommandOption("--owned-path <PATH>")]
        public string[]? OwnedPaths { get; set; }

        /// <summary>
        /// Employee the dispatch would name.
        /// </summary>
        [Description("Employee the dispatch would name, by name or ID")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string? Employee { get; set; }

        /// <summary>
        /// Duty the dispatch would name.
        /// </summary>
        [Description("Duty the dispatch would name")]
        [CommandOption("--duty <DUTY>")]
        public string? Duty { get; set; }

        /// <summary>
        /// Pipeline the dispatch would name.
        /// </summary>
        [Description("Pipeline the dispatch would name, by name or ID")]
        [CommandOption("--pipeline <PIPELINE>")]
        public string? Pipeline { get; set; }
    }
}
