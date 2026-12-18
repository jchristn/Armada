namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Filters for listing CLI permission requests (newest first). Every filter is optional.
    /// </summary>
    public class CliPermissionRequestQuery : PagedQuery
    {
        #region Public-Members

        /// <summary>
        /// Tenant, or null for every tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Owner (conversation or mission owner), or null.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Status, or null.
        /// </summary>
        public CliPermissionRequestStatusEnum? Status { get; set; } = null;

        /// <summary>
        /// Mission, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Conversation, or null.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Captain, or null.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Vessel, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public CliPermissionRequestQuery()
        {
        }

        #endregion
    }
}
