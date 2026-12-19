namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Channels;
    using System.Threading.Tasks;
    using Armada.Core.Services.Chat;

    /// <summary>
    /// A chat service a test writes: it delivers what the test says and records what Armada posts. It is the connector and its
    /// factory, so that it stays the same over a reconnection.
    /// </summary>
    public sealed class ScriptedChatConnector : IChatConnector, IChatConnectorFactory
    {
        private readonly Channel<ChatIncoming> _Arriving = Channel.CreateUnbounded<ChatIncoming>();
        private readonly ConcurrentQueue<ChatConnectorException> _SendFailures = new ConcurrentQueue<ChatConnectorException>();
        private readonly ConcurrentQueue<ChatOutgoing> _Sent = new ConcurrentQueue<ChatOutgoing>();
        private readonly ConcurrentQueue<ChatOutgoing> _Updated = new ConcurrentQueue<ChatOutgoing>();
        private int _Ids = 0;

        /// <summary>
        /// Who Armada is.
        /// </summary>
        public ChatIdentity Identity { get; set; } = new ChatIdentity { WorkspaceId = "W1", WorkspaceName = "Scripted", AppId = "A1", BotUserId = "BOT" };

        /// <summary>
        /// Fails every connection while it is set.
        /// </summary>
        public ChatConnectorException? ConnectFailure { get; set; } = null;

        /// <summary>
        /// The channels the provider describes.
        /// </summary>
        public Dictionary<string, ChatChannel> Channels { get; } = new Dictionary<string, ChatChannel>(StringComparer.Ordinal);

        /// <summary>
        /// What each connection was opened with.
        /// </summary>
        public ConcurrentQueue<ChatConnectorContext> Opened { get; } = new ConcurrentQueue<ChatConnectorContext>();

        /// <summary>
        /// What Armada posted, in order.
        /// </summary>
        public List<ChatOutgoing> Sent => _Sent.ToList();

        /// <summary>
        /// What Armada changed, in order.
        /// </summary>
        public List<ChatOutgoing> Updated => _Updated.ToList();

        /// <summary>
        /// How many connections are receiving.
        /// </summary>
        public int Receiving => _Receiving;

        private int _Receiving = 0;

        /// <summary>
        /// Deliver an event.
        /// </summary>
        /// <param name="incoming">Event.</param>
        public void Deliver(ChatIncoming incoming)
        {
            _Arriving.Writer.TryWrite(incoming);
        }

        /// <summary>
        /// Names by account.
        /// </summary>
        public System.Collections.Concurrent.ConcurrentDictionary<string, string> Names { get; } = new System.Collections.Concurrent.ConcurrentDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// How many names were asked for.
        /// </summary>
        public int NamesAsked { get; private set; } = 0;

        /// <summary>
        /// Fail the next post.
        /// </summary>
        /// <param name="failure">How.</param>
        public void FailNextSend(ChatConnectorException failure)
        {
            _SendFailures.Enqueue(failure);
        }

        /// <inheritdoc />
        public IChatConnector Create(ChatConnectorContext context)
        {
            Opened.Enqueue(context);
            return this;
        }

        /// <inheritdoc />
        public Task<ChatIdentity> ConnectAsync(CancellationToken token = default)
        {
            return ConnectFailure != null ? Task.FromException<ChatIdentity>(ConnectFailure) : Task.FromResult(Identity);
        }

        /// <inheritdoc />
        public async Task ReceiveAsync(IChatReceiver receiver, CancellationToken token = default)
        {
            Interlocked.Increment(ref _Receiving);
            try
            {
                await receiver.OnReadyAsync(token).ConfigureAwait(false);
                await foreach (ChatIncoming incoming in _Arriving.Reader.ReadAllAsync(token).ConfigureAwait(false)) await receiver.OnEventAsync(incoming, token).ConfigureAwait(false);
            }
            finally
            {
                Interlocked.Decrement(ref _Receiving);
            }
        }

        /// <inheritdoc />
        public Task<string> SendAsync(ChatOutgoing message, CancellationToken token = default)
        {
            if (_SendFailures.TryDequeue(out ChatConnectorException? failure)) return Task.FromException<string>(failure);
            _Sent.Enqueue(message);
            return Task.FromResult("sent-" + Interlocked.Increment(ref _Ids));
        }

        /// <inheritdoc />
        public Task UpdateAsync(string messageId, ChatOutgoing message, CancellationToken token = default)
        {
            _Updated.Enqueue(message);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task<ChatChannel?> FindChannelAsync(string channelId, CancellationToken token = default)
        {
            return Task.FromResult(Channels.TryGetValue(channelId, out ChatChannel? channel) ? channel : null);
        }

        /// <inheritdoc />
        public Task<string?> FindNameAsync(string accountId, CancellationToken token = default)
        {
            NamesAsked++;
            return Task.FromResult(Names.TryGetValue(accountId, out string? name) ? name : null);
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            return ValueTask.CompletedTask;
        }
    }
}
