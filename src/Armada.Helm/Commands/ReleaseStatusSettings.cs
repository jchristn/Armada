namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings that name a release.
    /// </summary>
    public class ReleaseStatusSettings : OutputSettings
    {
        /// <summary>
        /// Release ID (rel_ prefix)
        /// </summary>
        [Description("Release ID (rel_ prefix)")]
        [CommandArgument(0, "<RELEASE>")]
        public string Release { get; set; } = "";
    }
}
