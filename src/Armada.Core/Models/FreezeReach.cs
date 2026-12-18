namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// What a freeze holds, worked out once so that many pieces of work can be compared with it.
    /// </summary>
    public class FreezeReach
    {
        /// <summary>
        /// Kind of scope.
        /// </summary>
        public FreezeScopeEnum Scope { get; set; } = FreezeScopeEnum.Tenant;

        /// <summary>
        /// Tenant, or null for the server.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Employees it holds, for an employee or a subtree.
        /// </summary>
        public HashSet<string> EmployeeIds { get; set; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Lineages it holds: everything under the root for a lineage, and the lineages of the executives in a subtree.
        /// </summary>
        public HashSet<string> LineageIds { get; set; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Whether it holds a piece of work.
        /// </summary>
        /// <param name="tenantId">Tenant of the work.</param>
        /// <param name="employeeId">Employee that does it, or null.</param>
        /// <param name="lineageId">Lineage it belongs to, or null.</param>
        /// <returns>True when it does.</returns>
        public bool Holds(string? tenantId, string? employeeId, string? lineageId)
        {
            if (Scope == FreezeScopeEnum.Server) return true;
            if (!String.Equals(tenantId, TenantId, StringComparison.Ordinal)) return false;
            if (Scope == FreezeScopeEnum.Tenant) return true;
            return (employeeId != null && EmployeeIds.Contains(employeeId)) || (lineageId != null && LineageIds.Contains(lineageId));
        }
    }
}
