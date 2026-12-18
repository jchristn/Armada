namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What the records say of one employee's health: its newest report, the escalations that wait for it and how the last
    /// wake of its standing orders ended.
    /// </summary>
    public class EmployeeSignals
    {
        /// <summary>
        /// Employee id.
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// Its newest report inside the window asked for, or null.
        /// </summary>
        public string? ReportId { get; set; } = null;

        /// <summary>
        /// The health that report gives.
        /// </summary>
        public ReportHealthEnum ReportHealth { get; set; } = ReportHealthEnum.Unknown;

        /// <summary>
        /// Escalations waiting in its inbox.
        /// </summary>
        public long Escalations { get; set; } = 0;

        /// <summary>
        /// How the last wake of its standing orders ended, or null.
        /// </summary>
        public WakeOutcomeEnum? LastWake { get; set; } = null;
    }
}
