namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Metrics;
    using Armada.Core.Services;

    /// <summary>
    /// What one employee's jobs used of a Harbor over a metrics window: slots (seats), tokens and launch speed. New in 2.0.0.
    /// </summary>
    public class HarborEmployeeMetrics
    {
        /// <summary>
        /// Employee, or null for <see cref="IsUnattributed"/> and <see cref="IsOther"/>.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The employee's name now, "No employee" or "Others".
        /// </summary>
        public string EmployeeName { get; set; } = String.Empty;

        /// <summary>
        /// True for the work of no employee, such as a model probe.
        /// </summary>
        public bool IsUnattributed { get; set; } = false;

        /// <summary>
        /// True for the aggregate of the employees past <see cref="HarborMetricsRanges.MaxEmployees"/> and of those the caller may not
        /// see by name.
        /// </summary>
        public bool IsOther { get; set; } = false;

        /// <summary>
        /// Employees this entry combines: 1, or more for the IsOther aggregate.
        /// </summary>
        public int EmployeeCount { get; set; } = 1;

        /// <summary>
        /// Jobs that ended in the window.
        /// </summary>
        public int JobCount { get; set; } = 0;

        /// <summary>
        /// Jobs running now.
        /// </summary>
        public int Running { get; set; } = 0;

        /// <summary>
        /// Time the jobs held a slot within the window, in milliseconds. Two jobs side by side count twice.
        /// </summary>
        public long SeatMs { get; set; } = 0;

        /// <summary>
        /// Most slots held at one time.
        /// </summary>
        public int PeakSeats { get; set; } = 0;

        /// <summary>
        /// Time-weighted average of the slots held, one entry per bucket.
        /// </summary>
        [CollectionBound(HarborMetricsRanges.MaxBucketCount, Reason = "One per window bucket; the fixed ranges produce at most 60")]
        public List<double> AverageSeatsByBucket { get; set; } = new List<double>();

        /// <summary>
        /// Token-usage records counted.
        /// </summary>
        public int TokenRecordCount { get; set; } = 0;

        /// <summary>
        /// Token-usage records with estimated counts.
        /// </summary>
        public int EstimatedCount { get; set; } = 0;

        /// <summary>
        /// Input (prompt) tokens.
        /// </summary>
        public long InputTokens { get; set; } = 0;

        /// <summary>
        /// Output (completion) tokens.
        /// </summary>
        public long OutputTokens { get; set; } = 0;

        /// <summary>
        /// Cache-read tokens.
        /// </summary>
        public long CachedTokens { get; set; } = 0;

        /// <summary>
        /// Total tokens.
        /// </summary>
        public long TotalTokens { get; set; } = 0;

        /// <summary>
        /// Total tokens, one entry per bucket.
        /// </summary>
        [CollectionBound(HarborMetricsRanges.MaxBucketCount, Reason = "One per window bucket; the fixed ranges produce at most 60")]
        public List<long> TotalTokensByBucket { get; set; } = new List<long>();

        /// <summary>
        /// Ended jobs that reported a time to first output.
        /// </summary>
        public int FirstOutputCount { get; set; } = 0;

        /// <summary>
        /// Median time from launch to first output, in milliseconds, or null when no job reported one.
        /// </summary>
        public long? FirstOutputMedianMs { get; set; } = null;

        /// <summary>
        /// 95th percentile time from launch to first output, in milliseconds, or null when fewer than
        /// <see cref="HarborMetricsRanges.MinPercentileSamples"/> jobs reported one.
        /// </summary>
        public long? FirstOutputP95Ms { get; set; } = null;

        /// <summary>
        /// Median time to first output per bucket (by when the job ended), in milliseconds, null where no job reported one.
        /// </summary>
        [CollectionBound(HarborMetricsRanges.MaxBucketCount, Reason = "One per window bucket; the fixed ranges produce at most 60")]
        public List<long?> FirstOutputMedianMsByBucket { get; set; } = new List<long?>();
    }
}
