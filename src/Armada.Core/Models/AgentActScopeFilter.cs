namespace Armada.Core.Models
{
    using System.Collections.Generic;

    /// <summary>
    /// Which rows of the agent audit a caller may read. Every condition that is set must hold.
    /// </summary>
    public sealed class AgentActScopeFilter
    {
        /// <summary>Tenant the rows belong to, or null for all of them.</summary>
        public string? TenantId { get; set; } = null;

        /// <summary>Person the acts were done for, or null for anyone.</summary>
        public string? UserId { get; set; } = null;

        /// <summary>Employees that acted, or null for any. An empty list matches nothing.</summary>
        public IReadOnlyList<string>? EmployeeIds { get; set; } = null;
    }
}
