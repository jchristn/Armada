namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// What arrives from a chat (AG-16.13). An event is stored first, under a key that is unique in its connection, and the
    /// provider is told then, so nothing is lost and nothing is handled twice. The Admiral that holds the connection handles
    /// the stored events in their order. Armada's own posts and those of other apps are ignored, and so is everything in a
    /// channel without a link: it is not stored at all.
    /// </summary>
    public sealed class ChatIntake
    {
        #region Public-Members

        /// <summary>
        /// What a message means, by the kind of the link it came through.
        /// </summary>
        public Dictionary<ChatLinkKindEnum, IChatMessageHandler> Handlers { get; } = new Dictionary<ChatLinkKindEnum, IChatMessageHandler>();

        /// <summary>
        /// Says whether something freezes a link, or null when nothing can.
        /// </summary>
        public IFreezeGate? Freezes { get; set; } = null;

        /// <summary>
        /// Called after an event was stored, with its connection, so that it is handled at once.
        /// </summary>
        public Action<string>? OnStored { get; set; } = null;

        /// <summary>
        /// Names the people of messages, or null to leave their ids.
        /// </summary>
        public ChatNames? Names { get; set; } = null;

        /// <summary>
        /// The questions in the threads, or null when none are asked there. After a stop the open one is posted again.
        /// </summary>
        public ChatQuestions? Questions { get; set; } = null;

        /// <summary>
        /// Starts the triggers of the kind Chat, or null when there are none.
        /// </summary>
        public IChatTriggers? Triggers { get; set; } = null;

        /// <summary>
        /// Longest text that is kept. Both providers send less.
        /// </summary>
        public const int MaxTextLength = 32000;

        /// <summary>
        /// What somebody from outside is told.
        /// </summary>
        public const string LinkFirst = "I do not know who you are in Armada, so I did not act on this. To link your account, open Armada, go to Settings > Integrations > Chat, choose Get a code, and send it to me in a direct message.";

        /// <summary>
        /// What a linked person is told whom the channel's link does not name.
        /// </summary>
        public const string NotNamed = "Only the people that an admin named may give work in this channel. Ask an admin to add you to its link in Armada.";

        #endregion

        #region Private-Members

        private const string _Header = "[ChatIntake] ";
        private const int _Batch = 50;
        private readonly DatabaseDriver _Database;
        private readonly ChatPeopleService _People;
        private readonly ChatOutbox _Outbox;
        private readonly TimeProvider _Time;
        private readonly LoggingModule _Logging;
        private readonly OfficeService _Offices;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="people">Says who a chat account is.</param>
        /// <param name="outbox">Posts the answers.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument other than the clock is null.</exception>
        public ChatIntake(DatabaseDriver database, ChatPeopleService people, ChatOutbox outbox, TimeProvider? time, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _People = people ?? throw new ArgumentNullException(nameof(people));
            _Outbox = outbox ?? throw new ArgumentNullException(nameof(outbox));
            _Time = time ?? TimeProvider.System;
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Offices = new OfficeService(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Store what arrived, if Armada listens there. Any Admiral may call it.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="incoming">What arrived.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The event, or null when there is nothing to handle: it is Armada's own, a repeat, or not listened to.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<ChatEvent?> AcceptAsync(ChatConnection connection, ChatIncoming incoming, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(incoming);
            if (incoming.IsOwn || incoming.IsBot || incoming.ChannelId.Length == 0 || incoming.MessageId.Length == 0) return null;
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            if (incoming.Kind == ChatEventKindEnum.Action) return await AcceptActionAsync(connection, incoming, now, token).ConfigureAwait(false);
            if (incoming.Kind != ChatEventKindEnum.Message)
            {
                await MarkAsync(connection, incoming, now, token).ConfigureAwait(false);
                return null;
            }

            if (await _Database.ChatPosts.IsOwnAsync(connection.Id, incoming.ChannelId, incoming.MessageId, token).ConfigureAwait(false)) return null;
            string? code = incoming.IsDirect ? ChatPeopleService.ReadCode(incoming.Text) : null;
            ChatLink? link = await FindLinkAsync(connection.Id, incoming.ChannelId, incoming.IsDirect, token).ConfigureAwait(false);
            if (code == null && !Listens(link, incoming) && !await IsInFeedThreadAsync(link, incoming, token).ConfigureAwait(false) && !await HasTriggersAsync(link, incoming, token).ConfigureAwait(false)) return null;

            ChatEvent chatEvent = new ChatEvent
            {
                TenantId = connection.TenantId, ConnectionId = connection.Id, EventKey = "message:" + incoming.ChannelId + ":" + incoming.MessageId, Kind = incoming.Kind,
                ChannelId = incoming.ChannelId, ThreadId = incoming.ThreadId, MessageId = incoming.MessageId, IsDirect = incoming.IsDirect, AccountId = incoming.AccountId,
                AccountName = incoming.AccountName, Text = code == null ? Clip(incoming.Text) : ChatPeopleService.LinkWord + " (code removed)", Mentioned = incoming.Mentioned,
                HasFiles = incoming.HasFiles, LinkId = link?.Id, ReceivedUtc = now
            };
            if (code != null)
            {
                chatEvent.State = ChatEventStateEnum.Handled;
                chatEvent.HandledUtc = now;
            }
            else if (link != null && await IsFrozenAsync(link, token).ConfigureAwait(false) && !await IsHeardAsync(connection, link, chatEvent, token).ConfigureAwait(false))
            {
                // What is said to Armada during a freeze is not kept and never done later. What an employee only hears waits for it.
                chatEvent.State = ChatEventStateEnum.Refused;
                chatEvent.Text = String.Empty;
                chatEvent.Note = "A freeze stopped listening.";
                chatEvent.HandledUtc = now;
            }

            if (!await _Database.ChatEvents.TryCreateAsync(chatEvent, token).ConfigureAwait(false)) return null;
            await _Database.ChatConnections.RecordEventAsync(connection.Id, incoming.ServiceUrl, now, token).ConfigureAwait(false);
            if (chatEvent.HandledUtc != null) ChatTelemetry.Received(connection.Provider, chatEvent);
            if (code != null && incoming.AccountId != null)
            {
                string answer = await _People.ClaimAsync(connection, incoming.AccountId, incoming.AccountName, code, incoming.ChannelId, token).ConfigureAwait(false);
                await ReplyAsync(connection, chatEvent, "code:" + chatEvent.Id, answer, token).ConfigureAwait(false);
            }

            if (chatEvent.State == ChatEventStateEnum.Received) OnStored?.Invoke(connection.Id);
            return chatEvent;
        }

        /// <summary>
        /// Handle the stored events of a connection, oldest first. Only the Admiral that holds it calls this.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were handled.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the connection is null.</exception>
        public Task<int> ProcessAsync(ChatConnection connection, CancellationToken token = default)
        {
            return ProcessAsync(connection, null, token);
        }

        /// <summary>
        /// Handle the stored events of a connection, oldest first, and put names in them.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="connector">Asks the provider for names, or null for none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were handled.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the connection is null.</exception>
        public async Task<int> ProcessAsync(ChatConnection connection, IChatConnector? connector, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            int handled = 0;
            foreach (ChatEvent chatEvent in await _Database.ChatEvents.EnumerateReceivedAsync(connection.Id, _Batch, token).ConfigureAwait(false))
            {
                if (!await _Database.ChatEvents.ClaimAsync(chatEvent.Id, token).ConfigureAwait(false)) continue;
                chatEvent.State = ChatEventStateEnum.Handling;
                try
                {
                    if (connector != null && Names != null) await Names.NameAsync(connection, connector, chatEvent, token).ConfigureAwait(false);
                    await HandleAsync(connection, chatEvent, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + "event " + chatEvent.Id + " failed: " + ex.ToString());
                    chatEvent.State = ChatEventStateEnum.Refused;
                    chatEvent.Note = "Armada could not handle it.";
                    if (chatEvent.IsDirect || chatEvent.Mentioned || chatEvent.ThreadId != null) await ReplyAsync(connection, chatEvent, "failed:" + chatEvent.Id, "Armada could not take this message. Look in Armada before you write it again.", token).ConfigureAwait(false);
                }

                if (chatEvent.State == ChatEventStateEnum.Handling) chatEvent.State = ChatEventStateEnum.Handled;
                chatEvent.HandledUtc = chatEvent.State == ChatEventStateEnum.Heard ? null : _Time.GetUtcNow().UtcDateTime;
                await _Database.ChatEvents.UpdateAsync(chatEvent, CancellationToken.None).ConfigureAwait(false);
                ChatTelemetry.Received(connection.Provider, chatEvent);
                handled++;
            }

            return handled;
        }

        /// <summary>
        /// Settle the events that an Admiral had begun to handle when it stopped. They are not handled again, because what they
        /// asked for may have been started. Their writers are told; in the thread of open questions the current one is posted again. What an employee only hears starts nothing twice, so it is
        /// looked at again.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the connection is null.</exception>
        public async Task<int> RecoverAsync(ChatConnection connection, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            List<ChatEvent> cut = await _Database.ChatEvents.EnumerateHandlingAsync(connection.Id, token).ConfigureAwait(false);
            foreach (ChatEvent chatEvent in cut)
            {
                if (chatEvent.ConversationMessageId == null && !chatEvent.IsDirect)
                {
                    ChatLink? link = await FindLinkAsync(connection.Id, chatEvent.ChannelId, false, token).ConfigureAwait(false);
                    if (link == null && !chatEvent.Mentioned || link != null && await IsHeardAsync(connection, link, chatEvent, token).ConfigureAwait(false))
                    {
                        chatEvent.State = ChatEventStateEnum.Received;
                        await _Database.ChatEvents.UpdateAsync(chatEvent, token).ConfigureAwait(false);
                        continue;
                    }
                }

                chatEvent.HandledUtc = _Time.GetUtcNow().UtcDateTime;
                if (chatEvent.ConversationMessageId != null)
                {
                    // It was said. The turn that reads it answers.
                    chatEvent.State = ChatEventStateEnum.Handled;
                    await _Database.ChatEvents.UpdateAsync(chatEvent, token).ConfigureAwait(false);
                    ChatTelemetry.Received(connection.Provider, chatEvent);
                    continue;
                }

                chatEvent.State = ChatEventStateEnum.Refused;
                chatEvent.Note = "The Admiral stopped while it handled this.";
                ChatSpeaker? speaker = Questions == null ? null : await _People.FindAsync(connection, chatEvent.AccountId, token).ConfigureAwait(false);
                if (speaker == null || !await Questions!.RecoverAsync(chatEvent, speaker, token).ConfigureAwait(false))
                    await ReplyAsync(connection, chatEvent, "failed:" + chatEvent.Id, "Armada stopped while it read this message. Look in Armada before you write it again.", token).ConfigureAwait(false);
                await _Database.ChatEvents.UpdateAsync(chatEvent, token).ConfigureAwait(false);
                ChatTelemetry.Received(connection.Provider, chatEvent);
            }

            return cut.Count;
        }

        /// <summary>
        /// Answer a message as Armada itself, in its thread.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="chatEvent">The message.</param>
        /// <param name="key">Source key: the same key answers once.</param>
        /// <param name="text">Text.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the connection or the event is null.</exception>
        public Task ReplyAsync(ChatConnection connection, ChatEvent chatEvent, string key, string text, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(chatEvent);
            return _Outbox.QueueAsync(new ChatPost
            {
                TenantId = connection.TenantId, ConnectionId = connection.Id, LinkId = chatEvent.LinkId, ChannelId = chatEvent.ChannelId,
                ThreadId = chatEvent.ThreadId ?? (chatEvent.IsDirect ? null : chatEvent.MessageId), SourceKey = key, Text = text
            }, ChatShowEnum.Full, token);
        }

        /// <summary>
        /// Refuse a message and say why in its thread.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="chatEvent">The message.</param>
        /// <param name="note">Why, for the record.</param>
        /// <param name="key">Source key of the answer, so that it is given once.</param>
        /// <param name="answer">What the person is told.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the connection or the event is null.</exception>
        public async Task RefuseAsync(ChatConnection connection, ChatEvent chatEvent, string note, string key, string answer, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(chatEvent);
            chatEvent.State = ChatEventStateEnum.Refused;
            chatEvent.Note = note;
            await ReplyAsync(connection, chatEvent, key, answer, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Refuse a message of somebody whom the link does not let in (not linked, not named, not in the office), say why
        /// in its thread, and keep nothing of what they wrote.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="chatEvent">The message.</param>
        /// <param name="note">Why, for the record.</param>
        /// <param name="key">Source key of the answer, so that it is given once.</param>
        /// <param name="answer">What the person is told.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the connection or the event is null.</exception>
        public async Task RefuseStrangerAsync(ChatConnection connection, ChatEvent chatEvent, string note, string key, string answer, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(chatEvent);
            chatEvent.Text = String.Empty;
            await RefuseAsync(connection, chatEvent, note, key, answer, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The key of something an account is told once a day.
        /// </summary>
        /// <param name="what">What it is told.</param>
        /// <param name="chatEvent">A message of the account.</param>
        /// <returns>The key.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the event is null.</exception>
        public static string DailyKey(string what, ChatEvent chatEvent)
        {
            ArgumentNullException.ThrowIfNull(chatEvent);
            return what + ":" + chatEvent.AccountId + ":" + chatEvent.ChannelId + ":" + chatEvent.ReceivedUtc.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        }

        #endregion

        #region Private-Methods

        private async Task HandleAsync(ChatConnection connection, ChatEvent chatEvent, CancellationToken token)
        {
            ChatSpeaker? speaker = await _People.FindAsync(connection, chatEvent.AccountId, token).ConfigureAwait(false);
            ChatLink? link = chatEvent.Kind == ChatEventKindEnum.Action ? (chatEvent.LinkId == null ? null : await _Database.ChatLinks.ReadAsync(connection.TenantId, chatEvent.LinkId, token).ConfigureAwait(false))
                : await FindLinkAsync(connection.Id, chatEvent.ChannelId, chatEvent.IsDirect, token).ConfigureAwait(false);
            chatEvent.UserId = speaker?.Person.UserId;
            chatEvent.LinkId = link?.Id;
            if (link == null || !link.Enabled || !Handlers.TryGetValue(link.Kind, out IChatMessageHandler? handler))
            {
                chatEvent.State = ChatEventStateEnum.Ignored;
                chatEvent.Note = link == null || !link.Enabled ? "The channel is not linked any more." : "Nothing in Armada answers in a channel of this kind.";
                return;
            }

            if (await IsHeardAsync(connection, link, chatEvent, token).ConfigureAwait(false)) await HearAsync(link, chatEvent, speaker, token).ConfigureAwait(false);
            else await handler.HandleAsync(connection, link, chatEvent, speaker, token).ConfigureAwait(false);
            if (speaker != null) await _Database.ChatPeople.TouchAsync(speaker.Person.Id, _Time.GetUtcNow().UtcDateTime, chatEvent.IsDirect ? chatEvent.ChannelId : null, token).ConfigureAwait(false);
        }

        // A click counts for the card that Armada posted in that channel, and for no other value that somebody sends.
        private async Task<ChatEvent?> AcceptActionAsync(ChatConnection connection, ChatIncoming incoming, DateTime now, CancellationToken token)
        {
            ChatClick? click = ChatClick.Read(incoming.Text);
            if (click == null || String.IsNullOrEmpty(incoming.ActionId)) return null;
            ChatPost? post = await _Database.ChatPosts.ReadAsync(connection.TenantId, click.PostId, token).ConfigureAwait(false);
            if (post?.Card == null || post.LinkId == null || post.ConnectionId != connection.Id || post.ChannelId != incoming.ChannelId || post.ProviderMessageId == null) return null;
            ChatLink? link = await _Database.ChatLinks.ReadAsync(connection.TenantId, post.LinkId, token).ConfigureAwait(false);
            if (link == null || !link.Enabled || await IsFrozenAsync(link, token).ConfigureAwait(false)) return null;
            ChatEvent chatEvent = new ChatEvent
            {
                TenantId = connection.TenantId, ConnectionId = connection.Id, EventKey = "action:" + incoming.ChannelId + ":" + incoming.ActionId, Kind = ChatEventKindEnum.Action, ChannelId = incoming.ChannelId, ThreadId = post.ThreadId,
                MessageId = post.ProviderMessageId, IsDirect = link.ChannelId == ChatLink.Direct, AccountId = incoming.AccountId, AccountName = incoming.AccountName, Text = incoming.Text, Mentioned = true, LinkId = post.LinkId, ReceivedUtc = now
            };
            if (!await _Database.ChatEvents.TryCreateAsync(chatEvent, token).ConfigureAwait(false)) return null;
            await _Database.ChatConnections.RecordEventAsync(connection.Id, incoming.ServiceUrl, now, token).ConfigureAwait(false);
            OnStored?.Invoke(connection.Id);
            return chatEvent;
        }

        // An edit or a deletion changes nothing that Armada already did. It is noted on the message, and an edit is answered once.
        private async Task MarkAsync(ChatConnection connection, ChatIncoming incoming, DateTime now, CancellationToken token)
        {
            ChatEvent? original = await _Database.ChatEvents.ReadMessageAsync(connection.Id, incoming.ChannelId, incoming.MessageId, token).ConfigureAwait(false);
            if (original != null && original.State == ChatEventStateEnum.Heard)
            {
                string? text = incoming.Kind == ChatEventKindEnum.Deleted ? null : Clip(incoming.Text);
                if (text == null || !String.Equals(text, original.Text, StringComparison.Ordinal)) await _Database.ChatEvents.TryEditHeardAsync(original.Id, text, now, token).ConfigureAwait(false);
                return;
            }

            // A reply to a question is no message of the conversation before the last one is answered.
            if (original == null || original.State != ChatEventStateEnum.Handled || (original.ConversationMessageId == null && original.ConversationId == null)) return;
            if (incoming.Kind == ChatEventKindEnum.Deleted)
            {
                if (original.DeletedUtc != null) return;
                original.DeletedUtc = now;
                await _Database.ChatEvents.UpdateAsync(original, token).ConfigureAwait(false);
                return;
            }

            // Slack reports a change when it adds the preview of a link, and the words are the same then.
            if (String.Equals(Clip(incoming.Text), original.Text, StringComparison.Ordinal)) return;
            bool first = original.EditedUtc == null;
            original.EditedUtc = now;
            await _Database.ChatEvents.UpdateAsync(original, token).ConfigureAwait(false);
            if (first) await ReplyAsync(connection, original, "edited:" + original.Id, original.ConversationMessageId == null ? ChatQuestions.EditedReply : "Armada took this message as you first wrote it. Write a new message to change or add something.", token).ConfigureAwait(false);
        }

        private async Task<ChatLink?> FindLinkAsync(string connectionId, string channelId, bool isDirect, CancellationToken token)
        {
            List<ChatLink> links = await _Database.ChatLinks.EnumerateByChannelAsync(connectionId, isDirect ? ChatLink.Direct : channelId, token).ConfigureAwait(false);
            return links.FirstOrDefault(l => l.Kind == ChatLinkKindEnum.Office) ?? links.FirstOrDefault();
        }

        private static bool Listens(ChatLink? link, ChatIncoming incoming)
        {
            return link != null && link.Enabled && (incoming.IsDirect || incoming.Mentioned || link.Listen == ChatListenEnum.Everything);
        }

        // A channel that is linked for mentions only is read in full when a trigger names it.
        private async Task<bool> HasTriggersAsync(ChatLink? link, ChatIncoming incoming, CancellationToken token)
        {
            return Triggers != null && link != null && link.Enabled && link.Kind == ChatLinkKindEnum.Office && !incoming.IsDirect && await Triggers.AnyAsync(link, token).ConfigureAwait(false);
        }

        // Whether the employee of an office only hears a message: nobody said it to Armada, or somebody did who is not linked and
        // whom the link lets wake the employee. A reply of a linked person in the thread of a conversation goes on in it, and one
        // to what Armada posted is said to Armada.
        private async Task<bool> IsHeardAsync(ChatConnection connection, ChatLink link, ChatEvent chatEvent, CancellationToken token)
        {
            if (!link.Enabled || link.Kind != ChatLinkKindEnum.Office || chatEvent.IsDirect || chatEvent.Kind != ChatEventKindEnum.Message) return false;
            bool linked = await _People.FindAsync(connection, chatEvent.AccountId, token).ConfigureAwait(false) != null;
            if (chatEvent.Mentioned) return !linked && link.OutsidersMayWake;
            if (!linked || chatEvent.ThreadId == null) return true;
            ChatThread? thread = await _Database.ChatThreads.ReadAsync(connection.Id, chatEvent.ChannelId, chatEvent.ThreadId, token).ConfigureAwait(false);
            if (thread?.ConversationId != null && thread.LinkId == link.Id) return false;
            return !await _Database.ChatPosts.IsOwnAsync(connection.Id, chatEvent.ChannelId, chatEvent.ThreadId, token).ConfigureAwait(false);
        }

        // What the link does not allow is not kept, and nobody is told: it was not said to Armada.
        private async Task HearAsync(ChatLink link, ChatEvent chatEvent, ChatSpeaker? speaker, CancellationToken token)
        {
            bool allowed = link.OutsidersMayWake
                || (speaker != null && ChatLinkService.MayPost(link, speaker.Person.UserId) && await _Offices.ReadConversableAsync(speaker.Caller, link.EmployeeId, token).ConfigureAwait(false) != null);
            if (!allowed || (chatEvent.Text.Length == 0 && !chatEvent.HasFiles))
            {
                Ignore(chatEvent, allowed ? "It has no text." : "The link does not let this person wake the employee.");
                return;
            }

            bool listens = link.Listen == ChatListenEnum.Everything || chatEvent.Mentioned;
            ChatTriggerResult fired = Triggers == null ? new ChatTriggerResult() : await Triggers.FireAsync(link, chatEvent, token).ConfigureAwait(false);
            if (listens && !fired.WakesListener) chatEvent.State = ChatEventStateEnum.Heard;
            else if (!fired.Any) Ignore(chatEvent, "No trigger takes it.");
            if (fired.Any) chatEvent.Note = "It fired a trigger.";
        }

        private static void Ignore(ChatEvent chatEvent, string note)
        {
            chatEvent.State = ChatEventStateEnum.Ignored;
            chatEvent.Text = String.Empty;
            chatEvent.Note = note;
        }

        // In a feed the thread says who is meant, so an answer there needs no mention.
        private async Task<bool> IsInFeedThreadAsync(ChatLink? link, ChatIncoming incoming, CancellationToken token)
        {
            return link != null && link.Enabled && incoming.ThreadId != null && (link.Kind == ChatLinkKindEnum.TeamFeed || link.Kind == ChatLinkKindEnum.Lineage)
                && await _Database.ChatPosts.IsOwnAsync(link.ConnectionId, incoming.ChannelId, incoming.ThreadId, token).ConfigureAwait(false);
        }

        private async Task<bool> IsFrozenAsync(ChatLink link, CancellationToken token)
        {
            return Freezes != null && await Freezes.FindHoldAsync(link.TenantId, link.EmployeeId, link.LineageId, token).ConfigureAwait(false) != null;
        }

        private static string Clip(string? text)
        {
            string trimmed = (text ?? String.Empty).Trim();
            return trimmed.Length <= MaxTextLength ? trimmed : trimmed.Substring(0, MaxTextLength);
        }

        #endregion
    }
}
