namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for message threads, their messages and recipients.
    /// </summary>
    public interface IAgentMessageMethods
    {
        /// <summary>
        /// Store a thread.
        /// </summary>
        /// <param name="thread">Thread.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The thread.</returns>
        Task<MessageThread> CreateThreadAsync(MessageThread thread, CancellationToken token = default);

        /// <summary>
        /// Read a thread.
        /// </summary>
        /// <param name="id">Thread id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The thread, or null.</returns>
        Task<MessageThread?> ReadThreadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Close a thread for good.
        /// </summary>
        /// <param name="id">Thread id.</param>
        /// <param name="reason">Why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was not closed.</returns>
        Task<bool> CloseThreadAsync(string id, string reason, CancellationToken token = default);

        /// <summary>
        /// Hold an open thread.
        /// </summary>
        /// <param name="id">Thread id.</param>
        /// <param name="reason">Why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was open.</returns>
        Task<bool> FreezeThreadAsync(string id, string reason, CancellationToken token = default);

        /// <summary>
        /// Open a thread that was held.
        /// </summary>
        /// <param name="id">Thread id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was held.</returns>
        Task<bool> ReleaseThreadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Store a message with its recipients at the end of its thread, and number it.
        /// </summary>
        /// <param name="message">Message. Its sequence is set here.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the thread is closed or gone; nothing is stored then.</returns>
        Task<bool> AppendAsync(AgentMessage message, CancellationToken token = default);

        /// <summary>
        /// Read a message with its recipients.
        /// </summary>
        /// <param name="id">Message id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The message, or null.</returns>
        Task<AgentMessage?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// One page of threads, newest first unless the query orders them otherwise.
        /// </summary>
        /// <param name="query">Paging.</param>
        /// <param name="filter">Who may see which rows.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<MessageThread>> EnumerateThreadsAsync(EnumerationQuery query, ScopedEnumerationFilter filter, MessageThreadCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// One page of messages with their recipients, newest first unless the query orders them otherwise.
        /// </summary>
        /// <param name="query">Paging.</param>
        /// <param name="filter">Who may see which rows.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<AgentMessage>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, AgentMessageCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// The latest messages of a thread with their recipients, oldest first.
        /// </summary>
        /// <param name="threadId">Thread id.</param>
        /// <param name="limit">Most rows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The messages.</returns>
        Task<List<AgentMessage>> EnumerateLatestAsync(string threadId, int limit, CancellationToken token = default);

        /// <summary>
        /// Everybody who sent or got a message of a thread, each once, by employee or user id.
        /// </summary>
        /// <param name="threadId">Thread id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The participants.</returns>
        Task<List<AgentMessageRecipient>> EnumerateParticipantsAsync(string threadId, CancellationToken token = default);

        /// <summary>
        /// Store where a message was filed.
        /// </summary>
        /// <param name="recipientId">Recipient row id.</param>
        /// <param name="inboxItemId">Inbox item id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SetInboxItemAsync(string recipientId, string inboxItemId, CancellationToken token = default);

        /// <summary>
        /// Mark the messages that a turn took up as delivered.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The messages delivered now, each with the one recipient that read it.</returns>
        Task<List<AgentMessage>> MarkDeliveredAsync(string turnId, CancellationToken token = default);

        /// <summary>
        /// Messages to an employee that were stored and never filed in its inbox, oldest first.
        /// </summary>
        /// <param name="limit">Most rows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The messages, each with the recipients to file for.</returns>
        Task<List<AgentMessage>> EnumerateUnfiledAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// How many messages an employee sent since a time.
        /// </summary>
        /// <param name="senderEmployeeId">Employee.</param>
        /// <param name="sinceUtc">Time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountSinceAsync(string senderEmployeeId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// Whether an employee has a mission, a turn or a task in a lineage.
        /// </summary>
        /// <param name="lineageId">Lineage id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it has.</returns>
        Task<bool> HasWorkInLineageAsync(string lineageId, string employeeId, CancellationToken token = default);

        /// <summary>
        /// The highest hop of the messages and consult answers that a turn took up.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The hop, or 0.</returns>
        Task<int> ReadHighestHopAsync(string turnId, CancellationToken token = default);

        /// <summary>
        /// Delete the threads of a tenant whose last message is older than a time, with their messages. A frozen thread, and one
        /// with a message that an employee has not read yet, stays.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="beforeUtc">Quiet since before then (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Messages deleted.</returns>
        Task<int> DeleteQuietAsync(string tenantId, DateTime beforeUtc, CancellationToken token = default);
    }
}
