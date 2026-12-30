namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One choice of a question in a conversation.
    /// </summary>
    public class ConversationQuestionOption
    {
        /// <summary>
        /// What is chosen, in a few words. At most <see cref="ConversationQuestion.MaxLabelLength"/> characters, on one line.
        /// </summary>
        public string Label
        {
            get => _Label;
            set => _Label = value ?? String.Empty;
        }

        /// <summary>
        /// What choosing it means, or null. At most <see cref="ConversationQuestion.MaxDetailLength"/> characters.
        /// </summary>
        public string? Detail { get; set; } = null;

        private string _Label = String.Empty;
    }
}
