namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A version that a person lets the work of one objective write (AG-8.11).
    /// </summary>
    public class ObjectiveVersionApproval
    {
        /// <summary>
        /// The objective.
        /// </summary>
        public string ObjectiveId { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The version its work may write.
        /// </summary>
        public string Version { get; set; } = "";

        /// <summary>
        /// The person who approved it.
        /// </summary>
        public string ApprovedByUserId { get; set; } = "";

        /// <summary>
        /// When.
        /// </summary>
        public DateTime ApprovedUtc { get; set; } = DateTime.UtcNow;
    }
}
