namespace Armada.Core.Services
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Finds an employee of a tenant by what a plan, a request or a tool names it by: its ID, its name or its handle.
    /// </summary>
    public sealed class EmployeeReferenceReader
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when the database is null.</exception>
        public EmployeeReferenceReader(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// Read an employee of a tenant by ID, name or handle.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="reference">ID, name or handle.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee, or null.</returns>
        public async Task<Employee?> ReadAsync(string tenantId, string? reference, CancellationToken token = default)
        {
            string wanted = (reference ?? "").Trim();
            if (wanted.Length == 0 || String.IsNullOrEmpty(tenantId)) return null;
            if (wanted.StartsWith(Constants.EmployeeIdPrefix, StringComparison.Ordinal))
            {
                Employee? byId = await _Database.Employees.ReadAsync(tenantId, wanted, token).ConfigureAwait(false);
                if (byId != null) return byId;
            }

            Employee? byName = await EmployeeNameLookup.ReadAsync(_Database, tenantId, wanted, token).ConfigureAwait(false);
            if (byName != null) return byName;
            if (!EmployeeHandles.IsValid(wanted)) return null;
            return (await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), null, token).ConfigureAwait(false))
                .FirstOrDefault(e => String.Equals(e.Handle, wanted, StringComparison.Ordinal));
        }

        /// <summary>
        /// Read an employee the caller may see, or throw.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="reference">ID, name or handle.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="System.Collections.Generic.KeyNotFoundException">Thrown when there is no such employee the caller may see.</exception>
        public async Task<Employee> RequireVisibleAsync(AuthContext caller, string? reference, CancellationToken token = default)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            Employee? employee = await ReadAsync(TenantOf(caller), reference, token).ConfigureAwait(false);
            if (employee == null || !ScopedVisibility.CanView(caller, employee.Scope, employee.TenantId, employee.UserId))
                throw new System.Collections.Generic.KeyNotFoundException("Employee not found: " + reference + ". Search the directory to find one.");
            return employee;
        }

        /// <summary>
        /// The tenant of a caller, the default tenant when it has none.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <returns>Tenant.</returns>
        public static string TenantOf(AuthContext? caller)
        {
            return String.IsNullOrEmpty(caller?.TenantId) ? Constants.DefaultTenantId : caller!.TenantId!;
        }
    }
}
