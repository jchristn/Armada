namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Query parameters for deployment environment APIs and persistence.
    /// </summary>
    public class DeploymentEnvironmentQuery : PagedQuery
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
        /// Vessel filter.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Environment kind filter.
        /// </summary>
        public EnvironmentKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Default-environment filter.
        /// </summary>
        public bool? IsDefault { get; set; } = null;

        /// <summary>
        /// Active-state filter.
        /// </summary>
        public bool? Active { get; set; } = null;

        /// <summary>
        /// Free-text name/description/source search.
        /// </summary>
        public string? Search { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public DeploymentEnvironmentQuery() : base(25)
        {
        }
    }
}
