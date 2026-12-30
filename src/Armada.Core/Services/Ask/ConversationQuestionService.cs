namespace Armada.Core.Services.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// The questions an employee asks the person in a conversation (ask_user): it stores them, shows them as a Question message,
    /// and closes them once. The person of the conversation is asked directly, whatever the employee's place in the organization,
    /// and no authority is needed, since asking changes nothing. The answer becomes a message through the turn queue of the
    /// server. Hold the queue of the conversation while closing a set.
    /// </summary>
    public sealed class ConversationQuestionService
    {
        #region Public-Members

        /// <summary>
        /// Event type: questions were asked.
        /// </summary>
        public const string AskedEvent = "question.asked";

        /// <summary>
        /// Event type: questions were answered, dismissed or superseded.
        /// </summary>
        public const string ClosedEvent = "question.closed";

        /// <summary>
        /// Called when questions were asked. May be null.
        /// </summary>
        public Action<ConversationQuestionSet>? OnAsked { get; set; } = null;

        /// <summary>
        /// Called when questions no longer wait, also because their conversation was deleted. May be null.
        /// </summary>
        public Action<ConversationQuestionSet>? OnClosed { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[ConversationQuestionService] ";
        private readonly DatabaseDriver _Database;
        private readonly ConversationService _Conversations;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        internal ConversationQuestionService(DatabaseDriver database, ConversationService conversations, LoggingModule logging)
        {
            _Database = database;
            _Conversations = conversations;
            _Logging = logging;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Ask the person of the caller's conversation.
        /// </summary>
        /// <param name="caller">The run of a turn.</param>
        /// <param name="questions">One to four questions.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The open set.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a limit of the questions is not kept.</exception>
        /// <exception cref="ConversationQuestionRefusedException">Thrown outside a conversation, and while other questions are open.</exception>
        public async Task<ConversationQuestionSet> AskAsync(AuthContext caller, IReadOnlyList<ConversationQuestion?>? questions, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            bool turn = CallerKinds.IsRun(caller) && !String.IsNullOrEmpty(caller.ConversationId) && !String.IsNullOrEmpty(caller.TurnId) && String.IsNullOrEmpty(caller.MissionId);
            Conversation? conversation = turn ? await _Conversations.ReadConversationInternalAsync(caller.ConversationId!, token).ConfigureAwait(false) : null;
            if (conversation == null || String.IsNullOrEmpty(conversation.UserId) || !String.Equals(conversation.TenantId, caller.TenantId, StringComparison.Ordinal))
                throw new ConversationQuestionRefusedException(ConversationQuestionRefusedException.NoConversationCode, "ask_user works only in a conversation with a person, and this run has none. Use escalate to ask your manager.");

            ConversationQuestionSet set = new ConversationQuestionSet
            {
                TenantId = conversation.TenantId!,
                UserId = conversation.UserId,
                ConversationId = conversation.Id,
                TurnId = caller.TurnId,
                EmployeeId = caller.EmployeeId ?? conversation.EmployeeId,
                Questions = ConversationQuestionRules.Normalize(questions)
            };
            ConversationMessage card = new ConversationMessage { Role = ConversationMessageRoleEnum.Assistant, Kind = ConversationMessageKindEnum.Question, CaptainId = conversation.CaptainId, ContentText = ConversationQuestionText.Ask(set.Questions) };
            set.MessageId = card.Id;
            await StoreAsync(set, token).ConfigureAwait(false);
            try
            {
                await _Conversations.AppendMessageAsync(conversation, card, true, null, token).ConfigureAwait(false);
            }
            catch
            {
                // Without its message nobody can see it, and it would block the next question.
                await _Database.ConversationQuestions.DeleteAsync(set.Id, CancellationToken.None).ConfigureAwait(false);
                throw;
            }

            _Logging.Info(_Header + set.Id + " asked in conversation " + conversation.Id + " with " + set.Questions.Count + " question(s)");
            Announce(conversation, AskedEvent, set);
            Notify(set, () => OnAsked?.Invoke(set));
            return set;
        }

        /// <summary>
        /// Read a set of a conversation the caller may write in.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="questionSetId">Set id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The conversation with the set, or null when either does not exist for the caller.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller has no tenant or user.</exception>
        public async Task<ConversationQuestions?> ReadAsync(AuthContext caller, string conversationId, string questionSetId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Conversation? conversation = await _Conversations.GetForPostingAsync(caller, conversationId, token).ConfigureAwait(false);
            if (conversation == null || String.IsNullOrEmpty(questionSetId)) return null;
            ConversationQuestionSet? set = await _Database.ConversationQuestions.ReadAsync(conversation.TenantId!, questionSetId, token).ConfigureAwait(false);
            return set != null && String.Equals(set.ConversationId, conversation.Id, StringComparison.Ordinal) ? new ConversationQuestions(conversation, set) : null;
        }

        /// <summary>
        /// The open set of a conversation.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The set, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation is null.</exception>
        public async Task<ConversationQuestionSet?> ReadOpenAsync(Conversation conversation, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            return String.IsNullOrEmpty(conversation.TenantId) ? null : await _Database.ConversationQuestions.ReadOpenAsync(conversation.TenantId, conversation.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The open sets that wait for a person: those of the conversations the person started, and of the shared ones in the
        /// offices the person owns or belongs to.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="caller">The person.</param>
        /// <param name="limit">Most sets that are looked at.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The sets with their conversations, newest first.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<List<ConversationQuestions>> WaitingForAsync(DatabaseDriver database, AuthContext caller, int limit, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(caller);
            List<ConversationQuestions> waiting = new List<ConversationQuestions>();
            if (String.IsNullOrEmpty(caller.TenantId) || String.IsNullOrEmpty(caller.UserId)) return waiting;
            OfficeService offices = new OfficeService(database);
            foreach (ConversationQuestionSet set in await database.ConversationQuestions.EnumerateOpenAsync(caller.TenantId, caller.UserId, limit, token).ConfigureAwait(false))
            {
                Conversation? conversation = await database.Conversations.ReadByIdAsync(set.ConversationId, token).ConfigureAwait(false);
                if (conversation == null) continue;
                bool own = String.Equals(conversation.UserId, caller.UserId, StringComparison.Ordinal);
                if (own || await offices.CanReadSharedAsync(caller.UserId, conversation, token).ConfigureAwait(false)) waiting.Add(new ConversationQuestions(conversation, set));
            }

            return waiting;
        }

        /// <summary>
        /// Close a set and tell everyone. Hold the queue of the conversation.
        /// </summary>
        /// <param name="conversation">Its conversation.</param>
        /// <param name="set">The set; its state, person and time are set here.</param>
        /// <param name="state">Answered, Dismissed or Superseded.</param>
        /// <param name="userId">The person who closes it.</param>
        /// <param name="answerMessageId">The person's message, or null when it is dismissed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it was closed before; nothing changed then.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation or set is null.</exception>
        public async Task<bool> CloseAsync(Conversation conversation, ConversationQuestionSet set, ConversationQuestionStateEnum state, string? userId, string? answerMessageId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            ArgumentNullException.ThrowIfNull(set);
            set.State = state;
            set.ClosedByUserId = userId;
            set.AnswerMessageId = answerMessageId;
            set.ClosedUtc = DateTime.UtcNow;
            if (!await _Database.ConversationQuestions.TryCloseAsync(set, token).ConfigureAwait(false)) return false;
            _Logging.Info(_Header + set.Id + " in conversation " + conversation.Id + " is " + state);
            Announce(conversation, ClosedEvent, set);
            Notify(set, () => OnClosed?.Invoke(set));
            try
            {
                await _Conversations.RefreshMessageAsync(conversation.Id, set.MessageId, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "message of " + set.Id + " was not announced again: " + ex.Message);
            }

            return true;
        }

        /// <summary>
        /// Close the sets whose person wrote a message instead, where that message is stored and the close was cut off. Hold the
        /// queue of the conversation, and call it before a turn reads the message.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when conversation is null.</exception>
        public async Task FinishSupersededAsync(Conversation conversation, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(conversation);
            foreach (ConversationQuestionSet set in await _Database.ConversationQuestions.EnumerateRepliedAsync(conversation.Id, 1, token).ConfigureAwait(false))
                await CloseAsync(conversation, set, ConversationQuestionStateEnum.Superseded, set.ClosedByUserId, set.AnswerMessageId, token).ConfigureAwait(false);
        }

        // Its conversation was deleted, and the set with it.
        internal void Forget(ConversationQuestionSet set)
        {
            Notify(set, () => OnClosed?.Invoke(set));
        }

        #endregion

        #region Private-Methods

        private async Task StoreAsync(ConversationQuestionSet set, CancellationToken token)
        {
            try
            {
                await _Database.ConversationQuestions.CreateAsync(set, token).ConfigureAwait(false);
            }
            catch (DuplicateEntityException)
            {
                ConversationQuestionSet? open = await _Database.ConversationQuestions.ReadOpenAsync(set.TenantId, set.ConversationId, token).ConfigureAwait(false);
                throw new ConversationQuestionRefusedException(ConversationQuestionRefusedException.OpenCode,
                    "This conversation has open questions already" + (open == null ? String.Empty : " (" + open.Id + ")") + ". Put everything you need into one ask_user call. End your turn now; the answer starts your next one.");
            }
        }

        private void Announce(Conversation conversation, string eventType, ConversationQuestionSet set)
        {
            _Conversations.Emit(conversation, eventType, new { questionSetId = set.Id, conversationId = set.ConversationId, messageId = set.MessageId, state = set.State.ToString(), questionSet = set });
        }

        private void Notify(ConversationQuestionSet set, Action notify)
        {
            try
            {
                notify();
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "notification about " + set.Id + " failed: " + ex.Message);
            }
        }

        #endregion
    }
}
