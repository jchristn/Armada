namespace Armada.Client.Socket
{
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Payload of question.asked and question.closed: an employee asked questions in a conversation, or they were answered,
    /// dismissed or superseded by a message.
    /// </summary>
    public class ConversationQuestionEvent
    {
        /// <summary>
        /// Question set id (cqs_ prefix).
        /// </summary>
        public string? QuestionSetId { get; set; } = null;

        /// <summary>
        /// Conversation id.
        /// </summary>
        public string? ConversationId { get; set; } = null;

        /// <summary>
        /// The Question message that shows the set.
        /// </summary>
        public string? MessageId { get; set; } = null;

        /// <summary>
        /// Its state, or null when absent.
        /// </summary>
        public ConversationQuestionStateEnum? State { get; set; } = null;

        /// <summary>
        /// The set, or null when absent.
        /// </summary>
        public ConversationQuestionSet? QuestionSet { get; set; } = null;
    }
}
