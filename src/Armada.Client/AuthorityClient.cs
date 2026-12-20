namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Models;

    /// <summary>
    /// Employee authority API calls (<c>/api/v1/employees/{id}/authority</c>): what an employee may do without asking.
    /// </summary>
    public sealed class AuthorityClient
    {
        #region Private-Members

        private const string StandingRoot = "/api/v1/standing-approvals";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal AuthorityClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/employees/{id}/authority/enumerate: one page of authority items, newest first, revoked ones included.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="query">Paging, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employeeId"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateAuthority")]
        public Task<EnumerationResult<AuthorityItem>?> EnumerateAsync(string employeeId, EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<AuthorityItem>>(Root(employeeId) + "/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// POST /api/v1/employees/{id}/authority: grant an authority. It takes a session that a person signed in to.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="request">What to grant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The item.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (403 with PersonOnly for a token), timeout, or transport failure.</exception>
        [DashboardExport("grantAuthority")]
        public Task<AuthorityItem?> GrantAsync(string employeeId, AuthorityGrantRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<AuthorityItem>(Root(employeeId), request, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/employees/{id}/authority/{itemId}: revoke an authority.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="itemId">Authority item id (aui_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The revoked item.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("revokeAuthority")]
        public Task<AuthorityItem?> RevokeAsync(string employeeId, string itemId, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(itemId);
            return _Transport.DeleteAsync<AuthorityItem>(Root(employeeId) + "/" + ArmadaQueryString.Escape(itemId), null, token);
        }

        /// <summary>
        /// POST /api/v1/employees/{id}/authority/preview: what the employee could do without asking, in plain words.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="request">Drafts and a tool to judge, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employeeId"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("previewAuthority")]
        public Task<AuthorityPreview?> PreviewAsync(string employeeId, AuthorityPreviewRequest? request = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<AuthorityPreview>(Root(employeeId) + "/preview", request ?? new AuthorityPreviewRequest(), null, token);
        }

        /// <summary>
        /// POST /api/v1/standing-approvals/enumerate: one page of the tenant's standing approvals of commands on hosts, newest
        /// first, revoked ones included.
        /// </summary>
        /// <param name="query">Paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateStandingApprovals")]
        public Task<EnumerationResult<StandingApproval>?> EnumerateStandingApprovalsAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<StandingApproval>>(StandingRoot + "/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// POST /api/v1/standing-approvals: turn on a standing approval, which from now on approves at once the employees'
        /// proposals for commands on hosts in its scope, in the caller's name. It takes a tenant admin's session with a fresh
        /// elevation.
        /// </summary>
        /// <param name="request">Scope, employee, kinds of act and why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The standing approval.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (403 with PersonOnly for a token, ElevationRequired
        /// without an elevation), timeout, or transport failure.</exception>
        [DashboardExport("createStandingApproval")]
        public Task<StandingApproval?> CreateStandingApprovalAsync(StandingApprovalRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<StandingApproval>(StandingRoot, request, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/standing-approvals/{id}: revoke a standing approval. No elevation is needed.
        /// </summary>
        /// <param name="id">Standing approval id (sap_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The revoked standing approval.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("revokeStandingApproval")]
        public Task<StandingApproval?> RevokeStandingApprovalAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.DeleteAsync<StandingApproval>(StandingRoot + "/" + ArmadaQueryString.Escape(id), null, token);
        }

        #endregion

        #region Private-Methods

        private static string Root(string employeeId)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return "/api/v1/employees/" + ArmadaQueryString.Escape(employeeId) + "/authority";
        }

        #endregion
    }
}
