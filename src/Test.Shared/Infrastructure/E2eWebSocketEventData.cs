namespace Test.Shared.Infrastructure
{
    /// <summary>
    /// Identifier fields of a /ws event payload (entity change events and conversation events).
    /// </summary>
    public class E2eWebSocketEventData
    {
        #region Public-Members

        /// <summary>
        /// Entity id (entity change events such as voyage.changed).
        /// </summary>
        public string? Id { get; set; } = null;

        /// <summary>
        /// Entity status (entity change events).
        /// </summary>
        public string? Status { get; set; } = null;

        /// <summary>
        /// Conversation id (ask.* events).
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Tracked work id (conversation.work).
        /// </summary>
        public string? TrackedWorkId { get; set; } = null;

        /// <summary>
        /// Proposal (proposal.changed).
        /// </summary>
        public E2eWebSocketEntityRef? Proposal { get; set; } = null;

        /// <summary>
        /// Thread (conversation.changed).
        /// </summary>
        public E2eWebSocketEntityRef? Thread { get; set; } = null;

        #endregion
    }
}
