namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for tool calls recorded on conversation messages (conversation_tool_calls).
    /// </summary>
    public interface IConversationToolCallMethods
    {
        /// <summary>
        /// Store several tool calls in one transaction.
        /// </summary>
        /// <param name="calls">Tool calls; each needs TenantId, ConversationId, and MessageId.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored tool calls.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the list is null.</exception>
        Task<List<ConversationToolCall>> CreateManyAsync(List<ConversationToolCall> calls, CancellationToken token = default);

        /// <summary>
        /// Read the tool calls of several messages, ordered by creation.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="messageIds">Message identifiers.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Tool calls of those messages.</returns>
        Task<List<ConversationToolCall>> EnumerateByMessagesAsync(string tenantId, string conversationId, List<string> messageIds, CancellationToken token = default);

        /// <summary>
        /// Read one page of one message's tool calls. CreatedAscending is the order the calls were made in,
        /// CreatedDescending (the default) the reverse; the id breaks ties. The page is cut in the database.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="messageId">Message identifier.</param>
        /// <param name="query">Page number, page size (1 to 1000), and order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page of tool calls.</returns>
        Task<EnumerationResult<ConversationToolCall>> EnumeratePageByMessageAsync(string tenantId, string conversationId, string messageId, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Count the tool calls of each of several messages of a conversation. Messages without tool calls are absent.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="messageIds">Message identifiers.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Tool call count by message id.</returns>
        Task<Dictionary<string, int>> CountByMessagesAsync(string tenantId, string conversationId, List<string> messageIds, CancellationToken token = default);
    }
}
