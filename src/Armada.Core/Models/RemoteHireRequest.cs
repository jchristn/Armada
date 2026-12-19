namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Accept an announced remote employee into a tree (AG-4.14).
    /// </summary>
    public class RemoteHireRequest
    {
        /// <summary>
        /// Its manager, or null for an employee the person owns.
        /// </summary>
        public string? ParentEmployeeId { get; set; } = null;

        /// <summary>
        /// The duties it takes. Null keeps what it announced.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<DutyEnum>? Duties { get; set; } = null;

        /// <summary>
        /// Why, for the audit.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
