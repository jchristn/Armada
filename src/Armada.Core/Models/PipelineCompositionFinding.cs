namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// One objection of the composition policy to a composed stage list (AG-6.6).
    /// </summary>
    public sealed class PipelineCompositionFinding
    {
        /// <summary>
        /// Order of the stage the objection concerns, or null for the whole list.
        /// </summary>
        public int? StageOrder { get; set; } = null;

        /// <summary>
        /// Rule broken.
        /// </summary>
        public PipelineCompositionRuleEnum Rule { get; set; } = PipelineCompositionRuleEnum.Empty;

        /// <summary>
        /// What is wrong and how to fix it.
        /// </summary>
        public string Message { get; set; } = "";
    }
}
