namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// The payload of the event finding.changed: ids and states only.
    /// </summary>
    public class FindingChange
    {
        /// <summary>
        /// The WebSocket event and the stored event type.
        /// </summary>
        public const string EventType = "finding.changed";

        /// <summary>
        /// The finding (fnd_).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// State.
        /// </summary>
        public FindingStateEnum State { get; set; } = FindingStateEnum.Open;

        /// <summary>
        /// What it is about.
        /// </summary>
        public FindingSubjectKindEnum SubjectKind { get; set; } = FindingSubjectKindEnum.Change;

        /// <summary>
        /// Severity.
        /// </summary>
        public HandoffFindingSeverityEnum Severity { get; set; } = HandoffFindingSeverityEnum.Blocking;

        /// <summary>
        /// How it was answered, or null.
        /// </summary>
        public FindingDispositionEnum? Disposition { get; set; } = null;

        /// <summary>
        /// Employee that raised it.
        /// </summary>
        public string? AuthorEmployeeId { get; set; } = null;

        /// <summary>
        /// Employee that must answer it.
        /// </summary>
        public string? AddresseeEmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Voyage.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Mission it is about.
        /// </summary>
        public string? MissionId { get; set; } = null;
    }
}
