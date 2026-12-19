namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// A2A management calls (AG-4.25): an employee's exposure, the keys that sign the tenant's Agent Cards, peers
    /// (<c>/api/v1/a2a/peers</c>), remote employees (<c>/api/v1/remote-employees</c>) and employees offered as MCP tools
    /// (<c>/api/v1/employees/{id}/mcp-tool</c>). To call an employee over A2A itself, use an A2A client (Voltaic.A2A's
    /// A2AClient) at <c>/a2a/{tenant}/{handle}</c>.
    /// </summary>
    public sealed class A2AManagementClient
    {
        #region Private-Members

        private const string Keys = "/api/v1/a2a/signing-keys";
        private const string Peers = "/api/v1/a2a/peers";
        private const string Remote = "/api/v1/remote-employees";
        private const string Employees = "/api/v1/employees";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal A2AManagementClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// PUT /api/v1/employees/{id}/exposure: set who outside the tree may reach the employee. Raising it is a person's act.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="exposure">None, Tenant or Public.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employeeId"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (403 PersonOnly for a token that raises it), timeout, or transport failure.</exception>
        [DashboardExport("setEmployeeExposure")]
        public Task<Employee?> SetExposureAsync(string employeeId, EmployeeExposureEnum exposure, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return _Transport.PutAsync<Employee>("/api/v1/employees/" + ArmadaQueryString.Escape(employeeId) + "/exposure", new EmployeeExposureRequest { Exposure = exposure }, null, token);
        }

        /// <summary>
        /// GET /api/v1/a2a/signing-keys: the keys that still verify a card of the tenant, newest first (public halves only).
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The keys.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listA2ASigningKeys")]
        public Task<List<A2ASigningKey>?> ListSigningKeysAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<List<A2ASigningKey>>(Keys, null, token);
        }

        /// <summary>
        /// POST /api/v1/a2a/signing-keys/rotate: a new key signs from now on; the previous one verifies for a2a.previousKeyDays.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The keys after the rotation, newest first.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("rotateA2ASigningKey")]
        public Task<List<A2ASigningKey>?> RotateSigningKeyAsync(CancellationToken token = default)
        {
            return _Transport.PostAsync<List<A2ASigningKey>>(Keys + "/rotate", new object(), null, token);
        }

        /// <summary>
        /// POST /api/v1/a2a/peers: register a peer. The answer carries its credential once. A person's act.
        /// </summary>
        /// <param name="request">Name, scope and rates.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("registerPeer")]
        public Task<A2APeerRegistration?> RegisterPeerAsync(A2APeerRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<A2APeerRegistration>(Peers, request, null, token);
        }

        /// <summary>
        /// POST /api/v1/a2a/peers/enumerate: one page of the tenant's peers.
        /// </summary>
        /// <param name="query">Paging and the State filter; null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumeratePeers")]
        public Task<EnumerationResult<A2APeer>?> EnumeratePeersAsync(A2APeerEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<A2APeer>>(Peers + "/enumerate", query ?? new A2APeerEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/a2a/peers/{id}: one peer.
        /// </summary>
        /// <param name="id">Peer ID (apr_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getPeer")]
        public Task<A2APeer?> GetPeerAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.GetAsync<A2APeer>($"{Peers}/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// PUT /api/v1/a2a/peers/{id}: change a peer's scope, rates or state. A person's act.
        /// </summary>
        /// <param name="id">Peer ID (apr_ prefix).</param>
        /// <param name="request">What changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updatePeer")]
        public Task<A2APeer?> UpdatePeerAsync(string id, A2APeerRequest request, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PutAsync<A2APeer>($"{Peers}/{ArmadaQueryString.Escape(id)}", request, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/a2a/peers/{id}: remove a peer; its credential stops working.
        /// </summary>
        /// <param name="id">Peer ID (apr_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("removePeer")]
        public Task<A2APeer?> RemovePeerAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.DeleteAsync<A2APeer>($"{Peers}/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/remote-employees: hire an agent outside Armada as a remote employee.
        /// </summary>
        /// <param name="request">Endpoint, protocol, credential and duties.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("addRemoteEmployee")]
        public Task<RemoteEmployee?> AddRemoteEmployeeAsync(RemoteEmployeeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<RemoteEmployee>(Remote, request, null, token);
        }

        /// <summary>
        /// GET /api/v1/remote-employees/{id}: a remote employee, its agent and the changes of a card that waits.
        /// </summary>
        /// <param name="employeeId">Employee ID (emp_ prefix) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="employeeId"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getRemoteEmployee")]
        public Task<RemoteEmployee?> GetRemoteEmployeeAsync(string employeeId, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return _Transport.GetAsync<RemoteEmployee>($"{Remote}/{ArmadaQueryString.Escape(employeeId)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/remote-employees/{id}/refresh: fetch the Agent Card now.
        /// </summary>
        /// <param name="employeeId">Employee ID (emp_ prefix) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="employeeId"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("refreshRemoteAgentCard")]
        public Task<RemoteEmployee?> RefreshRemoteAgentCardAsync(string employeeId, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return _Transport.PostAsync<RemoteEmployee>($"{Remote}/{ArmadaQueryString.Escape(employeeId)}/refresh", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/remote-employees/{id}/accept-card: accept a changed Agent Card. A person's act.
        /// </summary>
        /// <param name="employeeId">Employee ID (emp_ prefix) or name.</param>
        /// <param name="pendingCardHash"><see cref="RemoteEmployee.PendingCardHash"/> of the card that was read. 409 when the card changed again.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentException">Thrown when an argument is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("acceptAgentCard")]
        public Task<RemoteEmployee?> AcceptAgentCardAsync(string employeeId, string pendingCardHash, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            ArgumentException.ThrowIfNullOrEmpty(pendingCardHash);
            return _Transport.PostAsync<RemoteEmployee>($"{Remote}/{ArmadaQueryString.Escape(employeeId)}/accept-card", new RemoteCardAcceptRequest { PendingCardHash = pendingCardHash }, null, token);
        }

        /// <summary>
        /// POST /api/v1/remote-employees/{id}/hire: accept an announced agent into a tree.
        /// </summary>
        /// <param name="employeeId">Employee ID (emp_ prefix) or name.</param>
        /// <param name="request">Manager, duties and reason.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="employeeId"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("hireRemoteEmployee")]
        public Task<RemoteEmployee?> HireRemoteEmployeeAsync(string employeeId, RemoteHireRequest? request = null, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return _Transport.PostAsync<RemoteEmployee>($"{Remote}/{ArmadaQueryString.Escape(employeeId)}/hire", request ?? new RemoteHireRequest(), null, token);
        }

        /// <summary>
        /// POST /api/v1/remote-employees/announcements: as a peer (its credential as the API key), announce an agent's card URL for a lifetime.
        /// </summary>
        /// <param name="announcement">Card URL, lifetime and duties.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="announcement"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("announceRemoteAgent")]
        public Task<RemoteAnnouncementResult?> AnnounceRemoteAgentAsync(RemoteAnnouncement announcement, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(announcement);
            return _Transport.PostAsync<RemoteAnnouncementResult>(Remote + "/announcements", announcement, null, token);
        }

        /// <summary>
        /// GET /api/v1/employees/{id}/mcp-tool: the MCP tool an employee is offered as.
        /// </summary>
        /// <param name="employeeId">Employee ID (emp_ prefix) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="employeeId"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getEmployeeMcpTool")]
        public Task<EmployeeTool?> GetEmployeeMcpToolAsync(string employeeId, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return _Transport.GetAsync<EmployeeTool>($"{Employees}/{ArmadaQueryString.Escape(employeeId)}/mcp-tool", null, token);
        }

        /// <summary>
        /// PUT /api/v1/employees/{id}/mcp-tool: offer an employee as an MCP tool, or rename its tool.
        /// </summary>
        /// <param name="employeeId">Employee ID (emp_ prefix) or name.</param>
        /// <param name="request">Tool name and description; null for the default name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="employeeId"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("offerEmployeeMcpTool")]
        public Task<EmployeeTool?> OfferEmployeeMcpToolAsync(string employeeId, EmployeeToolRequest? request = null, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return _Transport.PutAsync<EmployeeTool>($"{Employees}/{ArmadaQueryString.Escape(employeeId)}/mcp-tool", request ?? new EmployeeToolRequest(), null, token);
        }

        /// <summary>
        /// DELETE /api/v1/employees/{id}/mcp-tool: stop offering an employee as an MCP tool.
        /// </summary>
        /// <param name="employeeId">Employee ID (emp_ prefix) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="employeeId"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("withdrawEmployeeMcpTool")]
        public Task<EmployeeToolWithdrawal?> WithdrawEmployeeMcpToolAsync(string employeeId, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return _Transport.DeleteAsync<EmployeeToolWithdrawal>($"{Employees}/{ArmadaQueryString.Escape(employeeId)}/mcp-tool", null, token);
        }

        #endregion
    }
}
