namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One item in the inbox of an employee: something a later run of that employee reads.
    /// </summary>
    public class EmployeeInboxItem
    {
        #region Public-Members

        /// <summary>
        /// Unique identifier.
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.EmployeeInboxItemIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// The employee whose inbox it is in, or null in a tenant without an executive.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// What it is.
        /// </summary>
        public InboxItemKindEnum Kind { get; set; } = InboxItemKindEnum.Message;

        /// <summary>
        /// Where it is.
        /// </summary>
        public InboxItemStateEnum State { get; set; } = InboxItemStateEnum.Pending;

        /// <summary>
        /// How it was disposed of, or null while it is open.
        /// </summary>
        public InboxItemOutcomeEnum? Outcome { get; set; } = null;

        /// <summary>
        /// The conversation it belongs to, or null.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// The message it stands for, or null.
        /// </summary>
        public string? MessageId { get; set; } = null;

        /// <summary>
        /// The person who sent it, or null.
        /// </summary>
        public string? SenderUserId { get; set; } = null;

        /// <summary>
        /// The employee that sent it, or null.
        /// </summary>
        public string? SenderEmployeeId { get; set; } = null;

        /// <summary>
        /// The lineage it belongs to, or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The tracked work a completion notice is about, or null.
        /// </summary>
        public string? TrackedWorkId { get; set; } = null;

        /// <summary>
        /// How soon it should be read. Urgent items are read first.
        /// </summary>
        public InboxUrgencyEnum Urgency { get; set; } = InboxUrgencyEnum.Normal;

        /// <summary>
        /// When it goes stale, UTC, or null when it does not. Only the kinds that can go stale take one.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// When a run that failed holding it may be handed it again, UTC, or null when it is free now.
        /// </summary>
        public DateTime? RedeliverUtc { get; set; } = null;

        /// <summary>
        /// The record it is about (a task, a finding, an escalation, a consult), or null.
        /// </summary>
        public string? SubjectId { get; set; } = null;

        /// <summary>
        /// The employee it was delivered to three times without a disposition before it came here, or null.
        /// </summary>
        public string? ForwardedFromEmployeeId { get; set; } = null;

        /// <summary>
        /// Text for the employee, or null when the message holds it.
        /// </summary>
        public string? Body { get; set; } = null;

        /// <summary>
        /// Whether the sender wants to see the employee think.
        /// </summary>
        public bool ShowThinking { get; set; } = false;

        /// <summary>
        /// The last message of the conversation when the item was filed, or null.
        /// </summary>
        public int? AfterSequence { get; set; } = null;

        /// <summary>
        /// Names the event the item stands for, so that it is filed once, or null.
        /// </summary>
        public string? DedupeKey { get; set; } = null;

        /// <summary>
        /// How many runs it was handed to.
        /// </summary>
        public int DeliveryCount { get; set; } = 0;

        /// <summary>
        /// The turn that will read it or has read it, or null.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// Creation time, UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When a run last got it, UTC, or null.
        /// </summary>
        public DateTime? DeliveredUtc { get; set; } = null;

        /// <summary>
        /// When it was disposed of, UTC, or null.
        /// </summary>
        public DateTime? DoneUtc { get; set; } = null;

        /// <summary>
        /// Last update time, UTC.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public EmployeeInboxItem()
        {
        }

        #endregion
    }
}
