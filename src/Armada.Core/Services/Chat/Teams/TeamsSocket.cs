namespace Armada.Core.Services.Chat.Teams
{
    using System;
    using System.IO;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Net.WebSockets;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.AspNetCore.Http.Connections;
    using Microsoft.AspNetCore.SignalR.Client;

    /// <summary>
    /// One SignalR socket of Microsoft's socket mode, from its SocketReady to its end.
    /// </summary>
    internal sealed class TeamsSocket : IAsyncDisposable
    {
        private static readonly TimeSpan _ReadyWithin = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan _KeepAfterReplaced = TimeSpan.FromSeconds(5);
        private static readonly TimeSpan _FinishWithin = TimeSpan.FromSeconds(25);
        private readonly HubConnection _Hub;
        private readonly TaskCompletionSource<string> _Ready = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _Closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _InFlight = 0;

        private TeamsSocket(HubConnection hub, TimeSpan lifetime)
        {
            _Hub = hub;
            Lifetime = lifetime;
        }

        internal TimeSpan Lifetime { get; }

        internal string ConnectionId { get; private set; } = "";

        internal Task Closed => _Closed.Task;

        // Microsoft said that no other socket may be opened.
        internal bool EndedForGood { get; private set; } = false;

        internal static async Task<TeamsSocket> OpenAsync(ChatHttp http, TeamsTokenSource tokens, TeamsAddresses addresses, string address, string appId, IChatReceiver receiver, string? replaces, CancellationToken token)
        {
            TeamsSocketSession session = await ConnectAsync(http, tokens, addresses, address, replaces, token).ConfigureAwait(false);
            HttpMessageHandler handler = await http.HandlerAsync(token).ConfigureAwait(false);
            HubConnection hub = new HubConnectionBuilder().WithUrl(session.Url!, options =>
            {
                options.Transports = HttpTransportType.WebSockets;
                options.AccessTokenProvider = () => Task.FromResult(session.AccessToken);
                // Both the first request and the socket itself pass the outbound address policy.
                options.HttpMessageHandlerFactory = _ => handler;
                options.WebSocketFactory = async (context, cancel) =>
                {
                    ClientWebSocket socket = new ClientWebSocket();
                    try
                    {
                        string? bearer = context.Options.AccessTokenProvider == null ? null : await context.Options.AccessTokenProvider().ConfigureAwait(false);
                        if (bearer != null) socket.Options.SetRequestHeader("Authorization", "Bearer " + bearer);
                        await socket.ConnectAsync(context.Uri, new HttpMessageInvoker(await http.HandlerAsync(cancel).ConfigureAwait(false), true), cancel).ConfigureAwait(false);
                        return socket;
                    }
                    catch
                    {
                        socket.Dispose();
                        throw;
                    }
                };
            }).Build();
            hub.ServerTimeout = addresses.SocketSilence;
            TeamsSocket opened = new TeamsSocket(hub, TimeSpan.FromSeconds(Math.Max(10, session.ExpiresIn ?? 3600)));
            opened.Listen(appId, receiver, token);
            try
            {
                await hub.StartAsync(token).ConfigureAwait(false);
                opened.ConnectionId = await opened._Ready.Task.WaitAsync(_ReadyWithin, token).ConfigureAwait(false);
                await receiver.OnReadyAsync(token).ConfigureAwait(false);
                return opened;
            }
            catch (Exception ex)
            {
                await opened.DisposeAsync().ConfigureAwait(false);
                if (ex is TimeoutException) throw new ChatConnectorException("not_ready", "Microsoft Teams opened a socket and did not use it. Armada tries again.", false, null, ex);
                if (ex is HttpRequestException || ex is WebSocketException || ex is IOException || ex is InvalidOperationException || (ex is OperationCanceledException && !token.IsCancellationRequested)) throw http.Unreachable(ex);
                throw;
            }
        }

        // It was replaced: it stays a little, and until it answered what it has.
        internal async Task RetireAsync(CancellationToken token)
        {
            try
            {
                await Task.Delay(_KeepAfterReplaced, token).ConfigureAwait(false);
                long until = Environment.TickCount64 + (long)_FinishWithin.TotalMilliseconds;
                while (Volatile.Read(ref _InFlight) > 0 && Environment.TickCount64 < until) await Task.Delay(250, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }

            await DisposeAsync().ConfigureAwait(false);
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            return _Hub.DisposeAsync();
        }

        private void Listen(string appId, IChatReceiver receiver, CancellationToken token)
        {
            _Hub.Closed += _ =>
            {
                _Ready.TrySetException(new IOException("The socket closed before it was ready."));
                _ = _Ready.Task.Exception;
                _Closed.TrySetResult();
                return Task.CompletedTask;
            };
            _Hub.On<TeamsSocketNotice>("SocketReady", notice => { _Ready.TrySetResult(notice.ConnectionId ?? ""); });
            _Hub.On<TeamsSocketNotice>("SocketClosing", notice =>
            {
                if (notice.Code == "SocketModeDisabled" || (notice.Reconnect == false && notice.Code != "Replaced")) EndedForGood = true;
            });
            _Hub.On<TeamsSocketEnvelope, TeamsSocketReply>("Activity", envelope => ReplyAsync(envelope, appId, receiver, token));
        }

        private async Task<TeamsSocketReply> ReplyAsync(TeamsSocketEnvelope envelope, string appId, IChatReceiver receiver, CancellationToken token)
        {
            Interlocked.Increment(ref _InFlight);
            TeamsSocketReply reply = new TeamsSocketReply { ProtocolVersion = 1, EnvelopeId = envelope.EnvelopeId, Status = 200 };
            try
            {
                if (envelope.Type == "invoke") reply.Status = 501;
                else
                {
                    ChatIncoming? incoming = envelope.Payload == null ? null : TeamsActivityReader.Read(envelope.Payload, appId);
                    if (incoming != null) await receiver.OnEventAsync(incoming, token).ConfigureAwait(false);
                }
            }
            catch (Exception)
            {
                reply.Status = 500;
            }
            finally
            {
                Interlocked.Decrement(ref _InFlight);
            }

            return reply;
        }

        private static async Task<TeamsSocketSession> ConnectAsync(ChatHttp http, TeamsTokenSource tokens, TeamsAddresses addresses, string address, string? replaces, CancellationToken token)
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, address);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await tokens.GetAsync(false, token).ConfigureAwait(false));
            if (!String.IsNullOrEmpty(replaces)) request.Headers.TryAddWithoutValidation("x-ms-socket-replaces-connection-id", replaces);
            request.Content = new ByteArrayContent(Array.Empty<byte>());
            ChatHttpAnswer answer = await http.SendAsync(request, token).ConfigureAwait(false);
            if (answer.Status == 401) throw new ChatConnectorException("http_401", "Microsoft Teams does not accept the app's token for a socket. Check the app id and the client secret.", true);
            if (answer.Status == 403) throw new ChatConnectorException("http_403", "Socket mode is not turned on for this bot, or Microsoft does not offer it to this tenant yet. Turn it on in the Teams Developer Portal and wait a minute, or choose HTTPS here.", true);
            if (!answer.IsSuccess) throw new ChatConnectorException("http_" + answer.Status, "Microsoft Teams gave no socket. Armada tries again.", false, answer.RetryAfter);
            TeamsSocketSession? session = ChatHttp.Read<TeamsSocketSession>(answer.Body);
            if (session == null || String.IsNullOrEmpty(session.AccessToken) || !Uri.TryCreate(session.Url, UriKind.Absolute, out Uri? url) || (url.Scheme != "https" && !addresses.AllowsPlainHttp))
                throw new ChatConnectorException("bad_answer", "Microsoft Teams answered a socket that cannot be used. Armada tries again.", false);
            if (session.ProtocolVersion != 1) throw new ChatConnectorException("protocol_version", "Microsoft changed its preview of the socket. This version of Armada cannot use it: choose HTTPS.", true);
            return session;
        }
    }
}
