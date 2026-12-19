namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// How far one Insights table is behind.
    /// </summary>
    public class InsightsRollupTable
    {
        /// <summary>Table: employee_daily_rollups, org_daily_rollups or lineage_summaries.</summary>
        public string Table { get; set; } = "";

        /// <summary>When it was last written. Null when it never was.</summary>
        public DateTime? RolledUtc { get; set; } = null;

        /// <summary>
        /// Seconds it is behind: the age of the last rollup, or for lineage_summaries the age of the oldest closed lineage
        /// without a summary. Null when nothing was rolled up yet, which is not the same as no lag.
        /// </summary>
        public double? LagSeconds { get; set; } = null;
    }
}
