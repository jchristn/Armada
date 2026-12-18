namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A stored output that is not a commit (AG-6.9): a report, a data file, a build output. Its bytes live on the storage
    /// backend the black box uses, and every write was scanned by the redactor before it was kept. The attribution
    /// (employee, lineage and the rest, AG-2.26) says who produced it; the per-lineage size limit counts every artifact of
    /// its lineage.
    /// </summary>
    public class Artifact : AttributedRecord
    {
        #region Public-Members

        /// <summary>
        /// Event raised when an artifact is stored.
        /// </summary>
        public const string CreatedEventType = "artifact.created";

        /// <summary>
        /// Longest name.
        /// </summary>
        public const int MaxNameLength = 255;

        /// <summary>
        /// Unique identifier (prefix: atf_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ArtifactIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The person who stored it or whose work stored it, or null.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// File name, without a directory: letters, digits, space, dot, dash and underscore.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Media type, for example text/markdown.
        /// </summary>
        public string MediaType { get; set; } = "application/octet-stream";

        /// <summary>
        /// Size in bytes.
        /// </summary>
        public long SizeBytes { get; set; } = 0;

        /// <summary>
        /// SHA-256 of the bytes, lower-case hex.
        /// </summary>
        public string Sha256 { get; set; } = "";

        /// <summary>
        /// What produced it.
        /// </summary>
        public ArtifactOriginEnum Origin { get; set; } = ArtifactOriginEnum.Person;

        /// <summary>
        /// The run that produced it: a mission (msn_) or a turn, or null.
        /// </summary>
        public string? RunId { get; set; } = null;

        /// <summary>
        /// The mission that produced it, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The run token that stored it (rtk_), or null (AG-2.25 attribution).
        /// </summary>
        public string? RunTokenId { get; set; } = null;

        /// <summary>
        /// Where the bytes are: Database or the black box storage target named here.
        /// </summary>
        public BlackBoxStorageTargetEnum StorageTarget { get; set; } = BlackBoxStorageTargetEnum.Database;

        /// <summary>
        /// Key of the bytes on an external target, or null on the database.
        /// </summary>
        [JsonIgnore]
        public string? StorageKey { get; set; } = null;

        /// <summary>
        /// Days it is kept, or null for the server's retention.
        /// </summary>
        public int? RetentionDays { get; set; } = null;

        /// <summary>
        /// When it may be deleted, or null.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// Whether anyone but a person wrote it. Such an artifact reaches an agent wrapped as untrusted content (AG-6.11).
        /// </summary>
        public bool WrittenByAgent { get; set; } = false;

        /// <summary>
        /// What it is attached to. Filled on a read, not on a list.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<ArtifactAttachment>? Attachments { get; set; } = null;

        /// <summary>
        /// Creation timestamp in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
