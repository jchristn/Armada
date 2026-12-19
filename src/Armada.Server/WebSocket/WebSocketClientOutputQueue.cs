namespace Armada.Server.WebSocket
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Ordered outbound frames for one WebSocket client. Callers enqueue without waiting for the network send, and one
    /// loop sends in order. A newer state of a record takes the place of the one that still waits, at the end, so the
    /// events of a record arrive in the order they happened. A burst waits; a client is stopped when a frame waited
    /// longer than the limit, when more waits than the queue holds, or when a send fails. That stops this client only.
    /// Thread-safe.
    /// </summary>
    public sealed class WebSocketClientOutputQueue : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// How many frames may wait for one client.
        /// </summary>
        public const int DefaultCapacity = 8192;

        /// <summary>
        /// How many characters may wait for one client (16 million). One larger frame is accepted when nothing waits.
        /// </summary>
        public const long MaximumWaitingCharacters = 16L * 1024 * 1024;

        /// <summary>
        /// How long a client may stay behind before it is stopped.
        /// </summary>
        public static readonly TimeSpan DefaultMaximumWait = TimeSpan.FromSeconds(30);

        /// <summary>
        /// Frames waiting to be sent.
        /// </summary>
        public int Waiting
        {
            get { lock (_Lock) return _Waiting.Count; }
        }

        #endregion

        #region Private-Members

        private readonly object _Lock = new object();
        private readonly LinkedList<WebSocketOutboundFrame> _Waiting = new LinkedList<WebSocketOutboundFrame>();
        private readonly Dictionary<string, LinkedListNode<WebSocketOutboundFrame>> _ByRecord = new Dictionary<string, LinkedListNode<WebSocketOutboundFrame>>(StringComparer.Ordinal);
        private readonly SemaphoreSlim _Ready = new SemaphoreSlim(0);
        private readonly Func<string, Task> _Send;
        private readonly Action<Exception?> _Stopped;
        private readonly int _Capacity;
        private readonly TimeSpan _MaximumWait;
        private readonly TimeProvider _Time;
        private long _Characters = 0;
        private long? _SendingSince = null;
        private bool _Accepting = true;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Create the output queue of one connection.
        /// </summary>
        /// <param name="send">Sends one frame. The queue awaits it so frames stay in order.</param>
        /// <param name="stopped">Called once when the client stayed behind or a send fails. Must not wait for an in-flight send.</param>
        /// <param name="capacity">Maximum number of frames waiting to send. At least one.</param>
        /// <param name="maximumWait">How long a frame may wait, or null for <see cref="DefaultMaximumWait"/>.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">Thrown when a callback is null.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when capacity is below one.</exception>
        public WebSocketClientOutputQueue(Func<string, Task> send, Action<Exception?> stopped, int capacity = DefaultCapacity, TimeSpan? maximumWait = null, TimeProvider? time = null)
        {
            _Send = send ?? throw new ArgumentNullException(nameof(send));
            _Stopped = stopped ?? throw new ArgumentNullException(nameof(stopped));
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            _Capacity = capacity;
            _MaximumWait = maximumWait ?? DefaultMaximumWait;
            _Time = time ?? TimeProvider.System;
            _ = SendLoopAsync();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Queue one frame. Returns without waiting for the network send.
        /// </summary>
        /// <param name="frame">Serialized frame.</param>
        /// <param name="recordKey">The record that the frame tells the whole state of (<see cref="WebSocketEventRecords"/>):
        /// a waiting frame with the same key is not sent. Null for a frame that must arrive.</param>
        /// <returns>True when the frame was accepted. False when the queue is stopped, or stops now because the client
        /// stayed behind.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the frame is null.</exception>
        public bool TryEnqueue(string frame, string? recordKey = null)
        {
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            lock (_Lock)
            {
                if (!_Accepting) return false;
                if (!StayedBehind())
                {
                    bool replaces = recordKey != null && _ByRecord.TryGetValue(recordKey, out LinkedListNode<WebSocketOutboundFrame>? older) && Remove(older);
                    if (_Waiting.Count == 0 || (_Waiting.Count < _Capacity && _Characters + frame.Length <= MaximumWaitingCharacters))
                    {
                        LinkedListNode<WebSocketOutboundFrame> node = _Waiting.AddLast(new WebSocketOutboundFrame(frame, recordKey, _Time.GetTimestamp()));
                        _Characters += frame.Length;
                        if (recordKey != null) _ByRecord[recordKey] = node;
                        if (!replaces) _Ready.Release();
                        return true;
                    }
                }
            }

            Stop(null);
            return false;
        }

        /// <summary>
        /// Stop accepting frames. Does not wait for the current send.
        /// </summary>
        public void Dispose()
        {
            EndAccepting();
        }

        #endregion

        #region Private-Methods

        private bool StayedBehind()
        {
            // The oldest frame that waits, and the send that keeps it waiting: newer states of one record alone would
            // otherwise look young for ever.
            if (_Waiting.First != null && _Time.GetElapsedTime(_Waiting.First.Value.WaitingSince) > _MaximumWait) return true;
            return _SendingSince != null && _Time.GetElapsedTime(_SendingSince.Value) > _MaximumWait;
        }

        private bool Remove(LinkedListNode<WebSocketOutboundFrame> node)
        {
            _Waiting.Remove(node);
            _Characters -= node.Value.Text.Length;
            if (node.Value.RecordKey != null) _ByRecord.Remove(node.Value.RecordKey);
            return true;
        }

        private async Task SendLoopAsync()
        {
            try
            {
                while (true)
                {
                    await _Ready.WaitAsync().ConfigureAwait(false);
                    string frame;
                    lock (_Lock)
                    {
                        LinkedListNode<WebSocketOutboundFrame>? next = _Waiting.First;
                        if (next == null) return;
                        Remove(next);
                        frame = next.Value.Text;
                        _SendingSince = _Time.GetTimestamp();
                    }

                    await _Send(frame).ConfigureAwait(false);
                    lock (_Lock) _SendingSince = null;
                }
            }
            catch (Exception ex)
            {
                Stop(ex);
            }
        }

        private bool EndAccepting()
        {
            lock (_Lock)
            {
                if (!_Accepting) return false;
                _Accepting = false;
            }

            // Wakes the loop once more than there are frames, so it ends after the last one.
            _Ready.Release();
            return true;
        }

        private void Stop(Exception? error)
        {
            if (EndAccepting()) _Stopped(error);
        }

        #endregion
    }
}
