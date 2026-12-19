namespace Armada.Core.Services
{
    /// <summary>
    /// Counts from one <see cref="RetentionService.PruneAsync"/> pass.
    /// </summary>
    public class RetentionResult
    {
        /// <summary>
        /// Conversations archived for inactivity.
        /// </summary>
        public int ConversationsArchived { get; set; } = 0;

        /// <summary>
        /// Conversations deleted for inactivity (with their messages and related rows).
        /// </summary>
        public int ConversationsDeleted { get; set; } = 0;

        /// <summary>
        /// Finished background jobs deleted.
        /// </summary>
        public int JobsDeleted { get; set; } = 0;

        /// <summary>
        /// Finished vessel import batches deleted (with their items and recommendations).
        /// </summary>
        public int ImportBatchesDeleted { get; set; } = 0;

        /// <summary>
        /// Decided, expired, or cancelled CLI tool permission requests deleted.
        /// </summary>
        public int CliPermissionRequestsDeleted { get; set; } = 0;

        /// <summary>
        /// Harbor metrics rows (job records, link samples, link events) deleted.
        /// </summary>
        public int HarborMetricsDeleted { get; set; } = 0;

        /// <summary>
        /// Raw usage observations deleted with their captain links.
        /// </summary>
        public int UsageSnapshotsDeleted { get; set; }

        /// <summary>
        /// Rows of the agent audit deleted.
        /// </summary>
        public int AgentActsDeleted { get; set; } = 0;

        /// <summary>Inbox items deleted.</summary>
        public int InboxItemsDeleted { get; set; } = 0;

        /// <summary>Wakes deleted.</summary>
        public int WakesDeleted { get; set; } = 0;

        /// <summary>Rows the rules of later items archived or deleted.</summary>
        public int OtherDeleted { get; set; } = 0;

        /// <summary>Total affected records.</summary>
        public int Total
        {
            get { return ConversationsArchived + ConversationsDeleted + JobsDeleted + ImportBatchesDeleted + CliPermissionRequestsDeleted + HarborMetricsDeleted + UsageSnapshotsDeleted + AgentActsDeleted + InboxItemsDeleted + WakesDeleted + OtherDeleted; }
        }
    }
}
