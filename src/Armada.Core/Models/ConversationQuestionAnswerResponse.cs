namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// What an answer to the questions of a conversation did.
    /// </summary>
    public class ConversationQuestionAnswerResponse
    {
        /// <summary>
        /// The answered set.
        /// </summary>
        public ConversationQuestionSet QuestionSet { get; set; } = new ConversationQuestionSet();

        /// <summary>
        /// The person's message that holds the answer as text (amg_ prefix).
        /// </summary>
        public string MessageId { get; set; } = String.Empty;

        /// <summary>
        /// The turn that was started for it, or null when it waits for the turn under way.
        /// </summary>
        public string? TurnId { get; set; } = null;

        /// <summary>
        /// Its place in the queue from 1 while a turn is under way, or null.
        /// </summary>
        public int? QueuePosition { get; set; } = null;
    }
}
