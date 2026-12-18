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
    /// Captains API calls (dashboard <c>api/client.ts</c> parity).
    /// </summary>
    public sealed class CaptainsClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal CaptainsClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Dashboard <c>listCaptains</c>: GET `/api/v1/captains${buildQuery(params)}`.
        /// </summary>
        /// <param name="query">query.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listCaptains")]
        public Task<EnumerationResult<Captain>?> ListAsync(ArmadaPageQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<Captain>>($"/api/v1/captains{ArmadaQueryString.FromPage(query)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>getCaptain</c>: GET `/api/v1/captains/${id}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getCaptain")]
        public Task<Captain?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<Captain>($"/api/v1/captains/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>getCaptainFirstResponse</c>: GET `/api/v1/captains/${id}/first-response`, the observed time to first
        /// response (p50, p95, max) over the captain's most recent stage attempts (R17-4.7).
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getCaptainFirstResponse")]
        public Task<FirstResponseObservation?> GetFirstResponseAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<FirstResponseObservation>($"/api/v1/captains/{ArmadaQueryString.Escape(id)}/first-response", null, token);
        }

        /// <summary>
        /// Dashboard <c>getCaptainStageSpeed</c>: GET `/api/v1/captains/${id}/stage-speed`, the captain's observed stage
        /// duration per employee (p50, p95, samples, fleet median, slow) over its most recent completed stages (R17-5.17).
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="employee">Employee id or name, or null for every employee.</param>
        /// <param name="duty">Duty, or null for every duty.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getCaptainStageSpeed")]
        public Task<CaptainStageSpeed?> GetStageSpeedAsync(string id, string? employee = null, DutyEnum? duty = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<CaptainStageSpeed>($"/api/v1/captains/{ArmadaQueryString.Escape(id)}/stage-speed{SpeedQuery(employee, duty)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>getStageSpeed</c>: GET `/api/v1/stage-speed`, the observed stage duration per employee of every captain
        /// with completed stages (R17-5.20).
        /// </summary>
        /// <param name="employee">Employee id or name, or null for every employee.</param>
        /// <param name="duty">Duty, or null for every duty.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getStageSpeed")]
        public Task<StageSpeedReport?> GetStageSpeedReportAsync(string? employee = null, DutyEnum? duty = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<StageSpeedReport>("/api/v1/stage-speed" + SpeedQuery(employee, duty), null, token);
        }

        /// <summary>
        /// Dashboard <c>getCaptainTools</c>: GET `/api/v1/captains/${id}/tools`, the captain's tool sources and counts with
        /// the first page (10) of its tools. Read further pages with <see cref="EnumerateToolsAsync"/>.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getCaptainTools")]
        public Task<CaptainToolAccessResult?> GetToolsAsync(string id, CancellationToken token = default)
        {
            return EnumerateToolsAsync(id, new PagedQuery { MaxResults = 1000 }, null, false, token);
        }

        /// <summary>
        /// GET `/api/v1/captains/${id}/tools` with paging: the captain's tool sources and counts with one page of its tools.
        /// </summary>
        /// <param name="id">Captain id.</param>
        /// <param name="page">Paging: MaxResults (1 to 1000), then Skip or ContinuationToken. Null for the first records.</param>
        /// <param name="sourceKind">Only tools of this source kind, or null for all.</param>
        /// <param name="refresh">True to probe the runtime again instead of reusing the recent snapshot.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        public Task<CaptainToolAccessResult?> EnumerateToolsAsync(string id, PagedQuery? page, CaptainToolSourceKindEnum? sourceKind = null, bool refresh = false, CancellationToken token = default)
        {
            string query = PagingArguments.Querystring(page ?? new PagedQuery())
                + (sourceKind.HasValue ? "&sourceKind=" + sourceKind.Value : "")
                + (refresh ? "&refresh=true" : "");
            return _Transport.GetAsync<CaptainToolAccessResult>($"/api/v1/captains/{ArmadaQueryString.Escape(id)}/tools" + query, ArmadaRequestOptions.WithTimeout(120000), token);
        }

        /// <summary>
        /// Dashboard <c>createCaptain</c>: POST '/api/v1/captains'.
        /// </summary>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createCaptain")]
        public Task<Captain?> CreateAsync(Captain data, CancellationToken token = default)
        {
            return _Transport.PostAsync<Captain>("/api/v1/captains", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>updateCaptain</c>: PUT `/api/v1/captains/${id}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateCaptain")]
        public Task<Captain?> UpdateAsync(string id, Captain data, CancellationToken token = default)
        {
            return _Transport.PutAsync<Captain>($"/api/v1/captains/{ArmadaQueryString.Escape(id)}", data, null, token);
        }

        /// <summary>
        /// Unbind a captain from its runtime login (1.6.0): PUT `/api/v1/captains/${id}` with <c>{"LoginId": null}</c>, so
        /// the captain runs as its host default login again. Every other captain field is kept. Use this instead of
        /// <see cref="UpdateAsync"/> with a null <see cref="Captain.LoginId"/>, which the client omits from the body.
        /// </summary>
        /// <param name="id">Captain id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated captain.</returns>
        /// <exception cref="System.ArgumentNullException">Thrown when id is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("clearCaptainLogin")]
        public Task<Captain?> ClearLoginAsync(string id, CancellationToken token = default)
        {
            if (string.IsNullOrEmpty(id)) throw new System.ArgumentNullException(nameof(id));
            return _Transport.PutAsync<Captain>($"/api/v1/captains/{ArmadaQueryString.Escape(id)}", new CaptainLoginClearRequest(), null, token);
        }

        /// <summary>
        /// Dashboard <c>deleteCaptain</c>: DEL `/api/v1/captains/${id}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteCaptain")]
        public Task DeleteAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/captains/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        /// <summary>
        /// Dashboard <c>getCaptainLog</c>: GET /api/v1/captains/{id}/log.
        /// </summary>
        /// <param name="id">Captain id.</param>
        /// <param name="lines">Lines to return. Default 500.</param>
        /// <param name="formatted">Return readable formatted entries. Default false.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getCaptainLog")]
        public Task<LogResult?> GetLogAsync(string id, int lines = 500, bool formatted = false, CancellationToken token = default)
        {
            return _Transport.GetAsync<LogResult>($"/api/v1/captains/{ArmadaQueryString.Escape(id)}/log?lines={Math.Clamp(lines, 1, 100000)}" + (formatted ? "&formatted=true" : ""), null, token);
        }

        /// <summary>
        /// Dashboard <c>stopCaptain</c>: POST `/api/v1/captains/${id}/stop`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("stopCaptain")]
        public Task StopAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Post, $"/api/v1/captains/{ArmadaQueryString.Escape(id)}/stop", null, null, token);
        }

        /// <summary>
        /// Dashboard <c>unquarantineCaptain</c>: POST `/api/v1/captains/${id}/unquarantine`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The captain. When it was not quarantined the server replies <c>{ Status: "not_quarantined", CaptainId }</c>
        /// instead of the captain; the captain is then read with <see cref="GetAsync"/>.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("unquarantineCaptain")]
        public async Task<Captain?> UnquarantineAsync(string id, CancellationToken token = default)
        {
            ArmadaRawJson? raw = await _Transport.PostAsync<ArmadaRawJson>($"/api/v1/captains/{ArmadaQueryString.Escape(id)}/unquarantine", null, null, token).ConfigureAwait(false);
            if (raw == null || String.IsNullOrWhiteSpace(raw.Json)) return null;
            UnquarantineReply? reply = ArmadaJson.Deserialize<UnquarantineReply>(raw.Json);
            if (reply != null && reply.Status == "not_quarantined") return await GetAsync(reply.CaptainId ?? id, token).ConfigureAwait(false);
            return ArmadaJson.Deserialize<Captain>(raw.Json);
        }

        /// <summary>
        /// Dashboard <c>recallCaptain</c>: POST /api/v1/captains/{id}/stop. The stop route recalls the captain (kills its
        /// process and returns it to Idle); the same call as <see cref="StopAsync"/>.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("recallCaptain")]
        public Task RecallAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Post, $"/api/v1/captains/{ArmadaQueryString.Escape(id)}/stop", null, null, token);
        }

        /// <summary>
        /// Dashboard <c>restartCaptain</c>: restart a captain by deleting and recreating it with the same persisted configuration (GET, DELETE, POST).
        /// </summary>
        /// <param name="id">Captain id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("restartCaptain")]
        public async Task<Captain?> RestartAsync(string id, CancellationToken token = default)
        {
            Captain? captain = await GetAsync(id, token).ConfigureAwait(false);
            if (captain == null) throw new ArmadaApiException("Captain not found: " + id, 404, "not_found", null, null, "GET", "/api/v1/captains/" + id, null, null);
            await DeleteAsync(id, token).ConfigureAwait(false);
            Captain replacement = new Captain();
            replacement.Name = captain.Name;
            replacement.Runtime = captain.Runtime;
            replacement.SystemInstructions = captain.SystemInstructions;
            replacement.Model = captain.Model;
            replacement.AllowedDuties = captain.AllowedDuties;
            replacement.RuntimeOptionsJson = captain.RuntimeOptionsJson;
            return await CreateAsync(replacement, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Dashboard <c>chatWithCaptain</c>: POST /api/v1/captains/{captainId}/chat (5.5 minute timeout; cancel the token to stop the turn).
        /// </summary>
        /// <param name="captainId">Captain id.</param>
        /// <param name="body">Chat request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("chatWithCaptain")]
        public Task<CaptainChatResponse?> ChatAsync(string captainId, CaptainChatRequest body, CancellationToken token = default)
        {
            return _Transport.PostAsync<CaptainChatResponse>($"/api/v1/captains/{ArmadaQueryString.Escape(captainId)}/chat", body, ArmadaRequestOptions.WithTimeout(330000), token);
        }

        private static string SpeedQuery(string? employee, DutyEnum? duty)
        {
            return ArmadaQueryString.FromPairs(new List<KeyValuePair<string, string?>>
            {
                new KeyValuePair<string, string?>("employee", employee),
                new KeyValuePair<string, string?>("duty", duty?.ToString())
            });
        }

        #endregion
    }
}
