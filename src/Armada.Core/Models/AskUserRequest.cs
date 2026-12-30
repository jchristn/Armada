namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Arguments of the ask_user tool.
    /// </summary>
    public class AskUserRequest
    {
        /// <summary>
        /// One to four questions.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "At most four questions")]
        public List<ConversationQuestion> Questions
        {
            get => _Questions;
            set => _Questions = value ?? new List<ConversationQuestion>();
        }

        private List<ConversationQuestion> _Questions = new List<ConversationQuestion>();
    }
}
