namespace Test.Shared.Infrastructure
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Channels;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Core.Services;

    /// <summary>
    /// A Harbor transport whose inbound messages are queued by the test and whose outbound messages are kept. With
    /// <see cref="HoldOpen"/> the link stays open after the last queued message until <see cref="End"/> or a close.
    /// </summary>
    public sealed class QueueHarborTransport : IHarborTransport
    {
        private readonly Channel<string> _Inbound = Channel.CreateUnbounded<string>();
        private readonly List<string> _Sent = new List<string>();

        /// <summary>
        /// Whether the link stays open after the last queued message.
        /// </summary>
        public bool HoldOpen { get; set; } = false;

        /// <summary>
        /// Whether the client closed the transport.
        /// </summary>
        public bool Closed { get; private set; } = false;

        /// <summary>
        /// Queue a message for the client.
        /// </summary>
        /// <param name="message">Message.</param>
        public void Enqueue(HarborMessage message)
        {
            _Inbound.Writer.TryWrite(HarborProtocol.Serialize(message));
        }

        /// <summary>
        /// End the link from the Admiral's side.
        /// </summary>
        public void End()
        {
            _Inbound.Writer.TryComplete();
        }

        /// <summary>
        /// The messages the client sent.
        /// </summary>
        /// <returns>Copy, oldest first.</returns>
        public List<string> SentMessages()
        {
            lock (_Sent) return new List<string>(_Sent);
        }

        /// <inheritdoc />
        public Task ConnectAsync(CancellationToken token)
        {
            if (!HoldOpen) End();
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task SendAsync(string text, CancellationToken token)
        {
            lock (_Sent) _Sent.Add(text);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public async Task<string?> ReceiveAsync(CancellationToken token)
        {
            if (!await _Inbound.Reader.WaitToReadAsync(token).ConfigureAwait(false)) return null;
            return _Inbound.Reader.TryRead(out string? text) ? text : null;
        }

        /// <inheritdoc />
        public Task CloseAsync(CancellationToken token)
        {
            Closed = true;
            End();
            return Task.CompletedTask;
        }
    }
}
