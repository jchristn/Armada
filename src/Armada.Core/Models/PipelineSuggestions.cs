namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Pipelines ranked for a piece of work (AG-6.6), best first. A run of an employee is offered only the pipelines its
    /// ChoosePipeline authority names.
    /// </summary>
    public sealed class PipelineSuggestions
    {
        /// <summary>
        /// Days of finished voyages read.
        /// </summary>
        public int WindowDays { get; set; } = 0;

        /// <summary>
        /// Ranked pipelines.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PipelineSuggestion> Suggestions { get; set; } = new List<PipelineSuggestion>();
    }
}
