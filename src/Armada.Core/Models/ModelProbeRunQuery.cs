namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Filters and paging for listing model probe runs.
    /// </summary>
    public class ModelProbeRunQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Only runs of this tenant, or null for every tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Only runs of this captain, or null.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Only runs that used this model endpoint, or null.
        /// </summary>
        public string? ModelEndpointId { get; set; } = null;

        /// <summary>
        /// Only runs with this status, or null.
        /// </summary>
        public ModelProbeRunStatusEnum? Status { get; set; } = null;

        /// <summary>
        /// Only runs created at or after this time, or null.
        /// </summary>
        public DateTime? FromUtc { get; set; } = null;
        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ModelProbeRunQuery() : base(100)
        {
        }
        #endregion
    }
}
