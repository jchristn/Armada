namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// The answer to one question of a set: options, text or both.
    /// </summary>
    public class ConversationQuestionAnswer
    {
        /// <summary>
        /// Longest text of an answer.
        /// </summary>
        public const int MaxTextLength = 4000;

        /// <summary>
        /// Number of the question in the set, from 1.
        /// </summary>
        public int Question { get; set; } = 0;

        /// <summary>
        /// Numbers of the chosen options, from 1. One at most for SingleChoice and YesNo (1 is yes, 2 is no); none for OpenText.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "At most six options")]
        public List<int> Choices
        {
            get => _Choices;
            set => _Choices = value ?? new List<int>();
        }

        /// <summary>
        /// The person's own words, or null. Every kind takes them, instead of a choice or beside it.
        /// </summary>
        public string? Text { get; set; } = null;

        private List<int> _Choices = new List<int>();
    }
}
