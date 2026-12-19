namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// A message that was sent.
    /// </summary>
    public class AgentMessageChange
    {
        /// <summary>
        /// Message ID.
        /// </summary>
        public string Id { get; set; } = String.Empty;

        /// <summary>
        /// Tenant ID.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Thread ID.
        /// </summary>
        public string MessageThreadId { get; set; } = String.Empty;

        /// <summary>
        /// The employee that sent it, or null.
        /// </summary>
        public string? SenderEmployeeId { get; set; } = null;

        /// <summary>
        /// Lineage.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Urgency.
        /// </summary>
        public InboxUrgencyEnum Urgency { get; set; } = InboxUrgencyEnum.Normal;

        /// <summary>
        /// WebSocket event type.
        /// </summary>
        public const string EventType = "message.sent";
    }
}
