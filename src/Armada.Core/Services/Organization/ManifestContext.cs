namespace Armada.Core.Services.Organization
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
    /// What a manifest is read against: the employees the caller may see, the captains and the runtime logins of its tenant,
    /// each by name and by id, and the fleets, vessels and pipelines that authority may name.
    /// </summary>
    internal sealed class ManifestContext
    {
        #region Internal-Members

        internal string TenantId { get; }

        internal List<Employee> Employees { get; }

        internal List<Captain> Captains { get; }

        internal List<RuntimeLogin> Logins { get; }

        internal List<Fleet> Fleets { get; private set; } = new List<Fleet>();

        internal List<Vessel> Vessels { get; private set; } = new List<Vessel>();

        internal List<Pipeline> Pipelines { get; private set; } = new List<Pipeline>();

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
            List<Pipeline> pipelines = await database.Pipelines.EnumerateAsync(token).ConfigureAwait(false);
            return new ManifestContext(tenantId, employees, captains, logins)
            {
                Fleets = await database.Fleets.EnumerateAsync(tenantId, token).ConfigureAwait(false),
                Vessels = await database.Vessels.EnumerateAsync(tenantId, token).ConfigureAwait(false),
                Pipelines = pipelines.Where(p => String.IsNullOrEmpty(p.TenantId) || String.Equals(p.TenantId, tenantId, StringComparison.Ordinal)).ToList()
            };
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
            if (_ById.TryGetValue(key, out Employee? byId)) return byId;
            if (_ByName.TryGetValue(key, out Employee? byName)) return byName;
            // A manifest exported or written before the company structure names a built-in employee by its earlier name.
            CompanyRole? role = CompanyStructure.ForPreviousName(key);
            return role == null ? null : CompanyStructure.FindHolder(role, Employees);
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

        // The value of an authority scope as a file writes it: the name of what it points at, or the value itself.
        internal string ScopeName(AuthorityScope scope)
        {
            if (scope.Value == AuthorityScope.Any) return scope.Value;
            return scope.Kind switch
            {
                AuthorityScopeKindEnum.Subtree => Employee(scope.Value)?.Name ?? scope.Value,
                AuthorityScopeKindEnum.Captain => Captain(scope.Value)?.Name ?? scope.Value,
                AuthorityScopeKindEnum.Login => Login(scope.Value)?.Name ?? scope.Value,
                AuthorityScopeKindEnum.Fleet => Fleets.FirstOrDefault(f => Is(scope.Value, f.Id, f.Name))?.Name ?? scope.Value,
                AuthorityScopeKindEnum.Vessel => Vessels.FirstOrDefault(v => Is(scope.Value, v.Id, v.Name))?.Name ?? scope.Value,
                AuthorityScopeKindEnum.Pipeline => Pipelines.FirstOrDefault(p => Is(scope.Value, p.Id, p.Name))?.Name ?? scope.Value,
                _ => scope.Value
            };
        }

        // The value of an authority scope as Armada stores it: the id of what a file names, or the value itself.
        internal string ScopeId(AuthorityScope scope)
        {
            if (scope.Value == AuthorityScope.Any) return scope.Value;
            return scope.Kind switch
            {
                AuthorityScopeKindEnum.Subtree => Employee(scope.Value)?.Id ?? scope.Value,
                AuthorityScopeKindEnum.Captain => Captain(scope.Value)?.Id ?? scope.Value,
                AuthorityScopeKindEnum.Login => Login(scope.Value)?.Id ?? scope.Value,
                AuthorityScopeKindEnum.Fleet => Fleets.FirstOrDefault(f => Is(scope.Value, f.Id, f.Name))?.Id ?? scope.Value,
                AuthorityScopeKindEnum.Vessel => Vessels.FirstOrDefault(v => Is(scope.Value, v.Id, v.Name))?.Id ?? scope.Value,
                AuthorityScopeKindEnum.Pipeline => Pipelines.FirstOrDefault(p => Is(scope.Value, p.Id, p.Name))?.Id ?? scope.Value,
                _ => scope.Value
            };
        }

        internal string NameOfEmployee(string? id)
        {
            return id != null && _ById.TryGetValue(id, out Employee? employee) ? employee.Name : id ?? "";
        }

        #endregion

        #region Private-Methods

        private static bool Is(string value, string id, string name)
        {
            return String.Equals(value.Trim(), id, StringComparison.Ordinal) || String.Equals(value.Trim(), name, StringComparison.OrdinalIgnoreCase);
        }

        #endregion
    }
}
