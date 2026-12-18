namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Tenants API calls (dashboard <c>api/client.ts</c> parity).
    /// </summary>
    public sealed class TenantsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal TenantsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Dashboard <c>listTenants</c>: GET '/api/v1/tenants'.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listTenants")]
        public Task<EnumerationResult<TenantMetadata>?> ListAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<TenantMetadata>>("/api/v1/tenants", null, token);
        }

        /// <summary>
        /// GET /api/v1/tenants: the page the query names. Walk the whole list with
        /// <see cref="ArmadaPaging.ReadWholeAsync{T, TQuery}"/>.
        /// </summary>
        /// <param name="query">Position and page size.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when query is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<EnumerationResult<TenantMetadata>?> ListAsync(PagedQuery query, CancellationToken token = default)
        {
            if (query == null) throw new ArgumentNullException(nameof(query));
            return _Transport.GetAsync<EnumerationResult<TenantMetadata>>("/api/v1/tenants" + PagingArguments.Querystring(query), null, token);
        }

        /// <summary>
        /// POST /api/v1/tenants/enumerate: one page of the tenants (global admins), with the total.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<EnumerationResult<TenantMetadata>?> EnumerateAsync(EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<TenantMetadata>>("/api/v1/tenants/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// Dashboard <c>createTenant</c>: POST '/api/v1/tenants'. The server generates the seeded tenant admin's
        /// password and returns it once in <see cref="TenantCreateResult.AdminPassword"/>; pass a
        /// <see cref="TenantCreateRequest"/> with <see cref="TenantCreateRequest.AdminPassword"/> set to supply it instead
        /// (the body is serialized by its runtime type).
        /// </summary>
        /// <param name="data">Tenant, or a <see cref="TenantCreateRequest"/> carrying an admin password.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created tenant with the seeded admin's email and, when generated, its password (shown once).</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createTenant")]
        public Task<TenantCreateResult?> CreateAsync(TenantMetadata data, CancellationToken token = default)
        {
            return _Transport.PostAsync<TenantCreateResult>("/api/v1/tenants", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>updateTenant</c>: PUT `/api/v1/tenants/${id}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateTenant")]
        public Task<TenantMetadata?> UpdateAsync(string id, TenantMetadata data, CancellationToken token = default)
        {
            return _Transport.PutAsync<TenantMetadata>($"/api/v1/tenants/{ArmadaQueryString.Escape(id)}", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>deleteTenant</c>: DEL `/api/v1/tenants/${id}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteTenant")]
        public Task DeleteAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/tenants/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        /// <summary>
        /// POST /api/v1/tenants with an <c>Idempotency-Key</c> (2.0.0): repeating the call with the same key and body
        /// returns the first result instead of creating a second tenant. When a credential was created with the tenant, a
        /// repeat returns the tenant's id alone, because the credential is shown once.
        /// </summary>
        /// <param name="data">Tenant, owner and credential request.</param>
        /// <param name="idempotencyKey">1 to 128 characters, unique per intended tenant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created tenant, owner and optional credential.</returns>
        /// <exception cref="ArgumentNullException">A parameter is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 when the key was used with another body
        /// or the first request is still running), timeout, or transport failure.</exception>
        public Task<TenantCreateResult?> CreateAsync(TenantCreateRequest data, string idempotencyKey, CancellationToken token = default)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (String.IsNullOrEmpty(idempotencyKey)) throw new ArgumentNullException(nameof(idempotencyKey));
            ArmadaRequestOptions options = new ArmadaRequestOptions { IdempotencyKey = idempotencyKey };
            return _Transport.PostAsync<TenantCreateResult>("/api/v1/tenants", data, options, token);
        }

        /// <summary>
        /// DELETE /api/v1/tenants/{id}?purge=true (2.0.0): delete the tenant and every row and file that belongs to it,
        /// and return what was removed.
        /// </summary>
        /// <param name="id">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The purge receipt.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<TenantPurgeReceipt?> PurgeAsync(string id, CancellationToken token = default)
        {
            return _Transport.DeleteAsync<TenantPurgeReceipt>($"/api/v1/tenants/{ArmadaQueryString.Escape(id)}?purge=true", null, token);
        }

        /// <summary>
        /// PUT /api/v1/tenants/{id}/state (2.0.0, global admins): suspend, reactivate or schedule deletion.
        /// </summary>
        /// <param name="id">Tenant id.</param>
        /// <param name="request">New state, reason and (for PendingDeletion) the deletion time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated tenant.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<TenantMetadata?> SetStateAsync(string id, TenantStateRequest request, CancellationToken token = default)
        {
            return _Transport.PutAsync<TenantMetadata>($"/api/v1/tenants/{ArmadaQueryString.Escape(id)}/state", request, null, token);
        }

        /// <summary>
        /// GET /api/v1/tenants/{id}/entitlements (2.0.0).
        /// </summary>
        /// <param name="id">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tenant's limits (null limits are unlimited).</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<TenantEntitlements?> GetEntitlementsAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<TenantEntitlements>($"/api/v1/tenants/{ArmadaQueryString.Escape(id)}/entitlements", null, token);
        }

        /// <summary>
        /// PUT /api/v1/tenants/{id}/entitlements (2.0.0, global admins).
        /// </summary>
        /// <param name="id">Tenant id.</param>
        /// <param name="entitlements">New limits.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored limits.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<TenantEntitlements?> SetEntitlementsAsync(string id, TenantEntitlements entitlements, CancellationToken token = default)
        {
            return _Transport.PutAsync<TenantEntitlements>($"/api/v1/tenants/{ArmadaQueryString.Escape(id)}/entitlements", entitlements, null, token);
        }

        /// <summary>
        /// GET /api/v1/tenants/{id}/usage (2.0.0): counts and token use in a time range.
        /// </summary>
        /// <param name="id">Tenant id.</param>
        /// <param name="fromUtc">Range start, or null for 30 days ago.</param>
        /// <param name="toUtc">Range end, or null for now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The usage summary.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<TenantUsageSummary?> GetUsageAsync(string id, DateTime? fromUtc = null, DateTime? toUtc = null, CancellationToken token = default)
        {
            List<string> query = new List<string>();
            if (fromUtc.HasValue) query.Add("fromUtc=" + Uri.EscapeDataString(fromUtc.Value.ToUniversalTime().ToString("o")));
            if (toUtc.HasValue) query.Add("toUtc=" + Uri.EscapeDataString(toUtc.Value.ToUniversalTime().ToString("o")));
            string suffix = query.Count > 0 ? "?" + String.Join("&", query) : "";
            return _Transport.GetAsync<TenantUsageSummary>($"/api/v1/tenants/{ArmadaQueryString.Escape(id)}/usage{suffix}", null, token);
        }

        /// <summary>
        /// POST /api/v1/tenants/{id}/exports (2.0.0): start a data export; poll <see cref="GetExportAsync"/> until it is
        /// Completed or Failed.
        /// </summary>
        /// <param name="id">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The pending export.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<TenantExport?> StartExportAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<TenantExport>($"/api/v1/tenants/{ArmadaQueryString.Escape(id)}/exports", null, null, token);
        }

        /// <summary>
        /// GET /api/v1/tenants/{id}/exports (2.0.0): the tenant's exports, newest first.
        /// </summary>
        /// <param name="id">Tenant id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page of exports (the first 100 hold every live export, as they expire after 7 days).</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<EnumerationResult<TenantExport>?> ListExportsAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<TenantExport>>($"/api/v1/tenants/{ArmadaQueryString.Escape(id)}/exports?maxResults=100", null, token);
        }

        /// <summary>
        /// POST /api/v1/tenants/{id}/exports/enumerate (2.0.0): one page of the tenant's exports, newest first.
        /// </summary>
        /// <param name="id">Tenant id.</param>
        /// <param name="query">Paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<EnumerationResult<TenantExport>?> EnumerateExportsAsync(string id, EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<TenantExport>>($"/api/v1/tenants/{ArmadaQueryString.Escape(id)}/exports/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/tenants/{id}/exports/{exportId} (2.0.0).
        /// </summary>
        /// <param name="id">Tenant id.</param>
        /// <param name="exportId">Export id (tex_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The export.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<TenantExport?> GetExportAsync(string id, string exportId, CancellationToken token = default)
        {
            return _Transport.GetAsync<TenantExport>($"/api/v1/tenants/{ArmadaQueryString.Escape(id)}/exports/{ArmadaQueryString.Escape(exportId)}", null, token);
        }

        /// <summary>
        /// GET /api/v1/tenants/{id}/exports/{exportId}/download (2.0.0): the export zip as a stream. Dispose the returned
        /// response when the stream has been read.
        /// </summary>
        /// <param name="id">Tenant id.</param>
        /// <param name="exportId">Export id (tex_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The successful HTTP response; read its content as a stream.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public async Task<HttpResponseMessage> DownloadExportAsync(string id, string exportId, CancellationToken token = default)
        {
            string path = $"/api/v1/tenants/{ArmadaQueryString.Escape(id)}/exports/{ArmadaQueryString.Escape(exportId)}/download";
            HttpResponseMessage response = await _Transport.SendRawAsync(HttpMethod.Get, path, null, null, 3600000, token).ConfigureAwait(false);
            if (response.IsSuccessStatusCode) return response;
            using (response)
            {
                string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                ArmadaApiException ex = ArmadaTransport.BuildException("GET", path, "", response, text);
                if (ex.IsUnauthorized) _Transport.RaiseUnauthorized(ex);
                throw ex;
            }
        }

        /// <summary>
        /// POST /api/v1/users/verify-password (2.0.0, global admins): check a user's email and password in a tenant
        /// without opening a session, so the onboarding service can sign in the owner of a suspended tenant.
        /// </summary>
        /// <param name="request">Tenant, email and password.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Whether the password matched, with the user and tenant when it did.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<PasswordVerifyResult?> VerifyPasswordAsync(PasswordVerifyRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<PasswordVerifyResult>("/api/v1/users/verify-password", request, null, token);
        }

        #endregion
    }
}
