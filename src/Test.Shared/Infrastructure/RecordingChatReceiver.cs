namespace Test.Shared.Infrastructure
{
    using System.Collections.Concurrent;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Chat;

    /// <summary>
    /// Records what a connector receives.
    /// </summary>
    public sealed class RecordingChatReceiver : IChatReceiver
    {
        /// <summary>Events, in order.</summary>
        public ConcurrentQueue<ChatIncoming> Events { get; } = new ConcurrentQueue<ChatIncoming>();

        /// <summary>How often the connection was open.</summary>
        public int Ready => _Ready;

        /// <summary>Fails the storing of events while it is set.</summary>
        public System.Exception? Failure { get; set; } = null;

        private int _Ready = 0;

        /// <inheritdoc />
        public Task OnReadyAsync(CancellationToken token = default)
        {
            Interlocked.Increment(ref _Ready);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task OnEventAsync(ChatIncoming incoming, CancellationToken token = default)
        {
            if (Failure != null) return Task.FromException(Failure);
            Events.Enqueue(incoming);
            return Task.CompletedTask;
        }
    }
}
