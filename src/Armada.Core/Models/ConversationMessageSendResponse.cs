namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Response of POST /api/v1/conversations/{id}/messages (202).
    /// </summary>
    public class ConversationMessageSendResponse
    {
        #region Public-Members

        /// <summary>
        /// Persisted user message (amg_ prefix).
        /// </summary>
        public string MessageId
        {
            get => _MessageId;
            set => _MessageId = value ?? String.Empty;
        }

        /// <summary>
        /// Identifier of the turn that was started for the message, or null when the message waits for the next turn
        /// (<see cref="QueuePosition"/>).
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// The message's place in the queue, counted from 1, when a turn was already under way. Null when a turn was started
        /// for it.
        /// </summary>
        public int? QueuePosition { get; set; } = null;

        #endregion

        #region Private-Members

        private string _MessageId = String.Empty;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ConversationMessageSendResponse()
        {
        }

        #endregion
    }
}
