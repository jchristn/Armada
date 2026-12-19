namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// A scratch workspace (AG-6.8): a plain directory under the Admiral's data directory or under a Harbor's own root, in
    /// which a mission of workspace kind Scratch works. Its path is chosen by Armada and never taken from an agent.
    /// </summary>
    public class ScratchWorkspace
    {
        #region Public-Members

        /// <summary>
        /// Unique identifier (prefix: swk_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ScratchWorkspaceIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The person whose work created it, or null.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// What it serves.
        /// </summary>
        public ScratchWorkspaceKindEnum Kind { get; set; } = ScratchWorkspaceKindEnum.Mission;

        /// <summary>
        /// Where it stands.
        /// </summary>
        public ScratchWorkspaceStatusEnum Status { get; set; } = ScratchWorkspaceStatusEnum.Pending;

        /// <summary>
        /// The employee that owns it: the owner of a persistent workspace, else the employee of the mission that made it.
        /// Only the owner (and a person) may write to it; anyone else in the tenant reads it.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The mission that made it, or null for a persistent workspace.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The voyage of that mission, or null.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// The lineage of that mission. Retention starts when it closes.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The Harbor whose root holds it, or null for the Admiral's data directory.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// The directory on its host, or null until it is made. Never accepted from a request.
        /// </summary>
        public string? Path { get; set; } = null;

        /// <summary>
        /// Template directory it was seeded from, or null.
        /// </summary>
        public string? Template { get; set; } = null;

        /// <summary>
        /// Artifacts it was seeded with, as a JSON array of ids, or null.
        /// </summary>
        [JsonIgnore]
        public string? SeedArtifactIdsJson { get; set; } = null;

        /// <summary>
        /// Largest size in bytes. Writing past it fails the mission that writes, and it is reported by armada doctor.
        /// </summary>
        public long MaxBytes { get; set; } = 1024L * 1024L * 1024L;

        /// <summary>
        /// Size in bytes when it was last measured.
        /// </summary>
        public long BytesUsed { get; set; } = 0;

        /// <summary>
        /// When the size was last measured, or null.
        /// </summary>
        public DateTime? MeasuredUtc { get; set; } = null;

        /// <summary>
        /// Days it is kept after its lineage closes. A persistent workspace has no expiry and this is 0.
        /// </summary>
        public int RetentionDays { get; set; } = 7;

        /// <summary>
        /// When it may be cleaned, set when its lineage closes. Null while the lineage is open and for a persistent workspace.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// When it was cleaned, or null.
        /// </summary>
        public DateTime? CleanedUtc { get; set; } = null;

        /// <summary>
        /// Why it failed or was cleaned, or null.
        /// </summary>
        public string? Note { get; set; } = null;

        /// <summary>
        /// Creation timestamp in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last update timestamp in UTC.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
