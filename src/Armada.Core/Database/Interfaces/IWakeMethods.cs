namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Wakes (AG-5.6). A wake is unique for its standing order and due instant.
    /// </summary>
    public interface IWakeMethods
    {
        /// <summary>
        /// Write a wake for its order and due instant, unless one exists for both.
        /// </summary>
        /// <param name="wake">The wake.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when a wake already stands for the order and instant.</returns>
        Task<bool> TryClaimAsync(Wake wake, CancellationToken token = default);

        /// <summary>
        /// Read a wake.
        /// </summary>
        /// <param name="id">Wake id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wake, or null.</returns>
        Task<Wake?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// One page of wakes.
        /// </summary>
        /// <param name="query">Paging and the created-time range.</param>
        /// <param name="filter">Tenant and viewer. A viewer sees the wakes of the employees they can see.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<Wake>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, WakeCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// Wakes of every tenant that are Claimed or Running, oldest first.
        /// </summary>
        /// <param name="limit">At most this many.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wakes.</returns>
        Task<List<Wake>> EnumerateOpenAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// Set a claimed wake that dispatches Running, if fewer wakes of its tenant than the limit are at work. Counts and starts
        /// in one transaction.
        /// </summary>
        /// <param name="wake">The wake, with its start time set.</param>
        /// <param name="maxWakes">The most wakes of one tenant at work at once.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when there is no place, or another attempt moved the wake.</returns>
        Task<bool> TryStartDispatchAsync(Wake wake, int maxWakes, CancellationToken token = default);

        /// <summary>
        /// Count the wakes of a tenant that are Running, for its concurrency limit. A wake whose turn waits for a captain runs
        /// nothing and is not counted.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountRunningAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// The open wake of an order, or null.
        /// </summary>
        /// <param name="standingOrderId">Order id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wake.</returns>
        Task<Wake?> ReadOpenAsync(string standingOrderId, CancellationToken token = default);

        /// <summary>
        /// Count the wakes of an employee created since an instant that were not Skipped, over all its orders.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="sinceUtc">The instant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountStartedSinceAsync(string employeeId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// How many wakes of a tenant were claimed since an instant, not counting skipped ones.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="sinceUtc">The instant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountTenantStartedSinceAsync(string tenantId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// The latest ended wakes of an order, newest first.
        /// </summary>
        /// <param name="standingOrderId">Order id.</param>
        /// <param name="limit">At most this many.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wakes.</returns>
        Task<List<Wake>> EnumerateRecentAsync(string standingOrderId, int limit, CancellationToken token = default);

        /// <summary>
        /// The wakes whose turn reads one of the inbox items.
        /// </summary>
        /// <param name="inboxItemIds">Item ids.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wakes.</returns>
        Task<List<Wake>> EnumerateByInboxItemsAsync(List<string> inboxItemIds, CancellationToken token = default);

        /// <summary>
        /// Write a wake's state and outcome, only while it is in the expected state and attempt: the compare that lets one
        /// attempt, and one outcome, hold the row.
        /// </summary>
        /// <param name="wake">The wake as it should be stored.</param>
        /// <param name="expectedState">The state the caller read.</param>
        /// <param name="expectedAttempt">The attempt the caller read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when another attempt or outcome got there first.</returns>
        Task<bool> TryUpdateAsync(Wake wake, WakeStateEnum expectedState, int expectedAttempt, CancellationToken token = default);

        /// <summary>
        /// Delete ended wakes created before an instant, keeping the newest few of each order.
        /// </summary>
        /// <param name="beforeUtc">The instant.</param>
        /// <param name="keepPerOrder">How many of the newest ended wakes of each order stay.</param>
        /// <param name="limit">At most this many in one call.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number deleted.</returns>
        Task<int> DeleteEndedBeforeAsync(DateTime beforeUtc, int keepPerOrder, int limit, CancellationToken token = default);

        /// <summary>
        /// Write a one-time wake that waits, unless its employee has as many waiting as it may. Counts and writes in one
        /// transaction.
        /// </summary>
        /// <param name="wake">The wake, in the state Waiting.</param>
        /// <param name="maxWaiting">The most that may wait for one employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when there is no place.</returns>
        Task<bool> TryAddWaitingAsync(Wake wake, int maxWaiting, CancellationToken token = default);

        /// <summary>
        /// Write a wake for the messages of a channel, unless one for that employee and channel is open. Looks and writes in one
        /// transaction.
        /// </summary>
        /// <param name="wake">The wake, in the state Waiting, with the link as its reference.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when one is open.</returns>
        Task<bool> TryAddListeningAsync(Wake wake, CancellationToken token = default);

        /// <summary>
        /// The one-time wakes of every tenant that wait and have come due, by their time.
        /// </summary>
        /// <param name="nowUtc">Now.</param>
        /// <param name="after">The last wake of the page before, or null for the first page.</param>
        /// <param name="limit">At most this many.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wakes.</returns>
        Task<List<Wake>> EnumerateWaitingDueAsync(DateTime nowUtc, Wake? after, int limit, CancellationToken token = default);

        /// <summary>
        /// Claim a one-time wake that waits. Only one caller succeeds, and one that was cancelled is never claimed.
        /// </summary>
        /// <param name="wake">The wake, with its new holder, attribution and creation time set.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it no longer waits.</returns>
        Task<bool> TryClaimWaitingAsync(Wake wake, CancellationToken token = default);

        /// <summary>
        /// What wakes the employees of a tenant next: the earliest of their orders and one-time wakes, and how many triggers,
        /// drafts and paused orders they have. An employee that has none of these is left out.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Only this employee, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One entry for each employee.</returns>
        Task<List<NextWake>> EnumerateNextAsync(string tenantId, string? employeeId = null, CancellationToken token = default);

        /// <summary>
        /// The latest outcomes that count for the backoff of the one-time wakes an employee sets for itself in a conversation,
        /// latest end first: its own ended wakes, and those a person asked it for there unless they ended Quiet. Skipped and
        /// cancelled wakes are left out.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="conversationId">The conversation.</param>
        /// <param name="ownThread">Whether it is the employee's own thread, whose wakes name no conversation.</param>
        /// <param name="limit">At most this many.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wakes.</returns>
        Task<List<Wake>> EnumerateConversationOutcomesAsync(string employeeId, string conversationId, bool ownThread, int limit, CancellationToken token = default);

        /// <summary>
        /// The one-time wakes that an employee set in a conversation and that wait or run, in the order they were asked for.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="conversationId">The conversation.</param>
        /// <param name="ownThread">Whether it is the employee's own thread, whose wakes name no conversation.</param>
        /// <param name="limit">At most this many.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wakes.</returns>
        Task<List<Wake>> EnumerateConversationOpenAsync(string employeeId, string conversationId, bool ownThread, int limit, CancellationToken token = default);

        /// <summary>
        /// Whether an employee set a one-time wake in a conversation within a time, whatever became of it.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="conversationId">The conversation.</param>
        /// <param name="ownThread">Whether it is the employee's own thread, whose wakes name no conversation.</param>
        /// <param name="fromUtc">From this instant on.</param>
        /// <param name="beforeUtc">Before this instant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it did.</returns>
        Task<bool> WasAskedBetweenAsync(string employeeId, string conversationId, bool ownThread, DateTime fromUtc, DateTime beforeUtc, CancellationToken token = default);

        /// <summary>
        /// Move a one-time wake that waits to another time.
        /// </summary>
        /// <param name="wake">The wake, with its new time, summary and last change set.</param>
        /// <param name="expectedDueUtc">The time the caller read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it no longer waits for that time.</returns>
        Task<bool> TryMoveWaitingAsync(Wake wake, DateTime expectedDueUtc, CancellationToken token = default);
    }
}
