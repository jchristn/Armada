namespace Armada.Client.Metrics
{
    using System;
    using System.Globalization;
    using System.Net;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Metrics;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;

    /// <summary>
    /// Asks the Admiral for one Harbor's own metrics (GET /api/v1/harbors/{id}/metrics) with the Harbor's credential and
    /// says, in plain language, why when there are none: no address, no Harbor ID, a refused (401) or insufficient (403)
    /// credential, a Harbor the Admiral does not know, an Admiral too old to have the endpoint, or an Admiral that cannot be
    /// reached. An older Admiral answers 404 for the unknown route; the feed then asks for the Harbor itself, and a Harbor
    /// that exists means the endpoint is what is missing. Thread-safe; each call uses its own client.
    /// </summary>
    public class HarborMetricsFeed
    {
        #region Private-Members

        private readonly Func<ArmadaClient?> _ClientFactory;
        private readonly Func<string?> _HarborId;
        private readonly Func<bool> _IsAdmiralLocal;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="clientFactory">Creates a client authorized as the Harbor, or returns null when there is no Admiral
        /// address. The feed disposes each client after use.</param>
        /// <param name="harborId">The Harbor's own ID (read on each call, so a changed setting takes effect).</param>
        /// <param name="isAdmiralLocal">True when the Admiral's files are on this machine (changes the 401 advice); null
        /// means remote.</param>
        public HarborMetricsFeed(Func<ArmadaClient?> clientFactory, Func<string?> harborId, Func<bool>? isAdmiralLocal = null)
        {
            _ClientFactory = clientFactory ?? throw new ArgumentNullException(nameof(clientFactory));
            _HarborId = harborId ?? throw new ArgumentNullException(nameof(harborId));
            _IsAdmiralLocal = isAdmiralLocal ?? (() => false);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Load the metrics for a range.
        /// </summary>
        /// <param name="range">1h, 24h, or 7d.</param>
        /// <param name="token">Cancellation token. Cancelling throws <see cref="OperationCanceledException"/>.</param>
        /// <returns>The result; never null.</returns>
        public async Task<HarborMetricsLoadResult> LoadAsync(string range, CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();
            string wire = HarborMetricsRanges.TryParse(range, out Armada.Core.Enums.HarborMetricsRangeEnum parsed)
                ? HarborMetricsRanges.ToWireName(parsed)
                : HarborMetricsRanges.DefaultWireName;
            string harborId = (_HarborId() ?? String.Empty).Trim();
            HarborMetricsLoadResult result = new HarborMetricsLoadResult();
            result.Range = wire;
            result.HarborId = harborId;
            if (harborId.Length == 0) return Fail(result, HarborMetricsLoadStateEnum.NoHarborId, 0, String.Empty);

            ArmadaClient? client = _ClientFactory();
            if (client == null) return Fail(result, HarborMetricsLoadStateEnum.NoAddress, 0, String.Empty);
            using (client)
            {
                try
                {
                    HarborMetrics? metrics = await client.Harbors.GetMetricsAsync(harborId, wire, token).ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    if (metrics == null) return Fail(result, HarborMetricsLoadStateEnum.Failed, 200, HarborMessages.MetricsEmpty);
                    result.State = HarborMetricsLoadStateEnum.Loaded;
                    result.Metrics = metrics;
                    result.ReceivedUtc = DateTime.UtcNow;
                    return result;
                }
                catch (ArmadaApiException ex) when (!token.IsCancellationRequested)
                {
                    if (ex.StatusCode == (int)HttpStatusCode.NotFound || ex.StatusCode == (int)HttpStatusCode.MethodNotAllowed || ex.StatusCode == (int)HttpStatusCode.NotImplemented)
                    {
                        HarborMetricsLoadStateEnum missing = await ClassifyMissingAsync(client, harborId, token).ConfigureAwait(false);
                        return Fail(result, missing, ex.StatusCode, ex.Message);
                    }

                    return Fail(result, Classify(ex), ex.StatusCode, ex.Message);
                }
            }
        }

        /// <summary>
        /// The plain-language message for an outcome.
        /// </summary>
        /// <param name="state">Outcome.</param>
        /// <param name="harborId">Harbor ID.</param>
        /// <param name="statusCode">HTTP status, or 0.</param>
        /// <param name="admiralLocal">True when the Admiral's files are on this machine.</param>
        /// <returns>Message; empty for Loaded.</returns>
        public static string MessageFor(HarborMetricsLoadStateEnum state, string harborId, int statusCode, bool admiralLocal)
        {
            return WordsFor(state, harborId, statusCode, admiralLocal)?.Text ?? String.Empty;
        }

        /// <summary>
        /// <see cref="MessageFor"/> as a message the Harbor app words in its language, or null when loaded.
        /// </summary>
        /// <param name="state">State.</param>
        /// <param name="harborId">This Harbor's ID.</param>
        /// <param name="statusCode">HTTP status, or 0.</param>
        /// <param name="admiralLocal">Whether the Admiral runs on this machine.</param>
        /// <returns>The message, or null.</returns>
        public static ServerMessage? WordsFor(HarborMetricsLoadStateEnum state, string harborId, int statusCode, bool admiralLocal)
        {
            switch (state)
            {
                case HarborMetricsLoadStateEnum.Loaded:
                    return null;
                case HarborMetricsLoadStateEnum.NoAddress:
                    return new ServerMessage(HarborMessages.MetricsNoAddress);
                case HarborMetricsLoadStateEnum.NoHarborId:
                    return new ServerMessage(HarborMessages.MetricsNoHarborId);
                case HarborMetricsLoadStateEnum.Unauthorized:
                    return new ServerMessage(admiralLocal ? HarborMessages.MetricsUnauthorizedLocal : HarborMessages.MetricsUnauthorized);
                case HarborMetricsLoadStateEnum.Forbidden:
                    return new ServerMessage(HarborMessages.MetricsForbidden);
                case HarborMetricsLoadStateEnum.NotRegistered:
                    return new ServerMessage(HarborMessages.MetricsNotRegistered, "id", harborId);
                case HarborMetricsLoadStateEnum.AdmiralOutdated:
                    return new ServerMessage(HarborMessages.MetricsOutdated);
                case HarborMetricsLoadStateEnum.Offline:
                    return new ServerMessage(HarborMessages.MetricsOffline);
                default:
                    return statusCode > 0
                        ? new ServerMessage(HarborMessages.MetricsHttp, "status", statusCode.ToString(CultureInfo.InvariantCulture))
                        : new ServerMessage(HarborMessages.MetricsFailed);
            }
        }

        #endregion

        #region Private-Methods

        private static HarborMetricsLoadStateEnum Classify(ArmadaApiException ex)
        {
            if (ex.IsTransport) return HarborMetricsLoadStateEnum.Offline;
            if (ex.StatusCode == (int)HttpStatusCode.Unauthorized) return HarborMetricsLoadStateEnum.Unauthorized;
            if (ex.StatusCode == (int)HttpStatusCode.Forbidden) return HarborMetricsLoadStateEnum.Forbidden;
            if (ex.StatusCode == (int)HttpStatusCode.BadGateway || ex.StatusCode == (int)HttpStatusCode.ServiceUnavailable || ex.StatusCode == (int)HttpStatusCode.GatewayTimeout)
                return HarborMetricsLoadStateEnum.Offline;
            return HarborMetricsLoadStateEnum.Failed;
        }

        private static async Task<HarborMetricsLoadStateEnum> ClassifyMissingAsync(ArmadaClient client, string harborId, CancellationToken token)
        {
            // The metrics route answered "not found": either the Admiral does not know this Harbor (a current Admiral),
            // or it has no such route (an older Admiral). Asking for the Harbor itself tells them apart.
            try
            {
                Harbor? harbor = await client.Harbors.GetAsync(harborId, token).ConfigureAwait(false);
                return harbor != null ? HarborMetricsLoadStateEnum.AdmiralOutdated : HarborMetricsLoadStateEnum.NotRegistered;
            }
            catch (ArmadaApiException ex) when (!token.IsCancellationRequested)
            {
                if (ex.StatusCode == (int)HttpStatusCode.NotFound) return HarborMetricsLoadStateEnum.NotRegistered;
                return Classify(ex);
            }
        }

        private HarborMetricsLoadResult Fail(HarborMetricsLoadResult result, HarborMetricsLoadStateEnum state, int statusCode, string detail)
        {
            result.State = state;
            result.StatusCode = statusCode;
            result.Detail = detail ?? String.Empty;
            result.MessageWords = WordsFor(state, result.HarborId, statusCode, _IsAdmiralLocal());
            result.Message = result.MessageWords?.Text ?? String.Empty;
            result.ReceivedUtc = DateTime.UtcNow;
            return result;
        }

        #endregion
    }
}
