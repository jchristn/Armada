namespace Armada.Server.Ask
{
    using System;
    using System.Threading;

    /// <summary>
    /// A hold on a conversation's queue, ended by disposing of it.
    /// </summary>
    internal sealed class OfficeQueueHold : IDisposable
    {
        private SemaphoreSlim? _Gate;

        internal OfficeQueueHold(SemaphoreSlim gate)
        {
            _Gate = gate;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Interlocked.Exchange(ref _Gate, null)?.Release();
        }
    }
}
