namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Takes what a linked person writes in a feed to the employees as a message of that person (AG-16.7): to those it names with
    /// an @, else to those who take part in the thread's work, else to the manager of the team.
    /// </summary>
    public sealed class ChatFeedHandler : IChatMessageHandler
    {
        private readonly DatabaseDriver _Database;
        private readonly AgentMessageService _Messages;
        private readonly ChatIntake _Intake;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="messages">Sends the messages.</param>
        /// <param name="intake">Answers in the thread.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ChatFeedHandler(DatabaseDriver database, AgentMessageService messages, ChatIntake intake)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Messages = messages ?? throw new ArgumentNullException(nameof(messages));
            _Intake = intake ?? throw new ArgumentNullException(nameof(intake));
        }

        /// <inheritdoc />
        public async Task HandleAsync(ChatConnection connection, ChatLink link, ChatEvent chatEvent, ChatSpeaker? speaker, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(link);
            ArgumentNullException.ThrowIfNull(chatEvent);
            if (speaker == null || !ChatLinkService.MayPost(link, speaker.Person.UserId))
            {
                await _Intake.RefuseStrangerAsync(connection, chatEvent, speaker == null ? "The account is not linked." : "The link does not name this person.", ChatIntake.DailyKey(speaker == null ? "link" : "named", chatEvent),
                    speaker == null ? ChatIntake.LinkFirst : ChatIntake.NotNamed, token).ConfigureAwait(false);
                return;
            }

            if (chatEvent.Text.Length == 0)
            {
                chatEvent.State = ChatEventStateEnum.Ignored;
                chatEvent.Note = "It has no text.";
                return;
            }

            ChatPost? opening = chatEvent.ThreadId == null ? null : await _Database.ChatPosts.ReadByMessageAsync(connection.Id, chatEvent.ChannelId, chatEvent.ThreadId, token).ConfigureAwait(false);
            string? lineageId = link.Kind == ChatLinkKindEnum.Lineage ? link.LineageId : opening?.LineageId;
            string body = chatEvent.Text.Length <= AgentMessageService.MaxBodyLength ? chatEvent.Text : chatEvent.Text.Substring(0, AgentMessageService.MaxBodyLength);
            List<string> to = await RecipientsAsync(link, lineageId, body, token).ConfigureAwait(false);
            if (to.Count == 0)
            {
                await _Intake.RefuseAsync(connection, chatEvent, "Nobody to tell.", "nobody:" + chatEvent.Id, "No employee takes part in this work yet. Name one with @ and its handle.", token).ConfigureAwait(false);
                return;
            }

            // It stays in the work it is about. That names no run, so it goes on being a person's message.
            speaker.Caller.LineageId = lineageId;
            try
            {
                AgentMessage message;
                using (ChatFeed.Quiet(link.Id))
                    message = await _Messages.SendAsync(speaker.Caller, new MessageSendRequest { To = to, Body = body }, token).ConfigureAwait(false);
                await _Database.ChatPosts.TryCreateAsync(new ChatPost
                {
                    TenantId = link.TenantId, ConnectionId = connection.Id, LinkId = link.Id, ChannelId = chatEvent.ChannelId, ThreadId = chatEvent.ThreadId, SourceKey = ChatVoice.KeyPrefix + ChatFeedReader.MessageKey(message.Id),
                    Text = body, AuthorName = speaker.Name, LineageId = message.LineageId, MessageThreadId = message.MessageThreadId, State = ChatPostStateEnum.Sent, ProviderMessageId = chatEvent.MessageId, SentUtc = chatEvent.ReceivedUtc
                }, CancellationToken.None).ConfigureAwait(false);
                chatEvent.Note = "Message " + message.Id + " to " + String.Join(", ", message.Recipients.Select(r => r.Name)) + ".";
            }
            catch (Exception ex) when (ex is OrganizationRefusedException || ex is FrozenException || ex is GuardTrippedException || ex is KeyNotFoundException || ex is ArgumentException)
            {
                await _Intake.RefuseAsync(connection, chatEvent, ex.Message, "refused:" + chatEvent.Id, ex.Message, token).ConfigureAwait(false);
            }
        }

        private async Task<List<string>> RecipientsAsync(ChatLink link, string? lineageId, string text, CancellationToken token)
        {
            List<Employee> known = new List<Employee>();
            if (lineageId != null)
            {
                foreach (string id in await _Database.ChatPosts.EnumerateSpeakersAsync(link.Id, lineageId, token).ConfigureAwait(false))
                    if (await _Database.Employees.ReadAsync(link.TenantId, id, token).ConfigureAwait(false) is Employee speaker) known.Add(speaker);
            }

            List<Employee> team = link.EmployeeId == null ? known : await _Database.Employees.EnumerateSubtreeAsync(link.TenantId, link.EmployeeId, token).ConfigureAwait(false);
            List<Employee> builtIn = team.Concat(known).Where(e => e.IsBuiltIn).ToList();
            List<string> named = team.Concat(known).Where(e => Names(text, e.Handle) || EmployeeNameLookup.NamesOf(e, builtIn).Any(n => Names(text, n))).Select(e => e.Id).Distinct(StringComparer.Ordinal).ToList();
            List<string> to = named.Count > 0 ? named : known.Where(e => e.Status == EmployeeStatusEnum.Active && e.RuntimeKind != EmployeeRuntimeKindEnum.Remote).Select(e => e.Id).ToList();
            if (to.Count == 0 && link.EmployeeId != null) to.Add(link.EmployeeId);
            return to.Take(AgentMessageService.MaxRecipients).ToList();
        }

        private static bool Names(string text, string? name)
        {
            if (String.IsNullOrEmpty(name)) return false;
            int at = text.IndexOf("@" + name, StringComparison.OrdinalIgnoreCase);
            int end = at + name.Length + 1;
            return at >= 0 && (end == text.Length || !(Char.IsLetterOrDigit(text[end]) || text[end] == '-' || text[end] == '_'));
        }
    }
}
