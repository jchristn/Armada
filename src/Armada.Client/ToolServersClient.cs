namespace Armada.Client
{
    using System;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Tool servers and their grants (AG-6.10): registering, changing, removing and probing one, and giving it to an employee.
    /// </summary>
    public sealed class ToolServersClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal ToolServersClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/tool-servers/enumerate: one page of tool servers.
        /// </summary>
        /// <param name="query">Paging, dates and status (a health), or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateToolServers")]
        public Task<EnumerationResult<ToolServer>?> EnumerateAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<ToolServer>>("/api/v1/tool-servers/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/tool-servers: the first page of tool servers.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listToolServers")]
        public Task<EnumerationResult<ToolServer>?> ListAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<ToolServer>>("/api/v1/tool-servers", null, token);
        }

        /// <summary>
        /// GET /api/v1/tool-servers/{id}: one tool server.
        /// </summary>
        /// <param name="serverIdOrName">Tool server id (tls_) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The server.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getToolServer")]
        public Task<ToolServer?> GetAsync(string serverIdOrName, CancellationToken token = default)
        {
            return _Transport.GetAsync<ToolServer>($"/api/v1/tool-servers/{ArmadaQueryString.Escape(serverIdOrName)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/tool-servers: register a tool server. Tenant admins.
        /// </summary>
        /// <param name="request">Name, transport, effect class and a command or URL.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The server.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("registerToolServer")]
        public Task<ToolServer?> RegisterAsync(ToolServerRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<ToolServer>("/api/v1/tool-servers", request, null, token);
        }

        /// <summary>
        /// PUT /api/v1/tool-servers/{id}: change a tool server. Null leaves a field as it is.
        /// </summary>
        /// <param name="serverIdOrName">Tool server id (tls_) or name.</param>
        /// <param name="request">What changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The server.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateToolServer")]
        public Task<ToolServer?> UpdateAsync(string serverIdOrName, ToolServerRequest request, CancellationToken token = default)
        {
            return _Transport.PutAsync<ToolServer>($"/api/v1/tool-servers/{ArmadaQueryString.Escape(serverIdOrName)}", request, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/tool-servers/{id}: remove a tool server and every grant of it.
        /// </summary>
        /// <param name="serverIdOrName">Tool server id (tls_) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("removeToolServer")]
        public Task RemoveAsync(string serverIdOrName, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/tool-servers/{ArmadaQueryString.Escape(serverIdOrName)}", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/tool-servers/{id}/probe: ask a tool server for its tools and record its health.
        /// </summary>
        /// <param name="serverIdOrName">Tool server id (tls_) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the probe found.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("probeToolServer")]
        public Task<ToolServerProbeResult?> ProbeAsync(string serverIdOrName, CancellationToken token = default)
        {
            return _Transport.PostAsync<ToolServerProbeResult>($"/api/v1/tool-servers/{ArmadaQueryString.Escape(serverIdOrName)}/probe", null, null, token);
        }

        /// <summary>
        /// GET /api/v1/employees/{id}/tool-grants: the tool servers of an employee.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grants.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listEmployeeToolGrants")]
        public Task<EmployeeToolGrants?> ListGrantsAsync(string employeeId, CancellationToken token = default)
        {
            return _Transport.GetAsync<EmployeeToolGrants>($"/api/v1/employees/{ArmadaQueryString.Escape(employeeId)}/tool-grants", null, token);
        }

        /// <summary>
        /// POST /api/v1/employees/{id}/tool-grants: give a tool server to an employee.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="serverIdOrName">Tool server id (tls_) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grant.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("grantToolServer")]
        public Task<EmployeeToolGrant?> GrantAsync(string employeeId, string serverIdOrName, CancellationToken token = default)
        {
            return _Transport.PostAsync<EmployeeToolGrant>($"/api/v1/employees/{ArmadaQueryString.Escape(employeeId)}/tool-grants", new ToolGrantRequest { ToolServerId = serverIdOrName }, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/employees/{id}/tool-grants/{serverId}: take a tool server away from an employee.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="serverIdOrName">Tool server id (tls_) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("revokeToolServerGrant")]
        public Task RevokeAsync(string employeeId, string serverIdOrName, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/employees/{ArmadaQueryString.Escape(employeeId)}/tool-grants/{ArmadaQueryString.Escape(serverIdOrName)}", null, null, token);
        }

        #endregion
    }
}
