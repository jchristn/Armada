namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One attachment of an artifact to a mission, a turn, a report, a finding or an A2A file part (AG-6.9).
    /// </summary>
    public class ArtifactAttachment
    {
        #region Public-Members

        /// <summary>
        /// The artifact (atf_).
        /// </summary>
        public string ArtifactId { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// What it is attached to.
        /// </summary>
        public ArtifactAttachmentKindEnum Kind { get; set; } = ArtifactAttachmentKindEnum.Mission;

        /// <summary>
        /// The id of what it is attached to.
        /// </summary>
        public string TargetId { get; set; } = "";

        /// <summary>
        /// When it was attached.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
