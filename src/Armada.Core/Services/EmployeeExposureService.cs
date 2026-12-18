namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Who outside the tree may reach an employee over A2A (AG-4.5): None, the people and peers of its tenant (Tenant), or
    /// anyone for its card (Public). The employee's owner and the tenant's administrators change it. Lowering it is open to
    /// any such caller, a token or an agent's run included; raising it is a person's act (PersonOnlyActs, RaiseExposure).
    /// </summary>
    public sealed class EmployeeExposureService
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public EmployeeExposureService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// Whether one exposure reaches further than another.
        /// </summary>
        /// <param name="from">The exposure now.</param>
        /// <param name="to">The exposure asked for.</param>
        /// <returns>True when the change raises it.</returns>
        public static bool Raises(EmployeeExposureEnum from, EmployeeExposureEnum to)
        {
            return Rank(to) > Rank(from);
        }

        /// <summary>
        /// Set the exposure of an employee.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee ID.</param>
        /// <param name="exposure">The exposure.</param>
        /// <param name="lowerOnly">True when the surface may only lower it (the MCP tool); a raise is then refused.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee after the change.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">The caller sees no such employee.</exception>
        /// <exception cref="UnauthorizedAccessException">The caller is not the owner or an administrator.</exception>
        /// <exception cref="PersonOnlyException">The change raises the exposure and the caller is not a signed-in person, or the surface only lowers.</exception>
        /// <exception cref="InvalidOperationException">The employee is retired.</exception>
        public async Task<Employee> SetAsync(AuthContext caller, string? employeeId, EmployeeExposureEnum exposure, bool lowerOnly = false, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (!Enum.IsDefined(exposure)) throw new ArgumentException("Exposure is None, Tenant or Public.", nameof(exposure));
            Employee? employee = String.IsNullOrWhiteSpace(employeeId) ? null : await _Database.Employees.ReadAsync(employeeId.Trim(), token).ConfigureAwait(false);
            if (employee == null || !ScopedVisibility.CanView(caller, employee.Scope, employee.TenantId, employee.UserId))
                throw new KeyNotFoundException("Employee not found: " + employeeId + ". Search the directory to find one.");
            bool owner = !String.IsNullOrEmpty(caller.UserId) && (caller.UserId == employee.OwnerUserId || (employee.OwnerUserId == null && caller.UserId == employee.CreatedByUserId));
            if (!caller.IsAdmin && !caller.IsTenantAdmin && !owner)
                throw new UnauthorizedAccessException("Only the owner of " + employee.Name + " or an administrator of its tenant may change its exposure.");
            if (employee.Status == EmployeeStatusEnum.Retired) throw new InvalidOperationException(employee.Name + " is retired and cannot be exposed.");
            if (Raises(employee.Exposure, exposure))
            {
                if (lowerOnly) throw new PersonOnlyException("This tool only lowers an employee's exposure. Raising it to " + exposure + " is a person's act: use the dashboard or armada employee expose.");
                if (!CallerKinds.IsPerson(caller) || caller.ConversationId != null)
                    throw new PersonOnlyException("Raising an employee's exposure is a person's act. A token or an agent cannot do it; sign in and do it there.");
            }

            if (employee.Exposure == exposure) return employee;
            employee.Exposure = exposure;
            await _Database.Employees.UpdateAsync(employee, null, null, token).ConfigureAwait(false);
            return employee;
        }

        private static int Rank(EmployeeExposureEnum exposure)
        {
            switch (exposure)
            {
                case EmployeeExposureEnum.Public: return 2;
                case EmployeeExposureEnum.Tenant: return 1;
                default: return 0;
            }
        }
    }
}
