namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Channels;
    using System.Threading.Tasks;
    using Armada.Core.Harbor;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// A loopback link that behaves as a socket does: a send is done once the transport took the message, before the Admiral has
    /// handled it, and an error in the Admiral's handler ends the link. It can hide the outbox epoch of the handshake, as a Harbor
    /// older than the acknowledgements sends none; the real Admiral then answers without a job sequence. It can also take
    /// <c>job-ack-v1</c> out of the handshake. The Admiral then sees an older Harbor, and answers the Harbor as an older Admiral
    /// that does not know the flag would.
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
        /// Whether the handshake the Harbor wrote carried <c>job-ack-v1</c>, before the link took anything out.
        /// </summary>
        public bool JobAckAdvertised { get; private set; } = false;

        /// <summary>
        /// Everything the Admiral sent to the Harbor and the Harbor has read, as it was on the wire.
        /// </summary>
        public List<string> Received
        {
            get { lock (_Received) return new List<string>(_Received); }
        }

        private readonly List<string> _Received = new List<string>();

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="manager">Admiral-side manager.</param>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="hideEpoch">Whether the handshake arrives without its outbox epoch.</param>
        /// <param name="hideJobAck">Whether the handshake arrives without <c>job-ack-v1</c>.</param>
        /// <param name="userId">User the link authenticates as, or null.</param>
        public HarborQueuedTransport(HarborConnectionManager manager, string harborId, bool hideEpoch, bool hideJobAck = false, string? userId = null)
        {
            _Inner = new LoopbackHarborTransport(manager, harborId, null, userId);
            if (hideJobAck) _Inner.Without.Add(HarborCapabilityFlags.JobAck);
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
            if (HarborProtocol.Deserialize(text) is HarborHandshake handshake)
            {
                JobAckAdvertised = HarborCapabilityFlags.Supports(handshake.Capabilities, HarborCapabilityFlags.JobAck);
                if (_HideEpoch) handshake.JobOutboxEpoch = null;
                text = HarborProtocol.Serialize(handshake);
            }

            await _Taken.Writer.WriteAsync(text, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<string?> ReceiveAsync(CancellationToken token)
        {
            string? text = await _Inner.ReceiveAsync(token).ConfigureAwait(false);
            if (text != null) lock (_Received) _Received.Add(text);
            return text;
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
