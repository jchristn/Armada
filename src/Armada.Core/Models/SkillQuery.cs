namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;

    /// <summary>
    /// Query parameters for skill APIs and storage.
    /// </summary>
    public class SkillQuery : PagedQuery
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
        /// When true, only tenant-wide skills plus the user-specific skills owned by <see cref="ViewerUserId"/> are
        /// returned (the visibility rule for a caller who is neither a global nor a tenant admin), applied in the data source
        /// before counting. Server-set; never read from a request body.
        /// </summary>
        [JsonIgnore]
        public bool RestrictToViewer { get; set; } = false;

        /// <summary>
        /// Viewer whose user-specific skills are included when <see cref="RestrictToViewer"/> is true.
        /// </summary>
        [JsonIgnore]
        public string? ViewerUserId { get; set; } = null;

        /// <summary>
        /// Category filter.
        /// </summary>
        public string? Category { get; set; } = null;

        /// <summary>
        /// Optional name/description search text.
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
