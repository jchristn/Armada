namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Observed time to first response for a captain or a model endpoint over its most recent stage attempts (R17-4.7).
    /// Display only: shown next to first-response timeout fields so a value is chosen from data; nothing changes a
    /// setting automatically (decision D3).
    /// </summary>
    public sealed class FirstResponseObservation
    {
        #region Public-Members

        /// <summary>The captain or endpoint identifier.</summary>
        public string SubjectId { get; set; } = "";

        /// <summary>"captain" or "endpoint".</summary>
        public string SubjectKind { get; set; } = "captain";

        /// <summary>Most samples considered (the rolling window).</summary>
        public int Window { get; set; } = 50;

        /// <summary>Samples found (at most the window).</summary>
        public int Samples { get; set; } = 0;

        /// <summary>Median time to first response in milliseconds, or null without samples.</summary>
        public long? P50Ms { get; set; } = null;

        /// <summary>95th percentile time to first response in milliseconds, or null without samples.</summary>
        public long? P95Ms { get; set; } = null;

        /// <summary>Longest sample in milliseconds, or null without samples.</summary>
        public long? MaxMs { get; set; } = null;

        /// <summary>When this was computed.</summary>
        public DateTime ComputedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
