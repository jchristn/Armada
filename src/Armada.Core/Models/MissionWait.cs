namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A mission whose run has ended and that waits (AG-7.8): for what, since when, and what became of its dock.
    /// </summary>
    public class MissionWait
    {
        /// <summary>
        /// Mission.
        /// </summary>
        public string MissionId { get; set; } = String.Empty;

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The waiting status.
        /// </summary>
        public MissionStatusEnum Status { get; set; } = MissionStatusEnum.WaitingForApproval;

        /// <summary>
        /// What it waits for: a proposal, a command request, an escalation or a finding.
        /// </summary>
        public string? ReferenceId { get; set; } = null;

        /// <summary>
        /// The captain that ran it.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// When it began to wait (UTC).
        /// </summary>
        public DateTime SinceUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When its dock was given back (UTC), or null while it is kept.
        /// </summary>
        public DateTime? DockReclaimedUtc { get; set; } = null;

        /// <summary>
        /// When its manager was told that it waits (UTC), or null.
        /// </summary>
        public DateTime? ManagerToldUtc { get; set; } = null;
    }
}
