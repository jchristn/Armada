namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Filters and paging for listing model profiles.
    /// </summary>
    public class ModelProfileQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Only profiles of this tenant, or null for every tenant (global admins only).
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Only profiles of this runtime (case-insensitive), or null.
        /// </summary>
        public string? Runtime { get; set; } = null;

        /// <summary>
        /// Only profiles of this provider (case-insensitive), or null.
        /// </summary>
        public string? Provider { get; set; } = null;

        /// <summary>
        /// Only profiles whose model name contains this text (case-insensitive), or null.
        /// </summary>
        public string? ModelContains { get; set; } = null;
        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ModelProfileQuery() : base(100)
        {
        }
        #endregion
    }
}
