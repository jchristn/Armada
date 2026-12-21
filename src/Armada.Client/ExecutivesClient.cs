namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Models;

    /// <summary>
    /// Executives, the employees people talk to, and the members of their offices.
    /// </summary>
    public sealed class ExecutivesClient
    {
        private const string Root = "/api/v1/executives";
        private readonly ArmadaTransport _Transport;

        internal ExecutivesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        /// <summary>
        /// POST /api/v1/executives/enumerate: one page of the executives the caller may see.
        /// </summary>
        /// <param name="query">Filters and paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateExecutives")]
        public Task<EnumerationResult<Employee>?> EnumerateAsync(EmployeeEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Employee>>(Root + "/enumerate", query ?? new EmployeeEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/executives/{id}.
        /// </summary>
        /// <param name="id">Executive id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The executive.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getExecutive")]
        public Task<Employee?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<Employee>(Item(id), null, token);
        }

        /// <summary>
        /// GET /api/v1/executives/{id}/readiness: whether a captain can answer the caller now, and who can change it when not.
        /// </summary>
        /// <param name="id">Employee id.</param>
        /// <param name="captainId">The captain the conversation names, or null for any.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The readiness.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getExecutiveReadiness")]
        public Task<TurnReadiness?> GetReadinessAsync(string id, string? captainId = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<TurnReadiness>(Item(id) + "/readiness" + (String.IsNullOrEmpty(captainId) ? "" : "?captainId=" + ArmadaQueryString.Escape(captainId)), null, token);
        }

        /// <summary>
        /// GET /api/v1/executives/{id}/readiness?includeCaptains=true: the captains the caller may choose for a conversation, and
        /// whether each can answer now.
        /// </summary>
        /// <param name="id">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The readiness, with its captains.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<TurnReadiness?> GetCaptainReadinessAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<TurnReadiness>(Item(id) + "/readiness?includeCaptains=true", null, token);
        }

        /// <summary>
        /// GET /api/v1/executives/templates: what an executive can be created from.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The templates.</returns>
        [DashboardExport("listExecutiveTemplates")]
        public Task<ExecutiveTemplateList?> GetTemplatesAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<ExecutiveTemplateList>(Root + "/templates", null, token);
        }

        /// <summary>
        /// POST /api/v1/executives/preview: what the executive of a request could do without asking, before it exists.
        /// </summary>
        /// <param name="request">The executive. The name may be missing.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview.</returns>
        /// <exception cref="ArgumentNullException">When the request is null.</exception>
        [DashboardExport("previewExecutive")]
        public Task<ExecutivePreview?> PreviewAsync(ExecutiveCreateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<ExecutivePreview>(Root + "/preview", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/executives: create an executive with its authority. It takes a signed-in person's session, and an
        /// elevation when it gives authority.
        /// </summary>
        /// <param name="request">The executive.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The executive.</returns>
        /// <exception cref="ArgumentNullException">When the request is null.</exception>
        [DashboardExport("createExecutive")]
        public Task<Employee?> CreateAsync(ExecutiveCreateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<Employee>(Root, request, null, token);
        }

        /// <summary>
        /// PUT /api/v1/executives/{id}: change the fields that are set. OwnerUserId names the person it answers to.
        /// </summary>
        /// <param name="id">Executive id.</param>
        /// <param name="request">Fields to change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The executive.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateExecutive")]
        public Task<Employee?> UpdateAsync(string id, EmployeeUpdateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PutAsync<Employee>(Item(id), EmployeesClient.BodyOf(request), null, token);
        }

        /// <summary>
        /// DELETE /api/v1/executives/{id}: retire the executive.
        /// </summary>
        /// <param name="id">Executive id.</param>
        /// <param name="successorId">Employee that takes over the direct reports, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The executive.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("retireExecutive")]
        public Task<Employee?> RetireAsync(string id, string? successorId = null, CancellationToken token = default)
        {
            string query = String.IsNullOrEmpty(successorId) ? "" : "?successorId=" + ArmadaQueryString.Escape(successorId);
            return _Transport.DeleteAsync<Employee>($"{Item(id)}{query}", null, token);
        }

        /// <summary>
        /// POST /api/v1/executives/{id}/members/enumerate: one page of the people in the office.
        /// </summary>
        /// <param name="id">Executive id.</param>
        /// <param name="query">Paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateOfficeMembers")]
        public Task<EnumerationResult<OfficeMember>?> EnumerateMembersAsync(string id, EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<OfficeMember>>($"{Item(id)}/members/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// PUT /api/v1/executives/{id}/members/{userId}: add a person to the office, or change whether the person may approve.
        /// </summary>
        /// <param name="id">Executive id.</param>
        /// <param name="userId">User id.</param>
        /// <param name="canApprove">Whether the person may approve for the executive.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The member.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("setOfficeMember")]
        public Task<OfficeMember?> SetMemberAsync(string id, string userId, bool canApprove = false, CancellationToken token = default)
        {
            return _Transport.PutAsync<OfficeMember>($"{Item(id)}/members/{ArmadaQueryString.Escape(userId)}", new OfficeMemberRequest { CanApprove = canApprove }, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/executives/{id}/members/{userId}: take a person out of the office.
        /// </summary>
        /// <param name="id">Executive id.</param>
        /// <param name="userId">User id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("removeOfficeMember")]
        public Task RemoveMemberAsync(string id, string userId, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"{Item(id)}/members/{ArmadaQueryString.Escape(userId)}", null, null, token);
        }

        private static string Item(string id)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return $"{Root}/{ArmadaQueryString.Escape(id)}";
        }
    }
}
