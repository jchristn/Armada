namespace Armada.Core.Services.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The last wake outcomes of an employee, for its desk (AG-5.4). <see cref="DeskWakeReader"/> reads them from
    /// the stored wakes.
    /// </summary>
    public interface IDeskWakeReader
    {
        /// <summary>
        /// The newest finished wakes of an employee, newest first.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The wakes.</returns>
        Task<List<DeskWakeOutcome>> ReadLastAsync(string tenantId, string employeeId, int limit, CancellationToken token = default);
    }
}
