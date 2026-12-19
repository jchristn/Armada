namespace Armada.Client.Socket
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Models;
    using Armada.Core.Enums;

    /// <summary>
    /// The Armada WebSocket connection. The credential travels as a subprotocol and the contract version as a header (see
    /// <see cref="ArmadaSocketHandshake"/>); on open it sends <c>{ Route: "subscribe" }</c>; dropped connections reconnect
    /// after growing pauses (up to 2 s, doubling to 30 s, each drawn from its upper half so that clients do not return
    /// together), which start over once a connection stayed open for 30 s; every open after the first raises <see cref="Reconnected"/> and increments
    /// <see cref="ReconnectCount"/>. <see cref="CommandAsync{T}"/> runs a command and returns its typed result.
    /// Events are raised on a background thread; UI consumers must marshal (the TUI's EventPump posts to the loop).
    /// Thread-safe.
    /// </summary>
    public class ArmadaSocket : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Longest first reconnect delay in milliseconds (2000).
        /// </summary>
        public const int ReconnectBaseMs = 2000;

        /// <summary>
        /// Maximum reconnect delay in milliseconds (30000).
        /// </summary>
        public const int ReconnectMaxMs = 30000;

        /// <summary>
        /// How long a connection stays open, in milliseconds (30000), before the reconnect delays start over.
        /// </summary>
        public const int ReconnectStableMs = 30000;

        /// <summary>
        /// Raised for every parsed message.
        /// </summary>
        public event EventHandler<ArmadaSocketMessage>? MessageReceived;

        /// <summary>
        /// Raised when the connection opens (true) or drops (false).
        /// </summary>
        public event EventHandler<bool>? ConnectionChanged;

        /// <summary>
        /// Raised after a reconnect (every open after the first), so consumers can refetch what they missed.
        /// </summary>
        public event EventHandler? Reconnected;

        /// <summary>
        /// Raised when the Admiral is on another contract major, once until a connection opens. The message of the
        /// exception says which side to update. The socket keeps trying, because the Admiral may be updated meanwhile.
        /// </summary>
        public event EventHandler<ArmadaContractMismatchException>? ContractMismatch;

        /// <summary>
        /// True while a connection is open.
        /// </summary>
        public bool IsConnected
        {
            get { return Volatile.Read(ref _Connected) == 1; }
        }

        /// <summary>
        /// Number of successful reconnects since <see cref="Start"/>.
        /// </summary>
        public int ReconnectCount
        {
            get { return Volatile.Read(ref _ReconnectCount); }
        }

        /// <summary>
        /// Attempts since the last connection that stayed open for <see cref="ReconnectStableMs"/> (drives the backoff).
        /// </summary>
        public int FailedAttempts
        {
            get { return Volatile.Read(ref _Attempt); }
        }

        /// <summary>
        /// True between <see cref="Start"/> and <see cref="StopAsync"/>.
        /// </summary>
        public bool IsRunning
        {
            get { return _Loop != null && !_Loop.IsCompleted; }
        }

        #endregion

        #region Private-Members

        private const string _CommandResult = "command.result";
        private static readonly Random _SharedRandom = new Random();
        private static readonly object _RandomLock = new object();

        private readonly ArmadaSocketOptions _Options;
        private readonly object _Lock = new object();
        private readonly SemaphoreSlim _SendLock = new SemaphoreSlim(1, 1);
        private readonly List<ArmadaSocketSubscription> _Subscriptions = new List<ArmadaSocketSubscription>();
        private readonly ConcurrentDictionary<string, TaskCompletionSource<ArmadaSocketMessage>> _Pending = new ConcurrentDictionary<string, TaskCompletionSource<ArmadaSocketMessage>>(StringComparer.Ordinal);
        private volatile ArmadaContractMismatchException? _Mismatch = null;
        private CancellationTokenSource? _Cts = null;
        private Task? _Loop = null;
        private IArmadaSocketTransport? _Transport = null;
        private int _Connected = 0;
        private int _ReconnectCount = 0;
        private int _Attempt = 0;
        private int _DispatchThreadId = 0;
        private bool _Opened = false;
        private bool _Disposed = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="options">Options.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is null.</exception>
        public ArmadaSocket(ArmadaSocketOptions options)
        {
            _Options = options ?? throw new ArgumentNullException(nameof(options));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The reconnect delay for an attempt, the same as the dashboard's: <c>min(30000, 2000 * 2^attempt)</c> scaled by a
        /// factor in [0.5, 1).
        /// </summary>
        /// <param name="attempt">Zero-based attempt; clamped to 0..10.</param>
        /// <param name="random">Jitter source value in [0, 1).</param>
        /// <returns>Delay in milliseconds.</returns>
        public static int ReconnectDelayMs(int attempt, double random)
        {
            int safeAttempt = Math.Max(0, Math.Min(attempt, 10));
            double raw = Math.Min(ReconnectMaxMs, ReconnectBaseMs * Math.Pow(2, safeAttempt));
            return (int)Math.Round(raw * (0.5 + Math.Clamp(random, 0.0, 1.0) * 0.5));
        }

        /// <summary>
        /// Build the socket URL for a REST base URL: http becomes ws and https becomes wss. A path prefix is kept.
        /// </summary>
        /// <param name="baseUrl">Admiral REST base URL.</param>
        /// <returns>The socket URI.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="baseUrl"/> is not an absolute http(s) URL.</exception>
        public static Uri BuildSocketUri(string baseUrl)
        {
            if (!Uri.TryCreate((baseUrl ?? "").TrimEnd('/'), UriKind.Absolute, out Uri? parsed))
                throw new ArgumentException("Base URL must be absolute: " + baseUrl, nameof(baseUrl));
            string scheme = parsed.Scheme == Uri.UriSchemeHttps ? "wss" : "ws";
            return new Uri(scheme + "://" + parsed.Authority + parsed.AbsolutePath.TrimEnd('/') + "/ws");
        }

        /// <summary>
        /// Subscribe to one event type with a typed handler. The handler runs on the socket's background thread.
        /// </summary>
        /// <typeparam name="T">Payload type (see <see cref="ArmadaEventTypes.PayloadTypes"/>).</typeparam>
        /// <param name="eventType">Event type, or <c>*</c> for every event.</param>
        /// <param name="handler">Handler receiving the typed payload (null when it does not match) and the message.</param>
        /// <returns>A token that unsubscribes when disposed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public IDisposable On<T>(string eventType, Action<T?, ArmadaSocketMessage> handler) where T : class
        {
            if (eventType == null) throw new ArgumentNullException(nameof(eventType));
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            ArmadaSocketSubscription subscription = new ArmadaSocketSubscription(eventType, msg => handler(msg.GetData<T>(), msg), Unsubscribe);
            lock (_Lock) _Subscriptions.Add(subscription);
            return subscription;
        }

        /// <summary>
        /// Start connecting (no-op when already running).
        /// </summary>
        /// <exception cref="ObjectDisposedException">Thrown after disposal.</exception>
        public void Start()
        {
            if (_Disposed) throw new ObjectDisposedException(nameof(ArmadaSocket));
            lock (_Lock)
            {
                if (_Loop != null && !_Loop.IsCompleted) return;
                _Cts = new CancellationTokenSource();
                _Opened = false;
                Volatile.Write(ref _Attempt, 0);
                Volatile.Write(ref _ReconnectCount, 0);
                CancellationToken token = _Cts.Token;
                _Loop = Task.Run(() => RunAsync(token));
            }
        }

        /// <summary>
        /// Close the connection and stop reconnecting. A handler may call it: no event follows the one it handles.
        /// </summary>
        /// <returns>A task that completes when the loop has exited, or, called by a handler, once the connection is closed.</returns>
        public async Task StopAsync()
        {
            // The loop waits for its handlers, so a handler that waited for the loop would never return.
            bool calledByHandler = Volatile.Read(ref _DispatchThreadId) == Environment.CurrentManagedThreadId;
            Task? loop;
            CancellationTokenSource? cts;
            lock (_Lock)
            {
                loop = _Loop;
                cts = _Cts;
                _Loop = null;
                _Cts = null;
            }

            if (cts == null) return;
            try { cts.Cancel(); } catch (ObjectDisposedException) { }
            IArmadaSocketTransport? transport = _Transport;
            if (transport != null)
            {
                try
                {
                    using (CancellationTokenSource closeCts = new CancellationTokenSource(2000))
                    {
                        await transport.CloseAsync(closeCts.Token).ConfigureAwait(false);
                    }
                }
                catch (Exception)
                {
                    // Best effort.
                }
            }

            if (loop != null && !calledByHandler)
            {
                try { await loop.ConfigureAwait(false); }
                catch (OperationCanceledException) { }
            }

            cts.Dispose();
            SetConnected(false);
        }

        /// <summary>
        /// Send a JSON command when connected; dropped silently otherwise.
        /// </summary>
        /// <param name="payload">Payload serialized with the client's JSON options.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when sent.</returns>
        public async Task<bool> SendAsync(object payload, CancellationToken token = default)
        {
            IArmadaSocketTransport? transport = _Transport;
            if (transport == null || !IsConnected) return false;
            await _SendLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                await transport.SendTextAsync(ArmadaJson.Serialize(payload), token).ConfigureAwait(false);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                _SendLock.Release();
            }
        }

        /// <summary>
        /// Run a command and wait for its result. The commands and their arguments are in docs/WEBSOCKET_API.md; each maps
        /// to a REST route, which the Admiral calls with the socket's credential.
        /// </summary>
        /// <typeparam name="T">Type of the result's data; <see cref="ArmadaRawJson"/> gives the JSON as it came.</typeparam>
        /// <param name="action">Command name.</param>
        /// <param name="arguments">Arguments, or null.</param>
        /// <param name="token">Cancellation token. The command may still run after it is cancelled.</param>
        /// <returns>The data, or null when the route answered with none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="action"/> is null or empty.</exception>
        /// <exception cref="ArmadaContractMismatchException">Thrown when the Admiral is on another contract major.</exception>
        /// <exception cref="ArmadaApiException">Thrown when the command is refused or fails, when the socket is not
        /// connected or closes first, and when the command times out.</exception>
        public async Task<T?> CommandAsync<T>(string action, ArmadaSocketCommand? arguments = null, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(action)) throw new ArgumentNullException(nameof(action));
            ArmadaContractMismatchException? mismatch = _Mismatch;
            if (mismatch != null) throw new ArmadaContractMismatchException(mismatch.Notice, null, "WS", action);

            string requestId = "cmd_" + Guid.NewGuid().ToString("N").Substring(0, 20);
            TaskCompletionSource<ArmadaSocketMessage> waiting = new TaskCompletionSource<ArmadaSocketMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
            _Pending[requestId] = waiting;
            try
            {
                if (!await SendAsync(new ArmadaSocketCommandFrame(action, requestId, arguments), token).ConfigureAwait(false))
                    throw new ArmadaApiException("The socket is not connected.", 0, "unreachable", null, requestId, "WS", action, null, null);

                ArmadaSocketMessage reply;
                try
                {
                    reply = await waiting.Task.WaitAsync(TimeSpan.FromMilliseconds(_Options.CommandTimeoutMs), token).ConfigureAwait(false);
                }
                catch (TimeoutException timeout)
                {
                    throw new ArmadaApiException("The command timed out. It may still run.", 0, ArmadaApiException.TimeoutCode, null, requestId, "WS", action, null, null, timeout);
                }

                if (reply.Type == ArmadaEventTypes.CommandError) throw CommandFailure(action, reply);
                if (typeof(T) == typeof(ArmadaRawJson)) return (T)(object)new ArmadaRawJson(reply.Data?.ToJsonString() ?? String.Empty);
                if (reply.Data == null) return default;
                try
                {
                    return reply.Data.Deserialize<T>(ArmadaJson.Options);
                }
                catch (JsonException unreadable)
                {
                    throw new ArmadaApiException("The command's result could not be read as " + typeof(T).Name + ": " + unreadable.Message, reply.StatusCode ?? 200, "invalid_response", null, requestId, "WS", action, reply.RawJson, null, unreadable);
                }
            }
            finally
            {
                _Pending.TryRemove(requestId, out _);
            }
        }

        /// <summary>
        /// Stop and release resources.
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        #endregion

        #region Protected-Methods

        /// <summary>
        /// Dispose pattern.
        /// </summary>
        /// <param name="disposing">True when called from <see cref="Dispose()"/>.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (_Disposed) return;
            if (disposing)
            {
                try { StopAsync().GetAwaiter().GetResult(); } catch (Exception) { }
                _SendLock.Dispose();
            }

            _Disposed = true;
        }

        #endregion

        #region Private-Methods

        private async Task RunAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                IArmadaSocketTransport transport = _Options.TransportFactory != null
                    ? _Options.TransportFactory()
                    : new ClientWebSocketTransport();
                _Transport = transport;
                bool opened = false;
                long openedAt = 0;
                try
                {
                    string? sessionToken = _Options.TokenProvider != null ? _Options.TokenProvider() : null;
                    ArmadaSocketHandshake handshake = new ArmadaSocketHandshake(_Options.BaseUrl, sessionToken);
                    using (CancellationTokenSource connectCts = CancellationTokenSource.CreateLinkedTokenSource(token))
                    {
                        connectCts.CancelAfter(_Options.ConnectTimeoutMs);
                        await CheckContractAsync(connectCts.Token).ConfigureAwait(false);
                        await transport.ConnectAsync(handshake, connectCts.Token).ConfigureAwait(false);
                    }

                    opened = true;
                    openedAt = Stopwatch.GetTimestamp();
                    bool isReconnect = _Opened;
                    _Opened = true;
                    _Mismatch = null;
                    SetConnected(true);

                    object subscribe = _Options.AllTenants
                        ? (object)new SubscribeAllMessage()
                        : new SubscribeMessage();
                    await SendFrameAsync(transport, ArmadaJson.Serialize(subscribe), token).ConfigureAwait(false);

                    if (isReconnect)
                    {
                        Interlocked.Increment(ref _ReconnectCount);
                        RaiseReconnected();
                    }

                    while (!token.IsCancellationRequested)
                    {
                        string? text = await transport.ReceiveTextAsync(token).ConfigureAwait(false);
                        if (text == null) break;
                        ArmadaSocketMessage? message = ArmadaSocketMessage.Parse(text);
                        if (message == null) continue;
                        Volatile.Write(ref _DispatchThreadId, Environment.CurrentManagedThreadId);
                        try { Dispatch(message); }
                        finally { Volatile.Write(ref _DispatchThreadId, 0); }
                    }
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    break;
                }
                catch (ArmadaContractMismatchException mismatch)
                {
                    ReportMismatch(mismatch);
                }
                catch (Exception)
                {
                    // Connection failed or dropped; fall through to the reconnect delay.
                }
                finally
                {
                    _Transport = null;
                    try { transport.Dispose(); } catch (Exception) { }
                    if (opened) SetConnected(false);
                    FailPending();
                }

                if (token.IsCancellationRequested) break;

                // A connection that is closed soon after it opened does not bring the client back faster.
                if (opened && Stopwatch.GetElapsedTime(openedAt).TotalMilliseconds >= ReconnectStableMs) Volatile.Write(ref _Attempt, 0);
                int attempt = Interlocked.Increment(ref _Attempt) - 1;
                int delay = ReconnectDelayMs(attempt, NextRandom());
                try
                {
                    if (_Options.Delay != null) await _Options.Delay(delay, token).ConfigureAwait(false);
                    else await Task.Delay(delay, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private async Task CheckContractAsync(CancellationToken token)
        {
            if (_Options.ContractCheck != null)
            {
                await _Options.ContractCheck(token).ConfigureAwait(false);
                return;
            }

            if (_Options.TransportFactory != null) return;
            using (ArmadaClient client = new ArmadaClient(_Options.BaseUrl))
            {
                await client.EnsureContractAsync(token).ConfigureAwait(false);
            }
        }

        private void ReportMismatch(ArmadaContractMismatchException mismatch)
        {
            bool known = _Mismatch != null;
            _Mismatch = mismatch;
            EventHandler<ArmadaContractMismatchException>? handler = ContractMismatch;
            if (known || handler == null) return;
            try { handler(this, mismatch); }
            catch (Exception) { }
        }

        private async Task SendFrameAsync(IArmadaSocketTransport transport, string text, CancellationToken token)
        {
            await _SendLock.WaitAsync(token).ConfigureAwait(false);
            try
            {
                await transport.SendTextAsync(text, token).ConfigureAwait(false);
            }
            finally
            {
                _SendLock.Release();
            }
        }

        private void FailPending()
        {
            foreach (string requestId in _Pending.Keys)
            {
                if (_Pending.TryRemove(requestId, out TaskCompletionSource<ArmadaSocketMessage>? waiting))
                    waiting.TrySetException(new ArmadaApiException("The socket closed before the command was answered. It may have run.", 0, "unreachable", null, requestId, "WS", "/ws", null, null));
            }
        }

        private static ArmadaApiException CommandFailure(string action, ArmadaSocketMessage reply)
        {
            CommandErrorMessage? error = CommandErrorMessage.From(reply);
            int status = reply.StatusCode ?? StatusFor(error?.ErrorCode);
            return new ArmadaApiException(error?.Error ?? "The command failed.", status, error?.Data?.Code, error?.Code, reply.RequestId, "WS", action, reply.RawJson, error?.Data);
        }

        private static int StatusFor(WebSocketCommandErrorCodeEnum? code)
        {
            // Errors of the command channel itself carry no status; give them the one REST would.
            switch (code)
            {
                case WebSocketCommandErrorCodeEnum.InvalidArgument: return 400;
                case WebSocketCommandErrorCodeEnum.Forbidden: return 403;
                case WebSocketCommandErrorCodeEnum.UnknownAction: return 404;
                case WebSocketCommandErrorCodeEnum.NotFound: return 404;
                case WebSocketCommandErrorCodeEnum.Conflict: return 409;
                case WebSocketCommandErrorCodeEnum.Removed: return 410;
                case WebSocketCommandErrorCodeEnum.Unavailable: return 503;
                default: return 500;
            }
        }

        private void Dispatch(ArmadaSocketMessage message)
        {
            if (message.RequestId != null
                && (message.Type == _CommandResult || message.Type == ArmadaEventTypes.CommandError)
                && _Pending.TryRemove(message.RequestId, out TaskCompletionSource<ArmadaSocketMessage>? waiting))
                waiting.TrySetResult(message);

            EventHandler<ArmadaSocketMessage>? handler = MessageReceived;
            if (handler != null)
            {
                try { handler(this, message); }
                catch (Exception) { }
            }

            List<ArmadaSocketSubscription> snapshot;
            lock (_Lock) snapshot = new List<ArmadaSocketSubscription>(_Subscriptions);
            foreach (ArmadaSocketSubscription subscription in snapshot)
            {
                if (_Cts == null) return;
                if (subscription.EventType != "*" && !String.Equals(subscription.EventType, message.Type, StringComparison.Ordinal)) continue;
                try { subscription.Handler(message); }
                catch (Exception) { }
            }
        }

        private void SetConnected(bool connected)
        {
            int next = connected ? 1 : 0;
            int previous = Interlocked.Exchange(ref _Connected, next);
            if (previous == next) return;
            EventHandler<bool>? handler = ConnectionChanged;
            if (handler == null) return;
            try { handler(this, connected); }
            catch (Exception) { }
        }

        private void RaiseReconnected()
        {
            EventHandler? handler = Reconnected;
            if (handler == null) return;
            try { handler(this, EventArgs.Empty); }
            catch (Exception) { }
        }

        private double NextRandom()
        {
            if (_Options.Random != null) return _Options.Random();
            lock (_RandomLock) return _SharedRandom.NextDouble();
        }

        private void Unsubscribe(ArmadaSocketSubscription subscription)
        {
            lock (_Lock) _Subscriptions.Remove(subscription);
        }

        #endregion
    }
}
