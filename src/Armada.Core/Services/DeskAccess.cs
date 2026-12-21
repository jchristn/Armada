namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Who may read an employee's desk and inbox: a tenant admin, the employee's own run and the runs of the managers above
    /// it, and a person who may talk to the root executive of its organization.
    /// </summary>
    public sealed class DeskAccess
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly OrganizationTreeService _Tree;
        private readonly OfficeService _Offices;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public DeskAccess(DatabaseDriver database)
        {
            ArgumentNullException.ThrowIfNull(database);
            _Database = database;
            _Tree = new OrganizationTreeService(database);
            _Offices = new OfficeService(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The employee of an id, or of a name in the caller's tenant, that the caller may read; null otherwise.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="idOrName">Employee id (emp_ prefix) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<Employee?> FindAsync(AuthContext caller, string? idOrName, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrWhiteSpace(idOrName)) return null;
            string key = idOrName.Trim();
            Employee? employee = await _Database.Employees.ReadAsync(key, token).ConfigureAwait(false);
            if (employee == null && !key.StartsWith(Constants.EmployeeIdPrefix, StringComparison.Ordinal))
                employee = await EmployeeNameLookup.ReadAsync(_Database, caller.TenantId ?? Constants.DefaultTenantId, key, token).ConfigureAwait(false);
            if (employee == null || !await CanReadAsync(caller, employee, token).ConfigureAwait(false)) return null;
            return employee;
        }

        /// <summary>
        /// Whether the caller may read the employee's desk and inbox.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employee">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it may.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<bool> CanReadAsync(AuthContext caller, Employee employee, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(employee);
            if (caller.IsAdmin) return true;
            string tenantId = employee.TenantId ?? Constants.DefaultTenantId;
            if (!String.Equals(caller.TenantId, tenantId, StringComparison.Ordinal)) return false;
            if (!String.IsNullOrEmpty(caller.EmployeeId))
            {
                if (String.Equals(caller.EmployeeId, employee.Id, StringComparison.Ordinal)) return true;
                List<Employee> above = await _Tree.ReadAncestorsAsync(tenantId, employee.Id, token).ConfigureAwait(false);
                return above.Any(e => String.Equals(e.Id, caller.EmployeeId, StringComparison.Ordinal));
            }

            if (caller.IsTenantAdmin) return true;
            Employee? root = await _Tree.ReadRootAsync(tenantId, employee.Id, token).ConfigureAwait(false);
            return root != null && await _Offices.CanConverseAsync(caller, root, token).ConfigureAwait(false);
        }

        #endregion
    }
}
