namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// Query parameters for workflow-profile APIs and storage.
    /// </summary>
    public class WorkflowProfileQuery : PagedQuery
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
        /// Server-set visibility for a regular user: when set, only tenant-wide rows and rows owned by this user are
        /// returned, applied in the data source before counting. Never read from a request body.
        /// </summary>
        [JsonIgnore]
        public string? ViewerUserId { get; set; } = null;

        /// <summary>
        /// Scope filter.
        /// </summary>
        public WorkflowProfileScopeEnum? Scope { get; set; } = null;

        /// <summary>
        /// Fleet filter.
        /// </summary>
        public string? FleetId { get; set; } = null;

        /// <summary>
        /// Vessel filter.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Optional name search text.
        /// </summary>
        public string? Search { get; set; } = null;

        /// <summary>
        /// Active-state filter.
        /// </summary>
        public bool? Active { get; set; } = null;

        /// <summary>
        /// Created-after filter.
        /// </summary>
        public DateTime? FromUtc { get; set; } = null;

        /// <summary>
        /// Created-before filter.
        /// </summary>
        public DateTime? ToUtc { get; set; } = null;
    }
}
