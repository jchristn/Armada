namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Client.Models;
    using Armada.Core.Models;

    /// <summary>
    /// Runtime login API calls (<c>/api/v1/runtime-logins</c>): the vendor accounts Armada runs captains as, one harness
    /// on one host each. Reads need captain read permission; writes and host operations (verify, sign-in, discover,
    /// adopt, import, API key, drain) need captain write permission. Every call is scoped to the caller's tenant. No
    /// response carries an API key. Thread safe.
    /// </summary>
    public sealed class RuntimeLoginsClient
    {
        #region Private-Members

        private const string Root = "/api/v1/runtime-logins";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal RuntimeLoginsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// GET /api/v1/runtime-logins: one page of logins with filters sent as the querystring.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listRuntimeLogins")]
        public Task<EnumerationResult<RuntimeLogin>?> ListAsync(RuntimeLoginQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<RuntimeLogin>>(Root + QueryOf(query ?? new RuntimeLoginQuery()), null, token);
        }

        /// <summary>
        /// POST /api/v1/runtime-logins/enumerate: one page of logins with paging and filters in the body.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateRuntimeLogins")]
        public Task<EnumerationResult<RuntimeLogin>?> EnumerateAsync(RuntimeLoginQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<RuntimeLogin>>(Root + "/enumerate", query ?? new RuntimeLoginQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/runtime-logins/summary: every login that matches the filters, aggregated in one small read
        /// (counts by status, harness and host; the logins that need attention, most urgent first; the active login
        /// closest to its weekly and to its five-hour limit).
        /// </summary>
        /// <param name="filters">Filters (Runtime, HarborId, AdmiralHostOnly, Status, Name, AccountEmail, Active), or null for every login. Paging, sort and IncludeUsage are not sent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The summary.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getRuntimeLoginsSummary")]
        public Task<RuntimeLoginOverview?> GetSummaryAsync(RuntimeLoginQuery? filters = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<RuntimeLoginOverview>(Root + "/summary" + FilterQueryOf(filters ?? new RuntimeLoginQuery()), null, token);
        }

        /// <summary>
        /// GET /api/v1/runtime-logins/{id}.
        /// </summary>
        /// <param name="id">Login id (rlg_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (404 when not visible), timeout, or transport failure.</exception>
        [DashboardExport("getRuntimeLogin")]
        public Task<RuntimeLogin?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<RuntimeLogin>(Item(id), null, token);
        }

        /// <summary>
        /// POST /api/v1/runtime-logins: create a login in the caller's tenant. It starts Unverified.
        /// </summary>
        /// <param name="request">Login configuration; Name is required.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created login.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (400 invalid, 409 name taken, 503 no host can store an API key), timeout, or transport failure.</exception>
        [DashboardExport("createRuntimeLogin")]
        public Task<RuntimeLogin?> CreateAsync(RuntimeLoginRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<RuntimeLogin>(Root, request, null, token);
        }

        /// <summary>
        /// PUT /api/v1/runtime-logins/{id}: change a login. Null request fields keep the stored values.
        /// </summary>
        /// <param name="id">Login id.</param>
        /// <param name="request">Changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated login.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (400 RuntimeLoginMismatch, 409 RuntimeLoginBusy), timeout, or transport failure.</exception>
        [DashboardExport("updateRuntimeLogin")]
        public Task<RuntimeLogin?> UpdateAsync(string id, RuntimeLoginRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PutAsync<RuntimeLogin>(Item(id), request, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/runtime-logins/{id}. When captains are bound, pass a replacement login (same runtime and host)
        /// or unbind them; with neither the server answers 409 RuntimeLoginInUse.
        /// </summary>
        /// <param name="id">Login id.</param>
        /// <param name="replacementLoginId">Login that takes over the bound captains, or null.</param>
        /// <param name="unbind">True to return the bound captains to the host default login.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The delete outcome, including the captains that moved.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteRuntimeLogin")]
        public Task<RuntimeLoginDeleteResult?> DeleteAsync(string id, string? replacementLoginId = null, bool unbind = false, CancellationToken token = default)
        {
            List<KeyValuePair<string, string?>> pairs = new List<KeyValuePair<string, string?>>
            {
                new KeyValuePair<string, string?>("replacementLoginId", replacementLoginId),
                new KeyValuePair<string, string?>("unbind", unbind ? "true" : null)
            };
            return _Transport.DeleteAsync<RuntimeLoginDeleteResult>(Item(id) + ArmadaQueryString.FromPairs(pairs), null, token);
        }

        /// <summary>
        /// POST /api/v1/runtime-logins/{id}/verify: probe the login on its host now.
        /// </summary>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login with its observed status.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (503 when the Admiral has no host-side login operations), timeout, or transport failure.</exception>
        [DashboardExport("verifyRuntimeLogin")]
        public Task<RuntimeLogin?> VerifyAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<RuntimeLogin>(Item(id) + "/verify", null, null, token);
        }

        /// <summary>
        /// GET /api/v1/runtime-logins/{id}/sign-in: the command to sign the login in on its host, per shell.
        /// </summary>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Sign-in guidance.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (503 when unavailable), timeout, or transport failure.</exception>
        [DashboardExport("getRuntimeLoginSignIn")]
        public Task<RuntimeLoginSignIn?> GetSignInAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<RuntimeLoginSignIn>(Item(id) + "/sign-in", null, token);
        }

        /// <summary>
        /// POST /api/v1/runtime-logins/{id}/open-terminal: open a terminal on the login's host desktop that runs its
        /// sign-in command. Offer it only when <see cref="RuntimeLoginSignIn.CanOpenTerminal"/> is true.
        /// </summary>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Whether a terminal opened, and the command to run by hand when it did not.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 when the host cannot open terminals, 503 when unavailable), timeout, or transport failure.</exception>
        [DashboardExport("openRuntimeLoginTerminal")]
        public Task<RuntimeLoginTerminalResult?> OpenTerminalAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<RuntimeLoginTerminalResult>(Item(id) + "/open-terminal", null, null, token);
        }

        /// <summary>
        /// GET /api/v1/runtime-logins/{id}/usage: the latest usage snapshot of each account the login's captains report.
        /// </summary>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The usage view, empty when nothing was captured.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getRuntimeLoginUsage")]
        public Task<RuntimeLoginUsage?> GetUsageAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<RuntimeLoginUsage>(Item(id) + "/usage", null, token);
        }

        /// <summary>
        /// GET /api/v1/runtime-logins/{id}/captains: one page of the captains bound to the login, ordered by name.
        /// </summary>
        /// <param name="id">Login id.</param>
        /// <param name="pageNumber">One-based page (default 1).</param>
        /// <param name="pageSize">Page size 1 to 1000 (default 25).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page; each captain carries its Login summary.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listRuntimeLoginCaptains")]
        public Task<EnumerationResult<Captain>?> GetCaptainsAsync(string id, int pageNumber = 1, int pageSize = 25, CancellationToken token = default)
        {
            string query = "?pageNumber=" + pageNumber.ToString(CultureInfo.InvariantCulture) + "&pageSize=" + pageSize.ToString(CultureInfo.InvariantCulture);
            return _Transport.GetAsync<EnumerationResult<Captain>>(Item(id) + "/captains" + query, null, token);
        }

        /// <summary>
        /// POST /api/v1/runtime-logins/{id}/captains/enumerate: the POST form of <see cref="GetCaptainsAsync"/>.
        /// </summary>
        /// <param name="id">Login id.</param>
        /// <param name="query">Paging (PageNumber, PageSize 1 to 1000), or null for the first page of 25.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page; each captain carries its Login summary.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateRuntimeLoginCaptains")]
        public Task<EnumerationResult<Captain>?> EnumerateCaptainsAsync(string id, EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Captain>>(Item(id) + "/captains/enumerate", query ?? new EnumerationQuery { PageSize = 25 }, null, token);
        }

        /// <summary>
        /// GET /api/v1/runtime-logins/discover: login locations on a host that Armada does not track yet. Read-only.
        /// </summary>
        /// <param name="harborId">Harbor to inspect, or null for the Admiral host.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The candidates.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (503 when unavailable), timeout, or transport failure.</exception>
        [DashboardExport("discoverRuntimeLogins")]
        public Task<RuntimeLoginDiscoveryResult?> DiscoverAsync(string? harborId = null, CancellationToken token = default)
        {
            string query = ArmadaQueryString.FromPairs(new[] { new KeyValuePair<string, string?>("harborId", harborId) });
            return _Transport.GetAsync<RuntimeLoginDiscoveryResult>(Root + "/discover" + query, null, token);
        }

        /// <summary>
        /// POST /api/v1/runtime-logins/adopt: track a discovered login and verify it.
        /// </summary>
        /// <param name="request">Candidate to adopt.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The new login.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("adoptRuntimeLogin")]
        public Task<RuntimeLogin?> AdoptAsync(RuntimeLoginAdoptRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<RuntimeLogin>(Root + "/adopt", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/runtime-logins/{id}/import: copy the host's current login or a credential file on the host into
        /// this login's directory, then verify. The source is never moved or edited.
        /// </summary>
        /// <param name="id">Login id.</param>
        /// <param name="request">Import source, or null for the host's current login.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The login with its observed status.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 RuntimeLoginBusy), timeout, or transport failure.</exception>
        [DashboardExport("importRuntimeLogin")]
        public Task<RuntimeLogin?> ImportAsync(string id, RuntimeLoginImportRequest? request = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<RuntimeLogin>(Item(id) + "/import", request ?? new RuntimeLoginImportRequest(), null, token);
        }

        /// <summary>
        /// PUT /api/v1/runtime-logins/{id}/api-key: write-only. The key is written on the login's host and never stored
        /// by the Admiral, returned, logged or kept in request history; only the preview comes back.
        /// </summary>
        /// <param name="id">Login id (mode ApiKey).</param>
        /// <param name="apiKey">The new key.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Whether a key is stored and its four-character preview.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="apiKey"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (400 wrong mode, 409 busy, 503 no host can store it), timeout, or transport failure.</exception>
        [DashboardExport("setRuntimeLoginApiKey")]
        public Task<RuntimeLoginApiKeyResult?> SetApiKeyAsync(string id, string apiKey, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(apiKey)) throw new ArgumentNullException(nameof(apiKey));
            return _Transport.PutAsync<RuntimeLoginApiKeyResult>(Item(id) + "/api-key", new RuntimeLoginApiKeyRequest { ApiKey = apiKey }, null, token);
        }

        /// <summary>
        /// POST /api/v1/runtime-logins/{id}/drain: stop new missions on the login and report the missions still running.
        /// Reactivate with <see cref="UpdateAsync"/> and Active true.
        /// </summary>
        /// <param name="id">Login id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The drain state.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("drainRuntimeLogin")]
        public Task<RuntimeLoginDrainResult?> DrainAsync(string id, CancellationToken token = default)
        {
            return _Transport.PostAsync<RuntimeLoginDrainResult>(Item(id) + "/drain", null, null, token);
        }

        #endregion

        #region Private-Methods

        private static string Item(string id)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            return Root + "/" + ArmadaQueryString.Escape(id);
        }

        private static string QueryOf(RuntimeLoginQuery query)
        {
            List<KeyValuePair<string, string?>> pairs = new List<KeyValuePair<string, string?>>
            {
                new KeyValuePair<string, string?>("pageNumber", query.PageNumber.ToString(CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string?>("pageSize", query.PageSize.ToString(CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string?>("order", query.Order.ToString()),
                new KeyValuePair<string, string?>("createdAfter", query.CreatedAfter?.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string?>("createdBefore", query.CreatedBefore?.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)),
                new KeyValuePair<string, string?>("status", query.Status),
                new KeyValuePair<string, string?>("runtime", query.Runtime?.ToString()),
                new KeyValuePair<string, string?>("harborId", query.HarborId),
                new KeyValuePair<string, string?>("admiralHostOnly", query.AdmiralHostOnly ? "true" : null),
                new KeyValuePair<string, string?>("name", query.Name),
                new KeyValuePair<string, string?>("accountEmail", query.AccountEmail),
                new KeyValuePair<string, string?>("active", query.Active.HasValue ? (query.Active.Value ? "true" : "false") : null),
                new KeyValuePair<string, string?>("sortBy", query.SortBy.ToString()),
                new KeyValuePair<string, string?>("includeUsage", query.IncludeUsage ? "true" : null)
            };
            return ArmadaQueryString.FromPairs(pairs);
        }

        private static string FilterQueryOf(RuntimeLoginQuery query)
        {
            List<KeyValuePair<string, string?>> pairs = new List<KeyValuePair<string, string?>>
            {
                new KeyValuePair<string, string?>("status", query.Status),
                new KeyValuePair<string, string?>("runtime", query.Runtime?.ToString()),
                new KeyValuePair<string, string?>("harborId", query.HarborId),
                new KeyValuePair<string, string?>("admiralHostOnly", query.AdmiralHostOnly ? "true" : null),
                new KeyValuePair<string, string?>("name", query.Name),
                new KeyValuePair<string, string?>("accountEmail", query.AccountEmail),
                new KeyValuePair<string, string?>("active", query.Active.HasValue ? (query.Active.Value ? "true" : "false") : null)
            };
            return ArmadaQueryString.FromPairs(pairs);
        }

        #endregion
    }
}
