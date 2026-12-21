namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services.Organization;

    /// <summary>
    /// Finds an employee of a tenant by its name, and a built-in employee also by the name it had before the company structure
    /// (<c>Ask Armada</c> finds the CEO, <c>Worker</c> the Software Engineer), so commands, pipelines, mentions and scripts
    /// written with the old names keep working. The new names find them too in a tenant that has not taken the structure on yet,
    /// so a command from the documentation works there. An employee that has the name itself always comes first.
    /// </summary>
    public static class EmployeeNameLookup
    {
        /// <summary>
        /// Read an employee of a tenant by name or previous built-in name.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="name">Name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public static async Task<Employee?> ReadAsync(DatabaseDriver database, string tenantId, string? name, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            if (String.IsNullOrEmpty(tenantId) || String.IsNullOrWhiteSpace(name)) return null;
            string wanted = name.Trim();
            Employee? found = await database.Employees.ReadByNameAsync(tenantId, wanted, token).ConfigureAwait(false);
            if (found != null) return found;
            CompanyRole? role = CompanyStructure.ForPreviousName(wanted) ?? CompanyStructure.Roles.FirstOrDefault(r => String.Equals(r.Name, wanted, StringComparison.OrdinalIgnoreCase));
            if (role == null) return null;
            List<Employee> builtIn = await database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), new EmployeeCriteria { IsBuiltIn = true }, token).ConfigureAwait(false);
            return CompanyStructure.FindHolder(role, builtIn);
        }

        /// <summary>
        /// The names an employee may be called by in a message: its name, and for a built-in employee the name it had before
        /// the company structure.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="builtIn">The tenant's built-in employees, to tell which role the employee holds.</param>
        /// <returns>The names, its own first.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static List<string> NamesOf(Employee employee, IReadOnlyCollection<Employee> builtIn)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(builtIn);
            List<string> names = new List<string> { employee.Name };
            if (!employee.IsBuiltIn) return names;
            foreach (CompanyRole role in CompanyStructure.Roles)
            {
                if (role.PreviousName == null || names.Contains(role.PreviousName)) continue;
                Employee? holder = CompanyStructure.FindHolder(role, builtIn);
                if (holder != null && String.Equals(holder.Id, employee.Id, StringComparison.Ordinal)) names.Add(role.PreviousName);
            }

            return names;
        }
    }
}
