namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The questions employees ask in conversations. The database allows one open set for each conversation, and a set closes
    /// once.
    /// </summary>
    public interface IConversationQuestionMethods
    {
        /// <summary>
        /// Store an open set.
        /// </summary>
        /// <param name="set">The set.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The set.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set is null.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the conversation has an open set.</exception>
        Task<ConversationQuestionSet> CreateAsync(ConversationQuestionSet set, CancellationToken token = default);

        /// <summary>
        /// Read a set.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Set id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The set, or null.</returns>
        Task<ConversationQuestionSet?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Read the open set of a conversation.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The set, or null.</returns>
        Task<ConversationQuestionSet?> ReadOpenAsync(string tenantId, string conversationId, CancellationToken token = default);

        /// <summary>
        /// Read the newest set of a conversation, open or closed.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The set, or null.</returns>
        Task<ConversationQuestionSet?> ReadLatestAsync(string tenantId, string conversationId, CancellationToken token = default);

        /// <summary>
        /// Read the answers given so far to an open set, where a person answers one question at a time. No other method shows
        /// them: a set that is open has no Answers.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Set id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answers to the first questions, in their order. None for a set that is closed.</returns>
        Task<List<ConversationQuestionAnswer>> ReadKeptAnswersAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Keep the answers given so far to an open set, in place of those kept before. Closing the set replaces them, or drops
        /// them when it is not answered.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Set id.</param>
        /// <param name="answers">The answers to the first questions, in their order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the set is closed; nothing changed then.</returns>
        /// <exception cref="ArgumentNullException">Thrown when answers is null.</exception>
        Task<bool> TryKeepAnswersAsync(string tenantId, string id, IReadOnlyList<ConversationQuestionAnswer> answers, CancellationToken token = default);

        /// <summary>
        /// Read the sets that messages show.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="messageIds">Message ids.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The sets by message id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when messageIds is null.</exception>
        Task<Dictionary<string, ConversationQuestionSet>> ReadByMessagesAsync(string tenantId, IReadOnlyList<string> messageIds, CancellationToken token = default);

        /// <summary>
        /// List open sets, newest first.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for all of them.</param>
        /// <param name="viewerUserId">Person who owns the conversation or may write in it because it is shared in their office, or
        /// null for all.</param>
        /// <param name="limit">Most sets.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The sets.</returns>
        Task<List<ConversationQuestionSet>> EnumerateOpenAsync(string? tenantId, string? viewerUserId, int limit, CancellationToken token = default);

        /// <summary>
        /// List the sets a turn asked, oldest first.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="turnId">Turn id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The sets, at most 100.</returns>
        Task<List<ConversationQuestionSet>> EnumerateByTurnAsync(string tenantId, string turnId, CancellationToken token = default);

        /// <summary>
        /// Close an open set. Only the first close of a set takes effect.
        /// </summary>
        /// <param name="set">The set with its new state, answers, message and person.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it was closed before.</returns>
        /// <exception cref="ArgumentNullException">Thrown when set is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the new state is Open.</exception>
        Task<bool> TryCloseAsync(ConversationQuestionSet set, CancellationToken token = default);

        /// <summary>
        /// Record on an open set which message a person is writing instead of using the card. Call it before the message is
        /// stored: once it is, the set is replied to and must close as Superseded, also after a stop in between.
        /// </summary>
        /// <param name="id">Set id.</param>
        /// <param name="messageId">Id of the message.</param>
        /// <param name="userId">The person who writes it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SetReplyAsync(string id, string messageId, string? userId, CancellationToken token = default);

        /// <summary>
        /// List the sets that are still open although the message recorded with <see cref="SetReplyAsync"/> is stored, oldest
        /// first. Their AnswerMessageId and ClosedByUserId name that message and its writer.
        /// </summary>
        /// <param name="conversationId">Conversation, or null for all.</param>
        /// <param name="limit">Most sets.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The sets.</returns>
        Task<List<ConversationQuestionSet>> EnumerateRepliedAsync(string? conversationId, int limit, CancellationToken token = default);

        /// <summary>
        /// List the answered sets whose answer is not in the conversation and its queue yet, oldest first.
        /// </summary>
        /// <param name="limit">Most sets.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The sets.</returns>
        Task<List<ConversationQuestionSet>> EnumerateUnfiledAnswersAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// Record that the answer of a set is in the conversation and its queue.
        /// </summary>
        /// <param name="id">Set id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task MarkAnswerFiledAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Delete a set.
        /// </summary>
        /// <param name="id">Set id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task DeleteAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Delete the open sets whose message was never stored: the Admiral stopped while they were asked, so nobody saw them.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Sets deleted.</returns>
        Task<int> DeleteUnshownAsync(CancellationToken token = default);
    }
}
