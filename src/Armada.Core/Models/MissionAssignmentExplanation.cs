namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Why this employee runs a mission on this captain (AG-6.5): who chose, the reason code, the fit result, the captains passed
    /// over and the employee's first-pass record on the captain.
    /// </summary>
    public sealed class MissionAssignmentExplanation
    {
        /// <summary>
        /// Mission id.
        /// </summary>
        public string MissionId { get; set; } = "";

        /// <summary>
        /// Mission status.
        /// </summary>
        public MissionStatusEnum Status { get; set; } = MissionStatusEnum.Pending;

        /// <summary>
        /// Employee id.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Employee name.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// Duty of the work.
        /// </summary>
        public DutyEnum Duty { get; set; } = DutyEnum.Build;

        /// <summary>
        /// Why this employee does the work.
        /// </summary>
        public string EmployeeReason { get; set; } = "";

        /// <summary>
        /// Captain id, or null while nothing is assigned.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Captain name.
        /// </summary>
        public string? CaptainName { get; set; } = null;

        /// <summary>
        /// Runtime of the captain.
        /// </summary>
        public AgentRuntimeEnum? Runtime { get; set; } = null;

        /// <summary>
        /// Model the captain runs.
        /// </summary>
        public string? Model { get; set; } = null;

        /// <summary>
        /// Login the captain runs as.
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// Effective tier of the captain when it was chosen.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// Who chose the captain.
        /// </summary>
        public RoutingChooserEnum Chooser { get; set; } = RoutingChooserEnum.Default;

        /// <summary>
        /// Reason code of the choice (the selection decision's primary reason, or the routing bucket).
        /// </summary>
        public string? ReasonCode { get; set; } = null;

        /// <summary>
        /// The answer in one sentence.
        /// </summary>
        public string Summary { get; set; } = "";

        /// <summary>
        /// The captain target routing applied, or null.
        /// </summary>
        public CaptainTarget? Target { get; set; } = null;

        /// <summary>
        /// Where the target came from.
        /// </summary>
        public CaptainTargetSourceEnum? TargetSource { get; set; } = null;

        /// <summary>
        /// Result of the slice's fit check, or null when it was not checked.
        /// </summary>
        public string? FitResult { get; set; } = null;

        /// <summary>
        /// Size band of the work, or null when not known.
        /// </summary>
        public SizeBandEnum? SizeBand { get; set; } = null;

        /// <summary>
        /// How many times the ladder moved the work to a stronger captain.
        /// </summary>
        public int TierUpCount { get; set; } = 0;

        /// <summary>
        /// Model the work ran on before its last tier-up.
        /// </summary>
        public string? TieredUpFromModel { get; set; } = null;

        /// <summary>
        /// The selection decision the answer reads, or null when none was recorded.
        /// </summary>
        public string? DecisionId { get; set; } = null;

        /// <summary>
        /// When that decision was made.
        /// </summary>
        public DateTime? DecidedUtc { get; set; } = null;

        /// <summary>
        /// Captains passed over, with the reason, from the decision (at most 25).
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<AssignmentCandidate> PassedOver { get; set; } = new List<AssignmentCandidate>();

        /// <summary>
        /// The employee's first-pass rate on this captain, by tier and size band, for the last 90 days.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<FirstPassRate> TrackRecord { get; set; } = new List<FirstPassRate>();
    }
}
