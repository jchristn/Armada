namespace Armada.Client.Models
{
    using System;

    /// <summary>
    /// Result of sending a conversation message (the turn runs in the background).
    /// </summary>
    public class ConversationSendMessageResult
    {
        #region Public-Members

        /// <summary>
        /// Persisted user message id.
        /// </summary>
        public string MessageId { get; set; } = "";

        /// <summary>
        /// Turn that was started for the message, or null when the message waits for the next turn.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// Place in the queue, counted from 1, when a turn was already under way; else null.
        /// </summary>
        public int? QueuePosition { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationSendMessageResult()
        {
        }

        #endregion
    }
}
