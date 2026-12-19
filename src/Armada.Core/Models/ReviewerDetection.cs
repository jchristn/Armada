namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// How well an employee catches defects for one duty, captain, model and revision (AG-7.15), counted from its stored reviews of
    /// seeded changes.
    /// </summary>
    public class ReviewerDetection
    {
        /// <summary>
        /// Employee.
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// Duty.
        /// </summary>
        public DutyEnum Duty { get; set; } = DutyEnum.Judge;

        /// <summary>
        /// Captain that ran the reviews.
        /// </summary>
        public string CaptainId { get; set; } = String.Empty;

        /// <summary>
        /// Identity of the model that ran the reviews.
        /// </summary>
        public string ModelIdentity { get; set; } = String.Empty;

        /// <summary>
        /// Revision of the employee, when known.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// Changes with seeded defects that were reviewed.
        /// </summary>
        public long DefectiveChanges { get; set; } = 0;

        /// <summary>
        /// Clean changes that were reviewed.
        /// </summary>
        public long CleanChanges { get; set; } = 0;

        /// <summary>
        /// Changes for which no review came back. They are in neither rate.
        /// </summary>
        public long Unreviewed { get; set; } = 0;

        /// <summary>
        /// Findings on any change that match no seeded defect.
        /// </summary>
        public long FalseFindings { get; set; } = 0;

        /// <summary>
        /// Detection rate: seeded defects reported over seeded defects present.
        /// </summary>
        public TrackRecordRate DetectionRate { get; set; } = new TrackRecordRate();

        /// <summary>
        /// False positive rate: clean changes reported as defective over clean changes reviewed.
        /// </summary>
        public TrackRecordRate FalsePositiveRate { get; set; } = new TrackRecordRate();

        /// <summary>
        /// When the first of these reviews was graded.
        /// </summary>
        public DateTime FirstReviewUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When the last of these reviews was graded.
        /// </summary>
        public DateTime LastReviewUtc { get; set; } = DateTime.UtcNow;
    }
}
