namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// One view of Insights.
    /// </summary>
    public class InsightsReport
    {
        /// <summary>View.</summary>
        public InsightViewEnum View { get; set; } = InsightViewEnum.Attention;

        /// <summary>The range.</summary>
        public InsightPeriod Period { get; set; } = new InsightPeriod();

        /// <summary>The range of the same length before it.</summary>
        public InsightPeriod Previous { get; set; } = new InsightPeriod();

        /// <summary>How the trends are cut.</summary>
        public InsightBucketEnum Bucket { get; set; } = InsightBucketEnum.Day;

        /// <summary>Time zone in which the days begin. State it on every chart.</summary>
        public string TimeZone { get; set; } = "UTC";

        /// <summary>What the caller sees.</summary>
        public InsightScope Scope { get; set; } = new InsightScope();

        /// <summary>When this was computed.</summary>
        public DateTime GeneratedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>When the newest day was rolled up. Null when none was.</summary>
        public DateTime? RolledUtc { get; set; } = null;

        /// <summary>First day of the range with rollups. Days before it are unavailable, not empty.</summary>
        public string? FirstRolledDay { get; set; } = null;

        /// <summary>Headline values by name.</summary>
        public Dictionary<string, InsightValue> Values { get; set; } = new Dictionary<string, InsightValue>();

        /// <summary>The headline values against the period before.</summary>
        public List<InsightComparison> Comparisons { get; set; } = new List<InsightComparison>();

        /// <summary>Tables.</summary>
        public List<InsightTable> Tables { get; set; } = new List<InsightTable>();

        /// <summary>What to know when reading it.</summary>
        public List<string> Notes { get; set; } = new List<string>();
    }
}
