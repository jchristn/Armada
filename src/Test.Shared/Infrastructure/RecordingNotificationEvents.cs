namespace Test.Shared.Infrastructure
{
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Notification events that are recorded and sent nowhere.
    /// </summary>
    public sealed class RecordingNotificationEvents : INotificationEvents
    {
        /// <summary>
        /// Every occurrence raised, in order.
        /// </summary>
        public ConcurrentQueue<NotificationOccurrence> Raised { get; } = new ConcurrentQueue<NotificationOccurrence>();

        /// <inheritdoc />
        public Task<int> RaiseAsync(NotificationOccurrence occurrence, CancellationToken token = default)
        {
            Raised.Enqueue(occurrence);
            return Task.FromResult(0);
        }
    }
}
