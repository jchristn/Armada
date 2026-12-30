namespace Armada.Server
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// The secrets of one turn, from before its process starts until it ended.
    /// </summary>
    internal sealed class TurnSecretLaunch : IAsyncDisposable
    {
        private readonly IDisposable _Place;
        private readonly string _RunId;
        private readonly ISecretDeliveryService _Delivery;
        private readonly LoggingModule _Logging;

        internal TurnSecretLaunch(IDisposable place, string runId, ISecretDeliveryService delivery, LoggingModule logging)
        {
            _Place = place;
            _RunId = runId;
            _Delivery = delivery;
            _Logging = logging;
        }

        /// <summary>What the Harbor of the turn hands it, or null.</summary>
        internal MissionSecretLaunch? Held { get; set; } = null;

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            _Place.Dispose();
            if (Held != null) await Held.DisposeAsync().ConfigureAwait(false);
            try
            {
                await _Delivery.EndRunAsync(_RunId).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn("[TurnSecretLaunch] could not close the secret uses of conversation " + _RunId + ": " + ex.Message);
            }
        }
    }
}
