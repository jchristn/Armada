namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Filters for listing handoff artifacts (newest first). Every filter is optional.
    /// </summary>
    public class HandoffArtifactQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Tenant, or null for every tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Mission, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Voyage, or null.
        /// </summary>
        public string? VoyageId { get; set; } = null;
        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public HandoffArtifactQuery() : base(100)
        {
        }
        #endregion
    }
}
