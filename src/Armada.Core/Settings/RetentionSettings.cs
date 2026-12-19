namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// Retention for data that otherwise grows without bound: conversations, finished background jobs, finished
    /// vessel import batches, and decided CLI tool permission requests. Pruning runs in the Admiral's health-check loop on its slow cadence (every
    /// 100 health-check cycles). All values apply live. For every setting, 0 means never; values are clamped to
    /// 0..3650 days. Fleet action runs are governed by <see cref="FleetActionSettings.RunRetentionDays"/> and
    /// request history by <see cref="ArmadaSettings.RequestHistoryRetentionDays"/>.
    /// </summary>
    public class RetentionSettings
    {
        #region Public-Members

        /// <summary>
        /// Archive conversations with no activity (last message, or creation when empty) for this many days. Pinned
        /// threads are never archived. Archived threads stay readable and searchable. Default 90; 0 never archives;
        /// maximum 3650.
        /// </summary>
        public int ConversationArchiveAfterDays
        {
            get => _ConversationArchiveAfterDays;
            set => _ConversationArchiveAfterDays = Clamp(value);
        }

        /// <summary>
        /// Permanently delete conversations (with their messages, tool calls, proposals, and tracked work) that have had
        /// no activity for this many days, archived or not. Pinned threads are never deleted. Default 0 (never);
        /// maximum 3650.
        /// </summary>
        public int ConversationDeleteAfterDays
        {
            get => _ConversationDeleteAfterDays;
            set => _ConversationDeleteAfterDays = Clamp(value);
        }

        /// <summary>
        /// Delete finished background jobs (Succeeded, Failed, Cancelled) that completed more than this many days
        /// ago. The newest finished job of each kind and name per tenant is always kept, because schedules (for
        /// example the vessel health interval) measure elapsed time from it. Default 30; 0 never deletes; maximum 3650.
        /// </summary>
        public int JobRetentionDays
        {
            get => _JobRetentionDays;
            set => _JobRetentionDays = Clamp(value);
        }

        /// <summary>
        /// Delete finished vessel import batches (Completed, CompletedWithFailures, Failed), with their candidate
        /// items and fleet recommendations, last updated more than this many days ago. Imported vessels are not
        /// affected. Default 90; 0 never deletes; maximum 3650.
        /// </summary>
        public int ImportBatchRetentionDays
        {
            get => _ImportBatchRetentionDays;
            set => _ImportBatchRetentionDays = Clamp(value);
        }

        /// <summary>
        /// Delete CLI tool permission requests that were decided (Allowed, Denied), expired, or cancelled more than this
        /// many days ago. Pending requests are never deleted here (the Admiral expires them first). A request's remembered
        /// rule is not affected. Default 90; 0 never deletes; maximum 3650.
        /// </summary>
        public int CliPermissionRequestRetentionDays
        {
            get => _CliPermissionRequestRetentionDays;
            set => _CliPermissionRequestRetentionDays = Clamp(value);
        }

        /// <summary>
        /// Delete rows of the agent audit older than this many days. Export them first to keep them longer. Default 90;
        /// 1 to 3650.
        /// </summary>
        public int AgentAuditRetentionDays
        {
            get => _AgentAuditRetentionDays;
            set => _AgentAuditRetentionDays = Math.Max(1, Clamp(value));
        }


        /// <summary>
        /// Days a disposed item of an employee's inbox is kept after it was done. 0 keeps them. Default 90.
        /// </summary>
        public int InboxItemRetentionDays
        {
            get => _InboxItemRetentionDays;
            set => _InboxItemRetentionDays = Clamp(value);
        }

        /// <summary>
        /// Days an ended wake is kept. The five latest of each standing order are always kept, because the next wake reads
        /// them. 0 keeps them all. Default 90.
        /// </summary>
        public int WakeRetentionDays
        {
            get => _WakeRetentionDays;
            set => _WakeRetentionDays = Clamp(value);
        }

        /// <summary>
        /// Days a fire of a trigger is kept in its log. 0 keeps them. Default 90.
        /// </summary>
        public int TriggerFireRetentionDays
        {
            get => _TriggerFireRetentionDays;
            set => _TriggerFireRetentionDays = Clamp(value);
        }

        /// <summary>
        /// Days a delivery to a notification endpoint is kept in its log. 0 keeps them. Default 90.
        /// </summary>
        public int NotificationDeliveryRetentionDays
        {
            get => _NotificationDeliveryRetentionDays;
            set => _NotificationDeliveryRetentionDays = Clamp(value);
        }

        /// <summary>
        /// Days after which a report or brief is archived: kept and readable, and out of the lists that show recent ones.
        /// 0 never archives. Default 90.
        /// </summary>
        public int ReportArchiveAfterDays
        {
            get => _ReportArchiveAfterDays;
            set => _ReportArchiveAfterDays = Clamp(value);
        }

        /// <summary>
        /// Days after which an archived report or brief is deleted. 0 keeps them, which is the default, because a person may
        /// want the record.
        /// </summary>
        public int ReportDeleteAfterDays
        {
            get => _ReportDeleteAfterDays;
            set => _ReportDeleteAfterDays = Clamp(value);
        }

        #endregion

        #region Private-Members

        private int _ConversationArchiveAfterDays = 90;
        private int _ConversationDeleteAfterDays = 0;
        private int _JobRetentionDays = 30;
        private int _ImportBatchRetentionDays = 90;
        private int _CliPermissionRequestRetentionDays = 90;
        private int _AgentAuditRetentionDays = 90;
        private int _InboxItemRetentionDays = 90;
        private int _WakeRetentionDays = 90;
        private int _TriggerFireRetentionDays = 90;
        private int _NotificationDeliveryRetentionDays = 90;
        private int _ReportArchiveAfterDays = 90;
        private int _ReportDeleteAfterDays = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with defaults.
        /// </summary>
        public RetentionSettings()
        {
        }

        #endregion

        #region Private-Methods

        private static int Clamp(int value)
        {
            return value < 0 ? 0 : (value > 3650 ? 3650 : value);
        }

        #endregion
    }
}
