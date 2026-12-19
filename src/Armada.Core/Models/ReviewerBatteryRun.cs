namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One verifying employee on one captain in a reviewer battery.
    /// </summary>
    public class ReviewerBatteryRun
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
        /// Captain, or null when the employee uses none that can be named.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Name of the captain.
        /// </summary>
        public string? CaptainName { get; set; } = null;

        /// <summary>
        /// Roughly the tokens the run will use, input and output, from what earlier reviews of seeded changes used on this captain and
        /// model. Null when there is none to go by.
        /// </summary>
        public long? EstimatedTokens { get; set; } = null;

        /// <summary>
        /// Earlier reviews the estimate comes from.
        /// </summary>
        public long EstimatedFromReviews { get; set; } = 0;

        /// <summary>
        /// Battery run that was queued, or null.
        /// </summary>
        public string? RunId { get; set; } = null;

        /// <summary>
        /// Why nothing was started, or null.
        /// </summary>
        public string? SkippedReason { get; set; } = null;
    }
}
