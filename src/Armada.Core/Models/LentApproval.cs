namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A kind of approval that the owner of a harness token lent it.
    /// </summary>
    public class LentApproval
    {
        /// <summary>
        /// Kind of approval.
        /// </summary>
        public LendableApprovalEnum Kind { get; set; } = LendableApprovalEnum.Proposal;

        /// <summary>
        /// Vessel it is narrowed to (vsl_), or null for any.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// When it ends (UTC), or null.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// Person who lent it. Read only.
        /// </summary>
        public string? LentByUserId { get; set; } = null;

        /// <summary>
        /// When it was lent (UTC). Read only.
        /// </summary>
        public DateTime? LentUtc { get; set; } = null;

        /// <summary>
        /// When the token last used it (UTC), or null. Read only.
        /// </summary>
        public DateTime? LastUsedUtc { get; set; } = null;
    }
}
