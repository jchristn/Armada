namespace Armada.Core.Services
{
    using System.Diagnostics.Metrics;

    /// <summary>
    /// Bucket limits for histograms in seconds. Without them a histogram takes the default limits, which begin at 5, so
    /// every p95 under 5 seconds reads as about 4.75 seconds.
    /// </summary>
    public static class TelemetryBuckets
    {
        /// <summary>A call or a step that takes milliseconds to a few minutes.</summary>
        public static readonly InstrumentAdvice<double> Call = new InstrumentAdvice<double>
        {
            HistogramBucketBoundaries = new double[] { 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60, 300 }
        };

        /// <summary>Work or a wait that takes under a second to a few hours.</summary>
        public static readonly InstrumentAdvice<double> Work = new InstrumentAdvice<double>
        {
            HistogramBucketBoundaries = new double[] { 0.1, 0.5, 1, 2.5, 5, 10, 30, 60, 120, 300, 600, 1800, 3600, 7200, 14400 }
        };

        /// <summary>An answer from a person or an employee, which takes seconds to weeks.</summary>
        public static readonly InstrumentAdvice<double> Answer = new InstrumentAdvice<double>
        {
            HistogramBucketBoundaries = new double[] { 0.5, 5, 30, 60, 300, 900, 1800, 3600, 7200, 14400, 28800, 86400, 172800, 604800, 1209600, 2592000 }
        };
    }
}
