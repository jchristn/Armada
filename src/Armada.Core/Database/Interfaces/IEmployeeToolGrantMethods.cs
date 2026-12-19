namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// The tool servers employees hold (AG-6.10).
    /// </summary>
    public interface IEmployeeToolGrantMethods
    {
        /// <summary>
        /// Store a grant. A grant that exists is kept as it is.
        /// </summary>
        /// <param name="grant">Grant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was new.</returns>
        Task<bool> GrantAsync(EmployeeToolGrant grant, CancellationToken token = default);

        /// <summary>
        /// Remove a grant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="toolServerId">Server.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it existed.</returns>
        Task<bool> RevokeAsync(string tenantId, string employeeId, string toolServerId, CancellationToken token = default);

        /// <summary>
        /// The grants of an employee.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Grants, oldest first.</returns>
        Task<List<EmployeeToolGrant>> ListByEmployeeAsync(string tenantId, string employeeId, CancellationToken token = default);

        /// <summary>
        /// The grants of a server.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="toolServerId">Server.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Grants, oldest first.</returns>
        Task<List<EmployeeToolGrant>> ListByServerAsync(string tenantId, string toolServerId, CancellationToken token = default);
    }
}
