namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the names of employees offered as MCP tools (AG-4.15).
    /// </summary>
    public interface IEmployeeToolMethods
    {
        /// <summary>
        /// Store or replace the tool of an employee.
        /// </summary>
        /// <param name="tool">Tool.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tool.</returns>
        Task<EmployeeTool> UpsertAsync(EmployeeTool tool, CancellationToken token = default);

        /// <summary>
        /// Read the tool of an employee.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tool or null.</returns>
        Task<EmployeeTool?> ReadAsync(string employeeId, CancellationToken token = default);

        /// <summary>
        /// Read a tool by its name in a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="toolName">Tool name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tool or null.</returns>
        Task<EmployeeTool?> ReadByNameAsync(string tenantId, string toolName, CancellationToken token = default);

        /// <summary>
        /// Forget the name of an employee's tool.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Whether one was removed.</returns>
        Task<bool> DeleteAsync(string employeeId, CancellationToken token = default);

        /// <summary>
        /// Named tools of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tools.</returns>
        Task<List<EmployeeTool>> EnumerateAsync(string tenantId, CancellationToken token = default);
    }
}
