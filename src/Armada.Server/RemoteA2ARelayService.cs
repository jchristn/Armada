namespace Armada.Server
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Answers the A2A requests the proxy relays through the tunnel (AG-4.17): it replays each on the Admiral's own listener
    /// with the relay mark, so the caller is judged there like any other, and sends a stream back in pieces as they come.
    /// </summary>
    public sealed class RemoteA2ARelayService : IDisposable
    {
        /// <summary>
        /// Most requests answered at once. Further ones get 503.
        /// </summary>
        public const int MaxAtOnce = 64;

        private const string _Header = "[RemoteA2ARelay] ";
        private readonly LoggingModule _Logging;
        private readonly ArmadaSettings _Settings;
        private readonly Func<string, object?, CancellationToken, Task> _PublishEventAsync;
        private readonly RelayedTrafficGuard _RelayedTraffic;
        private readonly HttpClient _HttpClient;
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _Open = new ConcurrentDictionary<string, CancellationTokenSource>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="settings">Armada settings.</param>
        /// <param name="publishEventAsync">Sends an event back through the tunnel.</param>
        /// <param name="relayedTraffic">Marks what this service replays.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public RemoteA2ARelayService(LoggingModule logging, ArmadaSettings settings, Func<string, object?, CancellationToken, Task> publishEventAsync, RelayedTrafficGuard relayedTraffic)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _PublishEventAsync = publishEventAsync ?? throw new ArgumentNullException(nameof(publishEventAsync));
            _RelayedTraffic = relayedTraffic ?? throw new ArgumentNullException(nameof(relayedTraffic));
            HttpClientHandler handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false };
            if (_Settings.Rest.Ssl) handler.ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
            _HttpClient = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        }

        /// <summary>
        /// Requests being answered.
        /// </summary>
        public int OpenCount => _Open.Count;

        /// <summary>
        /// Handle one tunnel request of the A2A relay.
        /// </summary>
        /// <param name="envelope">The request.</param>
        /// <param name="token">Cancellation token of the tunnel connection.</param>
        /// <returns>The answer, or its headers when <see cref="RemoteTunnelHttpRelayResponse.Streamed"/> is set.</returns>
        /// <exception cref="ArgumentNullException">Thrown when envelope is null.</exception>
        public async Task<RemoteTunnelRequestResult> HandleAsync(RemoteTunnelEnvelope envelope, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(envelope);
            if (String.Equals(envelope.Method, RemoteTunnelProtocol.A2ACancelMethod, StringComparison.OrdinalIgnoreCase))
            {
                RemoteTunnelA2AStreamPart? left = envelope.Payload?.Deserialize<RemoteTunnelA2AStreamPart>(RemoteTunnelProtocol.JsonOptions);
                if (left != null && _Open.TryGetValue(left.StreamId, out CancellationTokenSource? open)) Cancel(open);
                return new RemoteTunnelRequestResult { StatusCode = 200 };
            }

            RemoteTunnelA2ARequest? request = envelope.Payload?.Deserialize<RemoteTunnelA2ARequest>(RemoteTunnelProtocol.JsonOptions);
            if (request == null || String.IsNullOrEmpty(request.StreamId)) return Refuse(400, "invalid_request", "An A2A relay request needs a payload with a streamId.");
            if (!A2ARelayPath.TryNormalize(request.Path, out string path)) return Refuse(400, "invalid_path", "An A2A relay path is a canonical path under /a2a/.");
            byte[] body;
            try
            {
                body = String.IsNullOrEmpty(request.BodyBase64) ? Array.Empty<byte>() : Convert.FromBase64String(request.BodyBase64);
            }
            catch (FormatException)
            {
                return Refuse(400, "invalid_request", "The body is not base64.");
            }

            if (body.Length > Constants.DefaultRemoteRelayMaxBodyBytes) return Refuse(413, "relay_body_too_large", "Relayed request bodies are limited to " + Constants.DefaultRemoteRelayMaxBodyBytes + " bytes.");
            if (_Open.Count >= MaxAtOnce) return Refuse(503, "relay_busy", "The Admiral is answering " + MaxAtOnce + " relayed A2A requests. Try again shortly.");

            CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(token);
            if (!_Open.TryAdd(request.StreamId, stop))
            {
                stop.Dispose();
                return Refuse(409, "already_open", "That streamId is in use.");
            }

            HttpResponseMessage? response = null;
            bool streaming = false;
            try
            {
                using HttpRequestMessage replay = Replay(request, path, body, envelope.RequesterIp);
                response = await _HttpClient.SendAsync(replay, HttpCompletionOption.ResponseHeadersRead, stop.Token).ConfigureAwait(false);
                RemoteTunnelHttpRelayResponse answer = Describe(response);
                streaming = String.Equals(response.Content.Headers.ContentType?.MediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase);
                if (streaming)
                {
                    answer.Streamed = true;
                    HttpResponseMessage source = response;
                    _ = Task.Run(() => PumpAsync(request.StreamId, source, stop), CancellationToken.None);
                }
                else
                {
                    byte[] whole = await response.Content.ReadAsByteArrayAsync(stop.Token).ConfigureAwait(false);
                    if (whole.Length > Constants.DefaultRemoteRelayMaxBodyBytes) return Refuse(413, "relay_body_too_large", "Relayed answers are limited to " + Constants.DefaultRemoteRelayMaxBodyBytes + " bytes. Read a list in pages.");
                    if (whole.Length > 0) answer.BodyBase64 = Convert.ToBase64String(whole);
                }

                return new RemoteTunnelRequestResult { StatusCode = answer.StatusCode, Payload = answer };
            }
            catch (OperationCanceledException)
            {
                return Refuse(499, "caller_left", "The caller left before the answer.");
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is IOException)
            {
                _Logging.Warn(_Header + "A2A relay of " + path + " failed: " + ex.Message);
                return Refuse(502, "relay_failed", "The Admiral could not answer.");
            }
            finally
            {
                if (!streaming)
                {
                    response?.Dispose();
                    Close(request.StreamId, stop);
                }
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            foreach (CancellationTokenSource open in _Open.Values) Cancel(open);
            _HttpClient.Dispose();
        }

        private HttpRequestMessage Replay(RemoteTunnelA2ARequest request, string path, byte[] body, string? requesterIp)
        {
            UriBuilder address = new UriBuilder
            {
                Scheme = _Settings.Rest.Ssl ? Uri.UriSchemeHttps : Uri.UriSchemeHttp,
                Host = LocalListener.ResolveHost(_Settings),
                Port = _Settings.AdmiralPort,
                Path = path,
                Query = request.QueryString ?? String.Empty
            };
            HttpRequestMessage replay = new HttpRequestMessage(new HttpMethod((request.Method ?? "GET").Trim().ToUpperInvariant()), address.Uri);
            if (body.Length > 0)
            {
                replay.Content = new ByteArrayContent(body);
                if (!String.IsNullOrWhiteSpace(request.ContentType)) replay.Content.Headers.TryAddWithoutValidation("Content-Type", request.ContentType);
            }

            foreach (KeyValuePair<string, string> header in request.Headers ?? new Dictionary<string, string>())
            {
                if (String.IsNullOrWhiteSpace(header.Key) || RemoteDashboardRelayService.BlockedRequestHeaders.Contains(header.Key)) continue;
                replay.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            replay.Headers.Remove("X-Forwarded-For");
            if (!String.IsNullOrWhiteSpace(requesterIp)) replay.Headers.TryAddWithoutValidation("X-Forwarded-For", requesterIp);
            _RelayedTraffic.Mark(replay);
            return replay;
        }

        private static RemoteTunnelHttpRelayResponse Describe(HttpResponseMessage response)
        {
            RemoteTunnelHttpRelayResponse answer = new RemoteTunnelHttpRelayResponse
            {
                StatusCode = (int)response.StatusCode,
                ReasonPhrase = response.ReasonPhrase,
                ContentType = response.Content.Headers.ContentType?.ToString()
            };
            foreach (KeyValuePair<string, IEnumerable<string>> header in response.Headers)
                if (!RemoteDashboardRelayService.BlockedResponseHeaders.Contains(header.Key)) answer.Headers[header.Key] = String.Join(", ", header.Value);
            return answer;
        }

        // Sends what arrives as it arrives. A send is never cancelled, which would close the tunnel's socket. Publishing waits for the socket, so a slow tunnel slows the read and not the memory.
        private async Task PumpAsync(string streamId, HttpResponseMessage response, CancellationTokenSource stop)
        {
            try
            {
                using Stream source = await response.Content.ReadAsStreamAsync(stop.Token).ConfigureAwait(false);
                byte[] buffer = new byte[16384];
                while (true)
                {
                    int read = await source.ReadAsync(buffer, stop.Token).ConfigureAwait(false);
                    if (read == 0) break;
                    await _PublishEventAsync(RemoteTunnelProtocol.A2AStreamMethod, new RemoteTunnelA2AStreamPart { StreamId = streamId, DataBase64 = Convert.ToBase64String(buffer, 0, read) }, CancellationToken.None).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "a relayed A2A stream broke off: " + ex.Message);
            }
            finally
            {
                try
                {
                    await _PublishEventAsync(RemoteTunnelProtocol.A2AStreamMethod, new RemoteTunnelA2AStreamPart { StreamId = streamId, End = true }, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Debug(_Header + "the end of a relayed A2A stream was not sent: " + ex.Message);
                }

                response.Dispose();
                Close(streamId, stop);
            }
        }

        private void Close(string streamId, CancellationTokenSource stop)
        {
            _Open.TryRemove(streamId, out CancellationTokenSource? _);
            stop.Dispose();
        }

        private static void Cancel(CancellationTokenSource open)
        {
            try
            {
                open.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // The answer ended in the same moment.
            }
        }

        private static RemoteTunnelRequestResult Refuse(int status, string code, string message)
        {
            return new RemoteTunnelRequestResult { StatusCode = status, ErrorCode = code, Message = message };
        }
    }
}
