namespace Armada.Core.Client
{
    using System.Globalization;
    using System.Net.Http;
    using System.Net.Http.Json;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// HTTP client for the Admiral health, backlog and captain selection routes the command line uses.
    /// For every other route use <c>ArmadaClient</c> in Armada.Client.
    /// </summary>
    public class ArmadaApiClient : IDisposable
    {
        #region Private-Members

        private HttpClient _Client;
        private string _BaseUrl;
        private bool _OwnsClient;

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = false,
            Converters = { new OpenEnumConverterFactory() }
        };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with a base URL.
        /// </summary>
        /// <param name="baseUrl">Admiral server URL (e.g., http://localhost:7890).</param>
        /// <param name="token">Optional session or personal token, sent as a bearer token.</param>
        public ArmadaApiClient(string baseUrl, string? token = null)
        {
            if (String.IsNullOrEmpty(baseUrl)) throw new ArgumentNullException(nameof(baseUrl));
            _BaseUrl = baseUrl.TrimEnd('/');
            _Client = new HttpClient();
            _OwnsClient = true;
            if (!String.IsNullOrEmpty(token))
                _Client.DefaultRequestHeaders.Add("Authorization", "Bearer " + token);
        }

        /// <summary>
        /// Instantiate with an existing HttpClient.
        /// </summary>
        /// <param name="client">Pre-configured HttpClient.</param>
        /// <param name="baseUrl">Admiral server URL.</param>
        public ArmadaApiClient(HttpClient client, string baseUrl)
        {
            _Client = client ?? throw new ArgumentNullException(nameof(client));
            if (String.IsNullOrEmpty(baseUrl)) throw new ArgumentNullException(nameof(baseUrl));
            _BaseUrl = baseUrl.TrimEnd('/');
            _OwnsClient = false;
        }

        #endregion

        #region Public-Methods-Status

        /// <summary>
        /// Health check (no authentication required).
        /// </summary>
        public async Task<bool> HealthCheckAsync(CancellationToken token = default)
        {
            try
            {
                HttpResponseMessage response = await _Client.GetAsync(_BaseUrl + "/api/v1/status/health", token).ConfigureAwait(false);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        #endregion

        #region Public-Methods-Objectives

        /// <summary>
        /// Enumerate objectives/backlog entries with optional filters.
        /// </summary>
        public async Task<EnumerationResult<Objective>?> ListObjectivesAsync(ObjectiveQuery? query = null, CancellationToken token = default)
        {
            if (query == null)
                return await GetAsync<EnumerationResult<Objective>>("/api/v1/objectives", token).ConfigureAwait(false);

            return await PostAsync<EnumerationResult<Objective>, ObjectiveQuery>("/api/v1/objectives/enumerate", query, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Apply 1 to 1000 explicit objective/backlog rank updates. Returns the count and the applied ranks.
        /// </summary>
        public async Task<ObjectiveReorderResult?> ReorderObjectivesAsync(ObjectiveReorderRequest request, CancellationToken token = default)
        {
            return await PostAsync<ObjectiveReorderResult, ObjectiveReorderRequest>("/api/v1/objectives/reorder", request, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Get one objective/backlog entry by identifier.
        /// </summary>
        public async Task<Objective?> GetObjectiveAsync(string id, CancellationToken token = default)
        {
            return await GetAsync<Objective>("/api/v1/objectives/" + id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Create one objective/backlog entry.
        /// </summary>
        public async Task<Objective?> CreateObjectiveAsync(ObjectiveUpsertRequest request, CancellationToken token = default)
        {
            return await PostAsync<Objective, ObjectiveUpsertRequest>("/api/v1/objectives", request, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Update one objective/backlog entry.
        /// </summary>
        public async Task<Objective?> UpdateObjectiveAsync(string id, ObjectiveUpsertRequest request, CancellationToken token = default)
        {
            return await PutAsync<Objective, ObjectiveUpsertRequest>("/api/v1/objectives/" + id, request, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Delete one objective/backlog entry.
        /// </summary>
        public async Task DeleteObjectiveAsync(string id, CancellationToken token = default)
        {
            await DeleteAsync("/api/v1/objectives/" + id, token).ConfigureAwait(false);
        }

        #endregion

        #region Public-Methods-CaptainSelection

        /// <summary>Authorize or revoke mission recovery with a required audit reason and optimistic revision. Requires administrator.</summary>
        public Task<UsageSelectionRecovery?> AuthorizeCaptainSelectionRecoveryAsync(string missionId, UsageSelectionRecoveryRequest request, CancellationToken token = default)
            => PostAsync<UsageSelectionRecovery>("/api/v1/missions/" + Uri.EscapeDataString(missionId) + "/captain-selection/recovery", request, token);

        /// <summary>Read current attempt separately from the mission's latest retained decision.</summary>
        public Task<CaptainSelectionSummary?> GetCaptainSelectionAsync(string missionId, CancellationToken token = default)
            => GetAsync<CaptainSelectionSummary>("/api/v1/missions/" + Uri.EscapeDataString(missionId) + "/captain-selection", token);

        /// <summary>Read a scoped decision page, with filters evaluated before counts.</summary>
        public Task<EnumerationResult<CaptainSelectionDecisionView>?> GetCaptainSelectionHistoryAsync(string missionId, CaptainSelectionHistoryQuery? query = null, CancellationToken token = default)
        {
            query ??= new CaptainSelectionHistoryQuery();
            List<string> parts = PagingArguments.Parts(query);
            if (query.Trigger != null) parts.Add("trigger=" + Uri.EscapeDataString(query.Trigger));
            if (query.Outcome != null) parts.Add("outcome=" + Uri.EscapeDataString(query.Outcome));
            if (query.FromUtc.HasValue) parts.Add("from=" + Uri.EscapeDataString(query.FromUtc.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)));
            if (query.ToUtc.HasValue) parts.Add("to=" + Uri.EscapeDataString(query.ToUtc.Value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)));
            return GetAsync<EnumerationResult<CaptainSelectionDecisionView>>("/api/v1/missions/" + Uri.EscapeDataString(missionId) + "/captain-selection/history?" + String.Join("&", parts), token);
        }

        /// <summary>Preview current routing/evidence without captures, history writes, claims or launches.</summary>
        public Task<CaptainSelectionPreview?> PreviewCaptainSelectionAsync(string missionId, PagedQuery? page = null, CancellationToken token = default)
            => PostAsync<CaptainSelectionPreview>("/api/v1/missions/" + Uri.EscapeDataString(missionId) + "/captain-selection/preview?" + SelectionPaging(page, null), new object(), token);

        /// <summary>Read retained immutable decision detail. Explicit cross-tenant scope requires a global administrator.</summary>
        public Task<CaptainSelectionDecisionDetail?> GetCaptainSelectionDecisionAsync(string decisionId, string? tenantId = null, PagedQuery? page = null, CancellationToken token = default)
            => GetAsync<CaptainSelectionDecisionDetail>("/api/v1/captain-selection-decisions/" + Uri.EscapeDataString(decisionId) + "?" + SelectionPaging(page, tenantId), token);

        /// <summary>Page visible candidate explanations, excluding internal account identities.</summary>
        public Task<EnumerationResult<CaptainSelectionCandidateView>?> GetCaptainSelectionCandidatesAsync(string decisionId, string? tenantId = null, PagedQuery? page = null, CancellationToken token = default)
            => GetAsync<EnumerationResult<CaptainSelectionCandidateView>>("/api/v1/captain-selection-decisions/" + Uri.EscapeDataString(decisionId) + "/candidates?" + SelectionPaging(page, tenantId), token);

        #endregion

        #region Public-Methods-Dispose

        /// <summary>
        /// Dispose resources.
        /// </summary>
        public void Dispose()
        {
            if (_OwnsClient)
            {
                _Client?.Dispose();
            }
        }

        #endregion

        #region Private-Methods

        private static string SelectionPaging(PagedQuery? page, string? tenantId)
            => String.Join("&", PagingArguments.Parts(page ?? new PagedQuery(25)))
                + (tenantId == null ? "" : "&tenantId=" + Uri.EscapeDataString(tenantId));

        // A failed response becomes an HttpRequestException that keeps the status code and carries the server's own
        // explanation (the error envelope's Message, plus Data.Code when present), never a raw JSON body.
        private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken token)
        {
            if (response.IsSuccessStatusCode) return;
            string body = response.Content == null ? "" : await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            throw Failure(response, body);
        }

        private static HttpRequestException Failure(HttpResponseMessage response, string body)
        {
            int status = (int)response.StatusCode;
            string reason = String.IsNullOrWhiteSpace(response.ReasonPhrase) ? response.StatusCode.ToString() : response.ReasonPhrase!;
            string? message = null;
            string? code = null;
            if (!String.IsNullOrWhiteSpace(body) && body.TrimStart().StartsWith("{", StringComparison.Ordinal))
            {
                try
                {
                    ApiErrorEnvelope? envelope = JsonSerializer.Deserialize<ApiErrorEnvelope>(body, _JsonOptions);
                    message = envelope?.Message;
                    code = envelope?.Data?.Code;
                }
                catch (JsonException)
                {
                    message = null;
                }
            }
            if (String.IsNullOrWhiteSpace(message))
                message = !String.IsNullOrWhiteSpace(body) && body.Length <= 300 && !body.TrimStart().StartsWith("{", StringComparison.Ordinal) && !body.TrimStart().StartsWith("<", StringComparison.Ordinal)
                    ? body.Trim() : reason + ".";
            string suffix = " (HTTP " + status.ToString(System.Globalization.CultureInfo.InvariantCulture) + (String.IsNullOrWhiteSpace(code) ? "" : ", " + code) + ")";
            return new HttpRequestException(message!.TrimEnd() + suffix, null, response.StatusCode);
        }

        private async Task<T?> GetAsync<T>(string path, CancellationToken token) where T : class
        {
            HttpResponseMessage response = await _Client.GetAsync(_BaseUrl + path, token).ConfigureAwait(false);
            await EnsureSuccessAsync(response, token).ConfigureAwait(false);
            string json = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            return JsonSerializer.Deserialize<T>(json, _JsonOptions);
        }

        private async Task<TResponse?> PostAsync<TResponse, TBody>(string path, TBody body, CancellationToken token)
            where TResponse : class
        {
            HttpResponseMessage response = await _Client.PostAsJsonAsync(_BaseUrl + path, body, _JsonOptions, token).ConfigureAwait(false);
            string json = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) throw Failure(response, json);
            return JsonSerializer.Deserialize<TResponse>(json, _JsonOptions);
        }

        private async Task<T?> PostAsync<T>(string path, object body, CancellationToken token) where T : class
        {
            HttpResponseMessage response = await _Client.PostAsJsonAsync(_BaseUrl + path, body, _JsonOptions, token).ConfigureAwait(false);
            string json = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode) throw Failure(response, json);
            return JsonSerializer.Deserialize<T>(json, _JsonOptions);
        }

        private async Task<TResponse?> PutAsync<TResponse, TBody>(string path, TBody body, CancellationToken token)
            where TResponse : class
        {
            HttpResponseMessage response = await _Client.PutAsJsonAsync(_BaseUrl + path, body, _JsonOptions, token).ConfigureAwait(false);
            await EnsureSuccessAsync(response, token).ConfigureAwait(false);
            string json = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            return JsonSerializer.Deserialize<TResponse>(json, _JsonOptions);
        }

        private async Task DeleteAsync(string path, CancellationToken token)
        {
            HttpResponseMessage response = await _Client.DeleteAsync(_BaseUrl + path, token).ConfigureAwait(false);
            await EnsureSuccessAsync(response, token).ConfigureAwait(false);
        }

        #endregion
    }
}
