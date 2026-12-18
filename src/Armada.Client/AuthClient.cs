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
    using Armada.Core.Models;

    /// <summary>
    /// Auth API calls (dashboard <c>api/client.ts</c> parity).
    /// </summary>
    public sealed class AuthClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal AuthClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Dashboard <c>authenticate</c>: POST '/api/v1/authenticate'.
        /// </summary>
        /// <param name="req">req.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("authenticate")]
        public Task<AuthenticateResult?> AuthenticateAsync(AuthenticateRequest req, CancellationToken token = default)
        {
            return _Transport.PostAsync<AuthenticateResult>("/api/v1/authenticate", req, null, token);
        }

        /// <summary>
        /// Dashboard <c>whoami</c>: GET '/api/v1/whoami'.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("whoami")]
        public Task<WhoAmIResult?> WhoamiAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<WhoAmIResult>("/api/v1/whoami", null, token);
        }

        /// <summary>
        /// Dashboard <c>changePassword</c>: PUT /api/v1/account/password. Required before a session that signed in with
        /// the default administrator password can call anything else.
        /// </summary>
        /// <param name="request">Current and new password.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The caller's identity after the change.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("changePassword")]
        public Task<WhoAmIResult?> ChangePasswordAsync(PasswordChangeRequest request, CancellationToken token = default)
        {
            return _Transport.PutAsync<WhoAmIResult>("/api/v1/account/password", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/account/elevate: prove that the person of the session is present. Put the answer in
        /// <see cref="ArmadaClientOptions.Elevation"/>.
        /// </summary>
        /// <param name="request">Password, or the elevation secret registered at sign-in.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<ElevationResult?> ElevateAsync(ElevateRequest request, CancellationToken token = default)
        {
            return _Transport.PostAsync<ElevationResult>("/api/v1/account/elevate", request, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/account/session: sign out. The session and its elevation end on the Admiral.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("signOut")]
        public Task SignOutAsync(CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, "/api/v1/account/session", null, null, token);
        }

        /// <summary>
        /// Dashboard <c>getProxySessionContext</c>: GET /proxy-api/v1/session/context. Returns null when not connected through Armada.Proxy (404) or the proxy session is not authenticated (401).
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getProxySessionContext")]
        public async Task<ProxySessionContext?> GetProxySessionContextAsync(CancellationToken token = default)
        {
            try
            {
                return await _Transport.GetAsync<ProxySessionContext>("/proxy-api/v1/session/context", null, token).ConfigureAwait(false);
            }
            catch (ArmadaApiException ex) when (ex.StatusCode == 404 || ex.StatusCode == 401)
            {
                return null;
            }
        }

        /// <summary>
        /// Dashboard <c>clearProxySessionInstance</c>: POST /proxy-api/v1/session/logout-instance (Switch Deployment).
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("clearProxySessionInstance")]
        public Task ClearProxySessionInstanceAsync(CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Post, "/proxy-api/v1/session/logout-instance", null, null, token);
        }

        /// <summary>
        /// Dashboard <c>logoutProxy</c>: POST /proxy-api/v1/auth/logout. A 404 (not behind the proxy) is ignored.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("logoutProxy")]
        public async Task LogoutProxyAsync(CancellationToken token = default)
        {
            try
            {
                await _Transport.SendNoResultAsync(HttpMethod.Post, "/proxy-api/v1/auth/logout", null, null, token).ConfigureAwait(false);
            }
            catch (ArmadaApiException ex) when (ex.StatusCode == 404)
            {
                // Not connected through the proxy.
            }
        }

        /// <summary>
        /// Dashboard <c>lookupTenants</c>: POST '/api/v1/tenants/lookup'. Returns one page of the tenants where the
        /// email exists; follow ContinuationToken to read the rest.
        /// </summary>
        /// <param name="email">email.</param>
        /// <param name="page">Paging: MaxResults (1 to 1000), then Skip or ContinuationToken. Null for the first records.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page of tenants.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("lookupTenants")]
        public Task<TenantLookupResult?> LookupTenantsAsync(string email, PagedQuery? page = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<TenantLookupResult>("/api/v1/tenants/lookup", new { Email = email, MaxResults = page?.Limit, Skip = page?.Skip, ContinuationToken = page?.ContinuationToken }, null, token);
        }

        #endregion
    }
}
