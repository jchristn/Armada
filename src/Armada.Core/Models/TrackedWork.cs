namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// Work started from a conversation (a voyage, mission, fleet action run, job, or import batch) that the conversation
    /// monitors. Unique per (conversation, entity type, entity id). The work itself stays visible tenant-wide on the normal pages.
    /// </summary>
    public class TrackedWork
    {
        #region Public-Members

        /// <summary>
        /// Unique identifier (atw_ prefix).
        /// </summary>
        public string Id
        {
            get => _Id;
            set => _Id = String.IsNullOrEmpty(value) ? throw new ArgumentNullException(nameof(Id)) : value;
        }

        /// <summary>
        /// Tenant that owns the record.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// User that owns the record (the conversation owner).
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Conversation (ath_ prefix).
        /// </summary>
        public string ConversationId
        {
            get => _ThreadId;
            set => _ThreadId = value ?? String.Empty;
        }

        /// <summary>
        /// Type of the tracked entity.
        /// </summary>
        public TrackedEntityTypeEnum EntityType { get; set; } = TrackedEntityTypeEnum.Voyage;

        /// <summary>
        /// Identifier of the tracked entity.
        /// </summary>
        public string EntityId
        {
            get => _EntityId;
            set => _EntityId = value ?? String.Empty;
        }

        /// <summary>
        /// Display title of the tracked entity.
        /// </summary>
        public string Title
        {
            get => _Title;
            set => _Title = value ?? String.Empty;
        }

        /// <summary>
        /// Latest known entity status string (for example InProgress), or null.
        /// </summary>
        public string? Status { get; set; } = null;

        /// <summary>
        /// Coarse state; only Active items are watched.
        /// </summary>
        public TrackedWorkStateEnum State { get; set; } = TrackedWorkStateEnum.Active;

        /// <summary>
        /// Hash of the latest work snapshot, used to detect changes, or null.
        /// </summary>
        public string? SnapshotHash { get; set; } = null;

        /// <summary>
        /// UTC time the snapshot last changed, or null.
        /// </summary>
        public DateTime? LastChangeUtc { get; set; } = null;

        /// <summary>
        /// UTC time the work reached a terminal state, or null.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;

        /// <summary>
        /// UTC creation time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// UTC last update time.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Latest work snapshot (populated on conversation detail reads; not a column).
        /// </summary>
        public TrackedWorkSnapshot? Snapshot { get; set; } = null;

        /// <summary>
        /// The employee that started it, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The lineage it was started in, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// What was last seen of it, as stored. The next milestones are found by comparison with this.
        /// </summary>
        [JsonIgnore]
        public string? SnapshotJson { get; set; } = null;

        /// <summary>
        /// Milestones that were reached and are still to be posted, as stored.
        /// </summary>
        [JsonIgnore]
        public string? MilestonesJson { get; set; } = null;

        #endregion

        #region Private-Members

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.AskTrackedWorkIdPrefix, 24);
        private string _ThreadId = String.Empty;
        private string _EntityId = String.Empty;
        private string _Title = String.Empty;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public TrackedWork()
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The id of work that is followed for an employee and not for a conversation. There is one for each entity.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="entityType">Entity type.</param>
        /// <param name="entityId">Entity id.</param>
        /// <returns>The id.</returns>
        public static string IdFor(string employeeId, TrackedEntityTypeEnum entityType, string entityId)
        {
            return Constants.AskTrackedWorkIdPrefix + EmployeeDefinition.HashText(employeeId + "|" + entityType + "|" + entityId).Substring(0, 24);
        }

        #endregion
    }
}
