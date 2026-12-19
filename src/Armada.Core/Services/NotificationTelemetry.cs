namespace Armada.Core.Services
{
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// The instrument of notification endpoints on the Armada meter (AG-5.28): <c>armada.notifications.attempts.total</c> by
    /// event and the state the attempt left the delivery in. An event outside the catalog is counted as Other.
    /// </summary>
    public static class NotificationTelemetry
    {
        #region Private-Members

        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Attempts = _Meter.CreateCounter<long>("armada.notifications.attempts.total", null, "Attempts to deliver to a notification endpoint, by event and resulting state");

        #endregion

        #region Public-Methods

        /// <summary>
        /// Count one attempt.
        /// </summary>
        /// <param name="eventName">Event name.</param>
        /// <param name="state">The state the attempt left the delivery in.</param>
        public static void Attempted(string eventName, NotificationDeliveryStateEnum state)
        {
            string label = eventName == NotificationEventCatalog.Test || NotificationEventCatalog.Find(eventName) != null ? eventName : TelemetryLabel.Other;
            _Attempts.Add(1, new TagList { { "event", label }, { "state", TelemetryLabel.Name(state) } });
        }

        #endregion
    }
}
