namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada pipeline slice-cap</c>.
    /// </summary>
    public class PipelineSliceCapSettings : OutputSettings
    {
        /// <summary>
        /// Pipeline name.
        /// </summary>
        [Description("Pipeline name")]
        [CommandArgument(0, "<pipeline>")]
        public string Pipeline { get; set; } = string.Empty;

        /// <summary>
        /// New cap: a number from 1 to 50, unlimited (or 0), or probe to clear it; omitted shows the current cap.
        /// </summary>
        [Description("1 to 50, unlimited (or 0), or probe to let the size probe decide; omit to show the current cap")]
        [CommandArgument(1, "[cap]")]
        public string? Cap { get; set; }
    }
}
