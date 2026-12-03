namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Reads the stages of a pipeline update body with per-member presence (see
    /// <see cref="PipelineStageFieldPresence"/>), and whether the body sent MaxArchitectSlices (R17-5.2) or MaxParallelSlices (R17-5.14), so an explicit
    /// null clears it and an omitted member keeps it.
    /// </summary>
    public sealed class PipelineStagesPresence
    {
        /// <summary>Sent stages in request order, or null when no stages were sent.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PipelineStageFieldPresence>? Stages { get; set; }

        /// <summary>MaxArchitectSlices as sent, or null.</summary>
        public int? MaxArchitectSlices { get => _MaxArchitectSlices; set { _MaxArchitectSlices = value; MaxArchitectSlicesSent = true; } }

        /// <summary>Whether <see cref="MaxArchitectSlices"/> was sent (including an explicit null).</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool MaxArchitectSlicesSent { get; set; } = false;

        /// <summary>MaxParallelSlices as sent, or null (R17-5.14).</summary>
        public int? MaxParallelSlices { get => _MaxParallelSlices; set { _MaxParallelSlices = value; MaxParallelSlicesSent = true; } }

        /// <summary>Whether <see cref="MaxParallelSlices"/> was sent (including an explicit null).</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool MaxParallelSlicesSent { get; set; } = false;

        private int? _MaxArchitectSlices = null;
        private int? _MaxParallelSlices = null;
    }
}
