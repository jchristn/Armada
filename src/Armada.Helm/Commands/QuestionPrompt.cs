namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;

    /// <summary>Numbered terminal input with explicit send, dismiss and EOF handling.</summary>
    public static class QuestionPrompt
    {
        /// <summary>Parse repeated non-interactive options and text. Bare values target question 1.</summary>
        public static List<ConversationQuestionAnswer> Parse(IEnumerable<string> options, IEnumerable<string> texts)
        {
            Dictionary<int, ConversationQuestionAnswer> answers = new Dictionary<int, ConversationQuestionAnswer>();
            foreach (string option in options)
            {
                int number = Number(option, out string value);
                ConversationQuestionAnswer answer = Get(answers, number);
                foreach (string part in value.Split(','))
                {
                    if (!Int32.TryParse(part.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int choice) || choice < 1 || choice > 6) throw new ArgumentException("Options must be numbers from 1 to 6.");
                    if (!answer.Choices.Contains(choice)) answer.Choices.Add(choice);
                }
            }
            foreach (string text in texts)
            {
                int number = Number(text, out string value);
                ConversationQuestionAnswer answer = Get(answers, number);
                if (answer.Text != null) throw new ArgumentException("Give --text once per question.");
                if (String.IsNullOrWhiteSpace(value) || value.Length > ConversationQuestionAnswer.MaxTextLength) throw new ArgumentException("Text must contain 1 to 4000 characters.");
                answer.Text = value;
            }
            if (answers.Count == 0) throw new ArgumentException("Choose --option or write --text for each question.");
            return answers.Values.OrderBy(a => a.Question).ToList();
        }

        /// <summary>Print a set and its durable ID even when no input may be read.</summary>
        public static void Write(ConversationQuestionSet set, TextWriter output)
        {
            output.WriteLine("Questions " + set.Id + " (" + set.State + ")");
            for (int i = 0; i < set.Questions.Count; i++)
            {
                ConversationQuestion q = set.Questions[i];
                output.WriteLine((i + 1) + ". " + (String.IsNullOrEmpty(q.Header) ? "" : q.Header + ": ") + q.Question);
                List<ConversationQuestionOption> options = q.Kind == ConversationQuestionKindEnum.YesNo
                    ? new List<ConversationQuestionOption> { new ConversationQuestionOption { Label = "Yes" }, new ConversationQuestionOption { Label = "No" } } : q.Options;
                for (int j = 0; j < options.Count; j++)
                    output.WriteLine("  " + (j + 1) + ". " + options[j].Label + (q.Recommendation == j + 1 ? " (recommended)" : "") + (String.IsNullOrEmpty(options[j].Detail) ? "" : " - " + options[j].Detail));
                output.WriteLine("  Other: text is accepted with or without a choice.");
            }
            output.WriteLine("Answer: armada question answer " + set.Id + " --conversation " + set.ConversationId + " --option 1:2 --text '1:Your words'");
            output.WriteLine("Dismiss: armada question dismiss " + set.Id + " --conversation " + set.ConversationId);
        }

        /// <summary>Read a complete answer, or null for EOF/cancel; dismiss invokes its callback only explicitly.</summary>
        public static async Task<List<ConversationQuestionAnswer>?> ReadAsync(ConversationQuestionSet set, TextReader input, TextWriter output, Func<Task> dismiss, CancellationToken token)
        {
            List<ConversationQuestionAnswer> answers = new List<ConversationQuestionAnswer>();
            for (int i = 0; i < set.Questions.Count; i++)
            {
                ConversationQuestion q = set.Questions[i];
                while (true)
                {
                    ConversationQuestionAnswer answer = new ConversationQuestionAnswer { Question = i + 1 };
                    if (q.Kind != ConversationQuestionKindEnum.OpenText)
                    {
                        output.WriteLine("Question " + (i + 1) + ": option number" + (q.Kind == ConversationQuestionKindEnum.MultiChoice ? "s, separated by commas" : "") + "; blank for Other; /dismiss or /cancel:");
                        string? line = await input.ReadLineAsync(token).ConfigureAwait(false);
                        if (await StopAsync(line, dismiss).ConfigureAwait(false)) return null;
                        if (!String.IsNullOrWhiteSpace(line))
                        {
                            try { answer.Choices = Parse(new[] { line }, Array.Empty<string>())[0].Choices; }
                            catch (ArgumentException e) { output.WriteLine(e.Message); continue; }
                        }
                    }
                    output.WriteLine("Question " + (i + 1) + ": Other text (optional with a choice); /dismiss or /cancel:");
                    string? text = await input.ReadLineAsync(token).ConfigureAwait(false);
                    if (await StopAsync(text, dismiss).ConfigureAwait(false)) return null;
                    answer.Text = text;
                    try
                    {
                        ConversationQuestionAnswer candidate = new ConversationQuestionAnswer { Question = 1, Choices = answer.Choices, Text = answer.Text };
                        ConversationQuestionRules.Normalize(new[] { q }, new[] { candidate });
                    }
                    catch (ArgumentException e) { output.WriteLine(e.Message); continue; }
                    answers.Add(answer);
                    break;
                }
            }
            output.WriteLine("Type send to submit all answers, /dismiss to dismiss, or anything else to leave open:");
            string? send = await input.ReadLineAsync(token).ConfigureAwait(false);
            if (await StopAsync(send, dismiss).ConfigureAwait(false)) return null;
            return String.Equals(send, "send", StringComparison.OrdinalIgnoreCase) ? answers : null;
        }

        private static async Task<bool> StopAsync(string? line, Func<Task> dismiss)
        {
            if (line == "/dismiss") await dismiss().ConfigureAwait(false);
            return line == null || line == "/cancel" || line == "/dismiss";
        }

        private static int Number(string input, out string value)
        {
            int colon = input.IndexOf(':');
            value = input;
            if (colon < 0) return 1;
            if (!Int32.TryParse(input.Substring(0, colon), NumberStyles.None, CultureInfo.InvariantCulture, out int number) || number < 1 || number > 4) throw new ArgumentException("Use question:value with question numbered 1 to 4.");
            value = input.Substring(colon + 1);
            return number;
        }

        private static ConversationQuestionAnswer Get(Dictionary<int, ConversationQuestionAnswer> answers, int number)
        {
            if (!answers.TryGetValue(number, out ConversationQuestionAnswer? answer)) answers[number] = answer = new ConversationQuestionAnswer { Question = number };
            return answer;
        }
    }
}
