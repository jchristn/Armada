namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Chat;

    /// <summary>
    /// A person's answer to the questions of a conversation. It closes the set, stores the answer as the person's message and
    /// starts the next turn through the queue of the conversation, as a typed message does. The first answer wins.
    /// </summary>
    public sealed class QuestionAnswerService
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ConversationService _Conversations;
        private readonly AskTurnCoordinator _Turns;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="conversations">Conversation service.</param>
        /// <param name="turns">Turn coordinator.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public QuestionAnswerService(DatabaseDriver database, ConversationService conversations, AskTurnCoordinator turns)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
            _Turns = turns ?? throw new ArgumentNullException(nameof(turns));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Answer a set of questions.
        /// </summary>
        /// <param name="caller">A signed-in person who may write in the conversation.</param>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="questionSetId">Set id.</param>
        /// <param name="request">One answer for each question.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answered set, its message, and the turn or the place in the queue.</returns>
        /// <exception cref="PersonOnlyException">Thrown for every caller that is not a signed-in person.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the conversation or the set does not exist for the caller.</exception>
        /// <exception cref="ArgumentException">Thrown when an answer is missing or does not fit its question.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may no longer write in the conversation.</exception>
        /// <exception cref="ConversationQuestionRefusedException">Thrown when the set was closed before.</exception>
        public async Task<ConversationQuestionAnswerResponse> AnswerAsync(AuthContext caller, string conversationId, string questionSetId, ConversationQuestionAnswerRequest? request, CancellationToken token = default)
        {
            RequirePerson(caller);
            return await SendAsync(caller, conversationId, questionSetId, request, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Answer a set of questions from the thread of a chat that shows them. A linked account is no signed-in person, and
        /// what it writes there is its person's answer all the same.
        /// </summary>
        /// <param name="speaker">The linked person who replied.</param>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="questionSetId">Set id.</param>
        /// <param name="request">One answer for each question.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>As for a signed-in person, with the same exceptions.</returns>
        /// <exception cref="ArgumentNullException">Thrown when speaker is null.</exception>
        internal Task<ConversationQuestionAnswerResponse> AnswerAsync(ChatSpeaker speaker, string conversationId, string questionSetId, ConversationQuestionAnswerRequest? request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(speaker);
            return SendAsync(speaker.Caller, conversationId, questionSetId, request, token);
        }

        /// <summary>
        /// Close a set of questions without an answer. No turn starts.
        /// </summary>
        /// <param name="caller">A signed-in person who may write in the conversation.</param>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="questionSetId">Set id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dismissed set.</returns>
        /// <exception cref="PersonOnlyException">Thrown for every caller that is not a signed-in person.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the conversation or the set does not exist for the caller.</exception>
        /// <exception cref="ConversationQuestionRefusedException">Thrown when the set was closed before.</exception>
        public async Task<ConversationQuestionSet> DismissAsync(AuthContext caller, string conversationId, string questionSetId, CancellationToken token = default)
        {
            RequirePerson(caller);
            return await CloseAsync(caller, conversationId, questionSetId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Close a set of questions without an answer from the thread of a chat that shows them. No turn starts.
        /// </summary>
        /// <param name="speaker">The linked person who replied.</param>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="questionSetId">Set id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>As for a signed-in person, with the same exceptions.</returns>
        /// <exception cref="ArgumentNullException">Thrown when speaker is null.</exception>
        internal Task<ConversationQuestionSet> DismissAsync(ChatSpeaker speaker, string conversationId, string questionSetId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(speaker);
            return CloseAsync(speaker.Caller, conversationId, questionSetId, token);
        }

        #endregion

        #region Private-Methods

        private async Task<ConversationQuestionAnswerResponse> SendAsync(AuthContext caller, string conversationId, string questionSetId, ConversationQuestionAnswerRequest? request, CancellationToken token)
        {
            ConversationQuestions asked = await ReadAsync(caller, conversationId, questionSetId, token).ConfigureAwait(false);
            ConversationQuestionSet set = asked.Set;
            RequireOpen(set);
            AskTurnStart? refused = await _Turns.RefuseAsync(caller, asked.Conversation, token).ConfigureAwait(false);
            if (refused?.StatusCode == 403) throw new UnauthorizedAccessException(refused.Message);
            if (refused != null) throw new InvalidOperationException(refused.Message);
            set.Answers = ConversationQuestionRules.Normalize(set.Questions, request?.Answers);

            using (await _Turns.Queue.LockAsync(asked.Conversation.Id, token).ConfigureAwait(false))
            {
                string messageId = new ConversationMessage().Id;
                if (!await _Conversations.Questions.CloseAsync(asked.Conversation, set, ConversationQuestionStateEnum.Answered, caller.UserId, messageId, token).ConfigureAwait(false))
                    throw await ClosedAsync(set, token).ConfigureAwait(false);
                // From here on the answer counts, also when the client hangs up.
                await _Turns.Queue.FileAnswerAsync(asked.Conversation, set, CancellationToken.None).ConfigureAwait(false);
            }

            ConversationQuestionAnswerResponse response = new ConversationQuestionAnswerResponse { QuestionSet = set, MessageId = set.AnswerMessageId! };
            if (await _Turns.StartNextAsync(asked.Conversation.Id, CancellationToken.None).ConfigureAwait(false))
            {
                response.TurnId = _Turns.ActiveTurnId(asked.Conversation.Id);
                return response;
            }

            List<QueuedMessage> queue = await ConversationService.ReadQueueAsync(_Database, asked.Conversation.Id, CancellationToken.None).ConfigureAwait(false);
            response.QueuePosition = queue.FirstOrDefault(q => String.Equals(q.MessageId, response.MessageId, StringComparison.Ordinal))?.Position;
            await _Turns.AnnounceQueueAsync(asked.Conversation).ConfigureAwait(false);
            return response;
        }

        private async Task<ConversationQuestionSet> CloseAsync(AuthContext caller, string conversationId, string questionSetId, CancellationToken token)
        {
            ConversationQuestions asked = await ReadAsync(caller, conversationId, questionSetId, token).ConfigureAwait(false);
            RequireOpen(asked.Set);
            using (await _Turns.Queue.LockAsync(asked.Conversation.Id, token).ConfigureAwait(false))
            {
                if (await _Conversations.Questions.CloseAsync(asked.Conversation, asked.Set, ConversationQuestionStateEnum.Dismissed, caller.UserId, null, token).ConfigureAwait(false)) return asked.Set;
            }

            throw await ClosedAsync(asked.Set, token).ConfigureAwait(false);
        }

        private static void RequirePerson(AuthContext caller)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (!CallerKinds.IsPerson(caller)) throw new PersonOnlyException("Only a person signed in to Armada answers or dismisses these questions. A token cannot.");
        }

        private async Task<ConversationQuestions> ReadAsync(AuthContext caller, string conversationId, string questionSetId, CancellationToken token)
        {
            return await _Conversations.Questions.ReadAsync(caller, conversationId, questionSetId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Questions not found: " + questionSetId);
        }

        private static void RequireOpen(ConversationQuestionSet set)
        {
            if (set.State != ConversationQuestionStateEnum.Open) throw Closed(set);
        }

        private async Task<ConversationQuestionRefusedException> ClosedAsync(ConversationQuestionSet set, CancellationToken token)
        {
            return Closed(await _Database.ConversationQuestions.ReadAsync(set.TenantId, set.Id, token).ConfigureAwait(false) ?? set);
        }

        private static ConversationQuestionRefusedException Closed(ConversationQuestionSet set)
        {
            string how = set.State == ConversationQuestionStateEnum.Superseded ? "answered by a message instead" : set.State.ToString().ToLowerInvariant();
            return new ConversationQuestionRefusedException(ConversationQuestionRefusedException.ClosedCode, "These questions no longer wait: they were " + how + ".");
        }

        #endregion
    }
}
