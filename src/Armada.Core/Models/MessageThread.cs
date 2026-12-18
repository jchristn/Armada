namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A thread of messages between employees and people (AG-7.5).
    /// </summary>
    public class MessageThread
    {
        /// <summary>
        /// Thread ID (mth_ prefix).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.MessageThreadIdPrefix, 24);

        /// <summary>
        /// Tenant ID.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// What it is about.
        /// </summary>
        public string Subject { get; set; } = String.Empty;

        /// <summary>
        /// Whether it takes more messages.
        /// </summary>
        public MessageThreadStateEnum State { get; set; } = MessageThreadStateEnum.Open;

        /// <summary>
        /// Why it closed.
        /// </summary>
        public string? ClosedReason { get; set; } = null;

        /// <summary>
        /// Messages in it.
        /// </summary>
        public int MessageCount { get; set; } = 0;

        /// <summary>
        /// The employee that started it; null when a person did.
        /// </summary>
        public string? CreatedByEmployeeId { get; set; } = null;

        /// <summary>
        /// The person who started it, or for whom the starting employee ran.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// Lineage of its first message.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// When it was started.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When its last message was sent.
        /// </summary>
        public DateTime LastMessageUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
