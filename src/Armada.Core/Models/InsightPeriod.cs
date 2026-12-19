namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A range of days in a time zone.
    /// </summary>
    public class InsightPeriod
    {
        /// <summary>First day, yyyy-MM-dd.</summary>
        public string From { get; set; } = "";

        /// <summary>Last day, included.</summary>
        public string To { get; set; } = "";

        /// <summary>Start of the first day.</summary>
        public DateTime FromUtc { get; set; } = DateTime.MinValue;

        /// <summary>End of the last day, or now when that is earlier.</summary>
        public DateTime ToUtc { get; set; } = DateTime.MinValue;
    }
}
