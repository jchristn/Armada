namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// Observed stage durations of every captain with completed stages, per employee (R17-5.17, R17-5.20).
    /// </summary>
    public sealed class StageSpeedReport
    {
        /// <summary>Most completed stages considered per captain and employee (the rolling window).</summary>
        public int Window { get; set; } = 50;

        /// <summary>Completed stages a captain needs for an employee before routing compares its speed.</summary>
        public int MinimumSamples { get; set; } = 3;

        /// <summary>A captain is slow for an employee when its p50 is more than this many times the fleet median.</summary>
        public int SlowFactor { get; set; } = 5;

        /// <summary>Captains with completed stages, ordered by identifier.</summary>
        [CollectionBound(CollectionLimits.MaxSummaryBuckets, Reason = "One entry per captain with completed stages; Compute keeps the first 1000 by identifier")]
        public List<CaptainStageSpeed> Captains { get; set; } = new List<CaptainStageSpeed>();

        /// <summary>When this was computed.</summary>
        public DateTime ComputedUtc { get; set; } = DateTime.UtcNow;
    }
}
