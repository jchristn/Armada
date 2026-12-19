namespace Armada.Core.Services
{
    using System;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;

    /// <summary>
    /// <c>armada.consults.total</c> and <c>armada.consults.duration</c> on the Armada meter (AG-7.29). No id becomes a label.
    /// </summary>
    public static class ConsultTelemetry
    {
        /// <summary>The answer came while the asker waited.</summary>
        public const string Answered = "answered";

        /// <summary>The answer came later, as a ticket.</summary>
        public const string Ticketed = "ticketed";

        /// <summary>The consult time ran out.</summary>
        public const string TimedOut = "timed_out";

        /// <summary>The consult was refused.</summary>
        public const string Refused = "refused";

        /// <summary>The answerer's turn failed or was stopped.</summary>
        public const string Failed = "failed";

        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Total = _Meter.CreateCounter<long>("armada.consults.total", null, "Consults between employees, by outcome");
        private static readonly Histogram<double> _Duration = _Meter.CreateHistogram<double>("armada.consults.duration", "s", "Time from a question to its answer, or to the end of a consult without one", null, TelemetryBuckets.Work);

        /// <summary>
        /// Count a consult that ended or was refused.
        /// </summary>
        /// <param name="outcome">One of the outcome constants.</param>
        /// <param name="duration">How long it took, or null when it never started.</param>
        public static void Count(string outcome, TimeSpan? duration = null)
        {
            string label = outcome == Answered || outcome == Ticketed || outcome == TimedOut || outcome == Refused || outcome == Failed ? outcome : TelemetryLabel.Other;
            TagList tags = new TagList { { "outcome", label } };
            _Total.Add(1, tags);
            if (duration != null) _Duration.Record(Math.Max(0, duration.Value.TotalSeconds), tags);
        }
    }
}
