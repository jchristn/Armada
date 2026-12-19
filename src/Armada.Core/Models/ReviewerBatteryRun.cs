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
        /// Battery run that was queued, or null.
        /// </summary>
        public string? RunId { get; set; } = null;

        /// <summary>
        /// Why nothing was started, or null.
        /// </summary>
        public string? SkippedReason { get; set; } = null;
    }
}
