namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The exportable record of one release: who approved the version, which employees built, verified and published it, under which grant, on which host, with which hashes, to which addresses, and what was posted for it (AG-8.21). It holds names and hashes and never a secret value.
    /// </summary>
    public class ReleaseAudit
    {
        /// <summary>
        /// The release.
        /// </summary>
        public string ReleaseId { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The vessel.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Its name.
        /// </summary>
        public string? VesselName { get; set; } = null;

        /// <summary>
        /// Title of the release.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Version.
        /// </summary>
        public string? Version { get; set; } = null;

        /// <summary>
        /// Tag.
        /// </summary>
        public string? TagName { get; set; } = null;

        /// <summary>
        /// Where the release stands.
        /// </summary>
        public ReleaseStatusEnum Status { get; set; } = ReleaseStatusEnum.Draft;

        /// <summary>
        /// When it was published, or null.
        /// </summary>
        public DateTime? PublishedUtc { get; set; } = null;

        /// <summary>
        /// What was built.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxLinkedIds, Reason = "A release lists no more")]
        public List<ReleaseArtifact> Artifacts { get; set; } = new List<ReleaseArtifact>();

        /// <summary>
        /// What was done, in order.
        /// </summary>
        [CollectionBound(PropagationLimits.MaxAuditActs, Reason = "ReleaseAuditService keeps the first MaxAuditActs and sets Truncated")]
        public List<ReleaseAuditAct> Acts { get; set; } = new List<ReleaseAuditAct>();

        /// <summary>
        /// What the record cannot say, one sentence each. An approval that was never given is named here.
        /// </summary>
        [CollectionBound(16, Reason = "One line for each kind of act")]
        public List<string> Missing { get; set; } = new List<string>();

        /// <summary>
        /// Whether there were more acts than the record keeps.
        /// </summary>
        public bool Truncated { get; set; } = false;

        /// <summary>
        /// When it was put together.
        /// </summary>
        public DateTime GeneratedUtc { get; set; } = DateTime.UtcNow;
    }
}
