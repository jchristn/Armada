namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Query parameters for structured check-run APIs and storage.
    /// </summary>
    public class CheckRunQuery : PagedQuery
    {
        /// <summary>
        /// Tenant scope or filter.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// User scope or filter.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Workflow profile filter.
        /// </summary>
        public string? WorkflowProfileId { get; set; } = null;

        /// <summary>
        /// Vessel filter.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Mission filter.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Voyage filter.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Deployment filter.
        /// </summary>
        public string? DeploymentId { get; set; } = null;

        /// <summary>
        /// Type filter.
        /// </summary>
        public CheckRunTypeEnum? Type { get; set; } = null;

        /// <summary>
        /// Status filter.
        /// </summary>
        public CheckRunStatusEnum? Status { get; set; } = null;

        /// <summary>
        /// Source filter.
        /// </summary>
        public CheckRunSourceEnum? Source { get; set; } = null;

        /// <summary>
        /// Provider-name filter.
        /// </summary>
        public string? ProviderName { get; set; } = null;

        /// <summary>
        /// External provider identifier filter.
        /// </summary>
        public string? ExternalId { get; set; } = null;

        /// <summary>
        /// Environment-name filter.
        /// </summary>
        public string? EnvironmentName { get; set; } = null;

        /// <summary>
        /// Lower-bound timestamp filter.
        /// </summary>
        public DateTime? FromUtc { get; set; } = null;

        /// <summary>
        /// Upper-bound timestamp filter.
        /// </summary>
        public DateTime? ToUtc { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public CheckRunQuery() : base(25)
        {
        }
    }
}
