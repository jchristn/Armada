namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Database operations for the skills attached to employees (employee_skills, AG-3.8).
    /// </summary>
    public interface IEmployeeSkillMethods
    {
        /// <summary>
        /// The IDs of the skills attached to an employee, oldest first.
        /// </summary>
        /// <param name="employeeId">Employee ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Skill IDs.</returns>
        Task<List<string>> ReadSkillIdsAsync(string employeeId, CancellationToken token = default);

        /// <summary>
        /// The skills attached to every employee of a tenant, by employee ID.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Skill IDs by employee ID; an employee with none is left out.</returns>
        Task<Dictionary<string, List<string>>> ReadByTenantAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Replace the skills attached to an employee.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee ID.</param>
        /// <param name="skillIds">Skill IDs to attach.</param>
        /// <param name="userId">The person behind the change.</param>
        /// <param name="byEmployeeId">The employee that made the change, or null for a person.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task ReplaceAsync(string tenantId, string employeeId, IReadOnlyList<string> skillIds, string? userId, string? byEmployeeId, CancellationToken token = default);

        /// <summary>
        /// Remove a skill from every employee it is attached to.
        /// </summary>
        /// <param name="skillId">Skill ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many links were removed.</returns>
        Task<int> DetachEverywhereAsync(string skillId, CancellationToken token = default);
    }
}
