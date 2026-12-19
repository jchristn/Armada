namespace Armada.Core.Services
{
    using System;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// <c>armada.messages.total</c> and <c>armada.messages.delivery_lag</c> on the Armada meter (AG-7.29), counted per
    /// recipient. The kind is who sent it: employee or person. No id becomes a label.
    /// </summary>
    public static class MessageTelemetry
    {
        /// <summary>A turn of the recipient took it up.</summary>
        public const string Delivered = "delivered";

        /// <summary>It expired before a turn took it up.</summary>
        public const string Expired = "expired";

        /// <summary>It was refused.</summary>
        public const string Refused = "refused";

        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Total = _Meter.CreateCounter<long>("armada.messages.total", null, "Messages to employees, by sender kind, urgency and outcome");
        private static readonly Histogram<double> _Lag = _Meter.CreateHistogram<double>("armada.messages.delivery_lag", "s", "Time from sending a message to the turn that took it up", null, TelemetryBuckets.Work);

        /// <summary>
        /// Count a message.
        /// </summary>
        /// <param name="fromPerson">Whether a person sent it.</param>
        /// <param name="urgency">Urgency.</param>
        /// <param name="outcome">One of the outcome constants.</param>
        /// <param name="lag">Time to its delivery, or null when it was not delivered.</param>
        public static void Count(bool fromPerson, InboxUrgencyEnum urgency, string outcome, TimeSpan? lag = null)
        {
            string label = outcome == Delivered || outcome == Expired || outcome == Refused ? outcome : TelemetryLabel.Other;
            TagList tags = new TagList { { "kind", fromPerson ? "person" : "employee" }, { "urgency", TelemetryLabel.Of<InboxUrgencyEnum>(urgency) }, { "outcome", label } };
            _Total.Add(1, tags);
            if (lag != null) _Lag.Record(Math.Max(0, lag.Value.TotalSeconds), tags);
        }
    }
}
