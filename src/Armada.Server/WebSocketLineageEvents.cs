namespace Armada.Server
{
    using System;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.WebSocket;

    /// <summary>
    /// Sends lineage and freeze changes to the sockets that may read them.
    /// </summary>
    internal sealed class WebSocketLineageEvents : ILineageEvents
    {
        private readonly Func<ArmadaWebSocketHub?> _Hub;

        /// <summary>
        /// Called with each freeze that was placed or released, after the clients were told.
        /// </summary>
        internal Action<FreezeChange>? OnFreeze { get; set; } = null;

        internal WebSocketLineageEvents(Func<ArmadaWebSocketHub?> hub)
        {
            _Hub = hub ?? throw new ArgumentNullException(nameof(hub));
        }

        /// <inheritdoc />
        public void LineageChanged(LineageChange change)
        {
            _Hub()?.BroadcastLineageChange(change);
        }

        /// <inheritdoc />
        public void FreezeChanged(FreezeChange change)
        {
            _Hub()?.BroadcastFreezeChange(change);
            OnFreeze?.Invoke(change);
        }

        /// <inheritdoc />
        public void GuardTripped(GuardTripped trip)
        {
            _Hub()?.BroadcastGuardTripped(trip);
        }
    }
}
