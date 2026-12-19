namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for employee envelopes (AG-6.1).
    /// </summary>
    public interface IEmployeeEnvelopeMethods
    {
        /// <summary>
        /// Store an envelope, replacing the one of the same employee and scope key.
        /// </summary>
        /// <param name="envelope">Envelope.</param>
        /// <param name="scopeKey">Its duty, tier and target as one key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The envelope.</returns>
        Task<EmployeeEnvelope> UpsertAsync(EmployeeEnvelope envelope, string scopeKey, CancellationToken token = default);

        /// <summary>
        /// Remove an envelope.
        /// </summary>
        /// <param name="employeeId">Employee.</param>
        /// <param name="scopeKey">Scope key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when one was removed.</returns>
        Task<bool> DeleteAsync(string employeeId, string scopeKey, CancellationToken token = default);

        /// <summary>
        /// The envelopes of one employee.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Envelopes, oldest first.</returns>
        Task<List<EmployeeEnvelope>> EnumerateByEmployeeAsync(string tenantId, string employeeId, CancellationToken token = default);

        /// <summary>
        /// Every envelope of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Envelopes.</returns>
        Task<List<EmployeeEnvelope>> EnumerateByTenantAsync(string tenantId, CancellationToken token = default);
    }
}
