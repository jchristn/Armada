namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Says whether a freeze holds an employee (itself, a subtree above it), a lineage (or its root), the tenant or the server.
    /// </summary>
    public interface IFreezeGate
    {
        /// <summary>
        /// The freeze that holds the given scope, or null. When several do, one that cancels running work wins.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id, or null when no employee is involved.</param>
        /// <param name="lineageId">Lineage id, or null when there is none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The hold, or null.</returns>
        Task<FreezeHold?> FindHoldAsync(string tenantId, string? employeeId, string? lineageId, CancellationToken token = default);
    }
}
