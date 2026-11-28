namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Reads only the stages of a pipeline update body with per-member presence (see
    /// <see cref="PipelineStageFieldPresence"/>).
    /// </summary>
    public sealed class PipelineStagesPresence
    {
        /// <summary>Sent stages in request order, or null when no stages were sent.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PipelineStageFieldPresence>? Stages { get; set; }
    }
}
