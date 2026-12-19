namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada pipeline compose</c>.
    /// </summary>
    public class PipelineComposeSettings : OutputSettings
    {
        /// <summary>
        /// A stage as a duty, or duty:employee; repeat in order.
        /// </summary>
        [Description("A stage as a duty, or duty:employee; repeat in order")]
        [CommandOption("-s|--stage <STAGE>")]
        public string[] Stages { get; set; } = System.Array.Empty<string>();

        /// <summary>
        /// What the pipeline is for.
        /// </summary>
        [Description("What the pipeline is for")]
        [CommandOption("--description <TEXT>")]
        public string? PipelineDescription { get; set; } = null;

        /// <summary>
        /// Check the stages without storing them.
        /// </summary>
        [Description("Check the stages without storing them")]
        [CommandOption("--preview")]
        public bool Preview { get; set; } = false;
    }
}
