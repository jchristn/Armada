namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;

    /// <summary>
    /// The questions of a set in the thread of a chat, one at a time (SU-13). It posts a question, reads a reply, and says in
    /// the thread when the set was closed elsewhere. The answers so far are kept on the open set, and the current question is
    /// the one after them.
    /// </summary>
    public sealed class ChatQuestions
    {
        #region Public-Members

        /// <summary>
        /// A reply that returns to the question before, alone in it.
        /// </summary>
        public const string BackWord = "back";

        /// <summary>
        /// A reply that closes the questions without an answer, alone in it.
        /// </summary>
        public const string DismissWord = "dismiss";

        /// <summary>
        /// The last words of the line below each question.
        /// </summary>
        public const string OtherReplies = "Reply back to return to the question before, or dismiss to close the questions without an answer._";

        /// <summary>
        /// What the thread is told when its questions were dismissed there.
        /// </summary>
        public const string DismissedHere = "The questions are closed without an answer. Write here to go on.";

        /// <summary>
        /// What somebody is told who changes a reply to a question afterwards.
        /// </summary>
        public const string EditedReply = "Armada took this reply as you first wrote it. While the questions are open, reply back to change your answer.";

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ChatOutbox _Outbox;
        private readonly ConcurrentDictionary<string, byte> _ClosingHere = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="outbox">Posts.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ChatQuestions(DatabaseDriver database, ChatOutbox outbox)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Outbox = outbox ?? throw new ArgumentNullException(nameof(outbox));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The line below a question: how to answer it, and the two other replies.
        /// </summary>
        /// <param name="question">Question.</param>
        /// <returns>The line.</returns>
        /// <exception cref="ArgumentNullException">Thrown when question is null.</exception>
        public static string Below(ConversationQuestion question)
        {
            ArgumentNullException.ThrowIfNull(question);
            string how = question.Kind switch
            {
                ConversationQuestionKindEnum.OpenText => "_Reply here in your own words. ",
                ConversationQuestionKindEnum.MultiChoice => "_Reply here with the number of an option, or several with commas between them, or in your own words. ",
                _ => "_Reply here with the number of an option, or in your own words. "
            };
            return how + OtherReplies;
        }

        /// <summary>
        /// Read a reply as the answer to a question: option numbers where the whole reply is that, or else the person's words.
        /// </summary>
        /// <param name="question">Question.</param>
        /// <param name="number">Its number.</param>
        /// <param name="reply">The reply.</param>
        /// <param name="words">What counts as the person's words when it is no choice.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when question or reply is null.</exception>
        public static ConversationQuestionAnswer Read(ConversationQuestion question, int number, string reply, string words)
        {
            ArgumentNullException.ThrowIfNull(question);
            ArgumentNullException.ThrowIfNull(reply);
            int options = ConversationQuestionRules.LabelsOf(question).Count;
            List<int> choices = new List<int>();
            foreach (string part in question.Kind == ConversationQuestionKindEnum.MultiChoice ? reply.Split(',') : new[] { reply })
            {
                if (!Int32.TryParse(part.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int choice) || choice < 1 || choice > options)
                    return new ConversationQuestionAnswer { Question = number, Text = words };
                if (!choices.Contains(choice)) choices.Add(choice);
            }

            choices.Sort();
            return new ConversationQuestionAnswer { Question = number, Choices = choices };
        }

        /// <summary>
        /// The thread of a message: the one it replies in, the one it opens, or the direct messages.
        /// </summary>
        /// <param name="chatEvent">The message.</param>
        /// <returns>The thread id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the message is null.</exception>
        public static string ThreadOf(ChatEvent chatEvent)
        {
            ArgumentNullException.ThrowIfNull(chatEvent);
            return chatEvent.ThreadId ?? (chatEvent.IsDirect ? ChatLink.Direct : chatEvent.MessageId);
        }

        /// <summary>
        /// Post a question of a set in a thread. It is whole also where a channel shows summaries, because options that are cut
        /// cannot be chosen.
        /// </summary>
        /// <param name="set">The set.</param>
        /// <param name="thread">The thread.</param>
        /// <param name="number">Number of the question.</param>
        /// <param name="replyId">The chat event whose reply brings it, or null for the first. One reply brings one question.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The posts; none when this reply brought its question before, or the channel is not linked any more.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set or thread is null.</exception>
        public async Task<List<ChatPost>> PostAsync(ConversationQuestionSet set, ChatThread thread, int number, string? replyId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(set);
            ArgumentNullException.ThrowIfNull(thread);
            if (!await IsLinkedAsync(thread, token).ConfigureAwait(false)) return new List<ChatPost>();
            Employee? employee = set.EmployeeId == null ? null : await _Database.Employees.ReadAsync(set.EmployeeId, token).ConfigureAwait(false);
            Turn? turn = set.TurnId == null ? null : await _Database.Turns.ReadAsync(set.TurnId, token).ConfigureAwait(false);
            return await _Outbox.QueueAsync(new ChatPost
            {
                TenantId = thread.TenantId, ConnectionId = thread.ConnectionId, LinkId = thread.LinkId, ChannelId = thread.ChannelId, ThreadId = thread.ReplyThreadId(),
                SourceKey = FirstKey(set, thread) + (replyId == null ? String.Empty : ":" + replyId), Text = ConversationQuestionText.Ask(set.Questions, number) + "\n\n" + Below(set.Questions[number - 1]),
                EmployeeId = set.EmployeeId, AuthorName = employee?.Name, LineageId = turn?.LineageId, ConversationId = set.ConversationId
            }, ChatShowEnum.Full, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The newest set of the conversation of a thread, if its questions were posted there.
        /// </summary>
        /// <param name="thread">The thread.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The set, open or closed, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when thread is null.</exception>
        public async Task<ConversationQuestionSet?> FindAsync(ChatThread thread, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(thread);
            if (thread.ConversationId == null) return null;
            ConversationQuestionSet? set = await _Database.ConversationQuestions.ReadLatestAsync(thread.TenantId, thread.ConversationId, token).ConfigureAwait(false);
            return set != null && await WasPostedAsync(set, thread, token).ConfigureAwait(false) ? set : null;
        }

        /// <summary>
        /// Whether a reply was written before the thread said that its questions were closed elsewhere. It meant them, so it is
        /// no message of its own.
        /// </summary>
        /// <param name="set">The closed set, posted in the thread.</param>
        /// <param name="thread">The thread.</param>
        /// <param name="chatEvent">The reply.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it came too late.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<bool> IsTooLateAsync(ConversationQuestionSet set, ChatThread thread, ChatEvent chatEvent, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(set);
            ArgumentNullException.ThrowIfNull(thread);
            ArgumentNullException.ThrowIfNull(chatEvent);
            if (await _Database.ChatPosts.ReadBySourceAsync(thread.ConnectionId, DismissedKey(set, thread), token).ConfigureAwait(false) != null) return false;
            if (set.AnswerMessageId != null)
            {
                List<ChatEvent> closing = await _Database.ChatEvents.EnumerateByMessagesAsync(new List<string> { set.AnswerMessageId }, token).ConfigureAwait(false);
                if (closing.Any(e => e.ConnectionId == thread.ConnectionId && e.ChannelId == thread.ChannelId && ThreadOf(e) == thread.ThreadId)) return false;
            }

            ChatPost? told = await _Database.ChatPosts.ReadBySourceAsync(thread.ConnectionId, ClosedKey(set, thread), token).ConfigureAwait(false);
            if (told == null || told.State == ChatPostStateEnum.Waiting || told.State == ChatPostStateEnum.Sending) return true;
            return told.SentUtc > chatEvent.ReceivedUtc;
        }

        /// <summary>
        /// Say once in a thread that its questions were closed elsewhere, and how.
        /// </summary>
        /// <param name="set">The closed set.</param>
        /// <param name="thread">The thread.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set or thread is null.</exception>
        public Task SayClosedAsync(ConversationQuestionSet set, ChatThread thread, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(set);
            ArgumentNullException.ThrowIfNull(thread);
            string how = set.State switch
            {
                ConversationQuestionStateEnum.Answered => "These questions were answered in Armada.",
                ConversationQuestionStateEnum.Superseded => "These questions were closed by a message written in Armada.",
                ConversationQuestionStateEnum.Dismissed => "These questions were dismissed in Armada.",
                _ => "These questions no longer wait: their conversation was deleted in Armada."
            };
            return SayAsync(set, thread, ClosedKey(set, thread), how + " A reply to them no longer counts. Write here again to send a new message.", token);
        }

        /// <summary>
        /// Say in a thread that its questions were dismissed by a reply there.
        /// </summary>
        /// <param name="set">The set.</param>
        /// <param name="thread">The thread.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set or thread is null.</exception>
        public Task SayDismissedAsync(ConversationQuestionSet set, ChatThread thread, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(set);
            ArgumentNullException.ThrowIfNull(thread);
            return SayAsync(set, thread, DismissedKey(set, thread), DismissedHere, token);
        }

        /// <summary>
        /// A reply in the thread is about to close a set, so the thread need not be told. Call <see cref="NotClosing"/> when it
        /// did not.
        /// </summary>
        /// <param name="questionSetId">Set id.</param>
        public void Closing(string questionSetId)
        {
            _ClosingHere[questionSetId] = 0;
        }

        /// <summary>
        /// The reply did not close the set.
        /// </summary>
        /// <param name="questionSetId">Set id.</param>
        public void NotClosing(string questionSetId)
        {
            _ClosingHere.TryRemove(questionSetId, out _);
        }

        /// <summary>
        /// Tell the threads that show a set that it no longer waits, unless a reply there closed it.
        /// </summary>
        /// <param name="set">The set. It is still Open when its conversation was deleted.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set is null.</exception>
        public async Task OnClosedAsync(ConversationQuestionSet set, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(set);
            if (_ClosingHere.TryRemove(set.Id, out _)) return;
            foreach (ChatThread thread in await _Database.ChatThreads.EnumerateByConversationAsync(set.ConversationId, token).ConfigureAwait(false))
            {
                if (await WasPostedAsync(set, thread, token).ConfigureAwait(false)) await SayClosedAsync(set, thread, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// The number of the current question: the one after the answers that are kept.
        /// </summary>
        /// <param name="set">The open set.</param>
        /// <param name="kept">The kept answers.</param>
        /// <returns>The number.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set or kept is null.</exception>
        public static int Current(ConversationQuestionSet set, IReadOnlyList<ConversationQuestionAnswer> kept)
        {
            ArgumentNullException.ThrowIfNull(kept);
            return ConversationQuestionSteps.Restore(set, kept, kept.Count + 1);
        }

        /// <summary>
        /// Settle a reply that the Admiral was handling when it stopped: post the current question again, which is the next one
        /// when the reply was kept and the same one when it was not. A reply that closed the set is left to the turn that reads
        /// it, and one that came too late is told so.
        /// </summary>
        /// <param name="chatEvent">The reply. Its state and note are set here when it was the last answer.</param>
        /// <param name="speaker">Who wrote it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it was no reply to questions.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<bool> RecoverAsync(ChatEvent chatEvent, ChatSpeaker speaker, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(chatEvent);
            ArgumentNullException.ThrowIfNull(speaker);
            if (chatEvent.Kind != ChatEventKindEnum.Message) return false;
            ChatThread? thread = await _Database.ChatThreads.ReadAsync(chatEvent.ConnectionId, chatEvent.ChannelId, ThreadOf(chatEvent), token).ConfigureAwait(false);
            ConversationQuestionSet? set = thread == null ? null : await FindAsync(thread, token).ConfigureAwait(false);
            if (set == null) return false;
            if (set.State == ConversationQuestionStateEnum.Open)
            {
                List<ConversationQuestionAnswer> kept = await _Database.ConversationQuestions.ReadKeptAnswersAsync(set.TenantId, set.Id, token).ConfigureAwait(false);
                await PostAsync(set, thread!, Current(set, kept), chatEvent.Id, token).ConfigureAwait(false);
                return true;
            }

            bool own = set.ClosedByUserId == speaker.Person.UserId && set.ClosedUtc >= chatEvent.ReceivedUtc;
            if (own && set.State == ConversationQuestionStateEnum.Answered && set.AnswerMessageId != null)
            {
                // It was the last answer. Known as its message, the answer of its turn comes back to this thread.
                chatEvent.State = ChatEventStateEnum.Handled;
                chatEvent.Note = null;
                chatEvent.UserId = speaker.Person.UserId;
                chatEvent.ConversationId = set.ConversationId;
                chatEvent.ConversationMessageId = set.AnswerMessageId;
                return true;
            }

            if (!await IsTooLateAsync(set, thread!, chatEvent, token).ConfigureAwait(false)) return false;
            await SayClosedAsync(set, thread!, token).ConfigureAwait(false);
            return true;
        }

        #endregion

        #region Private-Methods

        private static string FirstKey(ConversationQuestionSet set, ChatThread thread)
        {
            return "question:" + set.Id + ":" + thread.Id;
        }

        private static string ClosedKey(ConversationQuestionSet set, ChatThread thread)
        {
            return "question-closed:" + set.Id + ":" + thread.Id;
        }

        private static string DismissedKey(ConversationQuestionSet set, ChatThread thread)
        {
            return "question-dismissed:" + set.Id + ":" + thread.Id;
        }

        // A question that the service never took was seen by nobody.
        private async Task<bool> WasPostedAsync(ConversationQuestionSet set, ChatThread thread, CancellationToken token)
        {
            ChatPost? first = await _Database.ChatPosts.ReadBySourceAsync(thread.ConnectionId, FirstKey(set, thread), token).ConfigureAwait(false);
            return first != null && first.State != ChatPostStateEnum.Undelivered;
        }

        private async Task<bool> IsLinkedAsync(ChatThread thread, CancellationToken token)
        {
            return (await _Database.ChatLinks.ReadAsync(thread.TenantId, thread.LinkId, token).ConfigureAwait(false))?.Enabled == true;
        }

        private async Task SayAsync(ConversationQuestionSet set, ChatThread thread, string key, string text, CancellationToken token)
        {
            if (!await IsLinkedAsync(thread, token).ConfigureAwait(false)) return;
            await _Outbox.QueueAsync(new ChatPost
            {
                TenantId = thread.TenantId, ConnectionId = thread.ConnectionId, LinkId = thread.LinkId, ChannelId = thread.ChannelId, ThreadId = thread.ReplyThreadId(),
                SourceKey = key, Text = text, ConversationId = set.ConversationId
            }, ChatShowEnum.Full, token).ConfigureAwait(false);
        }

        #endregion
    }
}
