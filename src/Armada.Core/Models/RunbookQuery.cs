namespace Armada.Core.Models
{
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Runbook enumeration filters.
    /// </summary>
    public class RunbookQuery : PagedQuery
    {
        /// <summary>
        /// Tenant filter; the service sets it from the caller's scope (a global admin may set it).
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// When set, only tenant-wide runbooks and this user's own user-specific runbooks; the service sets it for a
        /// caller who is not an admin.
        /// </summary>
        public string? VisibleToUserId { get; set; } = null;

        /// <summary>
        /// Optional workflow-profile filter.
        /// </summary>
        public string? WorkflowProfileId { get; set; } = null;

        /// <summary>
        /// Optional environment filter.
        /// </summary>
        public string? EnvironmentId { get; set; } = null;

        /// <summary>
        /// Optional suggested default check type filter.
        /// </summary>
        public CheckRunTypeEnum? DefaultCheckType { get; set; } = null;

        /// <summary>
        /// Optional active-state filter.
        /// </summary>
        public bool? Active { get; set; } = null;

        /// <summary>
        /// Optional search filter.
        /// </summary>
        public string? Search { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public RunbookQuery() : base(50)
        {
        }
    }
}
