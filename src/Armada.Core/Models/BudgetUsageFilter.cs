namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Which token usage a budget counts.
    /// </summary>
    public class BudgetUsageFilter
    {
        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Usage of these employees, or null for everybody's.
        /// </summary>
        internal List<string>? EmployeeIds { get; set; } = null;

        /// <summary>
        /// Usage recorded under this executive as well, so that an employee who left the team still counts for the time before.
        /// Read together with <see cref="EmployeeIds"/>; null otherwise.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// Usage of the lineages under this root, or null.
        /// </summary>
        public string? RootLineageId { get; set; } = null;

        /// <summary>
        /// Usage under this runtime login, or null.
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// From here (UTC), or null for all of it.
        /// </summary>
        public DateTime? FromUtc { get; set; } = null;
    }
}
