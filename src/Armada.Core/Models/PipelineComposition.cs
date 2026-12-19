namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// A composed stage list and the composition policy's objections to it (AG-6.6).
    /// </summary>
    public sealed class PipelineComposition
    {
        /// <summary>
        /// True when the policy has no objection.
        /// </summary>
        public bool Valid { get; set; } = false;

        /// <summary>
        /// The policy's objections, each with its stage and rule.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PipelineCompositionFinding> Findings { get; set; } = new List<PipelineCompositionFinding>();

        /// <summary>
        /// The composed pipeline: stored, with its id to dispatch the voyage with, after compose; as it would be stored after a
        /// preview. Null when the list has objections and was composed.
        /// </summary>
        public Pipeline? Pipeline { get; set; } = null;

        /// <summary>
        /// True when the pipeline was stored.
        /// </summary>
        public bool Stored { get; set; } = false;
    }
}
