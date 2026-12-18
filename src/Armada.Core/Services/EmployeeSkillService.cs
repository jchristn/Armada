namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The skills of an employee (AG-3.8): those attached to it, and those whose reach takes them to it. A skill reaches the
    /// prompt as it does for a project profile, plus the employee's own. Thread safe.
    /// </summary>
    public sealed class EmployeeSkillService : IEmployeeSkillWriter
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public EmployeeSkillService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The skills of an employee the caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The skills.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller sees no such employee.</exception>
        public async Task<EmployeeSkills> ReadAsync(AuthContext caller, string employeeId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Employee employee = await RequireVisibleAsync(caller, employeeId, token).ConfigureAwait(false);
            return await DescribeAsync(employee, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Replace the skills attached to an employee. A person who may edit the employee does it, and so does a run whose
        /// employee is above it; a mission's run does not.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee ID.</param>
        /// <param name="request">Skill IDs or names.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The skills after the change.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the employee or a skill is not found.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not change the employee.</exception>
        /// <exception cref="CollectionLimitExceededException">Thrown when the list is too long.</exception>
        public async Task<EmployeeSkills> SetAsync(AuthContext caller, string employeeId, EmployeeSkillsRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            CollectionBounds.Validate(request);
            Employee employee = await RequireVisibleAsync(caller, employeeId, token).ConfigureAwait(false);
            await RequireMayChangeAsync(caller, employee, token).ConfigureAwait(false);
            List<Skill> visible = await VisibleSkillsAsync(caller, employee.TenantId!, token).ConfigureAwait(false);
            List<string> ids = new List<string>();
            foreach (string reference in request.Skills.Where(r => !String.IsNullOrWhiteSpace(r)).Select(r => r.Trim()))
            {
                Skill? skill = visible.FirstOrDefault(s => String.Equals(s.Id, reference, StringComparison.Ordinal))
                    ?? visible.FirstOrDefault(s => String.Equals(s.Name, reference, StringComparison.OrdinalIgnoreCase));
                if (skill == null) throw new KeyNotFoundException("Skill not found: " + reference + ". List the skills with enumerate entityType skills.");
                ids.Add(skill.Id);
            }

            await _Database.EmployeeSkills.ReplaceAsync(employee.TenantId!, employee.Id, ids, caller.UserId, caller.EmployeeId, token).ConfigureAwait(false);
            return await DescribeAsync(employee, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The active skills an employee has: attached ones first, then those whose reach takes them to it. This is what its
        /// prompt, its Agent Card and the directory use.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Skills, each once.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public async Task<List<Skill>> EffectiveAsync(Employee employee, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            EmployeeSkills skills = await DescribeAsync(employee, token).ConfigureAwait(false);
            return skills.Attached.Concat(skills.Reaching).Where(s => s.Active).GroupBy(s => s.Id, StringComparer.Ordinal).Select(g => g.First()).ToList();
        }

        /// <summary>
        /// The skills of an employee, attached and reaching.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The skills.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public async Task<EmployeeSkills> DescribeAsync(Employee employee, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            EmployeeSkills result = new EmployeeSkills { EmployeeId = employee.Id };
            if (String.IsNullOrEmpty(employee.TenantId)) return result;
            List<Skill> tenant = await _Database.Skills.EnumerateAllAsync(new SkillQuery { TenantId = employee.TenantId, MaxResults = CollectionLimits.MaxPageSize }, token).ConfigureAwait(false);
            Dictionary<string, Skill> byId = tenant.ToDictionary(s => s.Id, StringComparer.Ordinal);
            foreach (string id in await _Database.EmployeeSkills.ReadSkillIdsAsync(employee.Id, token).ConfigureAwait(false))
            {
                if (byId.TryGetValue(id, out Skill? skill)) result.Attached.Add(skill);
            }

            List<Skill> reaching = tenant.Where(s => s.Reach != SkillReachEnum.Tenant && !String.IsNullOrEmpty(s.ReachEmployeeId)).ToList();
            if (reaching.Count == 0) return result;
            HashSet<string> chain = new HashSet<string>((await _Database.Employees.EnumerateChainAsync(employee.TenantId, employee.Id, token).ConfigureAwait(false)).Select(e => e.Id), StringComparer.Ordinal);
            chain.Add(employee.Id);
            foreach (Skill skill in reaching)
            {
                bool reaches = skill.Reach == SkillReachEnum.Employee
                    ? String.Equals(skill.ReachEmployeeId, employee.Id, StringComparison.Ordinal)
                    : chain.Contains(skill.ReachEmployeeId!);
                if (reaches && !result.Attached.Any(a => a.Id == skill.Id)) result.Reaching.Add(skill);
            }

            return result;
        }

        /// <summary>
        /// Replace the skills attached to an employee for a retune, whose caller the retune has checked already. Each id must
        /// name a skill of the employee's tenant.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="skillIds">Skill ids after the change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId, employeeId or skillIds is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when an id names no skill of the tenant.</exception>
        public async Task WriteAsync(string tenantId, string employeeId, IReadOnlyList<string> skillIds, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(tenantId);
            ArgumentNullException.ThrowIfNull(employeeId);
            ArgumentNullException.ThrowIfNull(skillIds);
            List<Skill> tenant = await _Database.Skills.EnumerateAllAsync(new SkillQuery { TenantId = tenantId, MaxResults = CollectionLimits.MaxPageSize }, token).ConfigureAwait(false);
            List<string> ids = new List<string>();
            foreach (string reference in skillIds.Where(r => !String.IsNullOrWhiteSpace(r)).Select(r => r.Trim()))
            {
                Skill? skill = tenant.FirstOrDefault(s => String.Equals(s.Id, reference, StringComparison.Ordinal))
                    ?? tenant.FirstOrDefault(s => String.Equals(s.Name, reference, StringComparison.OrdinalIgnoreCase));
                if (skill == null) throw new KeyNotFoundException("Skill not found: " + reference + ". List the skills with enumerate entityType skills.");
                if (!ids.Contains(skill.Id)) ids.Add(skill.Id);
            }

            await _Database.EmployeeSkills.ReplaceAsync(tenantId, employeeId, ids, null, null, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task<Employee> RequireVisibleAsync(AuthContext caller, string employeeId, CancellationToken token)
        {
            Employee? employee = String.IsNullOrWhiteSpace(employeeId) ? null : await _Database.Employees.ReadAsync(employeeId.Trim(), token).ConfigureAwait(false);
            if (employee == null || !ScopedVisibility.CanView(caller, employee.Scope, employee.TenantId, employee.UserId))
                throw new KeyNotFoundException("Employee not found: " + employeeId + ". List the employees to see their names and ids.");
            return employee;
        }

        private async Task RequireMayChangeAsync(AuthContext caller, Employee employee, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(caller.MissionId)) throw new UnauthorizedAccessException("A mission cannot change the skills of an employee.");
            if (employee.Status == EmployeeStatusEnum.Retired) throw new ArgumentException(employee.Name + " is retired.");
            if (!String.IsNullOrEmpty(caller.EmployeeId))
            {
                if (!await OrganizationLines.IsBelowAsync(_Database, employee.TenantId!, employee.Id, caller.EmployeeId, token).ConfigureAwait(false))
                    throw new UnauthorizedAccessException("You change the skills of employees below you only. " + employee.Name + " is not one.");
                return;
            }

            if (!ScopedVisibility.CanEdit(caller, employee.Scope, employee.TenantId, employee.UserId))
                throw new UnauthorizedAccessException("You may only change your own employees; a tenant-wide employee requires a tenant admin.");
        }

        private async Task<List<Skill>> VisibleSkillsAsync(AuthContext caller, string tenantId, CancellationToken token)
        {
            List<Skill> tenant = await _Database.Skills.EnumerateAllAsync(new SkillQuery { TenantId = tenantId, MaxResults = CollectionLimits.MaxPageSize }, token).ConfigureAwait(false);
            return tenant.Where(s => ScopedVisibility.CanView(caller, s.Scope, s.TenantId, s.UserId)).ToList();
        }

        #endregion
    }
}
