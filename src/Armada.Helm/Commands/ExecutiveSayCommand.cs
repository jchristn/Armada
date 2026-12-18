namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// Say something to an executive through the conversation API.
    /// </summary>
    [Description("Say something to an executive")]
    public class ExecutiveSayCommand : ExecutiveCommandBase<ExecutiveSaySettings>
    {
        private const int _PollMilliseconds = 1000;
        private const int _PageSize = 100;

        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, ExecutiveSaySettings settings, CancellationToken cancellationToken)
        {
            if (String.IsNullOrWhiteSpace(settings.Message)) throw new ArgumentException("The message is empty.");
            Employee executive = await ReadExecutiveAsync(settings.Name).ConfigureAwait(false);
            string conversationId;
            if (String.IsNullOrWhiteSpace(settings.Conversation))
            {
                Conversation? created = await PostAsync<Conversation>("/api/v1/conversations", new ConversationCreateRequest { EmployeeId = executive.Id }).ConfigureAwait(false);
                if (created == null) return 1;
                conversationId = created.Id;
            }
            else
            {
                conversationId = settings.Conversation.Trim();
                ConversationDetail? known = await GetAsync<ConversationDetail>(PathOf(conversationId)).ConfigureAwait(false);
                if (known == null || known.Conversation.EmployeeId != executive.Id) throw new ArgumentException(conversationId + " is not a conversation with " + executive.Name + ". List them with: armada executive conversations " + executive.Id);
            }

            ConversationMessageSendResponse? sent = await PostAsync<ConversationMessageSendResponse>(PathOf(conversationId) + "/messages", new ConversationMessageSendRequest { Content = settings.Message }).ConfigureAwait(false);
            if (sent == null) return 1;
            bool json = IsJsonMode(settings);
            ExecutiveSayResult result = new ExecutiveSayResult { ConversationId = conversationId, MessageId = sent.MessageId, TurnId = sent.TurnId, QueuePosition = sent.QueuePosition };
            if (!json) AnsiConsole.MarkupLine("[dim]Conversation " + Markup.Escape(conversationId) + (sent.TurnId == null ? ", waiting" + (sent.QueuePosition.HasValue ? " at place " + sent.QueuePosition : "") : "") + "[/]");
            if (settings.Follow) result.Messages = await FollowAsync(conversationId, sent.MessageId, json ? null : executive.Name, cancellationToken).ConfigureAwait(false);
            else if (!json) AnsiConsole.MarkupLine("Read the answer with --follow next time, or with: armada executive conversations " + Markup.Escape(executive.Id));
            if (json) WriteResponseJson(result);
            return result.Messages != null && result.Messages.Any(m => m.Kind == ConversationMessageKindEnum.Error) ? 1 : 0;
        }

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
                    followed.Add(message);
                    if (printFor != null) Write(message, printFor);
                }
            }

            return followed;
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
