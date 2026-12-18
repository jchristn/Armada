namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// What a manifest is read against: the employees the caller may see, the captains and the runtime logins of its tenant,
    /// each by name and by id.
    /// </summary>
    internal sealed class ManifestContext
    {
        #region Internal-Members

        internal string TenantId { get; }

        internal List<Employee> Employees { get; }

        internal List<Captain> Captains { get; }

        internal List<RuntimeLogin> Logins { get; }

        #endregion

        #region Private-Members

        private readonly Dictionary<string, Employee> _ByName;
        private readonly Dictionary<string, Employee> _ById;

        #endregion

        #region Constructors-and-Factories

        private ManifestContext(string tenantId, List<Employee> employees, List<Captain> captains, List<RuntimeLogin> logins)
        {
            TenantId = tenantId;
            Employees = employees;
            Captains = captains;
            Logins = logins;
            _ByName = new Dictionary<string, Employee>(StringComparer.OrdinalIgnoreCase);
            foreach (Employee employee in employees) _ByName[employee.Name] = employee;
            _ById = employees.ToDictionary(e => e.Id, e => e, StringComparer.Ordinal);
        }

        internal static async Task<ManifestContext> ReadAsync(DatabaseDriver database, AuthContext caller, CancellationToken token)
        {
            string tenantId = TenantOf(caller);
            List<Employee> employees = await database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForEmployees(caller), null, token).ConfigureAwait(false);
            employees = employees.Where(e => String.Equals(e.TenantId, tenantId, StringComparison.Ordinal)).ToList();
            List<Captain> captains = await database.Captains.EnumerateAsync(tenantId, token).ConfigureAwait(false);
            List<RuntimeLogin> logins = await database.RuntimeLogins.EnumerateAsync(tenantId, token).ConfigureAwait(false);
            return new ManifestContext(tenantId, employees, captains, logins);
        }

        #endregion

        #region Internal-Methods

        internal static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        internal Employee? Employee(string? nameOrId)
        {
            if (String.IsNullOrWhiteSpace(nameOrId)) return null;
            string key = nameOrId.Trim();
            return _ById.TryGetValue(key, out Employee? byId) ? byId : _ByName.TryGetValue(key, out Employee? byName) ? byName : null;
        }

        internal void Remember(Employee employee)
        {
            Employees.RemoveAll(e => e.Id == employee.Id);
            Employees.Add(employee);
            _ByName[employee.Name] = employee;
            _ById[employee.Id] = employee;
        }

        internal Captain? Captain(string? nameOrId)
        {
            if (String.IsNullOrWhiteSpace(nameOrId)) return null;
            string key = nameOrId.Trim();
            return Captains.FirstOrDefault(c => String.Equals(c.Id, key, StringComparison.Ordinal))
                ?? Captains.FirstOrDefault(c => String.Equals(c.Name, key, StringComparison.OrdinalIgnoreCase));
        }

        internal RuntimeLogin? Login(string? nameOrId)
        {
            if (String.IsNullOrWhiteSpace(nameOrId)) return null;
            string key = nameOrId.Trim();
            return Logins.FirstOrDefault(l => String.Equals(l.Id, key, StringComparison.Ordinal))
                ?? Logins.FirstOrDefault(l => String.Equals(l.Name, key, StringComparison.OrdinalIgnoreCase));
        }

        internal string NameOfEmployee(string? id)
        {
            return id != null && _ById.TryGetValue(id, out Employee? employee) ? employee.Name : id ?? "";
        }

        #endregion
    }
}
