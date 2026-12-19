namespace Armada.Proxy.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Collections.Specialized;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Models;
    using Armada.Proxy.Models;
    using Armada.Proxy.Settings;
    using SyslogLogging;
    using WatsonWebserver.Core;

    /// <summary>
    /// Relays A2A requests to the Admiral an address names (AG-4.17). Callers are other agents: they need no proxy session, and
    /// the Admiral judges their credential. The proxy limits them by address, and passes a streamed answer on as it arrives.
    /// </summary>
    public class A2ARelay
    {
        private const string _Header = "[A2ARelay] ";
        private static readonly byte[] _KeepAlive = Encoding.ASCII.GetBytes(": keep-alive\n\n");
        private static readonly HashSet<string> _Methods = new HashSet<string>(StringComparer.Ordinal) { "GET", "POST", "DELETE" };
        private static readonly HashSet<string> _NotRelayed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Connection", "Content-Length", "Content-Type", "Cookie", "Forwarded", "Host", "Keep-Alive", "Proxy-Authorization", "TE", "Trailer", "Transfer-Encoding", "Upgrade", "X-Forwarded-For"
        };

        private readonly InstanceRegistry _Registry;
        private readonly ProxySettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly A2ACallerLimiter _Limiter;
        private readonly ConcurrentDictionary<string, A2AStream> _Streams = new ConcurrentDictionary<string, A2AStream>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, long> _Relayed = new ConcurrentDictionary<string, long>(StringComparer.Ordinal);

        /// <summary>
        /// How long a stream may be silent before the proxy sends a comment line, so that nothing between it and the caller
        /// takes the connection for dead, and so that the proxy learns when the caller left.
        /// </summary>
        public TimeSpan KeepAliveInterval { get; set; } = TimeSpan.FromSeconds(15);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="registry">Connected instances.</param>
        /// <param name="settings">Proxy settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public A2ARelay(InstanceRegistry registry, ProxySettings settings, LoggingModule logging)
        {
            _Registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Limiter = new A2ACallerLimiter(settings);
        }

        /// <summary>
        /// A2A requests relayed to an instance since the proxy started.
        /// </summary>
        /// <param name="instanceId">Instance.</param>
        /// <returns>The count.</returns>
        public long CountOf(string instanceId)
        {
            return _Relayed.TryGetValue(instanceId, out long count) ? count : 0;
        }

        /// <summary>
        /// Streams being passed on.
        /// </summary>
        public int OpenStreams => _Streams.Count;

        /// <summary>
        /// Relay a request, if its path is one of an A2A agent.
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
            if (!A2ARelayPath.TryRead(path, out string instanceId, out string admiralPath)) return false;
            if (!_Limiter.TryEnter(callerAddress, out int retryAfter))
            {
                ctx.Response.Headers["Retry-After"] = retryAfter.ToString(CultureInfo.InvariantCulture);
                await RefuseAsync(ctx, 429, "SlowDown", "This address sent as many A2A requests as the proxy takes (" + _Settings.A2ARequestsPerMinute + " in a minute, " + _Settings.A2AOpenRequestsPerCaller + " at once). Try again in " + retryAfter + " seconds.").ConfigureAwait(false);
                return true;
            }

            try
            {
                await RelayAsync(ctx, instanceId, admiralPath, callerAddress).ConfigureAwait(false);
            }
            finally
            {
                _Limiter.Leave(callerAddress);
            }

            return true;
        }

        /// <summary>
        /// The published cards in the portal's shape, with the camel case names the rest of the portal's answers have.
        /// </summary>
        /// <param name="published">What the Admiral answered, or null.</param>
        /// <returns>The shape, or null.</returns>
        public static object? Describe(RemoteTunnelA2APublished? published)
        {
            if (published == null) return null;
            return new
            {
                enabled = published.Enabled,
                publicBaseUrl = published.PublicBaseUrl,
                addressMismatch = published.AddressMismatch,
                cards = published.Cards.Select(card => new { name = card.Name, path = card.Path }).ToList(),
                publicCount = published.PublicCount,
                tenantCount = published.TenantCount
            };
        }

        /// <summary>
        /// Take a piece of a streamed answer from a tunnel.
        /// </summary>
        /// <param name="instanceId">The instance whose tunnel it came through.</param>
        /// <param name="envelope">The event.</param>
        /// <returns>Whether the event was one of the relay.</returns>
        /// <exception cref="ArgumentNullException">Thrown when envelope is null.</exception>
        public bool TryTake(string instanceId, RemoteTunnelEnvelope envelope)
        {
            ArgumentNullException.ThrowIfNull(envelope);
            if (!String.Equals(envelope.Method, RemoteTunnelProtocol.A2AStreamMethod, StringComparison.OrdinalIgnoreCase)) return false;
            RemoteTunnelA2AStreamPart? part = envelope.Payload?.Deserialize<RemoteTunnelA2AStreamPart>(RemoteTunnelProtocol.JsonOptions);
            if (part == null || !_Streams.TryGetValue(part.StreamId, out A2AStream? stream) || !String.Equals(stream.InstanceId, instanceId, StringComparison.Ordinal)) return true;
            // The tunnel serves every caller, so it never waits for a slow one: that caller's stream breaks off instead.
            if (!String.IsNullOrEmpty(part.DataBase64) && !stream.Parts.Writer.TryWrite(Convert.FromBase64String(part.DataBase64)))
                stream.Parts.Writer.TryComplete(new IOException("The caller reads too slowly."));
            if (part.End) stream.Parts.Writer.TryComplete();
            return true;
        }

        /// <summary>
        /// End the streams of an instance whose tunnel closed.
        /// </summary>
        /// <param name="instanceId">Instance.</param>
        public void Drop(string instanceId)
        {
            foreach (A2AStream stream in _Streams.Values)
                if (String.Equals(stream.InstanceId, instanceId, StringComparison.Ordinal)) stream.Parts.Writer.TryComplete(new IOException("The Admiral left the proxy."));
        }

        /// <summary>
        /// Ask an instance which Agent Cards it publishes.
        /// </summary>
        /// <param name="instanceId">Instance.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The answer, or null when the instance does not relay A2A or did not answer.</returns>
        public async Task<RemoteTunnelA2APublished?> ReadPublishedAsync(string instanceId, CancellationToken token = default)
        {
            if (!Relays(instanceId)) return null;
            try
            {
                RemoteTunnelEnvelope answer = await _Registry.SendRequestAsync(instanceId, RemoteTunnelProtocol.A2APublishedMethod, null, token).ConfigureAwait(false);
                return answer.Payload?.Deserialize<RemoteTunnelA2APublished>(RemoteTunnelProtocol.JsonOptions);
            }
            catch (Exception ex) when (ex is TimeoutException || ex is InvalidOperationException || ex is IOException || ex is JsonException)
            {
                _Logging.Debug(_Header + "the published cards of " + instanceId + " could not be read: " + ex.Message);
                return null;
            }
        }

        private bool Relays(string instanceId)
        {
            RemoteInstanceSummary? summary = _Registry.GetRecord(instanceId)?.ToSummary(DateTime.UtcNow, _Settings.StaleAfterSeconds);
            return summary?.Capabilities != null && summary.Capabilities.Contains(RemoteTunnelProtocol.A2ARelayCapability, StringComparer.OrdinalIgnoreCase);
        }

        private async Task RelayAsync(HttpContextBase ctx, string instanceId, string admiralPath, string callerAddress)
        {
            string method = ctx.Request.Method.ToString().ToUpperInvariant();
            if (!_Settings.A2ARelay || !Relays(instanceId))
            {
                await RefuseAsync(ctx, 404, "NotFound", "No agent answers at this address.").ConfigureAwait(false);
                return;
            }

            if (!_Methods.Contains(method))
            {
                await RefuseAsync(ctx, 405, "BadRequest", "A2A uses GET, POST and DELETE.").ConfigureAwait(false);
                return;
            }

            if (ctx.Request.ContentLength > Constants.DefaultRemoteRelayMaxBodyBytes)
            {
                await SkipBodyAsync(ctx).ConfigureAwait(false);
                await TooLargeAsync(ctx).ConfigureAwait(false);
                return;
            }

            byte[] body = method == "GET" ? Array.Empty<byte>() : (ctx.Request.DataAsBytes ?? Array.Empty<byte>());
            if (body.Length > Constants.DefaultRemoteRelayMaxBodyBytes)
            {
                await TooLargeAsync(ctx).ConfigureAwait(false);
                return;
            }

            string raw = ctx.Request.Url.RawWithQuery ?? String.Empty;
            int query = raw.IndexOf('?', StringComparison.Ordinal);
            RemoteTunnelA2ARequest request = new RemoteTunnelA2ARequest
            {
                StreamId = Guid.NewGuid().ToString("N"),
                Method = method,
                Path = admiralPath,
                QueryString = query < 0 ? null : raw.Substring(query + 1),
                Headers = HeadersOf(ctx.Request.Headers),
                ContentType = ctx.Request.ContentType,
                BodyBase64 = body.Length == 0 ? null : Convert.ToBase64String(body)
            };

            A2AStream stream = new A2AStream(instanceId);
            _Streams[request.StreamId] = stream;
            _Relayed.AddOrUpdate(instanceId, 1, (string key, long count) => count + 1);
            bool ended = false;
            try
            {
                RemoteTunnelEnvelope answer = await _Registry.SendRequestAsync(instanceId, RemoteTunnelProtocol.A2ARequestMethod, request, ctx.Token, callerAddress, TimeSpan.FromSeconds(_Settings.A2ATimeoutSeconds)).ConfigureAwait(false);
                RemoteTunnelHttpRelayResponse? response = answer.Payload?.Deserialize<RemoteTunnelHttpRelayResponse>(RemoteTunnelProtocol.JsonOptions);
                if (response == null)
                {
                    ended = true;
                    await RefuseAsync(ctx, answer.StatusCode ?? 502, answer.StatusCode == 503 ? "SlowDown" : "Unavailable", answer.Message ?? "The Admiral gave no answer.").ConfigureAwait(false);
                    return;
                }

                ctx.Response.StatusCode = response.StatusCode;
                if (!String.IsNullOrWhiteSpace(response.ContentType)) ctx.Response.ContentType = response.ContentType;
                foreach (KeyValuePair<string, string> header in response.Headers)
                    if (!_NotRelayed.Contains(header.Key)) ctx.Response.Headers[header.Key] = header.Value;
                if (!response.Streamed)
                {
                    ended = true;
                    await ctx.Response.Send(String.IsNullOrEmpty(response.BodyBase64) ? Array.Empty<byte>() : Convert.FromBase64String(response.BodyBase64), ctx.Token).ConfigureAwait(false);
                    return;
                }

                ended = await PassOnAsync(ctx, stream).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                await RefuseAsync(ctx, 504, "Unavailable", "The answer took longer than " + _Settings.A2ATimeoutSeconds + " seconds. Use streaming, or returnImmediately and then read the task.").ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is IOException)
            {
                ended = true;
                _Logging.Debug(_Header + "A2A relay to " + instanceId + " failed: " + ex.Message);
                if (!ctx.Response.ResponseSent && !ctx.Response.ChunkedTransfer) await RefuseAsync(ctx, 503, "Unavailable", "The Admiral is not connected to this proxy now.").ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                _Streams.TryRemove(request.StreamId, out A2AStream? _);
                if (!ended) _ = LeaveAsync(instanceId, request.StreamId);
            }
        }

        // True when the answer came to its end, false when the caller left before it.
        private async Task<bool> PassOnAsync(HttpContextBase ctx, A2AStream stream)
        {
            ctx.Response.ChunkedTransfer = true;
            bool between = true;
            while (true)
            {
                Task<bool> ready = stream.Parts.Reader.WaitToReadAsync(ctx.Token).AsTask();
                while (await Task.WhenAny(ready, Task.Delay(KeepAliveInterval, ctx.Token)).ConfigureAwait(false) != ready)
                {
                    ctx.Token.ThrowIfCancellationRequested();
                    // A comment may stand only between two events.
                    if (between && !await ctx.Response.SendChunk(_KeepAlive, false, ctx.Token).ConfigureAwait(false)) return false;
                }

                if (!await ready.ConfigureAwait(false)) break;
                while (stream.Parts.Reader.TryRead(out byte[]? part))
                {
                    if (!await ctx.Response.SendChunk(part, false, ctx.Token).ConfigureAwait(false)) return false;
                    between = part.Length > 1 && part[part.Length - 1] == (byte)'\n' && (part[part.Length - 2] == (byte)'\n' || part[part.Length - 2] == (byte)'\r');
                }
            }

            await ctx.Response.SendChunk(Array.Empty<byte>(), true, ctx.Token).ConfigureAwait(false);
            return true;
        }

        private async Task LeaveAsync(string instanceId, string streamId)
        {
            try
            {
                await _Registry.SendRequestAsync(instanceId, RemoteTunnelProtocol.A2ACancelMethod, new RemoteTunnelA2AStreamPart { StreamId = streamId }, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "the Admiral was not told that a caller left: " + ex.Message);
            }
        }

        private static Dictionary<string, string> HeadersOf(NameValueCollection headers)
        {
            Dictionary<string, string> relayed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string? name in headers.AllKeys)
            {
                if (String.IsNullOrWhiteSpace(name) || _NotRelayed.Contains(name)) continue;
                string? value = headers.Get(name);
                if (!String.IsNullOrWhiteSpace(value)) relayed[name] = value;
            }

            ProxySessionCredentials.StripFromRelayHeaders(relayed);
            return relayed;
        }

        // Reads a body that is too large and throws it away, so the caller gets the answer and not a broken connection. Past a
        // few times the limit the connection may break.
        private static async Task SkipBodyAsync(HttpContextBase ctx)
        {
            byte[] buffer = new byte[65536];
            long left = Math.Min(ctx.Request.ContentLength, 4L * Constants.DefaultRemoteRelayMaxBodyBytes);
            try
            {
                while (left > 0)
                {
                    int read = await ctx.Request.Data.ReadAsync(buffer.AsMemory(0, (int)Math.Min(buffer.Length, left)), ctx.Token).ConfigureAwait(false);
                    if (read == 0) return;
                    left -= read;
                }
            }
            catch (IOException)
            {
                // The caller stopped sending.
            }
        }

        private static Task TooLargeAsync(HttpContextBase ctx)
        {
            return RefuseAsync(ctx, 413, "BadRequest", "The proxy relays requests of up to " + Constants.DefaultRemoteRelayMaxBodyBytes + " bytes.");
        }

        private static async Task RefuseAsync(HttpContextBase ctx, int status, string code, string message)
        {
            ctx.Response.StatusCode = status;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.Send(JsonSerializer.Serialize(new A2ARelayError { Code = code, Message = message })).ConfigureAwait(false);
        }
    }
}
