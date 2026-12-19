namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A limit that a person set over the server's: for a tenant, for the team of an employee, or for one lineage.
    /// </summary>
    public class GuardLimit
    {
        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// What it is set on.
        /// </summary>
        public GuardLimitScopeEnum Scope { get; set; } = GuardLimitScopeEnum.Tenant;

        /// <summary>
        /// The tenant, employee or lineage.
        /// </summary>
        public string ScopeId { get; set; } = "";

        /// <summary>
        /// Name of the setting, such as lineageWork.
        /// </summary>
        public string Setting { get; set; } = "";

        /// <summary>
        /// Whether the guard is on here.
        /// </summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// The limit, at least 1.
        /// </summary>
        public long Limit { get; set; } = 1;

        /// <summary>
        /// The person who set it, or null.
        /// </summary>
        public string? SetByUserId { get; set; } = null;

        /// <summary>
        /// When it was set (UTC).
        /// </summary>
        public DateTime SetUtc { get; set; } = DateTime.UtcNow;
    }
}
