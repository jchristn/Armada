namespace Test.Shared.Infrastructure
{
    using System;

    /// <summary>
    /// An owner-scoped Ask Armada event captured by <see cref="AskTestHarness"/>.
    /// </summary>
    public sealed class AskRecordedEvent
    {
        /// <summary>
        /// Tenant the event was addressed to.
        /// </summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>
        /// User the event was addressed to.
        /// </summary>
        public string UserId { get; set; } = String.Empty;

        /// <summary>
        /// Event type (conversation.message, conversation.changed, proposal.changed, conversation.work, ...).
        /// </summary>
        public string EventType { get; set; } = String.Empty;

        /// <summary>
        /// Payload.
        /// </summary>
        public object? Payload { get; set; } = null;
    }
}
