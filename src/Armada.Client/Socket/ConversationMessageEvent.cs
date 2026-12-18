namespace Armada.Client.Socket
{
    using System;

    /// <summary>
    /// Payload of conversation.message: a persisted message.
    /// </summary>
    public class ConversationMessageEvent
    {
        #region Public-Members

        /// <summary>
        /// Conversation id.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// The message.
        /// </summary>
        public Armada.Core.Models.ConversationMessage? Message { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationMessageEvent()
        {
        }

        #endregion
    }
}
