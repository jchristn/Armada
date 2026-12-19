namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The track record of an employee: its work per duty, captain, model and revision, the findings it raised, and how well it
    /// catches seeded defects.
    /// </summary>
    public class EmployeeTrackRecordReport
    {
        /// <summary>
        /// Employee.
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// Name of the employee.
        /// </summary>
        public string EmployeeName { get; set; } = String.Empty;

        /// <summary>
        /// Its work, the groups with the most attempts first.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The groups with the most attempts")]
        public List<EmployeeTrackRecord> Records { get; set; } = new List<EmployeeTrackRecord>();

        /// <summary>
        /// Its reviews of seeded changes, the groups measured last first. Empty when it has never been measured.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "The groups measured last")]
        public List<ReviewerDetection> Detection { get; set; } = new List<ReviewerDetection>();

        /// <summary>
        /// The findings it raised on real work, and how they were settled.
        /// </summary>
        public FindingTally Findings { get; set; } = new FindingTally();

        /// <summary>
        /// Reviewer precision: findings upheld over findings raised.
        /// </summary>
        public TrackRecordRate Precision { get; set; } = new TrackRecordRate();
    }
}
