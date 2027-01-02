namespace Armada.Tui.Ask
{
    using System.Collections.Generic;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;

    /// <summary>
    /// What a person filled in on an open question set, and the question they are at. Kept for the session only.
    /// </summary>
    public class AskQuestionDraft
    {
        /// <summary>
        /// Conversation of the set (ath_ prefix).
        /// </summary>
        public string ConversationId { get; set; } = "";

        /// <summary>
        /// Number of the current question, from 1.
        /// </summary>
        public int Step { get; set; } = ConversationQuestionSteps.Start();

        /// <summary>
        /// Answers filled in so far, each with the number of its question. An answer may still be incomplete.
        /// </summary>
        public List<ConversationQuestionAnswer> Answers { get; } = new List<ConversationQuestionAnswer>();
    }
}
