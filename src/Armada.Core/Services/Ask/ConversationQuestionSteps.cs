namespace Armada.Core.Services.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The steps through the questions of a set, one at a time. A step is the number of a question, from 1; one outside the
    /// set counts as the nearest question. Whether an answer fits is decided by <see cref="ConversationQuestionRules"/>. The
    /// dashboard's conversationQuestions.ts has the same rules, and both run the same table of tests.
    /// </summary>
    public static class ConversationQuestionSteps
    {
        #region Public-Methods

        /// <summary>
        /// The step a set starts at.
        /// </summary>
        /// <returns>The number of the first question.</returns>
        public static int Start()
        {
            return 1;
        }

        /// <summary>
        /// Whether the question of this step has an answer that fits, so that the person can go on, or send on the last one.
        /// </summary>
        /// <param name="set">Set.</param>
        /// <param name="answers">Answers filled in so far, each with the number of its question.</param>
        /// <param name="step">Step.</param>
        /// <returns>True when the question is answered.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set or answers is null.</exception>
        public static bool CanGoOn(ConversationQuestionSet set, IReadOnlyList<ConversationQuestionAnswer> answers, int step)
        {
            ArgumentNullException.ThrowIfNull(set);
            ArgumentNullException.ThrowIfNull(answers);
            int current = InSet(set, step);
            if (current > set.Questions.Count) return false;

            // The rules check a whole set, so this question is checked as a set of its own.
            List<ConversationQuestionAnswer> own = answers.Where(a => a.Question == current)
                .Select(a => new ConversationQuestionAnswer { Question = 1, Choices = a.Choices, Text = a.Text }).ToList();
            try
            {
                ConversationQuestionRules.Normalize(new List<ConversationQuestion> { set.Questions[current - 1] }, own);
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        /// <summary>
        /// Whether this is the step of the last question, where the answers are sent.
        /// </summary>
        /// <param name="set">Set.</param>
        /// <param name="step">Step.</param>
        /// <returns>True on the last question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set is null.</exception>
        public static bool IsLast(ConversationQuestionSet set, int step)
        {
            ArgumentNullException.ThrowIfNull(set);
            return InSet(set, step) >= set.Questions.Count;
        }

        /// <summary>
        /// The step after Next: the same one while its question has no answer, and on the last question.
        /// </summary>
        /// <param name="set">Set.</param>
        /// <param name="answers">Answers filled in so far, each with the number of its question.</param>
        /// <param name="step">Step.</param>
        /// <returns>The new step.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set or answers is null.</exception>
        public static int Next(ConversationQuestionSet set, IReadOnlyList<ConversationQuestionAnswer> answers, int step)
        {
            bool goOn = CanGoOn(set, answers, step) && !IsLast(set, step);
            return InSet(set, step) + (goOn ? 1 : 0);
        }

        /// <summary>
        /// The step after Back: the same one on the first question.
        /// </summary>
        /// <param name="set">Set.</param>
        /// <param name="step">Step.</param>
        /// <returns>The new step.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set is null.</exception>
        public static int Back(ConversationQuestionSet set, int step)
        {
            ArgumentNullException.ThrowIfNull(set);
            return InSet(set, InSet(set, step) - 1);
        }

        /// <summary>
        /// The step where a person goes on with the answers that were kept: the kept one, but never past a question without
        /// an answer.
        /// </summary>
        /// <param name="set">Set.</param>
        /// <param name="answers">Kept answers, each with the number of its question.</param>
        /// <param name="step">Kept step, or null when only answers were kept; that starts at question 1.</param>
        /// <returns>The step to show.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set or answers is null.</exception>
        public static int Restore(ConversationQuestionSet set, IReadOnlyList<ConversationQuestionAnswer> answers, int? step)
        {
            ArgumentNullException.ThrowIfNull(set);
            ArgumentNullException.ThrowIfNull(answers);
            int wanted = InSet(set, step ?? Start());
            int restored = Start();
            while (restored < wanted && CanGoOn(set, answers, restored)) restored++;
            return restored;
        }

        #endregion

        #region Private-Methods

        private static int InSet(ConversationQuestionSet set, int step)
        {
            return Math.Max(1, Math.Min(step, set.Questions.Count));
        }

        #endregion
    }
}
