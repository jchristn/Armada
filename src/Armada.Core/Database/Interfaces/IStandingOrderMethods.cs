namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Standing orders and their revisions (AG-5.5).
    /// </summary>
    public interface IStandingOrderMethods
    {
        /// <summary>
        /// Store a new order with its first revision, in one transaction.
        /// </summary>
        /// <param name="order">The order.</param>
        /// <param name="revision">Its first revision.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The order.</returns>
        Task<StandingOrder> CreateAsync(StandingOrder order, StandingOrderRevision revision, CancellationToken token = default);

        /// <summary>
        /// Read an order.
        /// </summary>
        /// <param name="id">Order id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The order, or null.</returns>
        Task<StandingOrder?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// One page of orders.
        /// </summary>
        /// <param name="query">Paging and the created-time range.</param>
        /// <param name="filter">Tenant and viewer. A viewer sees the orders of the employees they can see.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<StandingOrder>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, StandingOrderCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// Orders of every tenant that are Active or Frozen and due by the instant, earliest first.
        /// </summary>
        /// <param name="nowUtc">The instant.</param>
        /// <param name="limit">At most this many.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The orders.</returns>
        Task<List<StandingOrder>> EnumerateDueAsync(DateTime nowUtc, int limit, CancellationToken token = default);

        /// <summary>
        /// The earliest instant at which an Active or Frozen order is due, or null when none is.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The instant.</returns>
        Task<DateTime?> ReadNextDueAsync(CancellationToken token = default);

        /// <summary>
        /// Orders that an Attention or Escalated wake holds, oldest hold first.
        /// </summary>
        /// <param name="limit">At most this many.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The orders.</returns>
        Task<List<StandingOrder>> EnumerateHeldAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// Write the order's state, its definition and what the scheduler keeps for it, and a revision when one is given, in one
        /// transaction. The write applies only while the stored revision number is the one the caller read.
        /// </summary>
        /// <param name="order">The order, with its new revision number when a revision is given.</param>
        /// <param name="expectedRevision">The revision number the caller read.</param>
        /// <param name="revision">The revision to add, or null for a change of the scheduler's state only.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the order changed in between.</returns>
        Task<bool> UpdateAsync(StandingOrder order, int expectedRevision, StandingOrderRevision? revision, CancellationToken token = default);

        /// <summary>
        /// One page of an order's revisions, newest first unless the query asks for oldest first.
        /// </summary>
        /// <param name="standingOrderId">Order id.</param>
        /// <param name="query">Paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<StandingOrderRevision>> EnumerateRevisionsAsync(string standingOrderId, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Orders of every tenant that are not Draft, by id, after an id.
        /// </summary>
        /// <param name="afterId">The id to read after, or null for the first page.</param>
        /// <param name="limit">At most this many.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The orders.</returns>
        Task<List<StandingOrder>> EnumerateInForceAsync(string? afterId, int limit, CancellationToken token = default);

        /// <summary>
        /// Count the orders of a tenant that are not Draft.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountInForceAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Count the changes an employee made since an instant to standing orders of employees below it.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">The employee that made them.</param>
        /// <param name="sinceUtc">The instant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountRetunesSinceAsync(string tenantId, string employeeId, DateTime sinceUtc, CancellationToken token = default);
    }
}
