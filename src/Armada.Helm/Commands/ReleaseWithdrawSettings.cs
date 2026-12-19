namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for proposing to withdraw a release.
    /// </summary>
    public class ReleaseWithdrawSettings : OutputSettings
    {
        /// <summary>
        /// Release ID (rel_ prefix)
        /// </summary>
        [Description("Release ID (rel_ prefix)")]
        [CommandArgument(0, "<RELEASE>")]
        public string Release { get; set; } = "";

        /// <summary>
        /// What is wrong with it
        /// </summary>
        [Description("What is wrong with it")]
        [CommandOption("--reason <TEXT>")]
        public string Reason { get; set; } = "";
    }
}
