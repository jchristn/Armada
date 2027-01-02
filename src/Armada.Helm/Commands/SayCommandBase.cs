namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Base of the commands that say something to an employee through the conversation API: start a conversation or go on
    /// with one, send the message, and with --follow print what the employee answers.
    /// </summary>
    /// <typeparam name="T">Settings.</typeparam>
    public abstract class SayCommandBase<T> : ExecutiveCommandBase<T> where T : ExecutiveSaySettings
    {
        private const int _PollMilliseconds = 1000;
        private const int _PageSize = 100;

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, T settings, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (String.IsNullOrWhiteSpace(settings.Message)) throw new ArgumentException("The message is empty.");
            if (settings.Shared && !String.IsNullOrWhiteSpace(settings.Conversation)) throw new ArgumentException("--shared is for a new conversation. Leave out --conversation, or share that one in the dashboard.");
            if (!String.IsNullOrWhiteSpace(settings.Folder) && !String.IsNullOrWhiteSpace(settings.Conversation)) throw new ArgumentException("--folder is for a new conversation. Leave out --conversation, or move that one with: armada executive folders move");
            Employee executive = await ReadSpeakerAsync(settings).ConfigureAwait(false);
            string conversationId;
            if (String.IsNullOrWhiteSpace(settings.Conversation))
            {
                string? vesselId = await ReadVesselIdAsync(settings).ConfigureAwait(false);
                string? folderId = String.IsNullOrWhiteSpace(settings.Folder) ? null : ConversationFolderFinder.Find(await ReadFoldersAsync(executive).ConfigureAwait(false), settings.Folder, executive).Id;
                Conversation? created = await PostAsync<Conversation>("/api/v1/conversations", new ConversationCreateRequest { EmployeeId = executive.Id, VesselId = vesselId, FolderId = folderId, Shared = settings.Shared ? true : null }).ConfigureAwait(false);
                if (created == null) return 1;
                conversationId = created.Id;
            }
            else
            {
                conversationId = settings.Conversation.Trim();
                ConversationDetail? known = await GetAsync<ConversationDetail>(PathOf(conversationId)).ConfigureAwait(false);
                if (known == null || known.Conversation.EmployeeId != executive.Id) throw new ArgumentException(conversationId + " is not a conversation with " + executive.Name + "." + (ConversationsHint(executive) is string list ? " List them with: " + list : ""));
            }

            ConversationMessageSendResponse? sent = await PostAsync<ConversationMessageSendResponse>(PathOf(conversationId) + "/messages", new ConversationMessageSendRequest { Content = settings.Message }).ConfigureAwait(false);
            if (sent == null) return 1;
            bool json = IsJsonMode(settings);
            ExecutiveSayResult result = new ExecutiveSayResult { ConversationId = conversationId, MessageId = sent.MessageId, TurnId = sent.TurnId, QueuePosition = sent.QueuePosition };
            if (!json) AnsiConsole.MarkupLine("[dim]Conversation " + Markup.Escape(conversationId) + (sent.TurnId == null ? ", waiting" + (sent.QueuePosition.HasValue ? " at place " + sent.QueuePosition : "") : "") + "[/]");
            if (settings.Follow) result.Messages = await FollowAsync(conversationId, sent.MessageId, json ? null : executive.Name, cancellationToken).ConfigureAwait(false);
            else if (!json) AnsiConsole.MarkupLine("Read the answer with --follow next time" + (ConversationsHint(executive) is string list ? ", or with: " + Markup.Escape(list) : "."));
            if (json) WriteResponseJson(result);
            return result.Messages != null && result.Messages.Any(m => m.Kind == ConversationMessageKindEnum.Error) ? 1 : 0;
        }

        /// <summary>
        /// The employee the message goes to.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <returns>The employee.</returns>
        /// <exception cref="ArgumentException">Thrown when the employee cannot be talked to.</exception>
        protected abstract Task<Employee> ReadSpeakerAsync(T settings);

        /// <summary>
        /// The vessel a new conversation reads, or null.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <returns>Vessel id, or null.</returns>
        /// <exception cref="ArgumentException">Thrown when the vessel is not found.</exception>
        protected virtual Task<string?> ReadVesselIdAsync(T settings)
        {
            return Task.FromResult<string?>(null);
        }

        /// <summary>
        /// The command that lists the conversations with the employee, or null when there is none.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <returns>Command line, or null.</returns>
        protected abstract string? ConversationsHint(Employee employee);

        // The answer is complete when no turn runs and nothing waits, seen twice, because the next turn starts a moment after
        // the one before it ended.
        private async Task<List<ConversationMessage>> FollowAsync(string conversationId, string messageId, string? printFor, CancellationToken token)
        {
            List<ConversationMessage> followed = new List<ConversationMessage>();
            int quiet = 0;
            string? waiting = null;
            while (quiet < 2)
            {
                await Task.Delay(_PollMilliseconds, token).ConfigureAwait(false);
                ConversationDetail? detail = await GetAsync<ConversationDetail>(PathOf(conversationId)).ConfigureAwait(false);
                if (detail == null) break;
                quiet = detail.Conversation.ActiveTurnId == null && detail.Queue.Count == 0 ? quiet + 1 : 0;
                if (printFor != null && detail.ActiveTurn?.WaitReason != null && detail.ActiveTurn.WaitReason.ToString() != waiting)
                {
                    waiting = detail.ActiveTurn.WaitReason.ToString();
                    AnsiConsole.MarkupLine("[gold1]Waiting:[/] " + Markup.Escape(waiting + " " + (detail.ActiveTurn.WaitDetail ?? "")));
                }

                foreach (ConversationMessage message in await ReadAfterAsync(conversationId, messageId).ConfigureAwait(false))
                {
                    if (followed.Any(m => m.Id == message.Id) || message.Role == ConversationMessageRoleEnum.User) continue;
                    // The reply is there from the start of the turn, empty until it is written.
                    if (message.Kind == ConversationMessageKindEnum.Text && message.Proposal == null && String.IsNullOrWhiteSpace(message.ContentText)) continue;
                    followed.Add(message);
                    if (message.QuestionSet is ConversationQuestionSet set)
                    {
                        // Nobody is asked with redirected input or --json: a script gets the whole set.
                        if (printFor == null || Console.IsInputRedirected || !AnsiConsole.Profile.Capabilities.Interactive || set.State != ConversationQuestionStateEnum.Open)
                        {
                            if (printFor != null) QuestionPrompt.Write(set, AnsiConsole.Console.Profile.Out.Writer);
                            continue;
                        }

                        string path = PathOf(conversationId) + "/questions/" + Uri.EscapeDataString(set.Id);
                        message.QuestionSet = await QuestionPrompt.AskAsync(set, Console.In, AnsiConsole.Console.Profile.Out.Writer,
                            () => ReadQuestionsAsync(conversationId, messageId, message.Id),
                            async answers => (await PostAsync<ConversationQuestionAnswerResponse>(path + "/answer", new ConversationQuestionAnswerRequest { Answers = answers }).ConfigureAwait(false))?.QuestionSet ?? throw new InvalidOperationException("No answer was returned."),
                            async () => await PostAsync<ConversationQuestionSet>(path + "/dismiss", new object()).ConfigureAwait(false) ?? throw new InvalidOperationException("No dismissal was returned."),
                            token).ConfigureAwait(false);
                        // An answer starts the next turn, whoever gave it.
                        if (message.QuestionSet.State == ConversationQuestionStateEnum.Answered || message.QuestionSet.State == ConversationQuestionStateEnum.Superseded) quiet = 0;
                    }
                    else if (printFor != null) Write(message, printFor);
                }
            }

            return followed;
        }

        // Null when it cannot be read now: the person goes on, and the server refuses an answer that comes too late.
        private async Task<ConversationQuestionSet?> ReadQuestionsAsync(string conversationId, string messageId, string questionMessageId)
        {
            try
            {
                return (await ReadAfterAsync(conversationId, messageId).ConfigureAwait(false)).FirstOrDefault(m => m.Id == questionMessageId)?.QuestionSet;
            }
            catch (HttpRequestException)
            {
                return null;
            }
        }

        private async Task<List<ConversationMessage>> ReadAfterAsync(string conversationId, string messageId)
        {
            List<ConversationMessage> found = new List<ConversationMessage>();
            string? continuation = null;
            while (true)
            {
                ConversationMessagePage? page = await PostAsync<ConversationMessagePage>(PathOf(conversationId) + "/messages/enumerate", new ConversationMessageEnumerateRequest { MaxResults = _PageSize, ContinuationToken = continuation }).ConfigureAwait(false);
                if (page == null) break;
                found.AddRange(page.Messages);
                continuation = page.ContinuationToken;
                if (page.Messages.Any(m => m.Id == messageId) || String.IsNullOrEmpty(continuation)) break;
            }

            found = found.OrderBy(m => m.Sequence).ToList();
            int sent = found.FindIndex(m => m.Id == messageId);
            return sent < 0 ? found : found.Skip(sent + 1).ToList();
        }

        private static void Write(ConversationMessage message, string name)
        {
            if (message.Kind == ConversationMessageKindEnum.Error) HelmConsole.Error.MarkupLine("[red]" + Markup.Escape(message.ContentText) + "[/]");
            else if (message.Proposal != null) AnsiConsole.MarkupLine("[gold1]It asks:[/] " + Markup.Escape(message.Proposal.SummaryText) + "\n  Answer with: armada inbox answer " + Markup.Escape(message.Proposal.Id) + " approve");
            else AnsiConsole.MarkupLine("[bold]" + Markup.Escape(name) + ":[/] " + Markup.Escape(message.ContentText));
        }

        private static string PathOf(string conversationId)
        {
            return "/api/v1/conversations/" + Uri.EscapeDataString(conversationId);
        }
    }
}
