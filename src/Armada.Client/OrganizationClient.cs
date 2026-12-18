namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Organization API calls (<c>/api/v1/organization</c>, <c>/api/v1/team-connections</c>): who reports to whom, as far as the caller may see, the connections between teams, and advice about the organization.
    /// </summary>
    public sealed class OrganizationClient
    {
        #region Private-Members

        private const string Root = "/api/v1/organization/tree";
        private const string Connections = "/api/v1/team-connections";
        private const string Advice = "/api/v1/organization/advice";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal OrganizationClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// GET /api/v1/organization/tree: one page of whole trees, by the name of the root.
        /// </summary>
        /// <param name="page">Paging: MaxResults (1 to 1000), then Skip or ContinuationToken. Null for the first records.</param>
        /// <param name="includeRetired">Whether retired employees are shown.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getOrganizationTree")]
        public Task<EnumerationResult<OrganizationTreeNode>?> GetTreeAsync(PagedQuery? page = null, bool includeRetired = false, CancellationToken token = default)
        {
            string paging = PagingArguments.Querystring(page ?? new PagedQuery(100));
            return _Transport.GetAsync<EnumerationResult<OrganizationTreeNode>>($"{Root}{paging}{(includeRetired ? "&includeRetired=true" : "")}", null, token);
        }

        /// <summary>
        /// GET /api/v1/organization/tree/{id}: an employee with everyone below it.
        /// </summary>
        /// <param name="employeeId">Employee at the top (emp_ prefix).</param>
        /// <param name="includeRetired">Whether retired employees are shown.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee and its team.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employeeId"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (404 when not visible), timeout, or transport failure.</exception>
        [DashboardExport("getOrganizationSubtree")]
        public Task<OrganizationTreeNode?> GetSubtreeAsync(string employeeId, bool includeRetired = false, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return _Transport.GetAsync<OrganizationTreeNode>($"{Root}/{ArmadaQueryString.Escape(employeeId)}{(includeRetired ? "?includeRetired=true" : "")}", null, token);
        }

        /// <summary>
        /// POST /api/v1/team-connections: join the teams under two employees so that their employees reach each other.
        /// </summary>
        /// <param name="request">The tops of the two teams, and why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 when connected already), timeout, or transport failure.</exception>
        [DashboardExport("connectTeams")]
        public Task<TeamConnection?> ConnectTeamsAsync(TeamConnectionRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<TeamConnection>(Connections, request, null, token);
        }

        /// <summary>
        /// POST /api/v1/team-connections/enumerate: one page of the tenant's team connections.
        /// </summary>
        /// <param name="query">Paging and filters (EmployeeId keeps those that reach that employee); null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateTeamConnections")]
        public Task<EnumerationResult<TeamConnection>?> EnumerateTeamConnectionsAsync(TeamConnectionEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<TeamConnection>>(Connections + "/enumerate", query ?? new TeamConnectionEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/team-connections/{id}: one team connection.
        /// </summary>
        /// <param name="id">Team connection ID (tcn_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getTeamConnection")]
        public Task<TeamConnection?> GetTeamConnectionAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.GetAsync<TeamConnection>($"{Connections}/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// DELETE /api/v1/team-connections/{id}: separate two teams.
        /// </summary>
        /// <param name="id">Team connection ID (tcn_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The removed connection.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("disconnectTeams")]
        public Task<TeamConnection?> DisconnectTeamsAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.DeleteAsync<TeamConnection>($"{Connections}/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// GET /api/v1/organization/advice: one page of advice about the organization, by kind and then employee name.
        /// </summary>
        /// <param name="query">Paging, Kind and EmployeeId, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getOrganizationAdvice")]
        public Task<EnumerationResult<OrganizationAdvice>?> GetAdviceAsync(OrganizationAdviceQuery? query = null, CancellationToken token = default)
        {
            query ??= new OrganizationAdviceQuery();
            List<string> parts = PagingArguments.Parts(query);
            if (query.Kind.HasValue) parts.Add("kind=" + query.Kind.Value);
            if (!String.IsNullOrWhiteSpace(query.EmployeeId)) parts.Add("employeeId=" + ArmadaQueryString.Escape(query.EmployeeId));
            return _Transport.GetAsync<EnumerationResult<OrganizationAdvice>>(Advice + (parts.Count > 0 ? "?" + String.Join("&", parts) : ""), null, token);
        }

        /// <summary>
        /// POST /api/v1/organization/advice/enumerate: the POST form of the advice list.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateOrganizationAdvice")]
        public Task<EnumerationResult<OrganizationAdvice>?> EnumerateAdviceAsync(OrganizationAdviceQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<OrganizationAdvice>>(Advice + "/enumerate", query ?? new OrganizationAdviceQuery(), null, token);
        }

        #endregion
    }
}
