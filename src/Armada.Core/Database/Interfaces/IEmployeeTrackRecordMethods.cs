namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Storage of employee track records (employee_outcome_stats).
    /// </summary>
    public interface IEmployeeTrackRecordMethods
    {
        /// <summary>
        /// Replace every record of a tenant in one transaction.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="records">The records, at most one per employee, duty, captain, model profile and revision.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">The tenant or the records are missing.</exception>
        Task ReplaceAsync(string tenantId, IReadOnlyCollection<EmployeeTrackRecord> records, CancellationToken token = default);

        /// <summary>
        /// Read the records of one employee, the most used first.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The records.</returns>
        /// <exception cref="ArgumentNullException">The tenant or the employee is missing.</exception>
        Task<List<EmployeeTrackRecord>> EnumerateAsync(string tenantId, string employeeId, CancellationToken token = default);
    }
}
