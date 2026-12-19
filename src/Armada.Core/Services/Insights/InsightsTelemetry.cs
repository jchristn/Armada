namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using System.Linq;
    using Armada.Core.Database;

    /// <summary>
    /// Telemetry of the rollups on the Armada meter (AG-9.2). The only label is the name of one of the three tables.
    /// </summary>
    public static class InsightsTelemetry
    {
        private static readonly string[] _Tables = new[] { EmployeeDailyRollupsSchema.Table, OrgDailyRollupsSchema.Table, LineageSummariesSchema.Table };
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Histogram<double> _Duration = _Meter.CreateHistogram<double>("armada.insights.rollup.duration", "s", "Time one tenant's rollup of a table took", null,
            new InstrumentAdvice<double> { HistogramBucketBoundaries = new double[] { 0.01, 0.05, 0.1, 0.5, 1, 5, 15, 60, 300, 900 } });
        private static readonly Histogram<double> _Lag = _Meter.CreateHistogram<double>("armada.insights.rollup.lag", "s", "How far a rollup table was behind when a pass ended", null,
            new InstrumentAdvice<double> { HistogramBucketBoundaries = new double[] { 1, 10, 60, 300, 900, 1800, 3600, 7200, 14400, 86400 } });

        /// <summary>
        /// Record the time a table took.
        /// </summary>
        /// <param name="table">Table.</param>
        /// <param name="took">Time.</param>
        public static void Rolled(string table, TimeSpan took)
        {
            _Duration.Record(Math.Max(0, took.TotalSeconds), Label(table));
        }

        /// <summary>
        /// Record how far a table is behind. A table that was never written has no lag and records nothing.
        /// </summary>
        /// <param name="table">Table.</param>
        /// <param name="seconds">Seconds, or null.</param>
        public static void Behind(string table, double? seconds)
        {
            if (seconds.HasValue) _Lag.Record(Math.Max(0, seconds.Value), Label(table));
        }

        private static KeyValuePair<string, object?> Label(string table)
        {
            return new KeyValuePair<string, object?>("table", _Tables.Contains(table) ? table : "other");
        }
    }
}
