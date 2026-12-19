namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada brief show</c>.
    /// </summary>
    public class BriefShowSettings : OutputSettings
    {
        /// <summary>
        /// Brief id; the newest when left out.
        /// </summary>
        [Description("Brief ID (rpt_ prefix); the newest brief you may read when left out")]
        [CommandArgument(0, "[id]")]
        public string? Id { get; set; } = null;

        /// <summary>
        /// Executive whose newest brief is shown.
        /// </summary>
        [Description("The newest brief of this executive (emp_ prefix)")]
        [CommandOption("--executive")]
        public string? Executive { get; set; } = null;
    }
}
