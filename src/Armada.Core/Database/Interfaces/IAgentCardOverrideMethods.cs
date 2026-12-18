namespace Armada.Core.Database.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for what is written over an employee's generated Agent Card (employee_card_fields and
    /// employee_card_skills, AG-3.10).
    /// </summary>
    public interface IAgentCardOverrideMethods
    {
        /// <summary>
        /// The overrides of an employee; empty when it has none.
        /// </summary>
        /// <param name="employeeId">Employee ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Overrides.</returns>
        Task<AgentCardOverrides> ReadAsync(string employeeId, CancellationToken token = default);

        /// <summary>
        /// Replace the overrides of an employee.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee ID.</param>
        /// <param name="overrides">The new overrides.</param>
        /// <param name="userId">The person behind the change.</param>
        /// <param name="byEmployeeId">The manager that made the change, or null for a person.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task WriteAsync(string tenantId, string employeeId, AgentCardOverrides overrides, string? userId, string? byEmployeeId, CancellationToken token = default);
    }
}
