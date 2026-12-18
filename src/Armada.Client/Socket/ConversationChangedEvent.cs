namespace Armada.Client.Socket
{
    using System;

    /// <summary>
    /// Payload of conversation.changed: a conversation changed.
    /// </summary>
    public class ConversationChangedEvent
    {
        #region Public-Members

        /// <summary>
        /// Conversation id.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// The conversation.
        /// </summary>
        public Armada.Core.Models.Conversation? Conversation { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationChangedEvent()
        {
        }

        #endregion
    }
}
