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
    /// Where two employees stand to each other in the tree, read from the database (AG-3.9, AG-3.11).
    /// </summary>
    public static class OrganizationLines
    {
        /// <summary>
        /// Whether an employee is strictly below a manager.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">The employee.</param>
        /// <param name="managerId">The manager.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the manager is one of the employee's managers.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public static async Task<bool> IsBelowAsync(DatabaseDriver database, string tenantId, string employeeId, string managerId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            if (String.IsNullOrEmpty(tenantId) || String.IsNullOrEmpty(employeeId) || String.IsNullOrEmpty(managerId)) return false;
            if (String.Equals(employeeId, managerId, StringComparison.Ordinal)) return false;
            List<Employee> chain = await database.Employees.EnumerateChainAsync(tenantId, employeeId, token).ConfigureAwait(false);
            return chain.Any(e => String.Equals(e.Id, managerId, StringComparison.Ordinal));
        }

        /// <summary>
        /// The managers of an employee, nearest first, without the employee itself.
        /// </summary>
        /// <param name="byId">Every employee of the tenant by ID.</param>
        /// <param name="employeeId">The employee.</param>
        /// <returns>Its managers, nearest first.</returns>
        /// <exception cref="ArgumentNullException">Thrown when byId is null.</exception>
        public static List<Employee> Managers(IReadOnlyDictionary<string, Employee> byId, string employeeId)
        {
            ArgumentNullException.ThrowIfNull(byId);
            List<Employee> managers = new List<Employee>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal) { employeeId };
            string? next = byId.TryGetValue(employeeId, out Employee? self) ? self.ParentEmployeeId : null;
            while (next != null && seen.Add(next) && byId.TryGetValue(next, out Employee? manager))
            {
                managers.Add(manager);
                next = manager.ParentEmployeeId;
            }

            return managers;
        }

        /// <summary>
        /// Whether an employee is in the subtree of another, the top included.
        /// </summary>
        /// <param name="byId">Every employee of the tenant by ID.</param>
        /// <param name="employeeId">The employee.</param>
        /// <param name="topId">Top of the subtree.</param>
        /// <returns>True when it is the top or below it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when byId is null.</exception>
        public static bool InSubtree(IReadOnlyDictionary<string, Employee> byId, string employeeId, string topId)
        {
            ArgumentNullException.ThrowIfNull(byId);
            if (String.Equals(employeeId, topId, StringComparison.Ordinal)) return true;
            return Managers(byId, employeeId).Any(m => String.Equals(m.Id, topId, StringComparison.Ordinal));
        }

        /// <summary>
        /// The top of the organization an employee is in.
        /// </summary>
        /// <param name="byId">Every employee of the tenant by ID.</param>
        /// <param name="employeeId">The employee.</param>
        /// <returns>The ID of the top.</returns>
        /// <exception cref="ArgumentNullException">Thrown when byId is null.</exception>
        public static string RootOf(IReadOnlyDictionary<string, Employee> byId, string employeeId)
        {
            ArgumentNullException.ThrowIfNull(byId);
            List<Employee> managers = Managers(byId, employeeId);
            return managers.Count == 0 ? employeeId : managers[managers.Count - 1].Id;
        }

        /// <summary>
        /// The nearest manager two employees share, or null when they are in different organizations or one is the other's
        /// manager.
        /// </summary>
        /// <param name="byId">Every employee of the tenant by ID.</param>
        /// <param name="firstId">One employee.</param>
        /// <param name="secondId">The other.</param>
        /// <returns>The common manager, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when byId is null.</exception>
        public static Employee? CommonManager(IReadOnlyDictionary<string, Employee> byId, string firstId, string secondId)
        {
            ArgumentNullException.ThrowIfNull(byId);
            HashSet<string> above = new HashSet<string>(Managers(byId, firstId).Select(m => m.Id), StringComparer.Ordinal);
            if (above.Contains(secondId)) return null;
            foreach (Employee manager in Managers(byId, secondId))
            {
                if (String.Equals(manager.Id, firstId, StringComparison.Ordinal)) return null;
                if (above.Contains(manager.Id)) return manager;
            }

            return null;
        }
    }
}
