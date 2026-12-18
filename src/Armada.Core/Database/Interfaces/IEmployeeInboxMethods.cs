namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The inboxes of employees, and the people who spoke to a turn. Items of a conversation are read oldest first.
    /// </summary>
    public interface IEmployeeInboxMethods
    {
        /// <summary>
        /// File an item.
        /// </summary>
        /// <param name="item">Item.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when an item with the same dedupe key is there already, whatever its state.</returns>
        /// <exception cref="ArgumentNullException">Thrown when item is null.</exception>
        Task<bool> TryCreateAsync(EmployeeInboxItem item, CancellationToken token = default);

        /// <summary>
        /// Read one item.
        /// </summary>
        /// <param name="id">Item id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The item, or null.</returns>
        Task<EmployeeInboxItem?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// The pending items of a conversation, oldest first.
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="limit">Most items to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The items.</returns>
        Task<List<EmployeeInboxItem>> EnumeratePendingAsync(string conversationId, int limit, CancellationToken token = default);

        /// <summary>
        /// The items of one turn: those it will read, holds or has read, oldest first.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The items.</returns>
        Task<List<EmployeeInboxItem>> EnumerateByTurnAsync(string turnId, CancellationToken token = default);

        /// <summary>
        /// Items addressed to an employee that no turn has taken yet, oldest first.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="limit">Most items.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The items.</returns>
        Task<List<EmployeeInboxItem>> EnumerateOpenByEmployeeAsync(string tenantId, string employeeId, int limit, CancellationToken token = default);

        /// <summary>
        /// The conversations with a pending item, the longest waiting first.
        /// </summary>
        /// <param name="limit">Most conversations to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Conversation ids.</returns>
        Task<List<string>> EnumeratePendingConversationsAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// Items that an open state was left in by turns that are over or gone, so that a restart finds them.
        /// </summary>
        /// <param name="limit">Most items to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The items.</returns>
        Task<List<EmployeeInboxItem>> EnumerateStrandedAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// Name the turn that will read a pending item.
        /// </summary>
        /// <param name="id">Item id.</param>
        /// <param name="turnId">Turn id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the item was pending and free.</returns>
        Task<bool> TryBindAsync(string id, string turnId, CancellationToken token = default);

        /// <summary>
        /// Hand an item to a run: Pending to Delivered.
        /// </summary>
        /// <param name="id">Item id.</param>
        /// <param name="turnId">The turn that reads it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when this call handed it over.</returns>
        Task<bool> TryDeliverAsync(string id, string turnId, CancellationToken token = default);

        /// <summary>
        /// Put an open item back in the queue, free for the next turn.
        /// </summary>
        /// <param name="id">Item id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the item was open.</returns>
        Task<bool> ReleaseAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Dispose of an open item.
        /// </summary>
        /// <param name="id">Item id.</param>
        /// <param name="outcome">How.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the item was open.</returns>
        Task<bool> CompleteAsync(string id, InboxItemOutcomeEnum outcome, CancellationToken token = default);

        /// <summary>
        /// Remove disposed items, and the speakers of turns that are gone.
        /// </summary>
        /// <param name="beforeUtc">Items disposed of before this time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of items removed.</returns>
        Task<int> DeleteDoneAsync(DateTime beforeUtc, CancellationToken token = default);

        /// <summary>
        /// Record a person as a speaker of a turn. Recording the same person again changes nothing.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="userId">User id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task AddSpeakerAsync(string turnId, string userId, CancellationToken token = default);

        /// <summary>
        /// The people a turn read messages of, in the order they spoke.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>User ids.</returns>
        Task<List<string>> EnumerateSpeakersAsync(string turnId, CancellationToken token = default);

        /// <summary>
        /// Proposals of an employee's conversations that nobody has decided, oldest first. Only the id, the tool, the summary,
        /// the conversation's person and the time are read.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="limit">Maximum number.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The proposals.</returns>
        Task<List<Proposal>> EnumerateOpenProposalsAsync(string employeeId, int limit, CancellationToken token = default);
    }
}
