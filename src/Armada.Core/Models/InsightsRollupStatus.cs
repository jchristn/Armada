namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Services;

    /// <summary>
    /// State of the Insights rollup job.
    /// </summary>
    public class InsightsRollupStatus
    {
        /// <summary>Lag above this many seconds is a fault: one hour, as the alert rule has it.</summary>
        public const int LagLimitSeconds = 3600;

        /// <summary>When the last pass over every tenant ended. Null since the Admiral started when none has.</summary>
        public DateTime? LastPassUtc { get; set; } = null;

        /// <summary>How long that pass took, in milliseconds.</summary>
        public long? LastPassMs { get; set; } = null;

        /// <summary>The tables.</summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<InsightsRollupTable> Tables { get; set; } = new List<InsightsRollupTable>();

        /// <summary>Time zone in which the caller's days begin.</summary>
        public string TimeZone { get; set; } = "UTC";

        /// <summary>False when a table is further behind than the limit or was never written.</summary>
        public bool Healthy { get; set; } = false;

        /// <summary>What is wrong, in words, or null.</summary>
        public string? Problem { get; set; } = null;
    }
}
