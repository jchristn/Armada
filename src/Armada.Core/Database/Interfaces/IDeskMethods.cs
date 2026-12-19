namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The stored desks of executives and managers (AG-5.4).
    /// </summary>
    public interface IDeskMethods
    {
        /// <summary>
        /// Read a stored desk.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The desk, or null when none is stored.</returns>
        Task<StoredDesk?> ReadAsync(string employeeId, CancellationToken token = default);

        /// <summary>
        /// Store a desk just built, which is then not stale.
        /// </summary>
        /// <param name="desk">Desk.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when desk is null.</exception>
        Task UpsertAsync(Desk desk, CancellationToken token = default);

        /// <summary>
        /// Mark every desk of a tenant stale, so that the next read rebuilds it.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for every tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were marked.</returns>
        Task<int> MarkStaleAsync(string? tenantId, CancellationToken token = default);

        /// <summary>
        /// What the records say of the health of each employee of a tenant. An employee the records say nothing of is left out.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="reportsSinceUtc">The oldest report that still counts.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The signals, by employee id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId is null or empty.</exception>
        Task<Dictionary<string, EmployeeSignals>> ReadSignalsAsync(string tenantId, DateTime reportsSinceUtc, CancellationToken token = default);

        /// <summary>
        /// Remove a stored desk.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task DeleteAsync(string employeeId, CancellationToken token = default);
    }
}
