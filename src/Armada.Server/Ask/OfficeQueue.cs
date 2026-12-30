namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using SyslogLogging;

    /// <summary>
    /// What waits for an executive's next turn, stored in its inbox: messages of people, notes of Armada and notices of work
    /// that ended. An item is Pending until a running turn is handed it, Delivered while the turn holds it and Done when the
    /// turn disposed of it, so a stop of the Admiral at any point loses none of them.
    /// </summary>
    /// <remarks>Thread safe. What reads the queue and then starts or fills a turn holds <see cref="LockAsync"/>.</remarks>
    public sealed class OfficeQueue
    {
        #region Public-Members

        /// <summary>
        /// Most messages that can wait in one conversation.
        /// </summary>
        public const int MaxWaiting = 50;

        /// <summary>
        /// How often a note or a notice is handed to a turn before Armada gives up on it.
        /// </summary>
        public const int MaxDeliveries = EmployeeInboxService.MaxDeliveries;

        /// <summary>
        /// The longest a part of a manager's work waits for the other parts before it is reported alone.
        /// </summary>
        public static readonly TimeSpan MaxPartsWait = TimeSpan.FromMinutes(30);

        /// <summary>
        /// Clock that says when a returned item is due again.
        /// </summary>
        public TimeProvider Time
        {
            get => _Time;
            set => _Time = value ?? TimeProvider.System;
        }

        /// <summary>
        /// Returns the items of a failed turn for redelivery, or sends them to the manager after their last delivery (AG-5.3).
        /// Null marks them Failed, as 1.x did.
        /// </summary>
        public EmployeeInboxService? Returns { get; set; } = null;

        #endregion

        #region Private-Members

        private static readonly TimeSpan _GivenOutTogether = TimeSpan.FromMinutes(10);
        private readonly string _Header = "[OfficeQueue] ";
        private readonly DatabaseDriver _Database;
        private readonly ConversationService _Conversations;
        private readonly LoggingModule _Logging;
        private readonly SemaphoreSlim[] _Gates = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1)).ToArray();
        private TimeProvider _Time = TimeProvider.System;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="conversations">Conversation service.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public OfficeQueue(DatabaseDriver database, ConversationService conversations, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Hold a conversation's queue. Dispose of the result to let go.
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The hold.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversationId is null.</exception>
        public async Task<IDisposable> LockAsync(string conversationId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversationId);
            SemaphoreSlim gate = _Gates[(int)((uint)conversationId.GetHashCode(StringComparison.Ordinal) % (uint)_Gates.Length)];
            await gate.WaitAsync(token).ConfigureAwait(false);
            return new OfficeQueueHold(gate);
        }

        /// <summary>
        /// Store a person's message and its place in the queue.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="message">The message.</param>
        /// <param name="showThinking">Whether the person wants to see the thinking of the answer.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="note">What the turn is told beside the message, or null.</param>
        /// <returns>The stored item.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation or message is null.</exception>
        public async Task<EmployeeInboxItem> FileMessageAsync(Conversation conversation, ConversationMessage message, bool showThinking, CancellationToken token = default, string? note = null)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            ArgumentNullException.ThrowIfNull(message);
            // The item first: one whose message never arrived is dropped, while a message without one would wait for ever.
            EmployeeInboxItem item = New(conversation, InboxItemKindEnum.Message);
            item.MessageId = message.Id;
            item.SenderUserId = message.UserId;
            item.ShowThinking = showThinking;
            item.Body = note;
            await _Database.EmployeeInbox.TryCreateAsync(item, token).ConfigureAwait(false);
            CrashPoints.Hit(CrashPointNames.InboxItemFiled);
            await _Conversations.AppendMessageAsync(conversation, message, false, null, token).ConfigureAwait(false);
            CrashPoints.Hit(CrashPointNames.InboxMessageStored);
            return item;
        }

        /// <summary>
        /// Put the answer to questions in the conversation as the message of the person who gave it, and in the queue. Safe to
        /// repeat: after a stop in between, <see cref="ResumeAsync"/> does it again.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="set">The answered set.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation or set is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the set has no answer.</exception>
        public async Task FileAnswerAsync(Conversation conversation, ConversationQuestionSet set, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            ArgumentNullException.ThrowIfNull(set);
            if (set.State != ConversationQuestionStateEnum.Answered || String.IsNullOrEmpty(set.AnswerMessageId)) throw new ArgumentException(set.Id + " has no answer.", nameof(set));
            // The message first: the set remembers that its answer is not filed, and an item without its message would be dropped.
            if (await _Database.ConversationMessages.ReadAsync(set.TenantId, set.AnswerMessageId, token).ConfigureAwait(false) == null)
            {
                await _Conversations.AppendMessageAsync(conversation, new ConversationMessage
                {
                    Id = set.AnswerMessageId,
                    UserId = set.ClosedByUserId,
                    Role = ConversationMessageRoleEnum.User,
                    ContentText = ConversationQuestionText.Answer(set.Questions, set.Answers)
                }, false, null, token).ConfigureAwait(false);
            }

            EmployeeInboxItem item = New(conversation, InboxItemKindEnum.Message);
            item.MessageId = set.AnswerMessageId;
            item.SenderUserId = set.ClosedByUserId;
            item.DedupeKey = "question-answer:" + set.Id;
            await _Database.EmployeeInbox.TryCreateAsync(item, token).ConfigureAwait(false);
            await _Database.ConversationQuestions.MarkAnswerFiledAsync(set.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Store something Armada tells the executive in a conversation.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="note">What it is told.</param>
        /// <param name="dedupeKey">Key under which it is told once, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when a note with this key was stored before.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation is null, or note is null or empty.</exception>
        public async Task<bool> FileNoteAsync(Conversation conversation, string note, string? dedupeKey, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            if (String.IsNullOrWhiteSpace(note)) throw new ArgumentNullException(nameof(note));
            EmployeeInboxItem item = New(conversation, InboxItemKindEnum.Note);
            item.Body = note.Trim();
            item.DedupeKey = dedupeKey;
            bool stored = await _Database.EmployeeInbox.TryCreateAsync(item, token).ConfigureAwait(false);
            if (stored) CrashPoints.Hit(CrashPointNames.InboxItemFiled);
            return stored;
        }

        /// <summary>
        /// Store a note that its sender prepared: who sent it, in which lineage, under which key. It becomes a note of this
        /// conversation.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="note">The note. Its kind, conversation and employee are set here.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when a note with its key was stored before.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation or note is null, or the note has no body.</exception>
        public async Task<bool> FileNoteAsync(Conversation conversation, EmployeeInboxItem note, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            ArgumentNullException.ThrowIfNull(note);
            if (String.IsNullOrWhiteSpace(note.Body)) throw new ArgumentNullException(nameof(note));
            // A note keeps its kind when it is one a follow-up turn reads: an assignment, a ticket, a finding, an escalation.
            if (!EmployeeInboxKinds.IsNoteLike(note.Kind)) note.Kind = InboxItemKindEnum.Note;
            note.State = InboxItemStateEnum.Pending;
            note.TenantId = conversation.TenantId ?? Constants.DefaultTenantId;
            note.EmployeeId = conversation.EmployeeId;
            note.ConversationId = conversation.Id;
            note.Body = note.Body.Trim();
            bool stored = await _Database.EmployeeInbox.TryCreateAsync(note, token).ConfigureAwait(false);
            if (stored) CrashPoints.Hit(CrashPointNames.InboxItemFiled);
            return stored;
        }

        /// <summary>
        /// What waits in a conversation, oldest first, without the items whose message is gone, which are dropped, and without
        /// the items a failed turn returned whose redelivery is not due yet.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The items.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation is null.</exception>
        public async Task<List<EmployeeInboxItem>> WaitingAsync(Conversation conversation, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            List<EmployeeInboxItem> waiting = new List<EmployeeInboxItem>();
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            foreach (EmployeeInboxItem item in await _Database.EmployeeInbox.EnumeratePendingAsync(conversation.Id, CollectionLimits.MaxConfigItems, token).ConfigureAwait(false))
            {
                if (item.RedeliverUtc.HasValue && item.RedeliverUtc.Value > now) continue;
                if (item.Kind == InboxItemKindEnum.Message && (item.MessageId == null || await _Database.ConversationMessages.ReadAsync(item.TenantId, item.MessageId, token).ConfigureAwait(false) == null))
                {
                    await _Database.EmployeeInbox.CompleteAsync(item.Id, InboxItemOutcomeEnum.Skipped, token).ConfigureAwait(false);
                    continue;
                }

                waiting.Add(item);
            }

            return waiting;
        }

        /// <summary>
        /// Hand a running turn its items: the one it was started for, and the messages and notes that wait beside it, urgent
        /// first and then oldest first, at most <see cref="InboxSection.MaxItems"/>. Hold the queue. Finished work is reported one
        /// by one, except to a manager: it reads all parts of the same work that ended by now together, so it compares them once.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="turn">The running turn.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The items the turn now holds.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<List<EmployeeInboxItem>> DeliverAsync(Conversation conversation, Turn turn, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(turn);
            await FinishSupersededAsync(conversation, token).ConfigureAwait(false);
            List<EmployeeInboxItem> held = new List<EmployeeInboxItem>();
            List<EmployeeInboxItem> waiting = InboxSection.Order(await WaitingAsync(conversation, token).ConfigureAwait(false));
            InboxTelemetry.Depth(waiting.Count);
            bool together = turn.Kind == TurnKindEnum.Report && ExecutiveTurnBuilder.GoesOn(String.IsNullOrEmpty(turn.EmployeeId) ? null : await _Database.Employees.ReadAsync(turn.EmployeeId, token).ConfigureAwait(false));
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            // The item the turn was started for comes first, whatever the cap.
            foreach (EmployeeInboxItem item in waiting.Where(i => String.Equals(i.TurnId, turn.Id, StringComparison.Ordinal)).Concat(waiting.Where(i => !String.Equals(i.TurnId, turn.Id, StringComparison.Ordinal))))
            {
                bool own = String.Equals(item.TurnId, turn.Id, StringComparison.Ordinal);
                if (!own && (item.TurnId != null || (item.Kind == InboxItemKindEnum.CompletionNotice && !(together && item.LineageId == turn.LineageId)))) continue;
                if (!own && held.Count >= InboxSection.MaxItems) break;
                if (!await _Database.EmployeeInbox.TryDeliverAsync(item.Id, turn.Id, token).ConfigureAwait(false)) continue;
                item.DeliveryCount++;
                held.Add(item);
                InboxTelemetry.Message(item.Kind, item.Urgency, InboxTelemetry.Delivered, now - item.CreatedUtc);
            }

            CrashPoints.Hit(CrashPointNames.InboxItemsDelivered);
            return InboxSection.Order(held);
        }

        /// <summary>
        /// Whether a notice of finished work waits for the other missions a manager gave out beside it, so that it reads all
        /// parts in one turn and answers once. It waits at most <see cref="MaxPartsWait"/>.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="notice">The notice.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when another part still runs.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation or notice is null.</exception>
        public async Task<bool> WaitsForPartsAsync(Conversation conversation, EmployeeInboxItem notice, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            ArgumentNullException.ThrowIfNull(notice);
            if (notice.TrackedWorkId == null || notice.LineageId == null || String.IsNullOrEmpty(notice.EmployeeId)) return false;
            if (_Time.GetUtcNow().UtcDateTime - notice.CreatedUtc > MaxPartsWait) return false;
            if (!ExecutiveTurnBuilder.GoesOn(await _Database.Employees.ReadAsync(notice.EmployeeId, token).ConfigureAwait(false))) return false;
            string tenantId = conversation.TenantId ?? Constants.DefaultTenantId;
            TrackedWork? ended = await _Database.TrackedWork.ReadAsync(tenantId, notice.TrackedWorkId, token).ConfigureAwait(false);
            if (ended == null || ended.EntityType != TrackedEntityTypeEnum.Mission) return false;
            List<TrackedWork> work = await _Database.TrackedWork.EnumerateByConversationAsync(tenantId, conversation.Id, token).ConfigureAwait(false);
            return work.Any(w => w.State == TrackedWorkStateEnum.Active && w.EntityType == TrackedEntityTypeEnum.Mission && w.LineageId == notice.LineageId && (w.CreatedUtc - ended.CreatedUtc).Duration() < _GivenOutTogether);
        }

        /// <summary>
        /// Dispose of what a turn was started for or held.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="outcome">How it ended for them.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task CompleteAsync(string turnId, InboxItemOutcomeEnum outcome, CancellationToken token = default)
        {
            foreach (EmployeeInboxItem item in await _Database.EmployeeInbox.EnumerateByTurnAsync(turnId, token).ConfigureAwait(false))
            {
                if (item.State == InboxItemStateEnum.Done) continue;
                // A failed turn returns what it held for redelivery, and after the last delivery sends it to the manager.
                if (outcome == InboxItemOutcomeEnum.Failed && Returns != null && await Returns.ReturnAfterFailureAsync(item, token).ConfigureAwait(false)) continue;
                await _Database.EmployeeInbox.CompleteAsync(item.Id, outcome, token).ConfigureAwait(false);
            }

            CrashPoints.Hit(CrashPointNames.InboxItemsDone);
        }

        /// <summary>
        /// Settle the items of a turn that a stop of the Admiral cut off. What the turn never saw waits again. A message it
        /// had begun to answer is not given to another turn, since the turn may have acted on it. A note or a notice waits
        /// again until it was delivered <see cref="MaxDeliveries"/> times.
        /// </summary>
        /// <param name="turn">The turn.</param>
        /// <param name="reply">Its stored reply, or null when there is none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What to say in the conversation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when turn is null.</exception>
        public async Task<QueueRecoveryEnum> RecoverAsync(Turn turn, ConversationMessage? reply, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(turn);
            List<EmployeeInboxItem> items = await _Database.EmployeeInbox.EnumerateByTurnAsync(turn.Id, token).ConfigureAwait(false);
            if (items.Count == 0)
            {
                // The Admiral may have stopped before the item was bound to the turn that was started for it.
                EmployeeInboxItem? own = turn.InboxItemId == null ? null : await _Database.EmployeeInbox.ReadAsync(turn.InboxItemId, token).ConfigureAwait(false);
                return own != null && own.State == InboxItemStateEnum.Pending ? QueueRecoveryEnum.Nothing : QueueRecoveryEnum.Explain;
            }

            if (items.All(i => i.State == InboxItemStateEnum.Done)) return reply == null ? QueueRecoveryEnum.Explain : QueueRecoveryEnum.Nothing;
            bool interrupted = false;
            foreach (EmployeeInboxItem item in items.Where(i => i.State != InboxItemStateEnum.Done))
            {
                if (item.State == InboxItemStateEnum.Pending) await _Database.EmployeeInbox.ReleaseAsync(item.Id, token).ConfigureAwait(false);
                else if (reply != null) await _Database.EmployeeInbox.CompleteAsync(item.Id, reply.Role == ConversationMessageRoleEnum.Assistant ? InboxItemOutcomeEnum.Answered : InboxItemOutcomeEnum.Failed, token).ConfigureAwait(false);
                else if (item.Kind == InboxItemKindEnum.Message) interrupted = true;
                else if (item.DeliveryCount < MaxDeliveries) await _Database.EmployeeInbox.ReleaseAsync(item.Id, token).ConfigureAwait(false);
                else if (Returns == null || !await Returns.ReturnAfterFailureAsync(item, token).ConfigureAwait(false)) await _Database.EmployeeInbox.CompleteAsync(item.Id, InboxItemOutcomeEnum.Failed, token).ConfigureAwait(false);
            }

            // The messages stay open until the conversation says that they were cut off.
            return interrupted ? QueueRecoveryEnum.Explain : reply != null || turn.ReplyMessageId == null ? QueueRecoveryEnum.Nothing : QueueRecoveryEnum.Retried;
        }

        /// <summary>
        /// Make items wait again whose turn is over or gone, and list the conversations in which something waits.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Conversation ids, the longest waiting first.</returns>
        public async Task<List<string>> ResumeAsync(CancellationToken token = default)
        {
            foreach (EmployeeInboxItem item in await _Database.EmployeeInbox.EnumerateStrandedAsync(1000, token).ConfigureAwait(false))
                await _Database.EmployeeInbox.ReleaseAsync(item.Id, token).ConfigureAwait(false);
            await FinishQuestionsAsync(token).ConfigureAwait(false);
            return await _Database.EmployeeInbox.EnumeratePendingConversationsAsync(1000, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Tell the clients of a conversation what waits in it now.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="turn">The turn under way, or null. Its wait reason is told while it cannot start.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation is null.</exception>
        public async Task AnnounceAsync(Conversation conversation, Turn? turn)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            try
            {
                List<QueuedMessage> queue = await ConversationService.ReadQueueAsync(_Database, conversation.Id).ConfigureAwait(false);
                bool waits = turn?.State == TurnStateEnum.Queued;
                _Conversations.Emit(conversation, "employee.inbox.changed", new
                {
                    employeeId = conversation.EmployeeId,
                    conversationId = conversation.Id,
                    queuedMessageIds = queue.Select(q => q.MessageId).ToList(),
                    waitReason = waits ? turn!.WaitReason?.ToString() : null,
                    waitDetail = waits ? turn!.WaitDetail : null
                });
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "could not announce the queue of " + conversation.Id + ": " + ex.Message);
            }
        }

        #endregion

        #region Private-Methods

        // A message that was typed instead of an answer tells its turn that the questions are closed, so they are by then.
        private async Task FinishSupersededAsync(Conversation conversation, CancellationToken token)
        {
            try
            {
                await _Conversations.Questions.FinishSupersededAsync(conversation, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "the questions of conversation " + conversation.Id + " that were replied to could not be closed: " + ex.Message);
            }
        }

        // What a stop left half done: questions nobody ever saw, questions still open although a message was typed instead, and
        // an answer that is stored and not yet a message.
        private async Task FinishQuestionsAsync(CancellationToken token)
        {
            await _Database.ConversationQuestions.DeleteUnshownAsync(token).ConfigureAwait(false);
            foreach (ConversationQuestionSet set in await _Database.ConversationQuestions.EnumerateRepliedAsync(null, 1000, token).ConfigureAwait(false))
            {
                using (await LockAsync(set.ConversationId, token).ConfigureAwait(false))
                {
                    Conversation? conversation = await _Conversations.ReadConversationInternalAsync(set.ConversationId, token).ConfigureAwait(false);
                    if (conversation != null) await FinishSupersededAsync(conversation, token).ConfigureAwait(false);
                }
            }

            foreach (ConversationQuestionSet set in await _Database.ConversationQuestions.EnumerateUnfiledAnswersAsync(1000, token).ConfigureAwait(false))
            {
                try
                {
                    Conversation? conversation = await _Conversations.ReadConversationInternalAsync(set.ConversationId, token).ConfigureAwait(false);
                    if (conversation != null) await FileAnswerAsync(conversation, set, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "the answer to " + set.Id + " could not be filed: " + ex.Message);
                }
            }
        }

        private static EmployeeInboxItem New(Conversation conversation, InboxItemKindEnum kind)
        {
            return new EmployeeInboxItem { TenantId = conversation.TenantId ?? Constants.DefaultTenantId, EmployeeId = conversation.EmployeeId, Kind = kind, ConversationId = conversation.Id };
        }

        #endregion
    }
}
