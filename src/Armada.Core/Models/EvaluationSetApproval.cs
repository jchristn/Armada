namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A person's approval of a battery pack as an evaluation set that may judge a retune.
    /// </summary>
    public class EvaluationSetApproval
    {
        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Battery pack id.
        /// </summary>
        public string PackId { get; set; } = "";

        /// <summary>
        /// Person who approved it.
        /// </summary>
        public string? ApprovedByUserId { get; set; } = null;

        /// <summary>
        /// Employee that wrote the pack, if one did. It is never evaluated on it.
        /// </summary>
        public string? AuthorEmployeeId { get; set; } = null;

        /// <summary>
        /// Why.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// When (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
