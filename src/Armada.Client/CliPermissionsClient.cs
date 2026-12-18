namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// CLI tool permission calls: requests (<c>/api/v1/cli-permissions/requests</c>), rules
    /// (<c>/api/v1/cli-permissions/rules</c>), and the captain and conversation policy overrides (dashboard
    /// <c>api/client.ts</c> parity).
    /// </summary>
    public sealed class CliPermissionsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal CliPermissionsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/cli-permissions/requests/enumerate: one page of the CLI permission requests the caller may see,
        /// newest first, with the total, filtered by status, mission, thread, captain, or vessel.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listCliPermissionRequests")]
        public Task<EnumerationResult<CliPermissionRequest>?> ListRequestsAsync(CliPermissionRequestEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<CliPermissionRequest>>("/api/v1/cli-permissions/requests/enumerate", query ?? new CliPermissionRequestEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/cli-permissions/requests/{id}.
        /// </summary>
        /// <param name="id">Request id (cpr_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The request.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getCliPermissionRequest")]
        public Task<CliPermissionRequest?> GetRequestAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<CliPermissionRequest>($"/api/v1/cli-permissions/requests/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/cli-permissions/requests/{id}/decide: allow once, allow and remember (creates an allow rule), or
        /// deny a pending request. 403 when the caller may not decide it; 409 when it is no longer pending.
        /// </summary>
        /// <param name="id">Request id (cpr_ prefix).</param>
        /// <param name="decision">Decision.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decided request.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="decision"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("decideCliPermissionRequest")]
        public Task<CliPermissionRequest?> DecideRequestAsync(string id, CliPermissionDecisionRequest decision, CancellationToken token = default)
        {
            if (decision == null) throw new ArgumentNullException(nameof(decision));
            return _Transport.PostAsync<CliPermissionRequest>($"/api/v1/cli-permissions/requests/{ArmadaQueryString.Escape(id)}/decide", decision, null, token);
        }

        /// <summary>
        /// GET /api/v1/cli-permissions/rules: rules visible to the caller (own tenant plus all-tenant rules), filtered by
        /// scope, vessel, or captain.
        /// </summary>
        /// <param name="query">Filters, or null for every visible rule.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The rules.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listCliPermissionRules")]
        public Task<List<CliPermissionRule>?> ListRulesAsync(CliPermissionRuleQuery? query = null, CancellationToken token = default)
        {
            return _Transport.EnumerateAllAsync<CliPermissionRule>($"/api/v1/cli-permissions/rules/enumerate{ArmadaQueryString.FromObject(query)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>enumerateCliPermissionRules</c>: POST /api/v1/cli-permissions/rules/enumerate, one page of the rules
        /// visible to the caller with the exact total.
        /// </summary>
        /// <param name="query">Filters (scope, vessel, captain) and paging, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateCliPermissionRules")]
        public Task<EnumerationResult<CliPermissionRule>?> EnumerateRulesAsync(CliPermissionRuleQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<CliPermissionRule>>($"/api/v1/cli-permissions/rules/enumerate{ArmadaQueryString.FromObject(query)}", new { }, null, token);
        }

        /// <summary>
        /// GET /api/v1/cli-permissions/rules/{id}.
        /// </summary>
        /// <param name="id">Rule id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The rule.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getCliPermissionRule")]
        public Task<CliPermissionRule?> GetRuleAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<CliPermissionRule>($"/api/v1/cli-permissions/rules/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/cli-permissions/rules: create an allow or deny rule (global admin for any tenant or every
        /// tenant; tenant admin for the own tenant).
        /// </summary>
        /// <param name="rule">Rule (Pattern, Action, Scope, VesselId, CaptainId, TenantId, Description).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created rule.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="rule"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createCliPermissionRule")]
        public Task<CliPermissionRule?> CreateRuleAsync(CliPermissionRule rule, CancellationToken token = default)
        {
            if (rule == null) throw new ArgumentNullException(nameof(rule));
            return _Transport.PostAsync<CliPermissionRule>("/api/v1/cli-permissions/rules", rule, null, token);
        }

        /// <summary>
        /// PUT /api/v1/cli-permissions/rules/{id}: change a rule's pattern, action, or description (scope and target
        /// are fixed).
        /// </summary>
        /// <param name="id">Rule id.</param>
        /// <param name="rule">Rule with the new values.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated rule.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="rule"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateCliPermissionRule")]
        public Task<CliPermissionRule?> UpdateRuleAsync(string id, CliPermissionRule rule, CancellationToken token = default)
        {
            if (rule == null) throw new ArgumentNullException(nameof(rule));
            return _Transport.PutAsync<CliPermissionRule>($"/api/v1/cli-permissions/rules/{ArmadaQueryString.Escape(id)}", rule, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/cli-permissions/rules/{id}.
        /// </summary>
        /// <param name="id">Rule id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteCliPermissionRule")]
        public Task DeleteRuleAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/cli-permissions/rules/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        /// <summary>
        /// PUT /api/v1/captains/{id}/cli-permission-policy: set (or clear with null) a captain's CLI tool permission
        /// policy. Global admin or tenant admin of the captain's tenant.
        /// </summary>
        /// <param name="captainId">Captain id.</param>
        /// <param name="policy">Policy, or null to inherit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated captain.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("setCaptainCliPermissionPolicy")]
        public Task<Captain?> SetCaptainPolicyAsync(string captainId, CliPermissionPolicyEnum? policy, CancellationToken token = default)
        {
            CliPermissionPolicyUpdateRequest body = new CliPermissionPolicyUpdateRequest();
            body.Policy = policy;
            return _Transport.PutAsync<Captain>($"/api/v1/captains/{ArmadaQueryString.Escape(captainId)}/cli-permission-policy", body, null, token);
        }

        /// <summary>
        /// PUT /api/v1/employees/{id}/cli-permission-policy: set (or clear with null) an employee's CLI tool permission
        /// policy, which wins over the policy of the captain it runs on. Global admin or tenant admin of the employee's tenant.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="policy">Policy, or null to inherit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated employee.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("setEmployeeCliPermissionPolicy")]
        public Task<Employee?> SetEmployeePolicyAsync(string employeeId, CliPermissionPolicyEnum? policy, CancellationToken token = default)
        {
            CliPermissionPolicyUpdateRequest body = new CliPermissionPolicyUpdateRequest();
            body.Policy = policy;
            return _Transport.PutAsync<Employee>($"/api/v1/employees/{ArmadaQueryString.Escape(employeeId)}/cli-permission-policy", body, null, token);
        }

        #endregion
    }
}
