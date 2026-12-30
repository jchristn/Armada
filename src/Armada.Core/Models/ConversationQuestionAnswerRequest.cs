namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Body of POST /api/v1/conversations/{id}/questions/{questionSetId}/answer: one answer for each question of the set.
    /// </summary>
    public class ConversationQuestionAnswerRequest
    {
        /// <summary>
        /// The answers, in any order. Each names its question by number and has a choice, text or both.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One answer for each question")]
        public List<ConversationQuestionAnswer> Answers
        {
            get => _Answers;
            set => _Answers = value ?? new List<ConversationQuestionAnswer>();
        }

        private List<ConversationQuestionAnswer> _Answers = new List<ConversationQuestionAnswer>();
    }
}
