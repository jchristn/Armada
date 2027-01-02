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
            return String.Join("\n\n", questions.Select((question, index) => Ask(questions, index + 1)));
        }

        /// <summary>
        /// One of the questions with numbered options, and its position when there are several.
        /// </summary>
        /// <param name="questions">The questions of the set.</param>
        /// <param name="number">Number of the question, from 1.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when questions is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the set has no question with this number.</exception>
        public static string Ask(IReadOnlyList<ConversationQuestion> questions, int number)
        {
            ArgumentNullException.ThrowIfNull(questions);
            if (number < 1 || number > questions.Count) throw new ArgumentOutOfRangeException(nameof(number));
            return Ask(questions[number - 1], questions.Count == 1 ? String.Empty : "Question " + number + " of " + questions.Count + ": ");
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
            return String.Join("\n\n", questions.Zip(answers, (question, answer) => "> " + question.Question.ReplaceLineEndings("\n> ") + "\n\n" + Given(question, answer)));
        }

        /// <summary>
        /// What the next turn is told when the person wrote a message instead of answering the card.
        /// </summary>
        /// <param name="set">The set that was open.</param>
        /// <param name="given">The answers the person gave before, to the first questions in their order, or null for none.</param>
        /// <returns>The note.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set is null.</exception>
        public static string SupersededNote(ConversationQuestionSet set, IReadOnlyList<ConversationQuestionAnswer>? given = null)
        {
            ArgumentNullException.ThrowIfNull(set);
            string head = "Your questions (" + set.Id + ") were open when the person wrote a message instead of using the card, and they are closed now. "
                + "Read that message as the answer where it answers them, with a number meaning that option. Ask again only what it leaves open and you still need.\n\n";
            int count = Math.Min(given?.Count ?? 0, set.Questions.Count);
            if (count == 0) return head + Cut(Ask(set.Questions), _MaxNoteQuestions);

            // The answers come first and get the most room: unlike the questions, they are in no message.
            string open = String.Join("\n\n", Enumerable.Range(count + 1, set.Questions.Count - count).Select(number => Ask(set.Questions, number)));
            int room = (_MaxNoteQuestions - Math.Min(open.Length, _MinNoteOpen)) / count - _MaxNoteQuoted - _NoteMarks;
            string answers = String.Join("\n\n", given!.Take(count).Select((answer, index) => "Question " + (index + 1) + ": " + Cut(set.Questions[index].Question, _MaxNoteQuoted) + "\nAnswer: " + Cut(Given(set.Questions[index], answer), room)));
            return head + "The person answered these before:\n\n" + answers + (open.Length == 0 ? String.Empty : "\n\nThese had no answer yet:\n\n" + Cut(open, Math.Max(_MinNoteOpen, _MaxNoteQuestions - answers.Length)));
        }

        #endregion

        #region Private-Methods

        // The note must fit in the inbox section of a turn; the conversation holds the whole questions.
        private const int _MaxNoteQuestions = 1500;

        // Where the person had answered some of them: the least room for the open ones, and for each answer the most of its
        // question and the room for the words and dots around both.
        private const int _MinNoteOpen = 300;
        private const int _MaxNoteQuoted = 100;
        private const int _NoteMarks = 40;

        private static string Cut(string text, int max)
        {
            return text.Length <= max ? text : text.Substring(0, max) + " ...";
        }

        // The chosen labels, then the person's own words.
        private static string Given(ConversationQuestion question, ConversationQuestionAnswer answer)
        {
            List<string> labels = ConversationQuestionRules.LabelsOf(question);
            string chosen = answer.Choices.Count == 1 ? labels[answer.Choices[0] - 1] : String.Join('\n', answer.Choices.Select(c => "- " + labels[c - 1]));
            return answer.Text == null ? chosen : chosen + (answer.Choices.Count == 0 ? String.Empty : "\n\n") + answer.Text;
        }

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
