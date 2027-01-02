namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// Compact usage of one runtime login for list rows (ML-6.x), so a client can show every login's plan usage from one
    /// list call instead of one usage call per row. Built from the newest usage snapshot of the accounts the login's
    /// captains report; returned only when a list or enumerate request sets <c>IncludeUsage</c>. Carries percentages and
    /// times only, never account keys or credentials. Not thread safe.
    /// </summary>
    public class RuntimeLoginUsageSummary
    {
        #region Public-Members

        /// <summary>
        /// Percent used of the five-hour window in the newest snapshot (0 to 100), or null when it reports none.
        /// </summary>
        public double? FiveHourUsedPercent
        {
            get => _FiveHourUsedPercent;
            set => _FiveHourUsedPercent = Percent(value);
        }

        /// <summary>When the five-hour window resets (UTC), or null when unknown.</summary>
        public DateTime? FiveHourResetsUtc { get; set; } = null;

        /// <summary>
        /// Percent used of the weekly window in the newest snapshot (0 to 100), or null when it reports none.
        /// </summary>
        public double? WeeklyUsedPercent
        {
            get => _WeeklyUsedPercent;
            set => _WeeklyUsedPercent = Percent(value);
        }

        /// <summary>When the weekly window resets (UTC), or null when unknown.</summary>
        public DateTime? WeeklyResetsUtc { get; set; } = null;

        /// <summary>
        /// Remaining allowance in percent: 100 minus the higher of the five-hour and weekly used percent, or null when
        /// neither is known.
        /// </summary>
        public double? RemainingPercent
        {
            get => _RemainingPercent;
            set => _RemainingPercent = Percent(value);
        }

        /// <summary>
        /// Headroom band: Comfortable at or above <c>UsageSelection.ComfortableHeadroomPercent</c> remaining, Constrained
        /// below it, Blocked with nothing left, Unknown with no usable observation. Default Unknown.
        /// </summary>
        public UsageSelectionBandEnum Band { get; set; } = UsageSelectionBandEnum.Unknown;

        /// <summary>When the newest successful observation was made (UTC), or null when there is none.</summary>
        public DateTime? ObservedUtc { get; set; } = null;

        /// <summary>
        /// Whether the observation is stale (older than twice its capture interval, or the last capture failed). True when
        /// there is no observation.
        /// </summary>
        public bool Stale { get; set; } = true;

        /// <summary>Status of the newest capture, or null when nothing was captured.</summary>
        public UsageSnapshotStatusEnum? Status { get; set; } = null;

        /// <summary>Number of account snapshots the login's captains report. Minimum 0.</summary>
        public int SnapshotCount
        {
            get => _SnapshotCount;
            set => _SnapshotCount = Math.Max(0, value);
        }

        /// <summary>
        /// The windows of each model group for a vendor whose account has separate limits per group (Antigravity), or null.
        /// The other values of this summary are then those of the fullest window of any group.
        /// </summary>
        public List<RuntimeLoginUsageGroup>? Groups { get; set; } = null;

        #endregion

        #region Private-Members

        private double? _FiveHourUsedPercent = null;
        private double? _WeeklyUsedPercent = null;
        private double? _RemainingPercent = null;
        private int _SnapshotCount = 0;

        #endregion

        #region Private-Methods

        private static double? Percent(double? value)
        {
            if (!value.HasValue || Double.IsNaN(value.Value) || Double.IsInfinity(value.Value)) return null;
            return Math.Max(0, Math.Min(100, value.Value));
        }

        #endregion
    }
}
