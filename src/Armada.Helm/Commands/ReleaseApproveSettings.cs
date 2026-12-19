namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for answering a release approval.
    /// </summary>
    public class ReleaseApproveSettings : OutputSettings
    {
        /// <summary>
        /// Release ID (rel_ prefix) or release approval ID (rap_ prefix)
        /// </summary>
        [Description("Release ID (rel_ prefix) or release approval ID (rap_ prefix)")]
        [CommandArgument(0, "<RELEASE>")]
        public string Release { get; set; } = "";

        /// <summary>
        /// Another version than the proposed one
        /// </summary>
        [Description("Another version than the proposed one")]
        [CommandOption("--version <VERSION>")]
        public string? Version { get; set; } = null;

        /// <summary>
        /// Comment
        /// </summary>
        [Description("Comment")]
        [CommandOption("--comment <TEXT>")]
        public string? Comment { get; set; } = null;

        /// <summary>
        /// Say no instead
        /// </summary>
        [Description("Say no instead")]
        [CommandOption("--reject")]
        public bool Reject { get; set; } = false;

        /// <summary>
        /// Do not ask again
        /// </summary>
        [Description("Do not ask again")]
        [CommandOption("-y|--yes")]
        public bool Yes { get; set; } = false;
    }
}
