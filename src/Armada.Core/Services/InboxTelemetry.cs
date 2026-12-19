namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// The instruments of employee inboxes on the Armada meter (AG-5.28): <c>armada.inbox.depth</c>,
    /// <c>armada.inbox.redeliveries.total</c>, <c>armada.messages.total</c> and <c>armada.messages.delivery_lag</c>. No id
    /// becomes a label.
    /// </summary>
    public static class InboxTelemetry
    {
        #region Public-Members

        /// <summary>
        /// Outcome of an item handed to a run.
        /// </summary>
        public const string Delivered = "delivered";

        /// <summary>
        /// Outcome of an item that went stale first.
        /// </summary>
        public const string Expired = "expired";

        /// <summary>
        /// Outcome of an item that was not filed: unknown employee, bad kind or expiry.
        /// </summary>
        public const string Refused = "refused";

        #endregion

        #region Private-Members

        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Histogram<long> _Depth = _Meter.CreateHistogram<long>("armada.inbox.depth", "{item}", "Items waiting in an employee's inbox when a run takes its items", null,
            new InstrumentAdvice<long> { HistogramBucketBoundaries = new long[] { 0, 1, 2, 5, 10, 20, 50, 100, 200, 500 } });
        private static readonly Counter<long> _Redeliveries = _Meter.CreateCounter<long>("armada.inbox.redeliveries.total", null, "Items a failed run returned for redelivery");
        private static readonly Counter<long> _Messages = _Meter.CreateCounter<long>("armada.inbox.items.total", null, "Inbox items by kind, urgency and outcome (delivered, expired, refused)");
        private static readonly Histogram<double> _Lag = _Meter.CreateHistogram<double>("armada.inbox.delivery_lag", "s", "Time from filing an inbox item to handing it to a run", null,
            new InstrumentAdvice<double> { HistogramBucketBoundaries = new double[] { 1, 5, 15, 60, 300, 900, 3600, 14400, 86400 } });
        private static readonly HashSet<string> _Outcomes = new HashSet<string>(StringComparer.Ordinal) { Delivered, Expired, Refused };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Record how many items wait when a run takes its items.
        /// </summary>
        /// <param name="waiting">Items waiting.</param>
        public static void Depth(long waiting)
        {
            _Depth.Record(Math.Max(0, waiting));
        }

        /// <summary>
        /// Count an item returned for redelivery.
        /// </summary>
        public static void Redelivered()
        {
            _Redeliveries.Add(1);
        }

        /// <summary>
        /// Count an item's outcome, and the lag of a delivered one.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <param name="urgency">Urgency.</param>
        /// <param name="outcome">One of the outcome constants.</param>
        /// <param name="lag">For a delivered item, the time since it was filed; otherwise null.</param>
        public static void Message(InboxItemKindEnum kind, InboxUrgencyEnum urgency, string outcome, TimeSpan? lag = null)
        {
            string label = _Outcomes.Contains(outcome) ? outcome : TelemetryLabel.Other;
            TagList tags = new TagList { { "kind", TelemetryLabel.Name(kind) }, { "urgency", TelemetryLabel.Name(urgency) }, { "outcome", label } };
            _Messages.Add(1, tags);
            if (lag.HasValue && label == Delivered) _Lag.Record(Math.Max(0, lag.Value.TotalSeconds), new TagList { { "kind", TelemetryLabel.Name(kind) }, { "urgency", TelemetryLabel.Name(urgency) } });
        }

        #endregion
    }
}
