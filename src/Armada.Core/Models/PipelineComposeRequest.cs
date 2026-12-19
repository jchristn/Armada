namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A stage list to compose for one voyage (AG-6.6).
    /// </summary>
    public sealed class PipelineComposeRequest
    {
        /// <summary>
        /// What the list is for, shown with the composed pipeline.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Stages, in order. Each names an employee or a duty, as a pipeline stage does.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PipelineStage> Stages { get; set; } = new List<PipelineStage>();

        /// <summary>
        /// Judge strength rule for the voyage, or null for Wait (the rule for every new pipeline).
        /// </summary>
        public JudgeStrengthPolicyEnum? JudgeStrength { get; set; } = null;
    }
}
