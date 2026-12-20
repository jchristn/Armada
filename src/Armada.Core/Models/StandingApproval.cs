namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A person's standing approval of the proposals for commands on hosts (O-26) that employees raise: while it is on, such a
    /// proposal of an employee it reaches is approved at once in the person's name, and the record says so. Off until a tenant
    /// admin turns it on, signed in and elevated; revoked by anybody who may manage it.
    /// </summary>
    public class StandingApproval
    {
        /// <summary>
        /// Identifier (sap_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.StandingApprovalIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Whose proposals it answers.
        /// </summary>
        public StandingApprovalScopeEnum Scope { get; set; } = StandingApprovalScopeEnum.Employee;

        /// <summary>
        /// The employee (emp_) of an Employee or Team scope, or null for the tenant.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The kinds of act it answers. At least one.
        /// </summary>
        [CollectionBound(3, Reason = "One entry for each HostCommandActKindEnum value")]
        public List<HostCommandActKindEnum> Acts { get; set; } = new List<HostCommandActKindEnum>();

        /// <summary>
        /// Why it was turned on, or null.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The person who turned it on. Read only.
        /// </summary>
        public string? GrantedByUserId { get; set; } = null;

        /// <summary>
        /// Whether that person was a server administrator when they turned it on. Read only. On the Admiral's own host of more
        /// than one tenant it answers nothing unless the person still is one.
        /// </summary>
        public bool GrantedByServerAdmin { get; set; } = false;

        /// <summary>
        /// When it was turned on (UTC). Read only.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it was revoked (UTC), or null while it is on. Read only.
        /// </summary>
        public DateTime? RevokedUtc { get; set; } = null;

        /// <summary>
        /// Who revoked it, or null. Read only.
        /// </summary>
        public string? RevokedByUserId { get; set; } = null;

        /// <summary>
        /// When it last approved a proposal (UTC), or null. Read only.
        /// </summary>
        public DateTime? LastUsedUtc { get; set; } = null;

        /// <summary>
        /// How many proposals it approved. Read only.
        /// </summary>
        public int UseCount { get; set; } = 0;

        /// <summary>
        /// Whether it is on.
        /// </summary>
        public bool Active
        {
            get { return !RevokedUtc.HasValue; }
        }
    }
}
