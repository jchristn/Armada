namespace Armada.Core.Services.Ask
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// A set of questions with the conversation it was asked in.
    /// </summary>
    public sealed class ConversationQuestions
    {
        /// <summary>
        /// The conversation.
        /// </summary>
        public Conversation Conversation { get; }

        /// <summary>
        /// The set.
        /// </summary>
        public ConversationQuestionSet Set { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="conversation">The conversation.</param>
        /// <param name="set">The set.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ConversationQuestions(Conversation conversation, ConversationQuestionSet set)
        {
            Conversation = conversation ?? throw new ArgumentNullException(nameof(conversation));
            Set = set ?? throw new ArgumentNullException(nameof(set));
        }
    }
}
