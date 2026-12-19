namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for budgets and for what they count (AG-7.16).
    /// </summary>
    public interface IBudgetMethods
    {
        /// <summary>
        /// Store a new budget.
        /// </summary>
        /// <param name="budget">Budget.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The budget.</returns>
        /// <exception cref="ArgumentNullException">budget is null.</exception>
        Task<Budget> CreateAsync(Budget budget, CancellationToken token = default);

        /// <summary>
        /// Change the limit and the reason of a budget. The notice it gave is forgotten, so it can give another in the same period.
        /// </summary>
        /// <param name="budget">Budget.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was there.</returns>
        /// <exception cref="ArgumentNullException">budget is null.</exception>
        Task<bool> UpdateAsync(Budget budget, CancellationToken token = default);

        /// <summary>
        /// Read a budget.
        /// </summary>
        /// <param name="id">Budget id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The budget, or null.</returns>
        /// <exception cref="ArgumentNullException">id is empty.</exception>
        Task<Budget?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Delete a budget.
        /// </summary>
        /// <param name="id">Budget id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was there.</returns>
        /// <exception cref="ArgumentNullException">id is empty.</exception>
        Task<bool> DeleteAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Every budget, the newest first.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The budgets.</returns>
        Task<List<Budget>> EnumerateAsync(string? tenantId, CancellationToken token = default);

        /// <summary>
        /// Remember that a budget gave its notice. Of several callers at once, one wins.
        /// </summary>
        /// <param name="id">Budget id.</param>
        /// <param name="periodStartUtc">Start of the period it warns about.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it warned in this period already.</returns>
        /// <exception cref="ArgumentNullException">id is empty.</exception>
        Task<bool> TryMarkWarnedAsync(string id, DateTime periodStartUtc, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Total tokens of the usage a filter names.
        /// </summary>
        /// <param name="filter">Filter.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tokens.</returns>
        /// <exception cref="ArgumentNullException">filter is null.</exception>
        Task<long> SumTokensAsync(BudgetUsageFilter filter, CancellationToken token = default);

        /// <summary>
        /// The usage a filter names, added up for each day, model, runtime, provider, login and kind of cost, which is what a price
        /// depends on.
        /// </summary>
        /// <param name="filter">Filter.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The sums.</returns>
        /// <exception cref="ArgumentNullException">filter is null.</exception>
        Task<List<BudgetUsageRow>> EnumerateUsageAsync(BudgetUsageFilter filter, CancellationToken token = default);

        /// <summary>
        /// The newest good usage snapshot taken under a runtime login.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="loginId">Runtime login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The snapshot, or null when there is none.</returns>
        /// <exception cref="ArgumentNullException">An id is empty.</exception>
        Task<UsageSnapshotView?> ReadLoginSnapshotAsync(string tenantId, string loginId, CancellationToken token = default);
    }
}
