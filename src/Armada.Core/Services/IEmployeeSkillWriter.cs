namespace Armada.Core.Services
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Writes the skills attached to an employee. The directory (AG-3.10) implements it; until then a retune of the Skills
    /// class is refused.
    /// </summary>
    public interface IEmployeeSkillWriter
    {
        /// <summary>
        /// Replace the skills attached to an employee.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="skillIds">Skill ids after the change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task WriteAsync(string tenantId, string employeeId, IReadOnlyList<string> skillIds, CancellationToken token = default);
    }
}
