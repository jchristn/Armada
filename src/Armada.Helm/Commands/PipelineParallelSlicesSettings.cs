namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada pipeline parallel-slices</c>.
    /// </summary>
    public class PipelineParallelSlicesSettings : OutputSettings
    {
        /// <summary>
        /// Pipeline name.
        /// </summary>
        [Description("Pipeline name")]
        [CommandArgument(0, "<pipeline>")]
        public string Pipeline { get; set; } = string.Empty;

        /// <summary>
        /// New limit: a number from 1 to 20, unlimited (or 0), or server to clear it; omitted shows the current limit.
        /// </summary>
        [Description("1 to 20, unlimited (or 0), or server to use the server's MaxParallelSlices; omit to show the current limit")]
        [CommandArgument(1, "[limit]")]
        public string? Limit { get; set; }
    }
}
