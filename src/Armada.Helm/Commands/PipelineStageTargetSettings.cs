namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada pipeline stage-target &lt;pipeline&gt; &lt;stage-order&gt;</c>: the target flags shared with
    /// <c>armada go</c>, plus <c>--clear</c>.
    /// </summary>
    public class PipelineStageTargetSettings : CaptainTargetSettings
    {
        /// <summary>
        /// Pipeline name.
        /// </summary>
        [Description("Pipeline name (for example Reviewed)")]
        [CommandArgument(0, "<pipeline>")]
        public string Pipeline { get; set; } = string.Empty;

        /// <summary>
        /// Order of the stage within the pipeline (as <c>armada pipeline stage-target &lt;pipeline&gt;</c> lists it).
        /// </summary>
        [Description("Stage order within the pipeline (1 is the first stage); omit to list the stages and their targets")]
        [CommandArgument(1, "[stage-order]")]
        public int? StageOrder { get; set; }

        /// <summary>
        /// Remove the stage's target so the stage uses default routing again.
        /// </summary>
        [Description("Remove the stage's target (the stage then uses employee priorities and default routing)")]
        [CommandOption("--clear")]
        public bool Clear { get; set; } = false;
    }
}
