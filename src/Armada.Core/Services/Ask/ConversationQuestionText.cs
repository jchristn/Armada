namespace Armada.Core.Services.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The questions of a conversation and their answers as plain text, for clients without cards, for Slack and Teams, and for
    /// the captain.
    /// </summary>
    public static class ConversationQuestionText
    {
        #region Public-Methods

        /// <summary>
        /// The questions with numbered options. This is the ContentText of a Question message.
        /// </summary>
        /// <param name="questions">Questions.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when questions is null.</exception>
        public static string Ask(IReadOnlyList<ConversationQuestion> questions)
        {
            ArgumentNullException.ThrowIfNull(questions);
            return String.Join("\n\n", questions.Select((question, index) => Ask(question, questions.Count == 1 ? String.Empty : "Question " + (index + 1) + " of " + questions.Count + ": ")));
        }

        /// <summary>
        /// The answers as the person's message: each question, then the chosen labels and the person's own words.
        /// </summary>
        /// <param name="questions">Questions.</param>
        /// <param name="answers">One answer for each question, in their order.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Answer(IReadOnlyList<ConversationQuestion> questions, IReadOnlyList<ConversationQuestionAnswer> answers)
        {
            ArgumentNullException.ThrowIfNull(questions);
            ArgumentNullException.ThrowIfNull(answers);
            return String.Join("\n\n", questions.Zip(answers, (question, answer) =>
            {
                List<string> labels = ConversationQuestionRules.LabelsOf(question);
                StringBuilder text = new StringBuilder();
                text.Append("> ").Append(question.Question.ReplaceLineEndings("\n> ")).Append("\n\n");
                if (answer.Choices.Count == 1) text.Append(labels[answer.Choices[0] - 1]);
                else text.Append(String.Join('\n', answer.Choices.Select(c => "- " + labels[c - 1])));
                if (answer.Text != null) text.Append(answer.Choices.Count == 0 ? String.Empty : "\n\n").Append(answer.Text);
                return text.ToString();
            }));
        }

        /// <summary>
        /// What the next turn is told when the person wrote a message instead of answering the card.
        /// </summary>
        /// <param name="set">The set that was open.</param>
        /// <returns>The note.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set is null.</exception>
        public static string SupersededNote(ConversationQuestionSet set)
        {
            ArgumentNullException.ThrowIfNull(set);
            string questions = Ask(set.Questions);
            if (questions.Length > _MaxNoteQuestions) questions = questions.Substring(0, _MaxNoteQuestions) + " ...";
            return "Your questions (" + set.Id + ") were open when the person wrote a message instead of using the card, and they are closed now. "
                + "Read that message as the answer where it answers them, with a number meaning that option. Ask again only what it leaves open and you still need.\n\n" + questions;
        }

        #endregion

        #region Private-Methods

        // The note must fit in the inbox section of a turn; the conversation holds the whole questions.
        private const int _MaxNoteQuestions = 1500;

        private static string Ask(ConversationQuestion question, string number)
        {
            StringBuilder text = new StringBuilder();
            if (question.Header != null) text.Append("**").Append(question.Header).Append("**\n");
            text.Append(number).Append(question.Question);
            if (question.Kind == ConversationQuestionKindEnum.MultiChoice) text.Append(" (choose one or more)");
            List<string> labels = ConversationQuestionRules.LabelsOf(question);
            for (int i = 0; i < labels.Count; i++)
            {
                text.Append(i == 0 ? "\n\n" : "\n").Append(i + 1).Append(". ").Append(labels[i]);
                string? detail = question.Kind == ConversationQuestionKindEnum.YesNo ? null : question.Options[i].Detail;
                if (detail != null) text.Append(": ").Append(detail);
                if (question.Recommendation == i + 1) text.Append(" (recommended)");
            }

            return text.ToString();
        }

        #endregion
    }
}
