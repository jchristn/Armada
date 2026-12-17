namespace Armada.Core.Models
{
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Runbook execution enumeration filters.
    /// </summary>
    public class RunbookExecutionQuery : PagedQuery
    {
        /// <summary>
        /// Tenant filter; the service sets it from the caller's scope.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// User filter; the service sets it from the caller's scope.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Optional runbook filter.
        /// </summary>
        public string? RunbookId { get; set; } = null;

        /// <summary>
        /// Optional deployment filter.
        /// </summary>
        public string? DeploymentId { get; set; } = null;

        /// <summary>
        /// Optional incident filter.
        /// </summary>
        public string? IncidentId { get; set; } = null;

        /// <summary>
        /// Optional status filter.
        /// </summary>
        public RunbookExecutionStatusEnum? Status { get; set; } = null;

        /// <summary>
        /// Optional search filter.
        /// </summary>
        public string? Search { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public RunbookExecutionQuery() : base(50)
        {
        }
    }
}
