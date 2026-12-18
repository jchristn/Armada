namespace Armada.Core.Services
{
    using System;
    using System.Threading;

    /// <summary>
    /// Stops one check run that this process executes, and says why.
    /// </summary>
    internal sealed class CheckRunStop : IDisposable
    {
        private readonly CancellationTokenSource _Source;

        internal CheckRunStop(CancellationToken token)
        {
            _Source = CancellationTokenSource.CreateLinkedTokenSource(token);
        }

        /// <summary>
        /// Ends when the run is stopped, or when its caller gives up.
        /// </summary>
        internal CancellationToken Token => _Source.Token;

        /// <summary>
        /// Why it was stopped, or null while it was not.
        /// </summary>
        internal string? Reason { get; private set; }

        /// <summary>
        /// Stop the run. A run that ended meanwhile is left alone.
        /// </summary>
        internal void Request(string reason)
        {
            Reason = reason;
            try
            {
                _Source.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // The command ended between the lookup and the stop.
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Source.Dispose();
        }
    }
}
