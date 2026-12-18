namespace Armada.Client.Socket
{
    using System;

    /// <summary>
    /// Payload of conversation.chunk and conversation.thinking: text appended to a running turn.
    /// </summary>
    public class ConversationDeltaEvent
    {
        #region Public-Members

        /// <summary>
        /// Conversation id.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Turn id.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// Appended text.
        /// </summary>
        public string? Delta { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationDeltaEvent()
        {
        }

        #endregion
    }
}
