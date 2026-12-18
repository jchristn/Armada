namespace Armada.Client.Socket
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Payload of employee.inbox.changed: the messages of a conversation that wait for the next answer.
    /// </summary>
    public class EmployeeInboxEvent
    {
        #region Public-Members

        /// <summary>
        /// Executive the messages wait for.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Conversation id.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// Ids of the messages that wait, oldest first.
        /// </summary>
        public List<string> QueuedMessageIds { get; set; } = new List<string>();

        /// <summary>
        /// Why the turn cannot start yet, or null.
        /// </summary>
        public string? WaitReason { get; set; } = null;

        /// <summary>
        /// The wait in one sentence, or null.
        /// </summary>
        public string? WaitDetail { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public EmployeeInboxEvent()
        {
        }

        #endregion
    }
}
