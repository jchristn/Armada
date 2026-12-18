namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Which proposals to read.
    /// </summary>
    public sealed class ProposalQuery : PagedQuery
    {
        /// <summary>
        /// Order of creation. Newest first by default.
        /// </summary>
        public EnumerationOrderEnum Order { get; set; } = EnumerationOrderEnum.CreatedDescending;

        /// <summary>
        /// Tenant, or null for every tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Only proposals with this status, or null.
        /// </summary>
        public ProposalStatusEnum? Status { get; set; } = null;

        /// <summary>
        /// Only proposals about this mission, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Only proposals of employees that stand below this one, or null.
        /// </summary>
        public string? BelowEmployeeId { get; set; } = null;

        /// <summary>
        /// Only proposals to call this tool, or null.
        /// </summary>
        public string? ToolName { get; set; } = null;

        /// <summary>
        /// Only proposals of this employee, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Only proposals this person may be asked about: those of an executive the person owns or approves for, and those the
        /// person's own request raised. Null for every proposal.
        /// </summary>
        public string? ApproverUserId { get; set; } = null;

        /// <summary>
        /// Whether that person administers the tenant, and so is asked about every proposal of an employee.
        /// </summary>
        public bool ApproverIsAdmin { get; set; } = false;

        /// <summary>
        /// Tools whose proposals are left out, because the reader could not take the act.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<string> ExcludeTools { get; set; } = new List<string>();

        /// <summary>
        /// Ids to leave out.
        /// </summary>
        internal IReadOnlyCollection<string>? ExcludeIds { get; set; } = null;

        /// <summary>
        /// Leave out offers whose deadline had passed at this time, or null.
        /// </summary>
        public DateTime? OpenAtUtc { get; set; } = null;
    }
}
