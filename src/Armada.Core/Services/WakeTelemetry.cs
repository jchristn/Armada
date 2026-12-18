namespace Armada.Core.Services
{
    using System;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The wake instruments of AG-5.28: wakes by source and outcome, the lag from due to started, and the interval each was
    /// planned with. Labels are bounded: the snake case name of an enum value, or Other.
    /// </summary>
    public static class WakeTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Total = _Meter.CreateCounter<long>("armada.wakes.total", null, "Wakes that ended, by source and outcome");
        private static readonly Histogram<double> _Lag = _Meter.CreateHistogram<double>("armada.wakes.lag", "s", "Seconds from the instant a wake was due to the start of its turn or dispatch, by source");
        private static readonly Histogram<double> _Interval = _Meter.CreateHistogram<double>("armada.wakes.interval", "s", "The interval a scheduled wake was planned with, by outcome");

        /// <summary>
        /// Record an ended wake.
        /// </summary>
        /// <param name="wake">The wake.</param>
        /// <exception cref="ArgumentNullException">Thrown when wake is null.</exception>
        public static void Ended(Wake wake)
        {
            ArgumentNullException.ThrowIfNull(wake);
            string source = TelemetryLabel.Of<WakeSourceEnum>(wake.Source);
            string outcome = TelemetryLabel.Of(wake.Outcome);
            _Total.Add(1, new TagList { { "source", source }, { "outcome", outcome } });
            if (wake.IntervalMinutes.HasValue) _Interval.Record(wake.IntervalMinutes.Value * 60.0, new TagList { { "outcome", outcome } });
        }

        /// <summary>
        /// Record the start of a wake's turn or dispatch.
        /// </summary>
        /// <param name="wake">The wake, with its start.</param>
        /// <exception cref="ArgumentNullException">Thrown when wake is null.</exception>
        public static void Started(Wake wake)
        {
            ArgumentNullException.ThrowIfNull(wake);
            if (!wake.StartedUtc.HasValue) return;
            double lag = Math.Max(0, (wake.StartedUtc.Value - wake.DueUtc).TotalSeconds);
            _Lag.Record(lag, new TagList { { "source", TelemetryLabel.Of<WakeSourceEnum>(wake.Source) } });
        }
    }
}
