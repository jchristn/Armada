namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Filters of a report query in the database.
    /// </summary>
    public class ReportCriteria
    {
        /// <summary>
        /// Reports of this tenant, or null for any.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Reports of this kind, or null.
        /// </summary>
        public ReportKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Reports of this health, or null.
        /// </summary>
        public ReportHealthEnum? Health { get; set; } = null;

        /// <summary>
        /// Reports filed by one of these employees, or null for any.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "A filter built by the server")]
        public List<string>? EmployeeIds { get; set; } = null;

        /// <summary>
        /// When set, a report for the owner is listed only when its employee is one of these: the trees the caller owns.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "A filter built by the server")]
        public List<string>? OwnerAudienceEmployeeIds { get; set; } = null;

        /// <summary>
        /// Leave out reports filed before this instant, which are archived. Null for every report.
        /// </summary>
        public DateTime? NotBeforeUtc { get; set; } = null;
    }
}
