namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>Typed relational captain_selection_decisions record; managed fields are never stored as a JSON document.</summary>
    public sealed class CaptainSelectionDecision : CaptainSelectionRecord, IAttributedRecord
    {
        /// <summary>MissionId captured as mission_id in the selection ledger.</summary>
        public string MissionId { get; set; } = String.Empty;
        /// <summary>VoyageId captured as voyage_id in the selection ledger.</summary>
        public string? VoyageId { get; set; }
        /// <summary>ExecutionAttemptId captured as execution_attempt_id in the selection ledger.</summary>
        public string ExecutionAttemptId { get; set; } = String.Empty;
        /// <summary>Trigger captured as trigger_kind in the selection ledger.</summary>
        public string Trigger { get; set; } = String.Empty;
        /// <summary>Employee of the mission (emp_), or null.</summary>
        public string? EmployeeId { get; set; }
        /// <summary>Revision of that employee (erv_), or null.</summary>
        public string? RevisionId { get; set; }
        /// <summary>Root of the employee's tree at the time (emp_), or null.</summary>
        public string? ExecutiveId { get; set; }
        /// <summary>Lineage of the mission (lin_), or null.</summary>
        public string? LineageId { get; set; }
        /// <summary>Objective of the mission (obj_), or null.</summary>
        public string? ObjectiveId { get; set; }
        /// <summary>Duty of the mission, or null.</summary>
        public DutyEnum? Duty { get; set; }
        /// <summary>What started the mission, captured as work_trigger_kind. Trigger says why a captain was chosen.</summary>
        public WorkTriggerKindEnum? TriggerKind { get; set; }
        /// <summary>Runtime login of the chosen captain (rlg_), or null.</summary>
        public string? LoginId { get; set; }
        /// <summary>Mode captured as mode in the selection ledger.</summary>
        public UsageSelectionModeEnum Mode { get; set; }
        /// <summary>Outcome captured as outcome in the selection ledger.</summary>
        public string Outcome { get; set; } = String.Empty;
        /// <summary>SelectedCaptainId captured as selected_captain_id in the selection ledger.</summary>
        public string? SelectedCaptainId { get; set; }
        /// <summary>SelectedProvider captured as selected_provider in the selection ledger.</summary>
        public string? SelectedProvider { get; set; }
        /// <summary>SelectedModel captured as selected_model in the selection ledger.</summary>
        public string? SelectedModel { get; set; }
        /// <summary>HypotheticalCaptainId captured as hypothetical_captain_id in the selection ledger.</summary>
        public string? HypotheticalCaptainId { get; set; }
        /// <summary>HypotheticalOutcome captured as hypothetical_outcome in the selection ledger.</summary>
        public string? HypotheticalOutcome { get; set; }
        /// <summary>AlgorithmVersion captured as algorithm_version in the selection ledger.</summary>
        public string AlgorithmVersion { get; set; } = String.Empty;
        /// <summary>PolicyRevisionId captured as policy_revision_id in the selection ledger.</summary>
        public string PolicyRevisionId { get; set; } = String.Empty;
        /// <summary>RoutingRevision captured as routing_revision in the selection ledger.</summary>
        public string? RoutingRevision { get; set; }
        /// <summary>EvidenceFingerprint captured as evidence_fingerprint in the selection ledger.</summary>
        public string EvidenceFingerprint { get; set; } = String.Empty;
        /// <summary>PreviousDecisionId captured as previous_decision_id in the selection ledger.</summary>
        public string? PreviousDecisionId { get; set; }
        /// <summary>EvaluatedUtc captured as evaluated_utc in the selection ledger.</summary>
        public DateTime EvaluatedUtc { get; set; }
        /// <summary>NextReconsiderUtc captured as next_reconsider_utc in the selection ledger.</summary>
        public DateTime? NextReconsiderUtc { get; set; }
        /// <summary>PrimaryReasonCode captured as primary_reason_code in the selection ledger.</summary>
        public string PrimaryReasonCode { get; set; } = String.Empty;
        /// <summary>OverrideActorId captured as override_actor_id in the selection ledger.</summary>
        public string? OverrideActorId { get; set; }
        /// <summary>OverrideReason captured as override_reason in the selection ledger.</summary>
        public string? OverrideReason { get; set; }
        /// <summary>CandidateCount captured as candidate_count in the selection ledger.</summary>
        public int CandidateCount { get; set; }
        /// <summary>The captain target that routed the mission (target_* columns), or null when none applied.</summary>
        public CaptainTarget? Target { get; set; }
        /// <summary>Where <see cref="Target"/> came from (target_source): Mission, Voyage, Stage or Employee; null without a target.</summary>
        public CaptainTargetSourceEnum? TargetSource { get; set; }
        /// <summary>Strategy the evaluation ranked by (effective_strategy); null on decisions recorded before 1.6.0.</summary>
        public CaptainSelectionStrategyEnum? EffectiveStrategy { get; set; }
        /// <summary>Where <see cref="EffectiveStrategy"/> came from (strategy_source): Mission, Voyage, Stage, Employee or Server.</summary>
        public CaptainTargetSourceEnum? StrategySource { get; set; }
        /// <summary>Runtime login of the selected captain (selected_login_id); null for a host default login.</summary>
        public string? SelectedLoginId { get; set; }
        /// <summary>Usage band of the selected captain's login (selected_band); null when nothing was selected.</summary>
        public UsageSelectionBandEnum? SelectedBand { get; set; }
        /// <summary>Remaining allowance of the selected login's binding window, 0 to 100 (selected_available_percent); null when unknown.</summary>
        public double? SelectedAvailablePercent { get; set; }
        /// <summary>Routing bucket the selected captain came from (selected_routing_bucket), for example RequestedTarget, EmployeePriority2 or EligibleCaptain: which matcher won.</summary>
        public string? SelectedRoutingBucket { get; set; }

        /// <summary>
        /// Who chose the employee and captain (AG-6.5): a person, the dispatching executive, the plan, the default routing or the ladder.
        /// </summary>
        public RoutingChooserEnum? Chooser { get; set; }

        /// <summary>
        /// Result of the fit check of the slice the mission runs (Fits, TooLarge, NoCandidate, Unknown), or null when it was not checked.
        /// </summary>
        public string? FitResult { get; set; }

        /// <summary>
        /// Effective tier of the selected captain when it was chosen.
        /// </summary>
        public CaptainTierEnum? SelectedTier { get; set; }

        /// <summary>
        /// Size band of the work, from its estimate, or null when it has none.
        /// </summary>
        public SizeBandEnum? SizeBand { get; set; }
        /// <summary>Create an identified CaptainSelectionDecision record.</summary>
        public CaptainSelectionDecision() : base("csd_") { }
    }
}
