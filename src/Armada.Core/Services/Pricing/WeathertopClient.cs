namespace Armada.Core.Services.Pricing
{
    using System;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Typed, read-only client for the Weathertop rate card API. It sends GET requests only and never sends usage: the
    /// rate cards are fetched and cost is computed locally (POST /v1/estimates is deliberately not used).
    /// </summary>
    public class WeathertopClient : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Base URL requests are sent to.
        /// </summary>
        public string BaseUrl { get; }

        #endregion

        #region Private-Members

        private const int _MaxResponseBytes = 16 * 1024 * 1024;
        private readonly HttpClient _Http;
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        private bool _Disposed = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="baseUrl">Absolute http or https base URL, for example https://weathertop.info.</param>
        /// <param name="timeoutSeconds">Timeout of one request.</param>
        /// <param name="handler">Optional message handler (tests use a stub); null uses the default handler.</param>
        /// <exception cref="ArgumentException">Thrown when baseUrl is not an absolute http or https URL.</exception>
        public WeathertopClient(string baseUrl, int timeoutSeconds, HttpMessageHandler? handler = null)
        {
            BaseUrl = Armada.Core.Settings.WeathertopSettings.NormalizeBaseUrl(baseUrl);
            _Http = handler == null ? new HttpClient() : new HttpClient(handler, false);
            _Http.Timeout = TimeSpan.FromSeconds(Math.Max(1, timeoutSeconds));
            _Http.MaxResponseContentBufferSize = _MaxResponseBytes;
            _Http.DefaultRequestHeaders.UserAgent.ParseAdd("Armada-Admiral");
            _Http.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// GET /v1/rates?include_deprecated=true: the rate card of every provider and model in effect today.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rate cards.</returns>
        /// <exception cref="WeathertopRequestException">Thrown when the request fails or the response is not valid.</exception>
        public async Task<WeathertopRateCardList> GetRatesAsync(CancellationToken token = default)
        {
            WeathertopRateCardList result = await GetAsync<WeathertopRateCardList>("/v1/rates?include_deprecated=true", token).ConfigureAwait(false);
            if (result.Rates == null) throw new WeathertopRequestException("Weathertop /v1/rates returned no rates list.");
            return result;
        }

        /// <summary>
        /// GET /v1/providers/{provider}/models/{model}/history: every rate version of one model, oldest first.
        /// </summary>
        /// <param name="provider">Weathertop provider id.</param>
        /// <param name="model">Weathertop model id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>History.</returns>
        /// <exception cref="ArgumentNullException">Thrown when provider or model is null or blank.</exception>
        /// <exception cref="WeathertopRequestException">Thrown when the request fails or the response is not valid.</exception>
        public async Task<WeathertopModelHistory> GetHistoryAsync(string provider, string model, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(provider)) throw new ArgumentNullException(nameof(provider));
            if (String.IsNullOrWhiteSpace(model)) throw new ArgumentNullException(nameof(model));
            string path = "/v1/providers/" + Uri.EscapeDataString(provider) + "/models/" + Uri.EscapeDataString(model) + "/history";
            WeathertopModelHistory result = await GetAsync<WeathertopModelHistory>(path, token).ConfigureAwait(false);
            if (result.Versions == null) throw new WeathertopRequestException("Weathertop history returned no versions list.");
            return result;
        }

        /// <summary>
        /// Dispose the HTTP client.
        /// </summary>
        public void Dispose()
        {
            if (_Disposed) return;
            _Disposed = true;
            _Http.Dispose();
        }

        #endregion

        #region Private-Methods

        private async Task<T> GetAsync<T>(string path, CancellationToken token) where T : class
        {
            HttpResponseMessage response;
            try
            {
                response = await _Http.GetAsync(BaseUrl + path, HttpCompletionOption.ResponseContentRead, token).ConfigureAwait(false);
            }
            catch (TaskCanceledException ex) when (!token.IsCancellationRequested)
            {
                throw new WeathertopRequestException("Weathertop request timed out: GET " + path, ex);
            }
            catch (HttpRequestException ex)
            {
                throw new WeathertopRequestException("Weathertop request failed: GET " + path + ": " + ex.Message, ex);
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                    throw new WeathertopRequestException("Weathertop returned HTTP " + (int)response.StatusCode + " for GET " + path, (int)response.StatusCode);

                string body = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                try
                {
                    T? parsed = JsonSerializer.Deserialize<T>(body, _Json);
                    if (parsed == null) throw new WeathertopRequestException("Weathertop returned an empty body for GET " + path);
                    return parsed;
                }
                catch (JsonException ex)
                {
                    throw new WeathertopRequestException("Weathertop returned invalid JSON for GET " + path, ex);
                }
            }
        }

        #endregion
    }
}
