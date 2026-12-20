namespace Armada.Proxy.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Models;
    using Armada.Core.Services.Inbound;
    using Armada.Core.Services.Triggers;
    using Armada.Proxy.Models;
    using Armada.Proxy.Settings;
    using SyslogLogging;
    using WatsonWebserver.Core;

    /// <summary>
    /// Relays deliveries to a trigger of a connected Admiral (AG-5.27), which is how GitHub reaches an Admiral at home. The
    /// sender has no proxy session: the Admiral checks the signature of the body. Nothing else of the Admiral has an address
    /// here, and only the headers a trigger reads are passed on.
    /// </summary>
    public class WebhookRelay
    {
        private const string _Header = "[WebhookRelay] ";
        private static readonly string[] _Relayed = new string[] { TriggerSignature.ArmadaHeader, TriggerSignature.GitHubHeader, TriggerSignature.GitHubEventHeader, TriggerSignature.GitHubDeliveryHeader, Armada.Core.Services.LineageTrace.TraceParentHeader };
        private readonly InstanceRegistry _Registry;
        private readonly ProxySettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly A2ACallerLimiter _Limiter;
        private readonly ConcurrentDictionary<string, long> _Counts = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="registry">Connected instances.</param>
        /// <param name="settings">Proxy settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public WebhookRelay(InstanceRegistry registry, ProxySettings settings, LoggingModule logging)
        {
            _Registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Limiter = new A2ACallerLimiter(() => _Settings.WebhooksPerMinute, () => _Settings.A2AOpenRequestsPerCaller);
        }

        /// <summary>
        /// Deliveries relayed to an instance since the proxy started.
        /// </summary>
        /// <param name="instanceId">Instance.</param>
        /// <returns>The count.</returns>
        public long CountOf(string instanceId)
        {
            return _Counts.TryGetValue(instanceId, out long count) ? count : 0;
        }

        /// <summary>
        /// Relay a request, if its path is the webhook of a trigger: /instances/{instanceId}/api/v1/triggers/{id}/webhook.
        /// </summary>
        /// <param name="ctx">The request.</param>
        /// <param name="path">Its canonical path.</param>
        /// <param name="callerAddress">Address of the caller.</param>
        /// <returns>Whether the request was one for the relay; it is answered then.</returns>
        /// <exception cref="ArgumentNullException">Thrown when ctx or path is null.</exception>
        public async Task<bool> TryHandleAsync(HttpContextBase ctx, UrlPathCanonicalizationResult path, string callerAddress)
        {
            ArgumentNullException.ThrowIfNull(ctx);
            ArgumentNullException.ThrowIfNull(path);
            List<string> parts = path.Segments;
            if (!path.Success || parts.Count != 7 || parts[0] != "instances" || parts[2] != "api" || parts[3] != "v1" || parts[4] != "triggers" || parts[6] != "webhook") return false;
            if (!_Limiter.TryEnter(callerAddress, out int retryAfter))
            {
                ctx.Response.Headers["Retry-After"] = retryAfter.ToString(CultureInfo.InvariantCulture);
                await RefuseAsync(ctx, 429, "SlowDown", "This address sent as many deliveries as the proxy takes (" + _Settings.WebhooksPerMinute + " in a minute). Try again in " + retryAfter + " seconds.").ConfigureAwait(false);
                return true;
            }

            try
            {
                await RelayAsync(ctx, parts[1], "/api/v1/triggers/" + Uri.EscapeDataString(parts[5]) + "/webhook", callerAddress).ConfigureAwait(false);
            }
            finally
            {
                _Limiter.Leave(callerAddress);
            }

            return true;
        }

        private async Task RelayAsync(HttpContextBase ctx, string instanceId, string admiralPath, string callerAddress)
        {
            if (!_Settings.WebhookRelay || _Registry.GetRecord(instanceId) == null)
            {
                await RefuseAsync(ctx, 404, "NotFound", "No trigger answers at this address.").ConfigureAwait(false);
                return;
            }

            if (!String.Equals(ctx.Request.Method.ToString(), "POST", StringComparison.OrdinalIgnoreCase))
            {
                await RefuseAsync(ctx, 405, "BadRequest", "A delivery is a POST.").ConfigureAwait(false);
                return;
            }

            // Under the limit also when the sender left the length out (O-28).
            BoundedBody read = await BoundedBodyReader.ReadAsync(ctx.Request.ContentLength, ctx.Request.ChunkedTransfer, ctx.Request.Data ?? Stream.Null, () => ctx.Request.DataAsBytes, TriggerReceiver.MaxBodyBytes, ctx.Token).ConfigureAwait(false);
            byte[] body = read.Body;
            if (read.TooLarge)
            {
                await RefuseAsync(ctx, 413, "PayloadTooLarge", "A delivery holds at most " + TriggerReceiver.MaxBodyBytes + " bytes.").ConfigureAwait(false);
                return;
            }

            RemoteTunnelHttpRelayRequest request = new RemoteTunnelHttpRelayRequest
            {
                Method = "POST",
                Path = admiralPath,
                ContentType = ctx.Request.ContentType,
                BodyBase64 = body.Length == 0 ? null : Convert.ToBase64String(body)
            };
            foreach (string name in _Relayed)
            {
                string? value = ctx.Request.Headers.Get(name);
                if (!String.IsNullOrWhiteSpace(value)) request.Headers[name] = value;
            }

            _Counts.AddOrUpdate(instanceId, 1, (string key, long count) => count + 1);
            try
            {
                RemoteTunnelEnvelope answer = await _Registry.SendRequestAsync(instanceId, "armada.http.request", request, ctx.Token, callerAddress).ConfigureAwait(false);
                RemoteTunnelHttpRelayResponse? response = answer.Payload?.Deserialize<RemoteTunnelHttpRelayResponse>(RemoteTunnelProtocol.JsonOptions);
                if (response == null)
                {
                    await RefuseAsync(ctx, answer.StatusCode ?? 502, "Unavailable", answer.Message ?? "The Admiral gave no answer.").ConfigureAwait(false);
                    return;
                }

                ctx.Response.StatusCode = response.StatusCode;
                if (!String.IsNullOrWhiteSpace(response.ContentType)) ctx.Response.ContentType = response.ContentType;
                await ctx.Response.Send(String.IsNullOrEmpty(response.BodyBase64) ? Array.Empty<byte>() : Convert.FromBase64String(response.BodyBase64), ctx.Token).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                await RefuseAsync(ctx, 504, "Unavailable", "The Admiral did not answer in time. A delivery sent again starts nothing twice.").ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is IOException)
            {
                _Logging.Debug(_Header + "a delivery to " + instanceId + " failed: " + ex.Message);
                if (!ctx.Response.ResponseSent) await RefuseAsync(ctx, 503, "Unavailable", "The Admiral is not connected to this proxy now.").ConfigureAwait(false);
            }
        }

        private static async Task RefuseAsync(HttpContextBase ctx, int status, string code, string message)
        {
            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.Send(JsonSerializer.Serialize(new A2ARelayError { Code = code, Message = message })).ConfigureAwait(false);
        }
    }
}
