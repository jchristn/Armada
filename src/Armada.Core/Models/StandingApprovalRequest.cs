namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a person asks for when they turn a standing approval on.
    /// </summary>
    public class StandingApprovalRequest
    {
        /// <summary>
        /// Whose proposals it answers.
        /// </summary>
        public StandingApprovalScopeEnum Scope { get; set; } = StandingApprovalScopeEnum.Employee;

        /// <summary>
        /// The employee (emp_) for an Employee or Team scope; empty for Tenant.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The kinds of act it answers. At least one.
        /// </summary>
        [CollectionBound(3, Reason = "One entry for each HostCommandActKindEnum value")]
        public List<HostCommandActKindEnum> Acts { get; set; } = new List<HostCommandActKindEnum>();

        /// <summary>
        /// Why, or null. At most 500 characters.
        /// </summary>
        public string? Reason { get; set; } = null;
    }
}
