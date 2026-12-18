namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A finding that two employees disagree about, handed over for a decision.
    /// </summary>
    public class DisputeOpening
    {
        /// <summary>
        /// Finding (fnd_ prefix). The dispute has the same id.
        /// </summary>
        public string FindingId { get; set; } = String.Empty;

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Lineage, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The mission whose work the finding is about, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// Voyage, or null.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// The person the work runs for, or null.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// What the finding is about, in one line.
        /// </summary>
        public string Subject { get; set; } = String.Empty;

        /// <summary>
        /// Whether the finding blocks the work.
        /// </summary>
        public bool Blocking { get; set; } = true;

        /// <summary>
        /// The employee that raised the finding, and why it stands.
        /// </summary>
        public DisputePosition Author { get; set; } = new DisputePosition();

        /// <summary>
        /// The employee it was addressed to, and why it does not.
        /// </summary>
        public DisputePosition Addressee { get; set; } = new DisputePosition();

        /// <summary>
        /// What makes it the same finding if it is raised again (the findings service decides), or null.
        /// </summary>
        public string? FindingKey { get; set; } = null;
    }
}
