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
        }
    }
}
