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
    using Armada.Core.Services.Organization;

    /// <summary>
    /// Reads the employee a mission runs as, honoring tenant and user scope: an employee of the tenant that the user may
    /// use. A row without a tenant belongs to the default tenant, as employees always have one.
    /// </summary>
    public static class EmployeeScopeLookup
    {
        #region Public-Methods

        /// <summary>
        /// Whether a reference is an employee id rather than a name.
        /// </summary>
        /// <param name="employee">Employee id or name.</param>
        /// <returns>True for an id.</returns>
        public static bool IsId(string? employee)
        {
            return employee != null && employee.StartsWith(Constants.EmployeeIdPrefix, StringComparison.Ordinal);
        }

        /// <summary>
        /// Read an employee by id or name as seen by a tenant and user.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="tenantId">Tenant, or null for the default tenant.</param>
        /// <param name="employee">Employee id or name.</param>
        /// <param name="userId">User, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee, or null when none is visible.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public static async Task<Employee?> ReadAsync(DatabaseDriver database, string? tenantId, string? employee, string? userId = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            if (String.IsNullOrWhiteSpace(employee)) return null;
            string tenant = Tenant(tenantId);
            string wanted = employee.Trim();
            Employee? found = IsId(wanted) ? await database.Employees.ReadAsync(tenant, wanted, token).ConfigureAwait(false) : null;
            found ??= await EmployeeNameLookup.ReadAsync(database, tenant, wanted, token).ConfigureAwait(false);
            return found != null && Visible(found, userId) ? found : null;
        }

        /// <summary>
        /// Read the shared built-in employee that holds a duty.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="tenantId">Tenant, or null for the default tenant.</param>
        /// <param name="duty">Duty.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee, or null when the duty has none or it is retired.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public static async Task<Employee?> ReadBuiltInAsync(DatabaseDriver database, string? tenantId, DutyEnum duty, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            string? name = DutyCatalog.For(duty).BuiltInEmployeeName;
            if (name == null) return null;
            string tenant = Tenant(tenantId);
            Employee? found = null;
            if (DutyCatalog.For(duty).OwnEmployeeFirst)
            {
                // Another built-in employee has this duty only because a person gave it, before or after there was one for it.
                CompanyRole role = CompanyStructure.ForDuty(duty)!;
                found = (await WithDutyAsync(database, tenant, duty, token).ConfigureAwait(false)).OrderBy(e => CompanyStructure.IsNamedFor(role, e)).FirstOrDefault();
                return found == null || !Visible(found, null) ? null : found;
            }

            found = await database.Employees.ReadByNameAsync(tenant, name, token).ConfigureAwait(false);
            if (found == null || !found.IsBuiltIn || !found.Duties.Contains(duty))
                found = (await WithDutyAsync(database, tenant, duty, token).ConfigureAwait(false)).FirstOrDefault();
            return found == null || found.Status == EmployeeStatusEnum.Retired || !Visible(found, null) ? null : found;
        }

        /// <summary>
        /// Whether a user may use an employee of their tenant.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="userId">User, or null.</param>
        /// <returns>True when the employee is not private to someone else.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public static bool Visible(Employee employee, string? userId)
        {
            ArgumentNullException.ThrowIfNull(employee);
            return employee.UserId == null || employee.UserId == userId || employee.Scope == ScopeEnum.TenantWide;
        }

        #endregion

        #region Private-Methods

        private static async Task<List<Employee>> WithDutyAsync(DatabaseDriver database, string tenant, DutyEnum duty, CancellationToken token)
        {
            return await database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenant), new EmployeeCriteria { Duty = duty, IsBuiltIn = true, ExcludeRetired = true }, token).ConfigureAwait(false);
        }

        private static string Tenant(string? tenantId)
        {
            return String.IsNullOrEmpty(tenantId) ? Constants.DefaultTenantId : tenantId;
        }

        #endregion
    }
}
