namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Writes skills for REST and MCP alike (AG-3.8). A person writes them as before: a regular user their own, a tenant
    /// admin tenant-wide ones. A run writes only skills for employees below its own (reach Subtree or Employee), which is how
    /// an executive writes skills for its subtree; the Retune authority the MCP gate checks covers that. A mission's run
    /// writes none. Thread safe.
    /// </summary>
    public sealed class SkillService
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
        public SkillService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Create a skill.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="skill">The skill.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored skill.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or skill is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the name is missing or the reach is not valid.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not write a skill with that reach.</exception>
        public async Task<Skill> CreateAsync(AuthContext caller, Skill skill, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(skill);
            RefuseMission(caller);
            if (String.IsNullOrWhiteSpace(skill.Name)) throw new ArgumentException("Name is required");
            skill.TenantId = caller.IsAdmin && !String.IsNullOrWhiteSpace(skill.TenantId) ? skill.TenantId.Trim() : TenantOf(caller);
            skill.UserId = caller.UserId;
            skill.CreatedByEmployeeId = caller.EmployeeId;
            skill.IsBuiltIn = false;
            if (IsRun(caller))
            {
                skill.Scope = ScopeEnum.TenantWide;
                await RequireRunReachAsync(caller, skill, token).ConfigureAwait(false);
            }
            else
            {
                skill.Scope = ScopedVisibility.ResolveCreateScope(caller, skill.Scope);
                await RequirePersonReachAsync(caller, skill, token).ConfigureAwait(false);
            }

            skill.CreatedUtc = DateTime.UtcNow;
            return await _Database.Skills.CreateAsync(skill, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Change a skill: its name, description, category, content, whether it is active, and its reach.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Skill ID.</param>
        /// <param name="incoming">The new values.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored skill.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or incoming is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller sees no such skill.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not change it.</exception>
        /// <exception cref="ArgumentException">Thrown when the reach is not valid.</exception>
        public async Task<Skill> UpdateAsync(AuthContext caller, string id, Skill incoming, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(incoming);
            RefuseMission(caller);
            Skill existing = await RequireVisibleAsync(caller, id, token).ConfigureAwait(false);
            await RequireMayChangeAsync(caller, existing, token).ConfigureAwait(false);
            existing.Name = incoming.Name;
            existing.Description = Normalize(incoming.Description);
            existing.Category = Normalize(incoming.Category);
            existing.Content = incoming.Content ?? String.Empty;
            existing.Active = incoming.Active;
            existing.Reach = incoming.Reach;
            existing.ReachEmployeeId = Normalize(incoming.ReachEmployeeId);
            if (IsRun(caller)) await RequireRunReachAsync(caller, existing, token).ConfigureAwait(false);
            else
            {
                if (caller.IsAdmin || caller.IsTenantAdmin) existing.Scope = incoming.Scope;
                await RequirePersonReachAsync(caller, existing, token).ConfigureAwait(false);
            }

            existing.LastUpdateUtc = DateTime.UtcNow;
            return await _Database.Skills.UpdateAsync(existing, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Delete a skill and take it off every employee it is attached to.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Skill ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller sees no such skill.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not delete it.</exception>
        public async Task DeleteAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            RefuseMission(caller);
            Skill existing = await RequireVisibleAsync(caller, id, token).ConfigureAwait(false);
            await RequireMayChangeAsync(caller, existing, token).ConfigureAwait(false);
            await _Database.Skills.DeleteAsync(existing.Id, null, token).ConfigureAwait(false);
            await _Database.EmployeeSkills.DetachEverywhereAsync(existing.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read a skill the caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Skill ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The skill, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<Skill?> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrWhiteSpace(id)) return null;
            Skill? skill = await _Database.Skills.ReadAsync(id.Trim(), null, token).ConfigureAwait(false);
            return skill != null && ScopedVisibility.CanView(caller, skill.Scope, skill.TenantId, skill.UserId) ? skill : null;
        }

        #endregion

        #region Private-Methods

        private static bool IsRun(AuthContext caller)
        {
            return !String.IsNullOrEmpty(caller.EmployeeId);
        }

        private static void RefuseMission(AuthContext caller)
        {
            if (!String.IsNullOrEmpty(caller.MissionId)) throw new UnauthorizedAccessException("A mission cannot write skills.");
        }

        private async Task<Skill> RequireVisibleAsync(AuthContext caller, string id, CancellationToken token)
        {
            return await ReadAsync(caller, id, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Skill not found: " + id + ". List the skills with enumerate entityType skills.");
        }

        private async Task RequireMayChangeAsync(AuthContext caller, Skill existing, CancellationToken token)
        {
            if (IsRun(caller))
            {
                if (existing.Reach == SkillReachEnum.Tenant || String.IsNullOrEmpty(existing.ReachEmployeeId)
                    || !await OrganizationLines.IsBelowAsync(_Database, existing.TenantId ?? "", existing.ReachEmployeeId, caller.EmployeeId!, token).ConfigureAwait(false))
                    throw new UnauthorizedAccessException("You change only the skills of employees below you. " + existing.Name + " reaches others.");
                return;
            }

            if (!ScopedVisibility.CanEdit(caller, existing.Scope, existing.TenantId, existing.UserId))
                throw new UnauthorizedAccessException("You may only change your own skills; a tenant-wide skill requires a tenant admin.");
        }

        private async Task RequireRunReachAsync(AuthContext caller, Skill skill, CancellationToken token)
        {
            if (skill.Reach == SkillReachEnum.Tenant || String.IsNullOrWhiteSpace(skill.ReachEmployeeId))
                throw new UnauthorizedAccessException("An employee writes skills for the employees below it only: set reach to Subtree or Employee and employeeId to one of them. A tenant-wide skill is a person's to write.");
            skill.ReachEmployeeId = skill.ReachEmployeeId.Trim();
            if (!await OrganizationLines.IsBelowAsync(_Database, skill.TenantId ?? "", skill.ReachEmployeeId, caller.EmployeeId!, token).ConfigureAwait(false))
                throw new UnauthorizedAccessException("You write skills for the employees below you only. " + skill.ReachEmployeeId + " is not one.");
        }

        private async Task RequirePersonReachAsync(AuthContext caller, Skill skill, CancellationToken token)
        {
            if (skill.Reach == SkillReachEnum.Tenant)
            {
                skill.ReachEmployeeId = null;
                return;
            }

            if (String.IsNullOrWhiteSpace(skill.ReachEmployeeId)) throw new ArgumentException("A skill with reach " + skill.Reach + " names the employee in ReachEmployeeId.");
            skill.ReachEmployeeId = skill.ReachEmployeeId.Trim();
            Employee? employee = await _Database.Employees.ReadAsync(skill.ReachEmployeeId, token).ConfigureAwait(false);
            if (employee == null || !String.Equals(employee.TenantId, skill.TenantId, StringComparison.Ordinal) || !ScopedVisibility.CanView(caller, employee.Scope, employee.TenantId, employee.UserId))
                throw new ArgumentException("Employee not found: " + skill.ReachEmployeeId + ". List the employees to see their names and ids.");
        }

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        private static string? Normalize(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
