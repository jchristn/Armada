namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A message from an employee or a person (AG-7.5). The attribution names the sender when it is an employee.
    /// </summary>
    public class AgentMessage : AttributedRecord
    {
        /// <summary>
        /// Message ID (emg_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.AgentMessageIdPrefix, 24);

        /// <summary>
        /// Tenant ID.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Thread ID (mth_ prefix).
        /// </summary>
        public string MessageThreadId { get; set; } = String.Empty;

        /// <summary>
        /// Place in the thread, from 1.
        /// </summary>
        public int Sequence { get; set; } = 0;

        /// <summary>
        /// The employee that sent it; null when a person did.
        /// </summary>
        public string? SenderEmployeeId { get; set; } = null;

        /// <summary>
        /// The person who sent it, or for whom the sending employee ran.
        /// </summary>
        public string? SenderUserId { get; set; } = null;

        /// <summary>
        /// Name of the sender. Filled in on reading.
        /// </summary>
        public string? SenderName { get; set; } = null;

        /// <summary>
        /// Subject of the thread. Filled in on reading.
        /// </summary>
        public string? Subject { get; set; } = null;

        /// <summary>
        /// The text.
        /// </summary>
        public string BodyText { get; set; } = String.Empty;

        /// <summary>
        /// Urgent wakes the recipient; Normal waits for its next turn.
        /// </summary>
        public InboxUrgencyEnum Urgency { get; set; } = InboxUrgencyEnum.Normal;

        /// <summary>
        /// Hops from the root of the lineage. A person's message is at 0.
        /// </summary>
        public int Hop { get; set; } = 0;

        /// <summary>
        /// Who it went to, and whether each has read it.
        /// </summary>
        [CollectionBound(AgentMessageService.MaxRecipients, Reason = "AgentMessageService refuses more")]
        public List<AgentMessageRecipient> Recipients { get; set; } = new List<AgentMessageRecipient>();

        /// <summary>
        /// When it was sent.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
