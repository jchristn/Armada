namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What ask_user returns: the questions are asked, and nothing waits for the answer.
    /// </summary>
    public class AskUserResult
    {
        /// <summary>
        /// The set (cqs_ prefix).
        /// </summary>
        public string QuestionSetId { get; set; } = String.Empty;

        /// <summary>
        /// The message that shows it (amg_ prefix).
        /// </summary>
        public string MessageId { get; set; } = String.Empty;

        /// <summary>
        /// Open.
        /// </summary>
        public ConversationQuestionStateEnum State { get; set; } = ConversationQuestionStateEnum.Open;

        /// <summary>
        /// What the caller does now.
        /// </summary>
        public string Next { get; set; } = String.Empty;
    }
}
