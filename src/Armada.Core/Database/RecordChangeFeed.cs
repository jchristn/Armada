namespace Armada.Core.Database
{
    using System;
    using Armada.Core.Models;

    /// <summary>
    /// Says which records changed. The services that write them share one database driver and not always one instance, so the
    /// feed sits with the driver.
    /// </summary>
    public sealed class RecordChangeFeed
    {
        /// <summary>
        /// Hears every change. The Admiral sends it over the WebSocket.
        /// </summary>
        public Action<RecordChange>? OnChanged { get; set; } = null;

        /// <summary>
        /// Say that a record changed, after it was stored. A listener that fails does not undo the write.
        /// </summary>
        /// <param name="change">The change.</param>
        /// <exception cref="ArgumentNullException">Thrown when change is null.</exception>
        public void Raise(RecordChange change)
        {
            ArgumentNullException.ThrowIfNull(change);
            try
            {
                OnChanged?.Invoke(change);
            }
            catch (Exception)
            {
                // The write stands. A client that misses the event shows the change at its next read.
            }
        }
    }
}
