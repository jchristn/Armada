namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What one review of a seeded change found (AG-7.15). One row for each battery task a verifying employee reviewed, kept after
    /// the battery run itself is gone.
    /// </summary>
    public class ReviewDetection
    {
        /// <summary>
        /// Review detection id (rdt_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ReviewDetectionIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// Employee that reviewed.
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// Duty it reviewed under.
        /// </summary>
        public DutyEnum Duty { get; set; } = DutyEnum.Judge;

        /// <summary>
        /// Captain that ran the review.
        /// </summary>
        public string CaptainId { get; set; } = String.Empty;

        /// <summary>
        /// Identity of the captain's model (see JudgeStrengthRule.ModelIdentity).
        /// </summary>
        public string ModelIdentity { get; set; } = String.Empty;

        /// <summary>
        /// Revision of the employee, when known.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// Battery run.
        /// </summary>
        public string RunId { get; set; } = String.Empty;

        /// <summary>
        /// Pack.
        /// </summary>
        public string PackId { get; set; } = String.Empty;

        /// <summary>
        /// Task in the pack.
        /// </summary>
        public string TaskId { get; set; } = String.Empty;

        /// <summary>
        /// Mission that reviewed, when one was created.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Whether a review came back. False when the mission failed, timed out or said nothing that can be graded.
        /// </summary>
        public bool Reviewed { get; set; } = false;

        /// <summary>
        /// Defects seeded in the change. 0 is a clean change.
        /// </summary>
        public int SeededCount { get; set; } = 0;

        /// <summary>
        /// Seeded defects the review reported.
        /// </summary>
        public int DetectedCount { get; set; } = 0;

        /// <summary>
        /// Findings that match no seeded defect.
        /// </summary>
        public int FalseFindingCount { get; set; } = 0;

        /// <summary>
        /// Whether a clean change was reported as defective: its verdict is not PASS, or, with no verdict, it has a finding. A remark beside a PASS is not a report.
        /// </summary>
        public bool CleanFlagged { get; set; } = false;

        /// <summary>
        /// When the review was graded.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
