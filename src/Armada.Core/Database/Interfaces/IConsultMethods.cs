namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for consults.
    /// </summary>
    public interface IConsultMethods
    {
        /// <summary>
        /// Store a consult.
        /// </summary>
        /// <param name="consult">Consult.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The consult.</returns>
        Task<Consult> CreateAsync(Consult consult, CancellationToken token = default);

        /// <summary>
        /// Read a consult.
        /// </summary>
        /// <param name="id">Consult id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The consult, or null.</returns>
        Task<Consult?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// The consult a turn answers.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The consult, or null when the turn answers none.</returns>
        Task<Consult?> FindByTurnAsync(string turnId, CancellationToken token = default);

        /// <summary>
        /// One page of consults, newest first unless the query orders them otherwise.
        /// </summary>
        /// <param name="query">Paging.</param>
        /// <param name="filter">Who may see which rows.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<Consult>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, ConsultCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// The consults that have not ended, oldest first.
        /// </summary>
        /// <param name="limit">Most rows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The consults.</returns>
        Task<List<Consult>> EnumerateUnfinishedAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// Store where a consult stands: its state, turn, answer, error and times. One that has ended is left as it is.
        /// </summary>
        /// <param name="consult">Consult.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was changed.</returns>
        Task<bool> UpdateAsync(Consult consult, CancellationToken token = default);

        /// <summary>
        /// Store that the asker stopped waiting, or where its ticket was filed. A null leaves the value there is.
        /// </summary>
        /// <param name="id">Consult id.</param>
        /// <param name="ticketedUtc">When the asker stopped waiting, or null.</param>
        /// <param name="inboxItemId">Inbox item, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SetTicketAsync(string id, DateTime? ticketedUtc, string? inboxItemId, CancellationToken token = default);

        /// <summary>
        /// How many consults an employee asked since a time.
        /// </summary>
        /// <param name="askerEmployeeId">Employee.</param>
        /// <param name="sinceUtc">Time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The count.</returns>
        Task<long> CountSinceAsync(string askerEmployeeId, DateTime sinceUtc, CancellationToken token = default);

        /// <summary>
        /// Delete the finished consults of a tenant that are older than a time.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="beforeUtc">Finished before then (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Consults deleted.</returns>
        Task<int> DeleteFinishedAsync(string tenantId, DateTime beforeUtc, CancellationToken token = default);
    }
}
