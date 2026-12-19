namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// An addressed report about the work product of an employee, which its addressee must answer (AG-7.1).
    /// </summary>
    public class Finding
    {
        /// <summary>
        /// Unique identifier (fnd_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.FindingIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Where it stands.
        /// </summary>
        public FindingStateEnum State { get; set; } = FindingStateEnum.Open;

        /// <summary>
        /// What it is about.
        /// </summary>
        public FindingSubjectKindEnum SubjectKind { get; set; } = FindingSubjectKindEnum.Change;

        /// <summary>
        /// Blocking when the work must not move on until it is answered.
        /// </summary>
        public HandoffFindingSeverityEnum Severity { get; set; } = HandoffFindingSeverityEnum.Blocking;

        /// <summary>
        /// The situation, the requirement it breaks, and the expected and actual behavior.
        /// </summary>
        public string Scenario { get; set; } = String.Empty;

        /// <summary>
        /// The correction asked for, or null.
        /// </summary>
        public string? RequiredFix { get; set; } = null;

        /// <summary>
        /// What shows it, or null.
        /// </summary>
        public string? Evidence { get; set; } = null;

        /// <summary>
        /// Affected file, relative to the repository, or null.
        /// </summary>
        public string? File { get; set; } = null;

        /// <summary>
        /// Affected line, or null.
        /// </summary>
        public int? Line { get; set; } = null;

        /// <summary>
        /// Mission whose work, plan or report it is about (msn_), or null.
        /// </summary>
        public string? SubjectMissionId { get; set; } = null;

        /// <summary>
        /// Number of the plan slice it is about, from 1, or null.
        /// </summary>
        public int? SubjectSlice { get; set; } = null;

        /// <summary>
        /// Artifact it is about, or null.
        /// </summary>
        public string? SubjectArtifactId { get; set; } = null;

        /// <summary>
        /// Employee that raised it (emp_), or null.
        /// </summary>
        public string? AuthorEmployeeId { get; set; } = null;

        /// <summary>
        /// Name of that employee when it raised it.
        /// </summary>
        public string? AuthorEmployeeName { get; set; } = null;

        /// <summary>
        /// Mission in which it was raised (msn_), or null for a turn.
        /// </summary>
        public string? AuthorMissionId { get; set; } = null;

        /// <summary>
        /// Person whose call raised it, or null.
        /// </summary>
        public string? AuthorUserId { get; set; } = null;

        /// <summary>
        /// Employee that must answer it (emp_), or null when a person must.
        /// </summary>
        public string? AddresseeEmployeeId { get; set; } = null;

        /// <summary>
        /// Name of that employee when it was raised.
        /// </summary>
        public string? AddresseeEmployeeName { get; set; } = null;

        /// <summary>
        /// Person who must answer it when no employee wrote what it is about, or null.
        /// </summary>
        public string? AddresseeUserId { get; set; } = null;

        /// <summary>
        /// Voyage (vyg_), or null.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Vessel (vsl_), or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// How it was answered, or null while nobody has.
        /// </summary>
        public FindingDispositionEnum? Disposition { get; set; } = null;

        /// <summary>
        /// Why it was rejected, deferred or marked a duplicate.
        /// </summary>
        public string? DispositionReason { get; set; } = null;

        /// <summary>
        /// Commit that fixes it.
        /// </summary>
        public string? CommitHash { get; set; } = null;

        /// <summary>
        /// Backlog objective that holds it when it was deferred (obj_).
        /// </summary>
        public string? DeferredObjectiveId { get; set; } = null;

        /// <summary>
        /// The finding that says the same (fnd_).
        /// </summary>
        public string? DuplicateOfFindingId { get; set; } = null;

        /// <summary>
        /// Mission in which it was answered (msn_), or null.
        /// </summary>
        public string? DisposedMissionId { get; set; } = null;

        /// <summary>
        /// When it was last answered (UTC).
        /// </summary>
        public DateTime? DisposedUtc { get; set; } = null;

        /// <summary>
        /// What the author said about the answer, or null.
        /// </summary>
        public FindingVerificationEnum? Verification { get; set; } = null;

        /// <summary>
        /// What the author checked.
        /// </summary>
        public string? VerificationEvidence { get; set; } = null;

        /// <summary>
        /// When the author last checked the answer (UTC).
        /// </summary>
        public DateTime? VerifiedUtc { get; set; } = null;

        /// <summary>
        /// True when a dispute was decided for the author, false when against, null when nothing was decided.
        /// </summary>
        public bool? DisputeUpheld { get; set; } = null;

        /// <summary>
        /// Whether it was right: its addressee fixed or deferred it, or a dispute over it was decided for its author. Null until that is known.
        /// </summary>
        public bool? Upheld { get; set; } = null;

        /// <summary>
        /// The planner's run that changes the plan for it (msn_), or null.
        /// </summary>
        public string? AmendmentMissionId { get; set; } = null;

        /// <summary>
        /// The report it was read from, so that reading the report again makes no second one.
        /// </summary>
        public string? SourceKey { get; set; } = null;

        /// <summary>
        /// Revision of the author when it raised it (erv_).
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// Executive at the top of the author's organization (emp_).
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// Lineage (lin_).
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Objective the work belongs to (obj_), or null.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Duty the author held.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// What started the work.
        /// </summary>
        public WorkTriggerKindEnum? TriggerKind { get; set; } = null;

        /// <summary>
        /// Runtime login the author ran on (rlg_).
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// When it was raised (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed (UTC).
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it was closed (UTC), or null.
        /// </summary>
        public DateTime? ClosedUtc { get; set; } = null;
    }
}
