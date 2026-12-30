namespace Armada.Core.Services.Ask
{
    /// <summary>
    /// A question, or an answer to one, that the state of the conversation does not allow. REST and MCP answer it as a conflict
    /// with <see cref="OrganizationRefusedException.Code"/>.
    /// </summary>
    public sealed class ConversationQuestionRefusedException : OrganizationRefusedException
    {
        /// <summary>
        /// The conversation has an open set already.
        /// </summary>
        public const string OpenCode = "QuestionOpen";

        /// <summary>
        /// The set was answered, dismissed or superseded before.
        /// </summary>
        public const string ClosedCode = "QuestionClosed";

        /// <summary>
        /// The caller is not a turn of a conversation.
        /// </summary>
        public const string NoConversationCode = "NoConversation";

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="code">One of the codes of this class.</param>
        /// <param name="message">What was refused, for the caller.</param>
        public ConversationQuestionRefusedException(string code, string message) : base(code, message)
        {
        }
    }
}
