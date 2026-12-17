namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>Read-only current-state evaluation. A preview never writes history, reserves or probes usage.</summary>
    public sealed class CaptainSelectionPreview
    {
        /// <summary>Mission whose current inputs were evaluated.</summary>
        public string MissionId { get; set; } = String.Empty;
        /// <summary>Always true for this non-admitting response.</summary>
        public bool IsPreview { get; set; } = true;
        /// <summary>Current rollout mode.</summary>
        public UsageSelectionModeEnum Mode { get; set; }
        /// <summary>Configured selection strategy.</summary>
        public CaptainSelectionStrategyEnum Strategy { get; set; }
        /// <summary>Policy algorithm used.</summary>
        public string AlgorithmVersion { get; set; } = String.Empty;
        /// <summary>Evaluation time.</summary>
        public DateTime EvaluatedUtc { get; set; }
        /// <summary>Existing routing choice, when current safety gates permit selection.</summary>
        public string? ActualCaptainId { get; set; }
        /// <summary>Hypothetical usage-aware selection, when qualified and permitted.</summary>
        public string? HypotheticalCaptainId { get; set; }
        /// <summary>Stable summary reason.</summary>
        public string ReasonCode { get; set; } = String.Empty;
        /// <summary>The captain that would be picked next if the chosen one were busy, or null when there is none (1.6.0).</summary>
        public string? RunnerUpCaptainId { get; set; }
        /// <summary>The captain target that routes the mission, or null when none applies.</summary>
        public CaptainTarget? Target { get; set; }
        /// <summary>Where the target came from: Mission, Voyage, Stage or Employee; null without a target.</summary>
        public CaptainTargetSourceEnum? TargetSource { get; set; }
        /// <summary>Strategy the evaluation ranks by (the target's, voyage's, stage's, employee's or the server's).</summary>
        public CaptainSelectionStrategyEnum? EffectiveStrategy { get; set; }
        /// <summary>Where the effective strategy came from: Mission, Voyage, Stage, Employee or Server.</summary>
        public CaptainTargetSourceEnum? StrategySource { get; set; }
        /// <summary>Runtime login of the captain that would be picked; null for a host default login or no pick.</summary>
        public string? SelectedLoginId { get; set; }
        /// <summary>Usage band of the login that would be picked.</summary>
        public UsageSelectionBandEnum? SelectedBand { get; set; }
        /// <summary>Remaining allowance of that login's binding window, 0 to 100, or null when unknown.</summary>
        public double? SelectedAvailablePercent { get; set; }
        /// <summary>Routing bucket (matcher) the pick came from, for example RequestedTarget or EmployeePriority1.</summary>
        public string? SelectedRoutingBucket { get; set; }
        /// <summary>
        /// Every candidate the evaluation considered (all pages), the same number as <c>Candidates.TotalRecords</c>
        /// (1.6.0). Zero when a readiness gate stopped the evaluation before routing.
        /// </summary>
        public int CandidateCount { get; set; } = 0;
        /// <summary>
        /// How many of those candidates could be picked right now (<c>CanSelect</c>), counted across all pages, so a
        /// surface can show exactly how many captains match a target or employee priority now (1.6.0).
        /// </summary>
        public int EligibleCount { get; set; } = 0;
        /// <summary>One page of caller-visible candidate explanations.</summary>
        public EnumerationResult<CaptainSelectionCandidateView> Candidates { get; set; } = new EnumerationResult<CaptainSelectionCandidateView>();
    }
}
