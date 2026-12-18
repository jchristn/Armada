namespace Armada.Server.Hosting
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Services.Localization;
    using Armada.Core.Services.Push;
    using Armada.Server.WebSocket;

    /// <summary>
    /// The Admiral server's <see cref="IAdmiralNotifications"/> (R17-3.1): a finished voyage goes to the mission landing
    /// handler, a tier-up to push notifications, a concurrency event to the owning tenant's sockets. Each target is
    /// resolved on each call; one that does not exist yet is skipped. Thread safety: every member is safe to call from
    /// any thread.
    /// </summary>
    internal sealed class ServerAdmiralNotifications : IAdmiralNotifications
    {
        #region Private-Members

        private readonly Func<MissionLandingHandler?> _Landing;
        private readonly Func<PushNotificationService?> _Push;
        private readonly Func<ArmadaWebSocketHub?> _Hub;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="landing">Resolves the mission landing handler.</param>
        /// <param name="push">Resolves the push notification service.</param>
        /// <param name="hub">Resolves the WebSocket hub.</param>
        /// <exception cref="ArgumentNullException">Thrown when a resolver is null.</exception>
        internal ServerAdmiralNotifications(Func<MissionLandingHandler?> landing, Func<PushNotificationService?> push, Func<ArmadaWebSocketHub?> hub)
        {
            _Landing = landing ?? throw new ArgumentNullException(nameof(landing));
            _Push = push ?? throw new ArgumentNullException(nameof(push));
            _Hub = hub ?? throw new ArgumentNullException(nameof(hub));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public Task VoyageCompleteAsync(Voyage voyage)
        {
            MissionLandingHandler? landing = _Landing();
            return landing == null ? Task.CompletedTask : landing.HandleVoyageCompleteAsync(voyage);
        }

        /// <inheritdoc />
        public void MissionTieredUp(Mission mission, Captain? captain)
        {
            _Push()?.OnMissionTieredUp(mission, captain?.Name);
        }

        /// <inheritdoc />
        public void StageTimeOverrun(Mission mission, ServerMessage title, ServerMessage body)
        {
            _Push()?.OnStageTimeOverrun(mission, title, body);
        }

        public void ConcurrencyEventRecorded(ArmadaEvent evt)
        {
            if (evt == null) return;
            _Hub()?.BroadcastToTenant(evt.TenantId, evt.EventType, evt.Message, evt);
        }

        #endregion
    }
}
