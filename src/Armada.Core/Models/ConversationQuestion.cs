namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One question of a set an employee asks the person in a conversation.
    /// </summary>
    public class ConversationQuestion
    {
        /// <summary>
        /// Longest question.
        /// </summary>
        public const int MaxQuestionLength = 1000;

        /// <summary>
        /// Longest header.
        /// </summary>
        public const int MaxHeaderLength = 60;

        /// <summary>
        /// Longest label of an option.
        /// </summary>
        public const int MaxLabelLength = 200;

        /// <summary>
        /// Longest detail of an option.
        /// </summary>
        public const int MaxDetailLength = 500;

        /// <summary>
        /// Fewest options of a choice.
        /// </summary>
        public const int MinOptions = 2;

        /// <summary>
        /// Most options of a choice.
        /// </summary>
        public const int MaxOptions = 6;

        /// <summary>
        /// The question.
        /// </summary>
        public string Question
        {
            get => _Question;
            set => _Question = value ?? String.Empty;
        }

        /// <summary>
        /// How it is answered.
        /// </summary>
        public ConversationQuestionKindEnum Kind { get; set; } = ConversationQuestionKindEnum.SingleChoice;

        /// <summary>
        /// A few words that name its subject, or null.
        /// </summary>
        public string? Header { get; set; } = null;

        /// <summary>
        /// The options of SingleChoice and MultiChoice, numbered from 1 in this order. Empty for YesNo, where 1 is yes and 2 is
        /// no, and for OpenText.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "At most six options")]
        public List<ConversationQuestionOption> Options
        {
            get => _Options;
            set => _Options = value ?? new List<ConversationQuestionOption>();
        }

        /// <summary>
        /// Number of the option the employee recommends, from 1, or null.
        /// </summary>
        public int? Recommendation { get; set; } = null;

        private string _Question = String.Empty;
        private List<ConversationQuestionOption> _Options = new List<ConversationQuestionOption>();
    }
}
