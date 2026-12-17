namespace Armada.Client
{
    using System;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.ApiSurface;

    /// <summary>
    /// Keeps a client and its Admiral on one contract major: it puts the client's contract version on every request, and
    /// before the first one it reads the Admiral's version from the health route, which answers every client. Another major
    /// raises <see cref="ArmadaContractMismatchException"/> and the request is not sent. An Admiral that does not answer the
    /// check is not refused: the request itself then reports what is wrong. Thread-safe.
    /// </summary>
    public sealed class ArmadaContractHandler : DelegatingHandler
    {
        #region Public-Members

        /// <summary>
        /// The route that reports the Admiral's contract version. Requests to it carry no contract and are never refused.
        /// </summary>
        public const string HealthPath = "/api/v1/status/health";

        /// <summary>
        /// Whether the Admiral's version is read before the first request. Default true. The header is sent either way.
        /// </summary>
        public bool CheckAdmiral { get; set; } = true;

        #endregion

        #region Private-Members

        private const int _CheckTimeoutMs = 5000;
        private const string _ContractBeforeHeader = "1.x";

        private readonly Func<string> _BaseUrl;
        private readonly SemaphoreSlim _CheckLock = new SemaphoreSlim(1, 1);
        private volatile string? _CheckedBaseUrl = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="baseUrl">Current base URL of the Admiral. A request to any other address passes untouched.</param>
        /// <param name="inner">Handler that sends the requests.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ArmadaContractHandler(Func<string> baseUrl, HttpMessageHandler inner) : base(inner ?? throw new ArgumentNullException(nameof(inner)))
        {
            _BaseUrl = baseUrl ?? throw new ArgumentNullException(nameof(baseUrl));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the Admiral's contract version, unless it was already found to match.
        /// </summary>
        /// <param name="method">Method of the request that asks, for the error.</param>
        /// <param name="path">Path of the request that asks, for the error.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArmadaContractMismatchException">Thrown when the Admiral is on another major.</exception>
        public async Task EnsureAsync(string method, string path, CancellationToken token = default)
        {
            string baseUrl = _BaseUrl();
            if (String.Equals(_CheckedBaseUrl, baseUrl, StringComparison.Ordinal)) return;
            await _CheckLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                if (String.Equals(_CheckedBaseUrl, baseUrl, StringComparison.Ordinal)) return;
                HealthResult? health = await ReadHealthAsync(baseUrl, token).ConfigureAwait(false);
                if (health == null) return;
                // An Admiral before 2.0.0 reports its release and no contract.
                string admiral = String.IsNullOrEmpty(health.ContractVersion) ? _ContractBeforeHeader : health.ContractVersion;
                ContractMismatchNotice? mismatch = ContractMismatchNotice.Compare(Constants.ContractVersion, admiral);
                // A mismatch is not remembered: the Admiral may be updated while this client runs.
                if (mismatch != null) throw new ArmadaContractMismatchException(mismatch, null, method, path);
                _CheckedBaseUrl = baseUrl;
            }
            finally
            {
                _CheckLock.Release();
            }
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            string baseUrl = _BaseUrl();
            string url = request.RequestUri?.AbsoluteUri ?? String.Empty;
            bool toAdmiral = url.StartsWith(new Uri(baseUrl).AbsoluteUri.TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase);
            if (toAdmiral && !request.RequestUri!.AbsolutePath.EndsWith(HealthPath, StringComparison.OrdinalIgnoreCase))
            {
                if (CheckAdmiral) await EnsureAsync(request.Method.Method, request.RequestUri.PathAndQuery, cancellationToken).ConfigureAwait(false);
                request.Headers.Remove(Constants.ContractHeader);
                request.Headers.TryAddWithoutValidation(Constants.ContractHeader, Constants.ContractVersion);
            }

            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            if (disposing) _CheckLock.Dispose();
            base.Dispose(disposing);
        }

        #endregion

        #region Private-Methods

        private async Task<HealthResult?> ReadHealthAsync(string baseUrl, CancellationToken token)
        {
            using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(_CheckTimeoutMs);
            try
            {
                using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, baseUrl + HealthPath);
                using HttpResponseMessage response = await base.SendAsync(request, limit.Token).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode) return null;
                string text = await response.Content.ReadAsStringAsync(limit.Token).ConfigureAwait(false);
                HealthResult? health = ArmadaJson.Deserialize<HealthResult>(text);
                // Only an Armada health reply says anything about the contract.
                return health != null && !String.IsNullOrEmpty(health.Version) ? health : null;
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is JsonException || (ex is OperationCanceledException && !token.IsCancellationRequested))
            {
                return null;
            }
        }

        #endregion
    }
}
