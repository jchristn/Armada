namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada pipeline stage-time</c>.
    /// </summary>
    public class PipelineStageTimeSettings : StageTimeFlagSettings
    {
        /// <summary>
        /// Pipeline name.
        /// </summary>
        [Description("Pipeline name")]
        [CommandArgument(0, "<pipeline>")]
        public string Pipeline { get; set; } = string.Empty;

        /// <summary>
        /// Stage order (1 is the first stage); omitted lists every stage's settings.
        /// </summary>
        [Description("Stage order (1 is the first stage); omit to list every stage")]
        [CommandArgument(1, "[stage-order]")]
        public int? StageOrder { get; set; }
    }
}
