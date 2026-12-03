namespace Armada.Server.Mcp
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// MCP tool arguments for pipeline operations.
    /// </summary>
    public class PipelineArgs
    {
        /// <summary>
        /// Pipeline name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Pipeline description.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Ordered list of pipeline stages.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<PipelineStageArgs>? Stages { get; set; }

        /// <summary>
        /// Optional ownership scope for create (UserSpecific or TenantWide), resolved against what the caller may create.
        /// </summary>
        public Armada.Core.Enums.ScopeEnum? Scope { get; set; }

        /// <summary>
        /// Optional Judge strength rule (Off, Wait or ProceedAndFlag, RS-8.7). Create defaults to Wait; update keeps the
        /// stored value when omitted.
        /// </summary>
        public Armada.Core.Enums.JudgeStrengthPolicyEnum? JudgeStrength { get; set; }

        /// <summary>
        /// Optional slice cap for the pipeline's Architect (R17-5.2): 0 is unlimited, 1 to 50 caps it, and null (sent
        /// explicitly on update) clears it so the size probe decides. Update keeps the stored value when omitted.
        /// </summary>
        public int? MaxArchitectSlices { get => _MaxArchitectSlices; set { _MaxArchitectSlices = value; MaxArchitectSlicesSent = true; } }

        /// <summary>Whether <see cref="MaxArchitectSlices"/> was sent (including an explicit null).</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool MaxArchitectSlicesSent { get; set; } = false;

        /// <summary>
        /// Optional parallel slice limit (R17-5.14): 0 is no slice limit, 1 to 20 limits it, and null (sent explicitly on
        /// update) clears it so the server's MaxParallelSlices applies. Update keeps the stored value when omitted.
        /// </summary>
        public int? MaxParallelSlices { get => _MaxParallelSlices; set { _MaxParallelSlices = value; MaxParallelSlicesSent = true; } }

        /// <summary>Whether <see cref="MaxParallelSlices"/> was sent (including an explicit null).</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public bool MaxParallelSlicesSent { get; set; } = false;

        private int? _MaxArchitectSlices = null;
        private int? _MaxParallelSlices = null;
    }

    /// <summary>
    /// A single stage in a pipeline definition.
    /// </summary>
    public class PipelineStageArgs
    {
        /// <summary>
        /// Persona name for this stage.
        /// </summary>
        public string PersonaName { get; set; } = "";

        /// <summary>
        /// Whether this stage is optional.
        /// </summary>
        public bool? IsOptional { get; set; }

        /// <summary>
        /// Description of what this stage does.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Whether the stage's mission waits for human review before the pipeline advances.
        /// </summary>
        public bool? RequiresReview { get; set; }

        /// <summary>
        /// What a review denial does: RetryStage or FailPipeline (ReviewDenyActionEnum names, case-insensitive).
        /// </summary>
        public string? ReviewDenyAction { get; set; }

        /// <summary>
        /// Optional captain target for this stage (1.6.0), for example lowest usage Codex for a Judge stage.
        /// </summary>
        public Armada.Core.Models.CaptainTarget? CaptainTarget { get; set; }

        /// <summary>
        /// First-response timeout for this stage in milliseconds (R17-4.1), or null to inherit.
        /// </summary>
        public int? FirstResponseTimeoutMs { get; set; }

        /// <summary>
        /// Run-time budget for this stage in minutes (R17-4.1), or null to inherit.
        /// </summary>
        public int? StageBudgetMinutes { get; set; }

        /// <summary>
        /// Overrun action for this stage (RerouteThenEscalate, WarnOnly, Fail), or null to inherit.
        /// </summary>
        public string? OverrunAction { get; set; }
    }
}
