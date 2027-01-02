namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Protocol;

    /// <summary>
    /// Builds the compact <see cref="RuntimeLoginUsageSummary"/> of a login from the latest usage snapshots of its
    /// captains: the newest snapshot's five-hour and weekly windows (whole-account windows only, not per-model ones), the
    /// remaining percent and its band, and freshness. An account with model groups (Antigravity) also gets each group's pair; the
    /// login itself has no model, so its own numbers are those of the fullest window of any group. Thread safe for concurrent <see cref="Build"/> calls once configured.
    /// </summary>
    public class RuntimeLoginUsageSummaryBuilder
    {
        #region Public-Members

        /// <summary>
        /// Remaining percent at or above which a login is Comfortable. Default 30, clamped to 1..100. The server passes
        /// <c>UsageSelection.ComfortableHeadroomPercent</c>.
        /// </summary>
        public double ComfortableHeadroomPercent
        {
            get => _ComfortableHeadroomPercent;
            set => _ComfortableHeadroomPercent = Double.IsNaN(value) || Double.IsInfinity(value) ? 30 : Math.Max(1, Math.Min(100, value));
        }

        /// <summary>Length in minutes of the five-hour window. Default 300, minimum 1.</summary>
        public int FiveHourWindowMinutes
        {
            get => _FiveHourWindowMinutes;
            set => _FiveHourWindowMinutes = Math.Max(1, value);
        }

        /// <summary>Length in minutes of the weekly window. Default 10080, minimum 1.</summary>
        public int WeeklyWindowMinutes
        {
            get => _WeeklyWindowMinutes;
            set => _WeeklyWindowMinutes = Math.Max(1, value);
        }

        /// <summary>
        /// Window name fragments that identify the five-hour window when its length is not reported (Claude five_hour,
        /// Codex primary). Matched without regard to case. Null restores the defaults.
        /// </summary>
        public List<string> FiveHourWindowNames
        {
            get => _FiveHourWindowNames;
            set => _FiveHourWindowNames = value ?? new List<string>(_DefaultFiveHourNames);
        }

        /// <summary>
        /// Window name fragments that identify the weekly window when its length is not reported (Claude seven_day, Codex
        /// secondary). Matched without regard to case. Null restores the defaults.
        /// </summary>
        public List<string> WeeklyWindowNames
        {
            get => _WeeklyWindowNames;
            set => _WeeklyWindowNames = value ?? new List<string>(_DefaultWeeklyNames);
        }

        #endregion

        #region Private-Members

        private static readonly string[] _DefaultFiveHourNames = new string[] { "five_hour", "5h", "primary", "session" };
        private static readonly string[] _DefaultWeeklyNames = new string[] { "seven_day", "weekly", "week", "secondary" };

        private double _ComfortableHeadroomPercent = 30;
        private int _FiveHourWindowMinutes = 300;
        private int _WeeklyWindowMinutes = 10080;
        private List<string> _FiveHourWindowNames = new List<string>(_DefaultFiveHourNames);
        private List<string> _WeeklyWindowNames = new List<string>(_DefaultWeeklyNames);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with defaults.
        /// </summary>
        public RuntimeLoginUsageSummaryBuilder()
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Summarize the snapshots of one login's captains. An empty list gives an Unknown, stale summary.
        /// </summary>
        /// <param name="snapshots">Latest snapshots of the accounts the login's captains report.</param>
        /// <returns>The summary.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="snapshots"/> is null.</exception>
        public RuntimeLoginUsageSummary Build(IReadOnlyCollection<UsageSnapshotView> snapshots)
        {
            if (snapshots == null) throw new ArgumentNullException(nameof(snapshots));
            RuntimeLoginUsageSummary summary = new RuntimeLoginUsageSummary { SnapshotCount = snapshots.Count };
            if (snapshots.Count == 0) return summary;

            UsageSnapshotView newest = snapshots.OrderByDescending(s => s.ObservedUtc ?? s.CapturedUtc).First();
            summary.ObservedUtc = newest.ObservedUtc;
            summary.Stale = newest.Stale;
            summary.Status = newest.Status;

            UsageWindow? fiveHour = Window(newest, _FiveHourWindowMinutes, _FiveHourWindowNames);
            UsageWindow? weekly = Window(newest, _WeeklyWindowMinutes, _WeeklyWindowNames);
            summary.FiveHourUsedPercent = fiveHour?.UsedPercent;
            summary.FiveHourResetsUtc = fiveHour?.ResetsUtc;
            summary.WeeklyUsedPercent = weekly?.UsedPercent;
            summary.WeeklyResetsUtc = weekly?.ResetsUtc;

            summary.Groups = Groups(newest);

            double? used = Max(summary.FiveHourUsedPercent, summary.WeeklyUsedPercent);
            if (!used.HasValue || newest.Status != UsageSnapshotStatusEnum.Ok && !newest.ObservedUtc.HasValue) return summary;
            summary.RemainingPercent = 100 - used.Value;
            if (summary.RemainingPercent.Value <= 0) summary.Band = UsageSelectionBandEnum.Blocked;
            else if (summary.RemainingPercent.Value >= _ComfortableHeadroomPercent) summary.Band = UsageSelectionBandEnum.Comfortable;
            else summary.Band = UsageSelectionBandEnum.Constrained;
            return summary;
        }

        #endregion

        #region Private-Methods

        // One entry per model group in the order reported, or null for an account without groups.
        private List<RuntimeLoginUsageGroup>? Groups(UsageSnapshotView snapshot)
        {
            if (snapshot.Windows == null) return null;
            List<RuntimeLoginUsageGroup> groups = new List<RuntimeLoginUsageGroup>();
            foreach (string? key in snapshot.Windows.Select(w => AntigravityModelGroups.Of(w)).Distinct(StringComparer.Ordinal))
            {
                if (key == null) continue;
                UsageWindow? fiveHour = Window(snapshot, _FiveHourWindowMinutes, _FiveHourWindowNames, key);
                UsageWindow? weekly = Window(snapshot, _WeeklyWindowMinutes, _WeeklyWindowNames, key);
                groups.Add(new RuntimeLoginUsageGroup
                {
                    Key = key, Name = AntigravityModelGroups.DisplayName(key),
                    FiveHourUsedPercent = fiveHour?.UsedPercent, FiveHourResetsUtc = fiveHour?.ResetsUtc,
                    WeeklyUsedPercent = weekly?.UsedPercent, WeeklyResetsUtc = weekly?.ResetsUtc
                });
            }

            return groups.Count == 0 ? null : groups;
        }

        private static UsageWindow? Window(UsageSnapshotView snapshot, int minutes, List<string> names, string? group = null)
        {
            if (snapshot.Windows == null) return null;
            return snapshot.Windows
                .Where(w => w.Model == null && (group == null || AntigravityModelGroups.Of(w) == group) && w.UsedPercent.HasValue
                    && (w.WindowMinutes.HasValue ? w.WindowMinutes == minutes : names.Any(n => !String.IsNullOrEmpty(n) && (w.Name ?? "").IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0)))
                .OrderByDescending(w => w.UsedPercent)
                .FirstOrDefault();
        }

        private static double? Max(double? a, double? b)
        {
            if (!a.HasValue) return b;
            if (!b.HasValue) return a;
            return Math.Max(a.Value, b.Value);
        }

        #endregion
    }
}
