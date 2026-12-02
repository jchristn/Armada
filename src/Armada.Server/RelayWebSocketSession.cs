namespace Armada.Server
{
    using System;
    using System.Net.WebSockets;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// One proxied dashboard WebSocket relayed by <see cref="RemoteDashboardRelayService"/>: the local socket, its send
    /// lock and cancellation, and the receive loop. Exactly one shutdown path closes it (<see cref="TryBeginClose"/>).
    /// Thread safety: every member is safe to call from any thread.
    /// </summary>
    internal sealed class RelayWebSocketSession : IDisposable
    {
        #region Public-Members

        /// <summary>Proxy-side socket id.</summary>
        public string ProxySocketId { get; }

        /// <summary>The local socket.</summary>
        public ClientWebSocket Socket { get; }

        /// <summary>Serializes sends on the socket.</summary>
        public SemaphoreSlim SendLock { get; } = new SemaphoreSlim(1, 1);

        /// <summary>Cancels the session's loops.</summary>
        public CancellationTokenSource Cancellation { get; }

        /// <summary>The cancellation token of <see cref="Cancellation"/>.</summary>
        public CancellationToken Token => Cancellation.Token;

        /// <summary>The receive loop, once started.</summary>
        public Task? ReceiveTask { get; set; }

        #endregion

        #region Private-Members

        private int _Disposed = 0;
        private int _Closing = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="proxySocketId">Proxy-side socket id.</param>
        /// <param name="socket">The local socket.</param>
        public RelayWebSocketSession(string proxySocketId, ClientWebSocket socket)
        {
            ProxySocketId = proxySocketId;
            Socket = socket;
            Cancellation = new CancellationTokenSource();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Claim the close of this session; only the first caller gets true.
        /// </summary>
        /// <returns>True for the one caller that owns the close.</returns>
        public bool TryBeginClose() => Interlocked.Exchange(ref _Closing, 1) == 0;

        /// <summary>
        /// Cancel the session's loops; never throws.
        /// </summary>
        public void Cancel()
        {
            try
            {
                Cancellation.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
            catch (AggregateException)
            {
            }
        }

        /// <summary>
        /// Dispose the socket, lock and cancellation once.
        /// </summary>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _Disposed, 1) != 0)
            {
                return;
            }

            SendLock.Dispose();
            Cancellation.Dispose();
            Socket.Dispose();
        }

        #endregion
    }
}
