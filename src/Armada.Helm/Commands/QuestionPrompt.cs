namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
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

        /// <summary>Print a whole set and its durable ID, for a script or as a record.</summary>
        public static void Write(ConversationQuestionSet set, TextWriter output)
        {
            output.WriteLine("Questions " + set.Id + " (" + set.State + ")");
            for (int i = 0; i < set.Questions.Count; i++)
            {
                WriteQuestion(set.Questions[i], (i + 1) + ". ", output);
                output.WriteLine("  Other: text is accepted with or without a choice.");
            }
            WriteCommands(set, output);
        }

        /// <summary>
        /// Ask a person the questions of an open set one at a time, send the answers together and say what became of the set.
        /// Before each new question and before sending the set is read again, so that a person learns early when it closed.
        /// </summary>
        /// <param name="set">Open set.</param>
        /// <param name="input">Where the person types.</param>
        /// <param name="output">Where the questions are printed.</param>
        /// <param name="read">Reads the set as it stands, or null when it cannot be read.</param>
        /// <param name="send">Sends the answers and returns the set. A conflict is an <see cref="HttpRequestException"/> with status 409.</param>
        /// <param name="dismiss">Dismisses the set and returns it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The set as it stands now; still open when the person left it open.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<ConversationQuestionSet> AskAsync(ConversationQuestionSet set, TextReader input, TextWriter output, Func<Task<ConversationQuestionSet?>> read, Func<List<ConversationQuestionAnswer>, Task<ConversationQuestionSet>> send, Func<Task<ConversationQuestionSet>> dismiss, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(set);
            ArgumentNullException.ThrowIfNull(input);
            ArgumentNullException.ThrowIfNull(output);
            ArgumentNullException.ThrowIfNull(read);
            ArgumentNullException.ThrowIfNull(send);
            ArgumentNullException.ThrowIfNull(dismiss);
            ConversationQuestionSet current = set;
            bool dismissed = false;
            Func<Task<bool>> isOpen = async () =>
            {
                current = await read().ConfigureAwait(false) ?? current;
                return current.State == ConversationQuestionStateEnum.Open;
            };
            try
            {
                List<ConversationQuestionAnswer>? answers = await ReadAsync(set, input, output, async () =>
                {
                    current = await dismiss().ConfigureAwait(false);
                    dismissed = true;
                }, token, isOpen).ConfigureAwait(false);
                if (answers != null)
                {
                    current = await send(answers).ConfigureAwait(false);
                    output.WriteLine("Answered.");
                }
                else if (dismissed) output.WriteLine("Dismissed.");
                else if (current.State == ConversationQuestionStateEnum.Open) WriteCommands(set, output);
                else WriteClosed(current, output);
            }
            catch (HttpRequestException e) when (e.StatusCode == HttpStatusCode.Conflict)
            {
                // Any other conflict leaves the questions open, and the server says why.
                if (await isOpen().ConfigureAwait(false)) throw;
                WriteClosed(current, output);
            }

            return current;
        }

        /// <summary>
        /// Read a complete answer one question at a time, or null for EOF, cancel, dismiss and a set that closed meanwhile.
        /// Dismiss invokes its callback only explicitly. The steps are those of <see cref="ConversationQuestionSteps"/>.
        /// </summary>
        /// <param name="set">Open set.</param>
        /// <param name="input">Where the person types.</param>
        /// <param name="output">Where the questions are printed.</param>
        /// <param name="dismiss">Dismisses the set.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="isOpen">Whether the set still waits, asked after each step and before sending; null to go on without asking.</param>
        /// <returns>One answer for each question, or null.</returns>
        public static async Task<List<ConversationQuestionAnswer>?> ReadAsync(ConversationQuestionSet set, TextReader input, TextWriter output, Func<Task> dismiss, CancellationToken token, Func<Task<bool>>? isOpen = null)
        {
            List<ConversationQuestionAnswer> answers = new List<ConversationQuestionAnswer>();
            int step = ConversationQuestionSteps.Start();
            output.WriteLine("Questions " + set.Id);
            while (true)
            {
                ConversationQuestion question = set.Questions[step - 1];
                ConversationQuestionAnswer? kept = answers.FirstOrDefault(a => a.Question == step);
                output.WriteLine();
                if (set.Questions.Count > 1) output.WriteLine("Question " + step + " of " + set.Questions.Count);
                WriteQuestion(question, "", output);
                if (kept != null) output.WriteLine("  Your answer: " + Describe(kept));

                string commands = (step > ConversationQuestionSteps.Start() ? "/back, " : "") + "/dismiss or /cancel:";
                bool back = false;
                while (true)
                {
                    ConversationQuestionAnswer answer = new ConversationQuestionAnswer { Question = step };
                    bool choice = question.Kind != ConversationQuestionKindEnum.OpenText;
                    if (choice)
                    {
                        output.WriteLine("Option number" + (question.Kind == ConversationQuestionKindEnum.MultiChoice ? "s, separated by commas" : "") + (kept?.Choices.Count > 0 ? "; blank keeps your choice, 0 for none; " : "; blank for Other; ") + commands);
                        string? line = await input.ReadLineAsync(token).ConfigureAwait(false);
                        if (await StopAsync(line, dismiss).ConfigureAwait(false)) return null;
                        back = line!.Trim() == "/back";
                        if (back) break;
                        if (String.IsNullOrWhiteSpace(line)) answer.Choices = kept?.Choices ?? answer.Choices;
                        else if (line.Trim() != "0")
                        {
                            try { answer.Choices = Parse(new[] { line }, Array.Empty<string>())[0].Choices; }
                            catch (ArgumentException e) { output.WriteLine(e.Message); continue; }
                        }
                    }

                    bool keepsText = kept?.Text != null;
                    output.WriteLine((choice ? "Other text (optional with a choice)" : "Your answer") + (keepsText ? "; blank keeps your words" + (choice ? ", - for none" : "") : "") + "; " + commands);
                    string? text = await input.ReadLineAsync(token).ConfigureAwait(false);
                    if (await StopAsync(text, dismiss).ConfigureAwait(false)) return null;
                    back = text!.Trim() == "/back";
                    if (back || String.IsNullOrWhiteSpace(text)) answer.Text = kept?.Text;
                    else if (!(choice && keepsText && text.Trim() == "-")) answer.Text = text;

                    // Back keeps an option that was just typed; the person had not come to the words yet.
                    if (ConversationQuestionSteps.CanGoOn(set, new[] { answer }, step))
                    {
                        answers.RemoveAll(a => a.Question == step);
                        answers.Add(answer);
                        break;
                    }

                    if (back) break;
                    output.WriteLine("This needs " + (choice ? (question.Kind == ConversationQuestionKindEnum.MultiChoice ? "one or more options" : "one option") + " from the list, your own words, or both. Words" : "your own words. They") + " take up to " + ConversationQuestionAnswer.MaxTextLength + " characters.");
                }

                if (back)
                {
                    if (step == ConversationQuestionSteps.Start()) output.WriteLine("This is the first question.");
                    step = ConversationQuestionSteps.Back(set, step);
                    if (!await IsOpenAsync(isOpen).ConfigureAwait(false)) return null;
                    continue;
                }

                if (!await IsOpenAsync(isOpen).ConfigureAwait(false)) return null;
                if (!ConversationQuestionSteps.IsLast(set, step))
                {
                    step = ConversationQuestionSteps.Next(set, answers, step);
                    continue;
                }

                output.WriteLine("Type send to submit " + (set.Questions.Count > 1 ? "all answers" : "the answer") + ", /back to change it, /dismiss to dismiss, or anything else to leave open:");
                string? send = await input.ReadLineAsync(token).ConfigureAwait(false);
                if (await StopAsync(send, dismiss).ConfigureAwait(false)) return null;
                if (send!.Trim() == "/back") continue;
                if (!String.Equals(send.Trim(), "send", StringComparison.OrdinalIgnoreCase)) return null;
                return await IsOpenAsync(isOpen).ConfigureAwait(false) ? answers.OrderBy(a => a.Question).ToList() : null;
            }
        }

        private static async Task<bool> IsOpenAsync(Func<Task<bool>>? isOpen)
        {
            return isOpen == null || await isOpen().ConfigureAwait(false);
        }

        private static void WriteQuestion(ConversationQuestion question, string number, TextWriter output)
        {
            output.WriteLine(number + (String.IsNullOrEmpty(question.Header) ? "" : question.Header + ": ") + question.Question);
            List<ConversationQuestionOption> options = question.Kind == ConversationQuestionKindEnum.YesNo
                ? new List<ConversationQuestionOption> { new ConversationQuestionOption { Label = "Yes" }, new ConversationQuestionOption { Label = "No" } } : question.Options;
            for (int j = 0; j < options.Count; j++)
                output.WriteLine("  " + (j + 1) + ". " + options[j].Label + (question.Recommendation == j + 1 ? " (recommended)" : "") + (String.IsNullOrEmpty(options[j].Detail) ? "" : " - " + options[j].Detail));
        }

        private static void WriteCommands(ConversationQuestionSet set, TextWriter output)
        {
            output.WriteLine("Answer: armada question answer " + set.Id + " --conversation " + set.ConversationId + " --option 1:2 --text '1:Your words'");
            output.WriteLine("Dismiss: armada question dismiss " + set.Id + " --conversation " + set.ConversationId);
        }

        private static void WriteClosed(ConversationQuestionSet set, TextWriter output)
        {
            string how = set.State == ConversationQuestionStateEnum.Superseded ? "closed by a message" : set.State.ToString().ToLowerInvariant();
            output.WriteLine("These questions were already " + how + ". Nothing you entered was sent.");
        }

        private static string Describe(ConversationQuestionAnswer answer)
        {
            string choices = answer.Choices.Count == 0 ? "" : "option " + String.Join(",", answer.Choices);
            return choices + (choices.Length > 0 && answer.Text != null ? " - " : "") + answer.Text;
        }

        private static async Task<bool> StopAsync(string? line, Func<Task> dismiss)
        {
            string? command = line?.Trim();
            if (command == "/dismiss") await dismiss().ConfigureAwait(false);
            return command == null || command == "/cancel" || command == "/dismiss";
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
