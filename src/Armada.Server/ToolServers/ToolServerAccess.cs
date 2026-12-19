namespace Armada.Server.ToolServers
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Server.Responses;

    /// <summary>
    /// Tool server acts for a caller (AG-6.10), shared by REST, MCP and WebSocket: the tenant comes from the caller, an
    /// employee is found by id or name among those the caller may see, and every refusal is a status with a reason.
    /// Who may call each act is decided before, by the route and tool authorization registries.
    /// </summary>
    public sealed class ToolServerAccess
    {
        private readonly ToolServerService _Service;
        private readonly EmployeeService _Employees;
        private readonly ArmadaSettings _Settings;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="service">Tool server service.</param>
        /// <param name="employees">Employee service.</param>
        /// <param name="settings">Settings.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ToolServerAccess(ToolServerService service, EmployeeService employees, ArmadaSettings settings)
        {
            _Service = service ?? throw new ArgumentNullException(nameof(service));
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>
        /// One page of servers: every tenant's for a global admin of an Admiral its owner runs, else the caller's tenant's.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EnumerationResult<ToolServer>> EnumerateAsync(AuthContext caller, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            string? tenant = caller.IsAdmin && !_Settings.HostedMode ? null : caller.TenantId ?? Armada.Core.Constants.DefaultTenantId;
            return await _Service.EnumerateAsync(tenant, query, token).ConfigureAwait(false);
        }

        /// <summary>
        /// A server by id or name.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="idOrName">Id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Outcome.</returns>
        public async Task<ToolServerOutcome> GetAsync(AuthContext caller, string? idOrName, CancellationToken token = default)
        {
            ToolServer? server = await FindAsync(caller, idOrName, token).ConfigureAwait(false);
            return server == null ? NotFound("tool server", idOrName) : ToolServerOutcome.Ok(server);
        }

        /// <summary>
        /// Register a server.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Outcome; 201 on success.</returns>
        public Task<ToolServerOutcome> CreateAsync(AuthContext caller, ToolServerRequest? request, CancellationToken token = default)
        {
            if (request == null) return Task.FromResult(ToolServerOutcome.Fail(400, "A JSON body with Name, Transport, EffectClass and a Command or Url is required."));
            return GuardAsync(async () => ToolServerOutcome.Ok(await _Service.CreateAsync(caller, TenantOf(caller), request, token).ConfigureAwait(false), 201));
        }

        /// <summary>
        /// Change a server.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="idOrName">Id or name.</param>
        /// <param name="request">What changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Outcome.</returns>
        public async Task<ToolServerOutcome> UpdateAsync(AuthContext caller, string? idOrName, ToolServerRequest? request, CancellationToken token = default)
        {
            if (request == null) return ToolServerOutcome.Fail(400, "A JSON body is required.");
            ToolServer? server = await FindAsync(caller, idOrName, token).ConfigureAwait(false);
            if (server == null) return NotFound("tool server", idOrName);
            return await GuardAsync(async () => ToolServerOutcome.Ok(await _Service.UpdateAsync(caller, server, request, token).ConfigureAwait(false))).ConfigureAwait(false);
        }

        /// <summary>
        /// Remove a server and its grants.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="idOrName">Id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Outcome.</returns>
        public async Task<ToolServerOutcome> DeleteAsync(AuthContext caller, string? idOrName, CancellationToken token = default)
        {
            ToolServer? server = await FindAsync(caller, idOrName, token).ConfigureAwait(false);
            if (server == null) return NotFound("tool server", idOrName);
            await _Service.DeleteAsync(server.TenantId, server.Id, token).ConfigureAwait(false);
            return ToolServerOutcome.Ok(new SuccessResult { Success = true });
        }

        /// <summary>
        /// Probe a server.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="idOrName">Id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Outcome.</returns>
        public async Task<ToolServerOutcome> ProbeAsync(AuthContext caller, string? idOrName, CancellationToken token = default)
        {
            ToolServer? server = await FindAsync(caller, idOrName, token).ConfigureAwait(false);
            if (server == null) return NotFound("tool server", idOrName);
            ToolServerProbeResult result = await _Service.ProbeAsync(server, token).ConfigureAwait(false);
            ToolServerTelemetry.RecordProbe(result.Health);
            return ToolServerOutcome.Ok(result);
        }

        /// <summary>
        /// The servers granted to an employee.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeIdOrName">Employee id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Outcome.</returns>
        public async Task<ToolServerOutcome> ListGrantsAsync(AuthContext caller, string? employeeIdOrName, CancellationToken token = default)
        {
            Employee? employee = await FindEmployeeAsync(caller, employeeIdOrName, token).ConfigureAwait(false);
            if (employee == null) return NotFound("employee", employeeIdOrName);
            return ToolServerOutcome.Ok(await _Service.ListGrantsAsync(TenantOf(employee), employee.Id, token).ConfigureAwait(false));
        }

        /// <summary>
        /// Give a server to an employee.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeIdOrName">Employee id or name.</param>
        /// <param name="toolServerIdOrName">Server id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Outcome; 201 on success.</returns>
        public async Task<ToolServerOutcome> GrantAsync(AuthContext caller, string? employeeIdOrName, string? toolServerIdOrName, CancellationToken token = default)
        {
            Employee? employee = await FindEmployeeAsync(caller, employeeIdOrName, token).ConfigureAwait(false);
            if (employee == null) return NotFound("employee", employeeIdOrName);
            if (String.IsNullOrWhiteSpace(toolServerIdOrName)) return ToolServerOutcome.Fail(400, "ToolServerId is required.");
            ToolServer? server = await _Service.ReadAsync(TenantOf(employee), toolServerIdOrName, token).ConfigureAwait(false);
            if (server == null) return NotFound("tool server", toolServerIdOrName);
            return await GuardAsync(async () => ToolServerOutcome.Ok(await _Service.GrantAsync(employee, server, caller.UserId, token).ConfigureAwait(false), 201)).ConfigureAwait(false);
        }

        /// <summary>
        /// Take a server away from an employee.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeIdOrName">Employee id or name.</param>
        /// <param name="toolServerIdOrName">Server id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Outcome.</returns>
        public async Task<ToolServerOutcome> RevokeAsync(AuthContext caller, string? employeeIdOrName, string? toolServerIdOrName, CancellationToken token = default)
        {
            Employee? employee = await FindEmployeeAsync(caller, employeeIdOrName, token).ConfigureAwait(false);
            if (employee == null) return NotFound("employee", employeeIdOrName);
            ToolServer? server = await _Service.ReadAsync(TenantOf(employee), toolServerIdOrName, token).ConfigureAwait(false);
            string serverId = server?.Id ?? (toolServerIdOrName ?? "").Trim();
            bool removed = await _Service.RevokeAsync(TenantOf(employee), employee.Id, serverId, token).ConfigureAwait(false);
            return removed ? ToolServerOutcome.Ok(new SuccessResult { Success = true }) : NotFound("grant of tool server", toolServerIdOrName);
        }

        private async Task<ToolServer?> FindAsync(AuthContext caller, string? idOrName, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return await _Service.ReadAsync(TenantOf(caller), idOrName, token).ConfigureAwait(false);
        }

        private async Task<Employee?> FindEmployeeAsync(AuthContext caller, string? idOrName, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrWhiteSpace(idOrName)) return null;
            string key = idOrName.Trim();
            Employee? employee = await _Employees.ReadAsync(caller, key, token).ConfigureAwait(false);
            return employee ?? await _Employees.ReadByNameAsync(caller, key, token).ConfigureAwait(false);
        }

        private static string TenantOf(Employee employee)
        {
            return employee.TenantId ?? Armada.Core.Constants.DefaultTenantId;
        }

        private static string TenantOf(AuthContext caller)
        {
            return caller.TenantId ?? Armada.Core.Constants.DefaultTenantId;
        }

        private static ToolServerOutcome NotFound(string what, string? key)
        {
            return ToolServerOutcome.Fail(404, "No " + what + " " + (key ?? "") + ".");
        }

        private static async Task<ToolServerOutcome> GuardAsync(Func<Task<ToolServerOutcome>> act)
        {
            try
            {
                return await act().ConfigureAwait(false);
            }
            catch (DuplicateEntityException ex)
            {
                return ToolServerOutcome.Fail(409, ex.Message);
            }
            catch (ArgumentException ex)
            {
                return ToolServerOutcome.Fail(400, ex.Message);
            }
            catch (PersonOnlyException ex)
            {
                return new ToolServerOutcome { Status = 403, Message = ex.Message, Code = ex.Code };
            }
        }
    }
}
