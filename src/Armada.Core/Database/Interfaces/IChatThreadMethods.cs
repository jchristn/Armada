namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for threads of a chat (AG-16.5).
    /// </summary>
    public interface IChatThreadMethods
    {
        /// <summary>
        /// Store a thread.
        /// </summary>
        /// <param name="thread">Thread.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The thread.</returns>
        Task<ChatThread> CreateAsync(ChatThread thread, CancellationToken token = default);

        /// <summary>
        /// Read a thread.
        /// </summary>
        /// <param name="connectionId">Connection.</param>
        /// <param name="channelId">Channel, by the provider's id.</param>
        /// <param name="threadId">First message, or "direct".</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The thread or null.</returns>
        Task<ChatThread?> ReadAsync(string connectionId, string channelId, string threadId, CancellationToken token = default);

        /// <summary>
        /// The threads a conversation is shown in.
        /// </summary>
        /// <param name="conversationId">Conversation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The threads, oldest first.</returns>
        Task<List<ChatThread>> EnumerateByConversationAsync(string conversationId, CancellationToken token = default);

        /// <summary>
        /// The threads a piece of work is shown in.
        /// </summary>
        /// <param name="lineageId">Lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The threads, oldest first.</returns>
        Task<List<ChatThread>> EnumerateByLineageAsync(string lineageId, CancellationToken token = default);

        /// <summary>
        /// Forget a thread. Its conversation stays.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task DeleteAsync(string id, CancellationToken token = default);
    }
}
