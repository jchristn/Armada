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
    /// Team connections (AG-3.11): a line between two subtrees, so that their employees may contact each other. The common
    /// manager of the two sets it for teams below it. Across organizations, or wherever no employee is above both, a person
    /// sets it: a tenant admin, or a person who may edit both employees. A mission's run sets none. Thread safe.
    /// </summary>
    public sealed class TeamConnectionService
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
        public TeamConnectionService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Join two subtrees.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">The tops of the two subtrees.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when an employee is missing, or the two are one line already.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller sees no such employee.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not join them.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the two are joined already.</exception>
        public async Task<TeamConnection> CreateAsync(AuthContext caller, TeamConnectionRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            if (String.IsNullOrWhiteSpace(request.FirstEmployeeId) || String.IsNullOrWhiteSpace(request.SecondEmployeeId))
                throw new ArgumentException("FirstEmployeeId and SecondEmployeeId name the tops of the two teams.");
            string tenantId = TenantOf(caller);
            Dictionary<string, Employee> byId = await TenantEmployeesAsync(tenantId, token).ConfigureAwait(false);
            Employee first = Require(caller, byId, request.FirstEmployeeId.Trim());
            Employee second = Require(caller, byId, request.SecondEmployeeId.Trim());
            if (String.Equals(first.Id, second.Id, StringComparison.Ordinal)) throw new ArgumentException("A team connection joins two different teams.");
            if (OrganizationLines.InSubtree(byId, first.Id, second.Id) || OrganizationLines.InSubtree(byId, second.Id, first.Id))
                throw new ArgumentException(first.Name + " and " + second.Name + " are in one line of management already, so their teams reach each other without a connection.");
            if (first.Status == EmployeeStatusEnum.Retired || second.Status == EmployeeStatusEnum.Retired) throw new ArgumentException("A retired employee's team cannot be joined.");
            RequireMayJoin(caller, byId, first, second);
            TeamConnection? existing = await _Database.TeamConnections.ReadPairAsync(tenantId, first.Id, second.Id, token).ConfigureAwait(false);
            if (existing != null) throw new DuplicateEntityException("TeamConnection", "employees", existing.Id, "The teams of " + first.Name + " and " + second.Name + " are joined already (" + existing.Id + ").");

            string? reason = String.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
            if (reason != null && reason.Length > 1000) throw new ArgumentException("Reason is longer than 1000 characters.");
            TeamConnection connection = new TeamConnection
            {
                TenantId = tenantId,
                FirstEmployeeId = first.Id,
                SecondEmployeeId = second.Id,
                Reason = reason,
                CreatedByUserId = caller.UserId,
                CreatedByEmployeeId = caller.EmployeeId
            };
            await _Database.TeamConnections.CreateAsync(connection, token).ConfigureAwait(false);
            return Named(connection, byId);
        }

        /// <summary>
        /// Remove a connection. Whoever could join the two teams may separate them, and so may the one who joined them.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Connection ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The removed connection.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller sees no such connection.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not remove it.</exception>
        public async Task<TeamConnection> DeleteAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            TeamConnection connection = await RequireConnectionAsync(caller, id, token).ConfigureAwait(false);
            Dictionary<string, Employee> byId = await TenantEmployeesAsync(connection.TenantId!, token).ConfigureAwait(false);
            bool joinedIt = !String.IsNullOrEmpty(caller.EmployeeId) && String.Equals(caller.EmployeeId, connection.CreatedByEmployeeId, StringComparison.Ordinal);
            if (!joinedIt)
            {
                Employee first = byId.TryGetValue(connection.FirstEmployeeId, out Employee? a) ? a : throw new KeyNotFoundException("Employee not found: " + connection.FirstEmployeeId);
                Employee second = byId.TryGetValue(connection.SecondEmployeeId, out Employee? b) ? b : throw new KeyNotFoundException("Employee not found: " + connection.SecondEmployeeId);
                RequireMayJoin(caller, byId, first, second);
            }
            else if (!String.IsNullOrEmpty(caller.MissionId))
            {
                throw new UnauthorizedAccessException("A mission cannot change team connections.");
            }

            await _Database.TeamConnections.DeleteAsync(connection.Id, token).ConfigureAwait(false);
            return Named(connection, byId);
        }

        /// <summary>
        /// Read a connection of the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Connection ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection, with the names of the two employees.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller sees no such connection.</exception>
        public async Task<TeamConnection> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            TeamConnection connection = await RequireConnectionAsync(caller, id, token).ConfigureAwait(false);
            return Named(connection, await TenantEmployeesAsync(connection.TenantId!, token).ConfigureAwait(false));
        }

        /// <summary>
        /// One page of the connections of the caller's tenant; with EmployeeId, those of the subtrees that hold it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        public async Task<EnumerationResult<TeamConnection>> EnumerateAsync(AuthContext caller, TeamConnectionEnumerateRequest query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            string tenantId = TenantOf(caller);
            Dictionary<string, Employee> byId = await TenantEmployeesAsync(tenantId, token).ConfigureAwait(false);
            List<string>? touching = null;
            if (!String.IsNullOrWhiteSpace(query.EmployeeId))
            {
                string employeeId = query.EmployeeId.Trim();
                touching = byId.ContainsKey(employeeId) ? OrganizationLines.Managers(byId, employeeId).Select(e => e.Id).Prepend(employeeId).ToList() : new List<string>();
            }

            EnumerationResult<TeamConnection> page = await _Database.TeamConnections.EnumeratePageAsync(query, tenantId, touching, token).ConfigureAwait(false);
            foreach (TeamConnection connection in page.Objects) Named(connection, byId);
            return page;
        }

        /// <summary>
        /// Every connection of a tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Connections.</returns>
        public Task<List<TeamConnection>> ReadAllAsync(string tenantId, CancellationToken token = default)
        {
            return _Database.TeamConnections.EnumerateAllAsync(tenantId, token);
        }

        #endregion

        #region Private-Methods

        private static void RequireMayJoin(AuthContext caller, Dictionary<string, Employee> byId, Employee first, Employee second)
        {
            if (!String.IsNullOrEmpty(caller.MissionId)) throw new UnauthorizedAccessException("A mission cannot change team connections.");
            if (!String.IsNullOrEmpty(caller.EmployeeId))
            {
                bool above = OrganizationLines.Managers(byId, first.Id).Any(m => m.Id == caller.EmployeeId)
                    && OrganizationLines.Managers(byId, second.Id).Any(m => m.Id == caller.EmployeeId);
                if (!above) throw new UnauthorizedAccessException("An employee joins two teams below it only, as their common manager. Teams of different organizations are joined by a person.");
                return;
            }

            if (caller.IsAdmin || caller.IsTenantAdmin) return;
            if (!ScopedVisibility.CanEdit(caller, first.Scope, first.TenantId, first.UserId) || !ScopedVisibility.CanEdit(caller, second.Scope, second.TenantId, second.UserId))
                throw new UnauthorizedAccessException("You join the teams of your own employees only; tenant-wide employees need a tenant admin.");
        }

        private async Task<TeamConnection> RequireConnectionAsync(AuthContext caller, string id, CancellationToken token)
        {
            TeamConnection? connection = String.IsNullOrWhiteSpace(id) ? null : await _Database.TeamConnections.ReadAsync(id.Trim(), token).ConfigureAwait(false);
            if (connection == null || (!caller.IsAdmin && !String.Equals(connection.TenantId, TenantOf(caller), StringComparison.Ordinal)))
                throw new KeyNotFoundException("Team connection not found: " + id + ". List them with enumerate entityType team_connections.");
            return connection;
        }

        private static Employee Require(AuthContext caller, Dictionary<string, Employee> byId, string id)
        {
            if (!byId.TryGetValue(id, out Employee? employee) || !ScopedVisibility.CanView(caller, employee.Scope, employee.TenantId, employee.UserId))
                throw new KeyNotFoundException("Employee not found: " + id + ". List the employees to see their names and ids.");
            return employee;
        }

        private async Task<Dictionary<string, Employee>> TenantEmployeesAsync(string tenantId, CancellationToken token)
        {
            List<Employee> employees = await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), null, token).ConfigureAwait(false);
            return employees.ToDictionary(e => e.Id, StringComparer.Ordinal);
        }

        private static TeamConnection Named(TeamConnection connection, Dictionary<string, Employee> byId)
        {
            connection.FirstEmployeeName = byId.TryGetValue(connection.FirstEmployeeId, out Employee? first) ? first.Name : null;
            connection.SecondEmployeeName = byId.TryGetValue(connection.SecondEmployeeId, out Employee? second) ? second.Name : null;
            return connection;
        }

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        #endregion
    }
}
