namespace Armada.Core.Models
{
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Incident enumeration filters.
    /// </summary>
    public class IncidentQuery : PagedQuery
    {
        /// <summary>
        /// Optional tenant filter.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Optional user filter.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Optional vessel filter.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Optional environment filter.
        /// </summary>
        public string? EnvironmentId { get; set; } = null;

        /// <summary>
        /// Optional deployment filter.
        /// </summary>
        public string? DeploymentId { get; set; } = null;

        /// <summary>
        /// Optional release filter.
        /// </summary>
        public string? ReleaseId { get; set; } = null;

        /// <summary>
        /// Optional mission filter.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Optional voyage filter.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Optional status filter.
        /// </summary>
        public IncidentStatusEnum? Status { get; set; } = null;

        /// <summary>
        /// Optional severity filter.
        /// </summary>
        public IncidentSeverityEnum? Severity { get; set; } = null;

        /// <summary>
        /// When true, only incidents with a FailureKind (opened by autonomous mission recovery); when false, only
        /// incidents without one; null for both.
        /// </summary>
        public bool? HasFailureKind { get; set; } = null;

        /// <summary>
        /// Optional free-text filter.
        /// </summary>
        public string? Search { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public IncidentQuery() : base(50)
        {
        }
    }
}
