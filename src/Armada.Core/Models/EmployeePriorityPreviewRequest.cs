namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Asks how many captains each captain priority of an employee matches now, and how many of them could take work.
    /// Names a stored employee, or sends an unsaved list to check while editing.
    /// </summary>
    public class EmployeePriorityPreviewRequest
    {
        /// <summary>
        /// Tenant whose captains are counted. Taken from the caller; only a global administrator may name another.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Employee id or name, or null for one that does not exist yet.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Duty the stage asks for. Null is the employee's first duty, or Build with no employee.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Unsaved matchers to count in place of the stored list, or null for the stored list.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<EmployeeCaptainPriority>? CaptainPriorities { get; set; } = null;

        /// <summary>
        /// Availability policy, or null for the stored one.
        /// </summary>
        public EmployeePriorityAvailabilityEnum? PriorityAvailability { get; set; } = null;

        /// <summary>
        /// Exhaustion policy, or null for the stored one.
        /// </summary>
        public EmployeePriorityExhaustionEnum? PriorityExhaustion { get; set; } = null;

        /// <summary>
        /// Vessel the work would run on.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Fallback tier the work would ask for.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;
    }
}
