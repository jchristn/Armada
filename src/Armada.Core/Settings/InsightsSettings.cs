namespace Armada.Core.Settings
{
    using System;

    /// <summary>
    /// Insights settings: when the rollup job runs, and how long its rows are kept.
    /// </summary>
    public class InsightsSettings
    {
        #region Public-Members

        /// <summary>
        /// Days the daily rollups and the lineage summaries are kept. 30 to 3,650; 400 by default, so that a year compares
        /// with the year before. A hosted tenant is bound by its entitlement when that is shorter.
        /// </summary>
        public int RollupRetentionDays
        {
            get => _RollupRetentionDays;
            set => _RollupRetentionDays = Math.Clamp(value, 30, 3650);
        }

        /// <summary>
        /// Minutes between two passes of the rollup job. 1 to 60; 10 by default.
        /// </summary>
        public int RollupIntervalMinutes
        {
            get => _RollupIntervalMinutes;
            set => _RollupIntervalMinutes = Math.Clamp(value, 1, 60);
        }

        /// <summary>
        /// Whether a weekly digest is written for each organization: to notification endpoints that take insights.digest, and
        /// into the root executive's next brief.
        /// </summary>
        public bool WeeklyDigest { get; set; } = true;

        #endregion

        #region Private-Members

        private int _RollupRetentionDays = 400;
        private int _RollupIntervalMinutes = 10;

        #endregion
    }
}
