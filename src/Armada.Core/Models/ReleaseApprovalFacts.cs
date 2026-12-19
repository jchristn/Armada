namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What the approval of a release says, for the rules that ask whether it covers a publish (AG-8.11, AG-8.16). The release approvals fill it.
    /// </summary>
    public class ReleaseApprovalFacts
    {
        /// <summary>
        /// The approval.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The vessel it approves a release of.
        /// </summary>
        public string VesselId { get; set; } = "";

        /// <summary>
        /// The version it approves.
        /// </summary>
        public string Version { get; set; } = "";

        /// <summary>
        /// The commit it is bound to, or null.
        /// </summary>
        public string? Commit { get; set; } = null;

        /// <summary>
        /// The lineage it is bound to, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The person who approved it. Null means that nobody did.
        /// </summary>
        public string? ApprovedByUserId { get; set; } = null;

        /// <summary>
        /// That person's name, or null.
        /// </summary>
        public string? ApprovedByName { get; set; } = null;

        /// <summary>
        /// When.
        /// </summary>
        public DateTime ApprovedUtc { get; set; } = DateTime.UtcNow;
    }
}
