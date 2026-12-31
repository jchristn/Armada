namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Services;

    /// <summary>
    /// Who would do each stage of a pipeline if it were dispatched now. Nothing is written.
    /// </summary>
    public class StageResolutionPreview
    {
        /// <summary>
        /// Pipeline id.
        /// </summary>
        public string PipelineId { get; set; } = "";

        /// <summary>
        /// Pipeline name.
        /// </summary>
        public string PipelineName { get; set; } = "";

        /// <summary>
        /// Employee whose dispatch was previewed, or null for a person's.
        /// </summary>
        public string? DispatchingEmployeeId { get; set; } = null;

        /// <summary>
        /// What the dispatch would do because of what the text asks for, or null for nothing. When Action is Rerouted, Stages are the ones it
        /// would run instead of the pipeline's.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public RoutingAdvice? RoutingAdvice { get; set; } = null;

        /// <summary>
        /// Stages, in order.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<StageResolutionLine> Stages { get; set; } = new List<StageResolutionLine>();
    }
}
