namespace Armada.Core.Services.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The limits of the questions of a conversation and of their answers. What is wrong is named with the number of the
    /// question, so that a caller can correct it.
    /// </summary>
    public static class ConversationQuestionRules
    {
        #region Public-Members

        /// <summary>
        /// Label of option 1 of a YesNo question.
        /// </summary>
        public const string Yes = "Yes";

        /// <summary>
        /// Label of option 2 of a YesNo question.
        /// </summary>
        public const string No = "No";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Check the questions of a new set and bring them to their stored form: trimmed, with headers and labels on one line.
        /// </summary>
        /// <param name="questions">Questions as asked.</param>
        /// <returns>New questions.</returns>
        /// <exception cref="ArgumentException">Thrown when a limit is not kept.</exception>
        public static List<ConversationQuestion> Normalize(IReadOnlyList<ConversationQuestion?>? questions)
        {
            if (questions == null || questions.Count == 0) throw new ArgumentException("questions is required: 1 to " + ConversationQuestionSet.MaxQuestions + " questions.");
            if (questions.Count > ConversationQuestionSet.MaxQuestions) throw new ArgumentException("Ask at most " + ConversationQuestionSet.MaxQuestions + " questions at once, not " + questions.Count + ".");
            return questions.Select((question, index) => Normalize(question, "Question " + (index + 1))).ToList();
        }

        /// <summary>
        /// The labels a person chooses from, numbered from 1 in this order.
        /// </summary>
        /// <param name="question">Question.</param>
        /// <returns>The labels: yes and no for YesNo, none for OpenText.</returns>
        /// <exception cref="ArgumentNullException">Thrown when question is null.</exception>
        public static List<string> LabelsOf(ConversationQuestion question)
        {
            ArgumentNullException.ThrowIfNull(question);
            if (question.Kind == ConversationQuestionKindEnum.YesNo) return new List<string> { Yes, No };
            return question.Kind == ConversationQuestionKindEnum.OpenText ? new List<string>() : question.Options.Select(o => o.Label).ToList();
        }

        /// <summary>
        /// Check the answers to a set and bring them into the order of its questions.
        /// </summary>
        /// <param name="questions">The questions of the set.</param>
        /// <param name="answers">Answers as sent.</param>
        /// <returns>New answers, one for each question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when questions is null.</exception>
        /// <exception cref="ArgumentException">Thrown when an answer is missing or does not fit its question.</exception>
        public static List<ConversationQuestionAnswer> Normalize(IReadOnlyList<ConversationQuestion> questions, IReadOnlyList<ConversationQuestionAnswer?>? answers)
        {
            ArgumentNullException.ThrowIfNull(questions);
            Dictionary<int, ConversationQuestionAnswer> byNumber = new Dictionary<int, ConversationQuestionAnswer>();
            foreach (ConversationQuestionAnswer? answer in answers ?? Array.Empty<ConversationQuestionAnswer>())
            {
                if (answer == null || answer.Question < 1 || answer.Question > questions.Count) throw new ArgumentException("Each answer names its question in Question, 1 to " + questions.Count + ".");
                if (!byNumber.TryAdd(answer.Question, answer)) throw new ArgumentException("Question " + answer.Question + " is answered twice.");
            }

            List<ConversationQuestionAnswer> ordered = new List<ConversationQuestionAnswer>();
            for (int i = 0; i < questions.Count; i++)
            {
                if (!byNumber.TryGetValue(i + 1, out ConversationQuestionAnswer? answer)) throw new ArgumentException("Question " + (i + 1) + " has no answer.");
                ordered.Add(Normalize(questions[i], answer));
            }

            return ordered;
        }

        #endregion

        #region Private-Methods

        private static ConversationQuestion Normalize(ConversationQuestion? question, string name)
        {
            if (question == null) throw new ArgumentException(name + " is empty.");
            if (!Enum.IsDefined(question.Kind)) throw new ArgumentException(name + ": kind must be one of " + String.Join(", ", Enum.GetNames<ConversationQuestionKindEnum>()) + ".");
            ConversationQuestion normal = new ConversationQuestion
            {
                Kind = question.Kind,
                Question = question.Question.Trim(),
                Header = OneLine(question.Header),
                Recommendation = question.Recommendation
            };
            if (normal.Question.Length == 0) throw new ArgumentException(name + " has no question text.");
            if (normal.Question.Length > ConversationQuestion.MaxQuestionLength) throw new ArgumentException(name + " is longer than " + ConversationQuestion.MaxQuestionLength + " characters.");
            if (normal.Header?.Length > ConversationQuestion.MaxHeaderLength) throw new ArgumentException(name + ": header is longer than " + ConversationQuestion.MaxHeaderLength + " characters.");
            bool choice = question.Kind == ConversationQuestionKindEnum.SingleChoice || question.Kind == ConversationQuestionKindEnum.MultiChoice;
            if (!choice && question.Options.Count > 0) throw new ArgumentException(name + ": " + question.Kind + " takes no options. Use SingleChoice or MultiChoice to offer some.");
            if (choice)
            {
                if (question.Options.Count < ConversationQuestion.MinOptions || question.Options.Count > ConversationQuestion.MaxOptions)
                    throw new ArgumentException(name + ": " + question.Kind + " needs " + ConversationQuestion.MinOptions + " to " + ConversationQuestion.MaxOptions + " options, not " + question.Options.Count + ".");
                normal.Options = question.Options.Select((option, index) => Normalize(option, name + ", option " + (index + 1))).ToList();
                if (normal.Options.Select(o => o.Label).Distinct(StringComparer.OrdinalIgnoreCase).Count() < normal.Options.Count) throw new ArgumentException(name + ": two options have the same label.");
            }

            int options = LabelsOf(normal).Count;
            if (normal.Recommendation != null && (normal.Recommendation < 1 || normal.Recommendation > options))
                throw new ArgumentException(name + ": " + (options == 0 ? "OpenText has no option to recommend." : "recommendation must be an option number, 1 to " + options + "."));
            return normal;
        }

        private static ConversationQuestionOption Normalize(ConversationQuestionOption? option, string name)
        {
            string label = OneLine(option?.Label) ?? String.Empty;
            string? detail = OneLine(option?.Detail);
            if (label.Length == 0) throw new ArgumentException(name + " has no label.");
            if (label.Length > ConversationQuestion.MaxLabelLength) throw new ArgumentException(name + ": label is longer than " + ConversationQuestion.MaxLabelLength + " characters. Move the rest to detail.");
            if (detail?.Length > ConversationQuestion.MaxDetailLength) throw new ArgumentException(name + ": detail is longer than " + ConversationQuestion.MaxDetailLength + " characters.");
            return new ConversationQuestionOption { Label = label, Detail = detail };
        }

        private static ConversationQuestionAnswer Normalize(ConversationQuestion question, ConversationQuestionAnswer answer)
        {
            string name = "Question " + answer.Question;
            int options = LabelsOf(question).Count;
            List<int> choices = answer.Choices.Distinct().OrderBy(c => c).ToList();
            string? text = String.IsNullOrWhiteSpace(answer.Text) ? null : answer.Text.Trim();
            if (choices.Count > 0 && options == 0) throw new ArgumentException(name + " has no options. Answer it with Text.");
            if (choices.Any(c => c < 1 || c > options)) throw new ArgumentException(name + ": each choice must be an option number, 1 to " + options + ".");
            if (choices.Count > 1 && question.Kind != ConversationQuestionKindEnum.MultiChoice) throw new ArgumentException(name + " takes one choice.");
            if (choices.Count == 0 && text == null) throw new ArgumentException(name + " needs a choice or text.");
            if (text?.Length > ConversationQuestionAnswer.MaxTextLength) throw new ArgumentException(name + ": Text is longer than " + ConversationQuestionAnswer.MaxTextLength + " characters.");
            return new ConversationQuestionAnswer { Question = answer.Question, Choices = choices, Text = text };
        }

        private static string? OneLine(string? text)
        {
            return String.IsNullOrWhiteSpace(text) ? null : String.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        }

        #endregion
    }
}
