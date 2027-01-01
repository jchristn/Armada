namespace Test.Shared.Suites.Services
{
    using System;
    using System.Threading;
    using System.Threading.Channels;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// A loopback link that behaves as a socket does: a send is done once the transport took the message, before the Admiral has
    /// handled it, and an error in the Admiral's handler ends the link. It can hide the outbox epoch of the handshake, as a Harbor
    /// older than the acknowledgements sends none; the real Admiral then answers without a job sequence.
    /// </summary>
    public sealed class HarborQueuedTransport : IHarborTransport
    {
        private readonly LoopbackHarborTransport _Inner;
        private readonly bool _HideEpoch;
        private readonly Channel<string> _Taken = Channel.CreateUnbounded<string>();
        private readonly Task _Pump;

        /// <summary>
        /// Whether an error in the Admiral's handler ended the link.
        /// </summary>
        public bool EndedByAdmiral { get; private set; } = false;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="manager">Admiral-side manager.</param>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="hideEpoch">Whether the handshake arrives without its outbox epoch.</param>
        public HarborQueuedTransport(HarborConnectionManager manager, string harborId, bool hideEpoch)
        {
            _Inner = new LoopbackHarborTransport(manager, harborId, null, null);
            _HideEpoch = hideEpoch;
            _Pump = Task.Run(PumpAsync);
        }

        /// <inheritdoc />
        public Task ConnectAsync(CancellationToken token)
        {
            return _Inner.ConnectAsync(token);
        }

        /// <inheritdoc />
        public async Task SendAsync(string text, CancellationToken token)
        {
            if (_HideEpoch && HarborProtocol.Deserialize(text) is HarborHandshake handshake)
            {
                handshake.JobOutboxEpoch = null;
                text = HarborProtocol.Serialize(handshake);
            }

            await _Taken.Writer.WriteAsync(text, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<string?> ReceiveAsync(CancellationToken token)
        {
            return _Inner.ReceiveAsync(token);
        }

        /// <inheritdoc />
        public async Task CloseAsync(CancellationToken token)
        {
            _Taken.Writer.TryComplete();
            await _Pump.ConfigureAwait(false);
            await _Inner.CloseAsync(CancellationToken.None).ConfigureAwait(false);
        }

        private async Task PumpAsync()
        {
            try
            {
                await foreach (string text in _Taken.Reader.ReadAllAsync().ConfigureAwait(false))
                    await _Inner.SendAsync(text, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception)
            {
                EndedByAdmiral = true;
                _Inner.Complete();
            }
        }
    }
}
