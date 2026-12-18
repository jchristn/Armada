namespace Armada.Server.Mcp
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Arguments of explain_assignment, compose_pipeline and suggest_pipeline.
    /// </summary>
    public class RoutingToolArgs
    {
        /// <summary>
        /// Mission id (msn_ prefix).
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Title of the work.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// What the work or the composed pipeline is for.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// How many suggestions to return.
        /// </summary>
        public int? MaxResults { get; set; } = null;

        /// <summary>
        /// Stages to compose.
        /// </summary>
        public List<PipelineStage>? Stages { get; set; } = null;

        /// <summary>
        /// Judge strength rule of the composed pipeline.
        /// </summary>
        public JudgeStrengthPolicyEnum? JudgeStrength { get; set; } = null;

        /// <summary>
        /// True to check a composition without storing it.
        /// </summary>
        public bool Preview { get; set; } = false;
    }
}
