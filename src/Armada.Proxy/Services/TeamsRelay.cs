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
    using Armada.Core.Services.Chat.Teams;
    using Armada.Proxy.Models;
    using Armada.Proxy.Settings;
    using SyslogLogging;
    using WatsonWebserver.Core;

    /// <summary>
    /// Relays the calls of Microsoft Teams to a connected Admiral (AG-16.18), which is how Teams reaches an Admiral at home. The
    /// proxy checks first that Microsoft signed the call for that bot and tenant, and anything else never reaches the Admiral,
    /// which then checks it once more. The proxy holds no credential of a chat and writes nothing of a call down.
    /// </summary>
    public class TeamsRelay
    {
        private const string _Header = "[TeamsRelay] ";
        private readonly InstanceRegistry _Registry;
        private readonly ProxySettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly A2ACallerLimiter _Limiter;
        private readonly ConcurrentDictionary<string, long> _Relayed = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, long> _Refused = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="registry">Connected instances.</param>
        /// <param name="settings">Proxy settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public TeamsRelay(InstanceRegistry registry, ProxySettings settings, LoggingModule logging)
        {
            _Registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Limiter = new A2ACallerLimiter(() => _Settings.TeamsCallsPerMinute, () => Math.Max(64, _Settings.A2AOpenRequestsPerCaller));
            Bots = new TeamsBotCache(registry, TimeSpan.FromSeconds(30));
        }

        // Only a test replaces these two: Microsoft's addresses, and how long to wait before asking an Admiral again.
        internal TeamsCallCheck Check { get; set; } = new TeamsCallCheck();

        internal TeamsBotCache Bots { get; set; }

        /// <summary>
        /// Calls relayed to an instance since the proxy started.
        /// </summary>
        /// <param name="instanceId">Instance.</param>
        /// <returns>The count.</returns>
        public long CountOf(string instanceId)
        {
            return _Relayed.TryGetValue(instanceId, out long count) ? count : 0;
        }

        /// <summary>
        /// Calls for an instance that were refused here since the proxy started.
        /// </summary>
        /// <param name="instanceId">Instance.</param>
        /// <returns>The count.</returns>
        public long RefusedOf(string instanceId)
        {
            return _Refused.TryGetValue(instanceId, out long count) ? count : 0;
        }

        /// <summary>
        /// Relay a request, if its path is the messaging endpoint of a Teams connection:
        /// /instances/{instanceId}/api/v1/chat/connections/{id}/teams.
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
            if (!path.Success || parts.Count != 8 || parts[0] != "instances" || parts[2] != "api" || parts[3] != "v1" || parts[4] != "chat" || parts[5] != "connections" || parts[7] != "teams") return false;
            if (!_Limiter.TryEnter(callerAddress, out int retryAfter))
            {
                ctx.Response.Headers["Retry-After"] = retryAfter.ToString(CultureInfo.InvariantCulture);
                await AnswerAsync(ctx, 429, "SlowDown", "This address sent as many calls as the proxy takes (" + _Settings.TeamsCallsPerMinute + " in a minute). Try again in " + retryAfter + " seconds.").ConfigureAwait(false);
                return true;
            }

            try
            {
                await RelayAsync(ctx, parts[1], parts[6], callerAddress).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                await AnswerAsync(ctx, 504, "Unavailable", "The Admiral did not answer in time. A call sent again is handled once.").ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is IOException)
            {
                _Logging.Debug(_Header + "a call to " + parts[1] + " failed: " + ex.GetType().Name);
                if (!ctx.Response.ResponseSent) await AnswerAsync(ctx, 503, "Unavailable", "The Admiral is not connected to this proxy now.").ConfigureAwait(false);
            }
            finally
            {
                _Limiter.Leave(callerAddress);
            }

            return true;
        }

        private async Task RelayAsync(HttpContextBase ctx, string instanceId, string connectionId, string callerAddress)
        {
            if (!_Settings.TeamsRelay || _Registry.GetRecord(instanceId) == null)
            {
                await AnswerAsync(ctx, 404, "NotFound", "No Teams connection answers at this address.").ConfigureAwait(false);
                return;
            }

            if (!String.Equals(ctx.Request.Method.ToString(), "POST", StringComparison.OrdinalIgnoreCase))
            {
                await RefuseAsync(ctx, instanceId, 405, "BadRequest", "A call is a POST.").ConfigureAwait(false);
                return;
            }

            // Under the limit also when the sender left the length out (O-28).
            BoundedBody read = await BoundedBodyReader.ReadAsync(ctx.Request.ContentLength, ctx.Request.ChunkedTransfer, ctx.Request.Data ?? Stream.Null, () => ctx.Request.DataAsBytes, TeamsCallCheck.MaxBodyBytes, ctx.Token).ConfigureAwait(false);
            byte[] body = read.Body;
            if (read.TooLarge)
            {
                await RefuseAsync(ctx, instanceId, 413, "PayloadTooLarge", "A call holds at most " + TeamsCallCheck.MaxBodyBytes + " bytes.").ConfigureAwait(false);
                return;
            }

            // A call without a token is nobody's, and costs no question to the Admiral.
            string? authorization = ctx.Request.Headers.Get("Authorization");
            TeamsBot? bot = String.IsNullOrEmpty(authorization) ? null : await Bots.FindAsync(instanceId, connectionId, null, ctx.Token).ConfigureAwait(false);
            if (bot == null && !String.IsNullOrEmpty(authorization))
            {
                await RefuseAsync(ctx, instanceId, 404, "NotFound", "No Teams connection answers at this address.").ConfigureAwait(false);
                return;
            }

            int status = bot == null ? 401 : await Check.CheckAsync(bot, authorization, body, ctx.Token).ConfigureAwait(false);
            if (bot != null && (status == 401 || status == 403))
            {
                // The connection may have got another bot since the Admiral was asked.
                TeamsBot? newer = await Bots.FindAsync(instanceId, connectionId, bot, ctx.Token).ConfigureAwait(false);
                if (newer != null && (newer.AppId != bot.AppId || newer.WorkspaceId != bot.WorkspaceId)) status = await Check.CheckAsync(newer, authorization, body, ctx.Token).ConfigureAwait(false);
            }

            if (status != 200)
            {
                await RefuseAsync(ctx, instanceId, status, status == 503 ? "Unavailable" : status == 401 ? "Unauthorized" : "Forbidden", status == 503 ? "The call could not be checked now. Try again."
                    : status == 401 ? "The call is not signed by Microsoft for this bot." : "The call is for another tenant, bot or channel.").ConfigureAwait(false);
                return;
            }

            RemoteTunnelHttpRelayRequest request = new RemoteTunnelHttpRelayRequest
            {
                Method = "POST", Path = "/api/v1/chat/connections/" + Uri.EscapeDataString(connectionId) + "/teams", ContentType = ctx.Request.ContentType, BodyBase64 = Convert.ToBase64String(body)
            };
            request.Headers["Authorization"] = authorization!;
            Count(_Relayed, instanceId);
            RemoteTunnelEnvelope answer = await _Registry.SendRequestAsync(instanceId, "armada.http.request", request, ctx.Token, callerAddress).ConfigureAwait(false);
            RemoteTunnelHttpRelayResponse? response = answer.Payload?.Deserialize<RemoteTunnelHttpRelayResponse>(RemoteTunnelProtocol.JsonOptions);
            if (response == null)
            {
                await AnswerAsync(ctx, answer.StatusCode ?? 502, "Unavailable", answer.Message ?? "The Admiral gave no answer.").ConfigureAwait(false);
                return;
            }

            ctx.Response.StatusCode = response.StatusCode;
            if (!String.IsNullOrWhiteSpace(response.ContentType)) ctx.Response.ContentType = response.ContentType;
            await ctx.Response.Send(String.IsNullOrEmpty(response.BodyBase64) ? Array.Empty<byte>() : Convert.FromBase64String(response.BodyBase64), ctx.Token).ConfigureAwait(false);
        }

        private static void Count(ConcurrentDictionary<string, long> counts, string instanceId)
        {
            counts.AddOrUpdate(instanceId, 1, (string key, long count) => count + 1);
        }

        private Task RefuseAsync(HttpContextBase ctx, string instanceId, int status, string code, string message)
        {
            Count(_Refused, instanceId);
            return AnswerAsync(ctx, status, code, message);
        }

        private static async Task AnswerAsync(HttpContextBase ctx, int status, string code, string message)
        {
            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.Send(JsonSerializer.Serialize(new A2ARelayError { Code = code, Message = message })).ConfigureAwait(false);
        }
    }
}
