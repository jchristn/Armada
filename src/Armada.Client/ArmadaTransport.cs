namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Client.Models;
    using Armada.Core.ApiSurface;
    using Armada.Core.Models;

    /// <summary>
    /// HTTP, credential, JSON, error, and paging plumbing shared by every sub-client of one <see cref="ArmadaClient"/>.
    /// Requests are sent with the server's PascalCase JSON; non-success responses raise <see cref="ArmadaApiException"/>,
    /// and a 401 raises <see cref="ArmadaClient.Unauthorized"/> first. Thread-safe for concurrent requests.
    /// </summary>
    internal sealed class ArmadaTransport : IDisposable
    {
        #region Internal-Members

        /// <summary>
        /// Connection options shared with the owning client.
        /// </summary>
        internal ArmadaClientOptions Options { get; }

        /// <summary>
        /// Time source; request durations use its monotonic clock.
        /// </summary>
        internal TimeProvider Time
        {
            get => _Time;
            set => _Time = value ?? throw new ArgumentNullException(nameof(Time));
        }

        #endregion

        #region Private-Members

        private readonly ArmadaClient _Owner;
        private readonly HttpClient _Http;
        private readonly ArmadaContractHandler _Contract;
        private readonly SemaphoreSlim _Elevating = new SemaphoreSlim(1, 1);
        private int _ElevationAnswers = 0;
        private bool _LastElevated = false;
        private bool _Disposed = false;
        private TimeProvider _Time = TimeProvider.System;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="owner">Client whose events are raised.</param>
        /// <param name="options">Connection options.</param>
        /// <param name="handler">Optional HTTP handler; null uses the default handler.</param>
        internal ArmadaTransport(ArmadaClient owner, ArmadaClientOptions options, HttpMessageHandler? handler)
        {
            _Owner = owner ?? throw new ArgumentNullException(nameof(owner));
            Options = options ?? throw new ArgumentNullException(nameof(options));
            _Contract = new ArmadaContractHandler(() => Options.BaseUrl, handler ?? new HttpClientHandler()) { CheckAdmiral = options.CheckContract ?? handler == null };
            // A handler of the caller's stays the caller's to dispose.
            _Http = new HttpClient(_Contract, handler == null);
            _Http.Timeout = Timeout.InfiniteTimeSpan;
        }

        #endregion

        #region Internal-Methods

        internal async Task<HttpResponseMessage> SendRawAsync(
            HttpMethod method,
            string pathAndQuery,
            HttpContent? content,
            IDictionary<string, string>? extraHeaders,
            int? timeoutMs,
            CancellationToken token)
        {
            if (method == null) throw new ArgumentNullException(nameof(method));
            if (pathAndQuery == null) throw new ArgumentNullException(nameof(pathAndQuery));
            string requestId = NewRequestId();
            using (HttpRequestMessage request = BuildRequest(method, pathAndQuery, requestId))
            {
                request.Content = content;
                if (extraHeaders != null)
                {
                    foreach (KeyValuePair<string, string> kvp in extraHeaders)
                    {
                        request.Headers.Remove(kvp.Key);
                        request.Headers.TryAddWithoutValidation(kvp.Key, kvp.Value);
                    }
                }

                ArmadaRequestOptions options = new ArmadaRequestOptions();
                options.TimeoutMs = timeoutMs;
                return await SendCoreAsync(request, method.Method, pathAndQuery, requestId, options, token).ConfigureAwait(false);
            }
        }

        internal Task<T?> GetAsync<T>(string path, ArmadaRequestOptions? options, CancellationToken token)
        {
            return SendJsonAsync<T>(HttpMethod.Get, path, null, false, options, token);
        }

        internal Task<T?> PostAsync<T>(string path, object? body, ArmadaRequestOptions? options, CancellationToken token)
        {
            return SendJsonAsync<T>(HttpMethod.Post, path, body, true, options, token);
        }

        /// <summary>
        /// Every row of a paged <c>POST .../enumerate</c> route, read 1000 at a time. Each request returns one page.
        /// </summary>
        internal async Task<List<T>?> EnumerateAllAsync<T>(string path, Dictionary<string, object?>? filters, CancellationToken token)
        {
            return await ArmadaPaging.ReadAllAsync<T, Armada.Core.Models.PagedQuery>(new Armada.Core.Models.PagedQuery(), (page, pageToken) =>
            {
                Dictionary<string, object?> body = filters != null ? new Dictionary<string, object?>(filters) : new Dictionary<string, object?>();
                body["MaxResults"] = page.MaxResults;
                body["ContinuationToken"] = page.ContinuationToken;
                return PostAsync<Armada.Core.Models.EnumerationResult<T>>(path, body, null, pageToken);
            }, ArmadaPaging.DefaultMaxPages, token).ConfigureAwait(false);
        }

        internal Task<T?> PutAsync<T>(string path, object? body, ArmadaRequestOptions? options, CancellationToken token)
        {
            return SendJsonAsync<T>(HttpMethod.Put, path, body, true, options, token);
        }

        internal Task<T?> PatchAsync<T>(string path, object? body, ArmadaRequestOptions? options, CancellationToken token)
        {
            return SendJsonAsync<T>(HttpMethod.Patch, path, body, true, options, token);
        }

        internal Task<T?> DeleteAsync<T>(string path, ArmadaRequestOptions? options, CancellationToken token)
        {
            return SendJsonAsync<T>(HttpMethod.Delete, path, null, false, options, token);
        }

        internal async Task SendNoResultAsync(HttpMethod method, string path, object? body, ArmadaRequestOptions? options, CancellationToken token)
        {
            await SendJsonAsync<ArmadaRawJson>(method, path, body, method != HttpMethod.Get && method != HttpMethod.Delete, options, token).ConfigureAwait(false);
        }

        internal Task EnsureContractAsync(CancellationToken token)
        {
            return _Contract.EnsureAsync("GET", ArmadaContractHandler.HealthPath, token);
        }

        internal void RaiseUnauthorized(ArmadaApiException ex)
        {
            _Owner.OnUnauthorized(ex);
        }

        /// <summary>
        /// Dispose the HTTP client.
        /// </summary>
        public void Dispose()
        {
            if (_Disposed) return;
            _Http.Dispose();
            _Elevating.Dispose();
            _Disposed = true;
        }

        #endregion

        #region Private-Methods

        private async Task<T?> SendJsonAsync<T>(
            HttpMethod method,
            string path,
            object? body,
            bool sendBody,
            ArmadaRequestOptions? options,
            CancellationToken token)
        {
            string requestId = NewRequestId();
            string? key = options?.IdempotencyKey ?? (TakesIdempotencyKey(method, path) ? Guid.NewGuid().ToString("N") : null);
            string? elevation = Options.Elevation;
            try
            {
                return await SendJsonKeyedAsync<T>(method, path, body, sendBody, options, key, requestId, token).ConfigureAwait(false);
            }
            catch (ArmadaApiException refused) when (Options.AskPassword != null && String.Equals(refused.Code, ActRefusal.ElevationRequired, StringComparison.Ordinal))
            {
                if (!await ElevateAsync(elevation, token).ConfigureAwait(false)) throw;
            }

            return await SendJsonKeyedAsync<T>(method, path, body, sendBody, options, key, requestId, token).ConfigureAwait(false);
        }

        // Requests that are refused at the same time ask once: the later ones find an elevation newer than the one they sent,
        // or share the answer of a person who gave up while they waited.
        private async Task<bool> ElevateAsync(string? refused, CancellationToken token)
        {
            int answers = Volatile.Read(ref _ElevationAnswers);
            await _Elevating.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (!String.IsNullOrEmpty(Options.Elevation) && !String.Equals(Options.Elevation, refused, StringComparison.Ordinal)) return true;
                if (answers != _ElevationAnswers) return _LastElevated;
                _LastElevated = false;
                string? password = Options.AskPassword == null ? null : await Options.AskPassword(token).ConfigureAwait(false);
                if (String.IsNullOrEmpty(password)) return false;
                ElevationResult? elevated = await SendJsonOnceAsync<ElevationResult>(HttpMethod.Post, "/api/v1/account/elevate", new ElevateRequest { Password = password }, true, null, null, NewRequestId(), token).ConfigureAwait(false);
                Options.Elevation = elevated?.Elevation;
                _LastElevated = !String.IsNullOrEmpty(Options.Elevation);
                return _LastElevated;
            }
            finally
            {
                Interlocked.Increment(ref _ElevationAnswers);
                _Elevating.Release();
            }
        }

        private async Task<T?> SendJsonKeyedAsync<T>(
            HttpMethod method,
            string path,
            object? body,
            bool sendBody,
            ArmadaRequestOptions? options,
            string? key,
            string requestId,
            CancellationToken token)
        {
            try
            {
                return await SendJsonOnceAsync<T>(method, path, body, sendBody, options, key, requestId, token).ConfigureAwait(false);
            }
            catch (ArmadaApiException lost) when (key != null && !token.IsCancellationRequested && lost.InnerException is HttpRequestException cause && MayHaveArrived(cause))
            {
                // The connection broke after the request was sent. With its key the second one does nothing twice.
                return await SendJsonOnceAsync<T>(method, path, body, sendBody, options, key, requestId, token).ConfigureAwait(false);
            }
        }

        private static bool TakesIdempotencyKey(HttpMethod method, string path)
        {
            if (method != HttpMethod.Post) return false;
            int query = path.IndexOf('?', StringComparison.Ordinal);
            return RouteAuthorizationRegistry.TryResolvePath("POST", query < 0 ? path : path.Substring(0, query), out AuthorizationRequirement? _, out string? template)
                && template != null && IdempotencyRegistry.FindRoute("POST", template)?.TakesKey == true;
        }

        private static bool MayHaveArrived(HttpRequestException cause)
        {
            return cause.HttpRequestError != HttpRequestError.ConnectionError
                && cause.HttpRequestError != HttpRequestError.NameResolutionError
                && cause.HttpRequestError != HttpRequestError.SecureConnectionError
                && cause.HttpRequestError != HttpRequestError.ProxyTunnelError;
        }

        private async Task<T?> SendJsonOnceAsync<T>(
            HttpMethod method,
            string path,
            object? body,
            bool sendBody,
            ArmadaRequestOptions? options,
            string? key,
            string requestId,
            CancellationToken token)
        {
            using (HttpRequestMessage request = BuildRequest(method, path, requestId))
            {
                if (key != null) request.Headers.TryAddWithoutValidation(Armada.Core.Constants.IdempotencyKeyHeader, key);
                if (options != null)
                {
                    foreach (KeyValuePair<string, string> header in options.Headers)
                    {
                        request.Headers.Remove(header.Key);
                        request.Headers.TryAddWithoutValidation(header.Key, header.Value);
                    }
                }

                if (sendBody)
                {
                    string json = body == null ? "{}" : ArmadaJson.Serialize(body);
                    request.Content = new StringContent(json, Encoding.UTF8, "application/json");
                }

                using (HttpResponseMessage response = await SendCoreAsync(request, method.Method, path, requestId, options, token).ConfigureAwait(false))
                {
                    string text = response.Content != null
                        ? await response.Content.ReadAsStringAsync().ConfigureAwait(false)
                        : "";

                    int status = (int)response.StatusCode;
                    bool accepted = options != null && options.AcceptStatuses.Contains(status);
                    if (!response.IsSuccessStatusCode && !accepted)
                    {
                        ArmadaApiException ex = BuildException(method.Method, path, requestId, response, text);
                        if (ex.IsUnauthorized) RaiseUnauthorized(ex);
                        throw ex;
                    }

                    if (typeof(T) == typeof(ArmadaRawJson)) return (T)(object)new ArmadaRawJson(text);
                    if (typeof(T) == typeof(string)) return (T)(object)text;
                    if (response.StatusCode == HttpStatusCode.NoContent || String.IsNullOrWhiteSpace(text)) return default;

                    try
                    {
                        return ArmadaJson.Deserialize<T>(text);
                    }
                    catch (JsonException jex)
                    {
                        throw new ArmadaApiException(
                            "The server response could not be read as " + typeof(T).Name + ": " + jex.Message,
                            status, "invalid_response", null, requestId, method.Method, path, text, null, jex);
                    }
                }
            }
        }

        private HttpRequestMessage BuildRequest(HttpMethod method, string pathAndQuery, string requestId)
        {
            Uri uri = pathAndQuery.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || pathAndQuery.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? new Uri(pathAndQuery)
                : new Uri(Options.BaseUrl + (pathAndQuery.StartsWith("/") ? pathAndQuery : "/" + pathAndQuery));

            HttpRequestMessage request = new HttpRequestMessage(method, uri);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            request.Headers.TryAddWithoutValidation("User-Agent", Options.UserAgent);
            request.Headers.TryAddWithoutValidation("X-Request-Id", requestId);
            if (!String.IsNullOrEmpty(Options.AcceptLanguage))
                request.Headers.TryAddWithoutValidation("Accept-Language", Options.AcceptLanguage);
            if (!String.IsNullOrEmpty(Options.BearerToken))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Options.BearerToken);
            if (!String.IsNullOrEmpty(Options.Token))
                request.Headers.TryAddWithoutValidation("X-Token", Options.Token);
            if (!String.IsNullOrEmpty(Options.Elevation))
                request.Headers.TryAddWithoutValidation("X-Armada-Elevation", Options.Elevation);
            if (!String.IsNullOrEmpty(Options.ProxySessionToken))
                request.Headers.TryAddWithoutValidation("X-Armada-Proxy-Session", Options.ProxySessionToken);
            return request;
        }

        private async Task<HttpResponseMessage> SendCoreAsync(
            HttpRequestMessage request,
            string method,
            string path,
            string requestId,
            ArmadaRequestOptions? options,
            CancellationToken token)
        {
            int timeoutMs = options != null && options.TimeoutMs.HasValue ? options.TimeoutMs.Value : Options.TimeoutMs;
            long started = _Time.GetTimestamp();
            using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                timeout.CancelAfter(timeoutMs);
                try
                {
                    HttpResponseMessage response = await _Http.SendAsync(request, HttpCompletionOption.ResponseContentRead, timeout.Token).ConfigureAwait(false);
                    _Owner.OnRequestCompleted(method, path, (int)response.StatusCode, _Time.GetElapsedTime(started));
                    return response;
                }
                catch (OperationCanceledException oce) when (!token.IsCancellationRequested)
                {
                    _Owner.OnRequestCompleted(method, path, 0, _Time.GetElapsedTime(started));
                    throw new ArmadaApiException("Request timed out", 0, ArmadaApiException.TimeoutCode, null, requestId, method, path, null, null, oce);
                }
                catch (HttpRequestException hre)
                {
                    _Owner.OnRequestCompleted(method, path, 0, _Time.GetElapsedTime(started));
                    throw new ArmadaApiException(
                        "Could not reach the Armada server at " + Options.BaseUrl + ": " + hre.Message,
                        0, "unreachable", null, requestId, method, path, null, null, hre);
                }
            }
        }

        internal static ArmadaApiException BuildException(string method, string path, string requestId, HttpResponseMessage response, string text)
        {
            int status = (int)response.StatusCode;
            string message = status + ": " + (String.IsNullOrWhiteSpace(text) ? response.ReasonPhrase : text);
            string? code = null;
            string? errorName = null;
            string? serverRequestId = null;
            ApiErrorData? data = null;

            if (!String.IsNullOrWhiteSpace(text) && text.TrimStart().StartsWith("{"))
            {
                try
                {
                    ApiErrorBody? body = ArmadaJson.Deserialize<ApiErrorBody>(text);
                    if (body != null)
                    {
                        string? picked = !String.IsNullOrEmpty(body.Message) ? body.Message
                            : !String.IsNullOrEmpty(body.Description) ? body.Description
                            : body.Error;
                        if (!String.IsNullOrEmpty(picked)) message = picked!;
                        errorName = body.Error;
                        data = body.Data;
                        code = !String.IsNullOrEmpty(body.Data?.Code) ? body.Data!.Code : body.Code;
                        serverRequestId = body.RequestId ?? body.Data?.RequestId;
                    }
                }
                catch (JsonException)
                {
                    // Keep the raw text message.
                }
            }

            if (status == 401 && String.IsNullOrEmpty(code)) code = "unauthorized";

            if (response.Headers.TryGetValues("X-Request-Id", out IEnumerable<string>? values))
            {
                foreach (string value in values)
                {
                    if (!String.IsNullOrEmpty(value)) serverRequestId = value;
                }
            }

            if (String.Equals(code, ContractMismatchNotice.MismatchCode, StringComparison.Ordinal))
            {
                ContractMismatchNotice? notice = ContractMismatchNotice.Compare(data?.ClientContract, data?.AdmiralContract);
                if (notice != null) return new ArmadaContractMismatchException(notice, serverRequestId ?? requestId, method, path);
            }

            if (String.Equals(code, ActRefusal.ElevationRequired, StringComparison.Ordinal))
                return new ArmadaElevationRequiredException(message, status, errorName, serverRequestId ?? requestId, method, path, text, data);
            return new ArmadaApiException(message, status, code, errorName, serverRequestId ?? requestId, method, path, text, data);
        }

        private static string NewRequestId()
        {
            return "req_" + Guid.NewGuid().ToString("N").Substring(0, 20);
        }

        #endregion
    }
}
