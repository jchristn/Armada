namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Filters of the finding list.
    /// </summary>
    public class FindingCriteria
    {
        /// <summary>
        /// Findings in this state.
        /// </summary>
        public FindingStateEnum? State { get; set; } = null;

        /// <summary>
        /// Leave out the closed ones.
        /// </summary>
        public bool UnsettledOnly { get; set; } = false;

        /// <summary>
        /// Findings about this kind of subject.
        /// </summary>
        public FindingSubjectKindEnum? SubjectKind { get; set; } = null;

        /// <summary>
        /// Findings of this severity.
        /// </summary>
        public HandoffFindingSeverityEnum? Severity { get; set; } = null;

        /// <summary>
        /// Findings answered this way.
        /// </summary>
        public FindingDispositionEnum? Disposition { get; set; } = null;

        /// <summary>
        /// Findings this employee raised or must answer.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Findings of this lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Findings of this voyage.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Findings raised in, about or answered in this mission.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Findings on this vessel.
        /// </summary>
        public string? VesselId { get; set; } = null;
    }
}
