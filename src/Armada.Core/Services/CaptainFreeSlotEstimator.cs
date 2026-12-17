namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Estimates when a captain whose mission slots are all in use will next have one free (R17-1.4): for each mission it
    /// is running, its start plus the captain's median stage duration (for that employee when the captain has enough
    /// samples of it, otherwise over all its recent stages), and the earliest of those. Read-only and best effort: no
    /// samples means no estimate. Results are cached per captain for <see cref="CacheSeconds"/>.
    /// Thread safety: every member is safe to call from any thread.
    /// </summary>
    public sealed class CaptainFreeSlotEstimator
    {
        #region Public-Members

        /// <summary>
        /// How many of the captain's most recent completed stages are read. Default 50, minimum 1, maximum 1000.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside 1 to 1000.</exception>
        public int SampleSize
        {
            get { return _SampleSize; }
            set
            {
                if (value < 1 || value > 1000) throw new ArgumentOutOfRangeException(nameof(SampleSize), value, "SampleSize must be between 1 and 1000.");
                _SampleSize = value;
            }
        }

        /// <summary>
        /// Samples of one employee needed before the employee's own median is used instead of the captain's overall median.
        /// Default 3, minimum 1, maximum 100.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside 1 to 100.</exception>
        public int MinimumEmployeeSamples
        {
            get { return _MinimumEmployeeSamples; }
            set
            {
                if (value < 1 || value > 100) throw new ArgumentOutOfRangeException(nameof(MinimumEmployeeSamples), value, "MinimumEmployeeSamples must be between 1 and 100.");
                _MinimumEmployeeSamples = value;
            }
        }

        /// <summary>
        /// How long one captain's estimate is reused before it is computed again. Default 30 seconds, minimum 0 (no
        /// cache), maximum 3600.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside 0 to 3600.</exception>
        public int CacheSeconds
        {
            get { return _CacheSeconds; }
            set
            {
                if (value < 0 || value > 3600) throw new ArgumentOutOfRangeException(nameof(CacheSeconds), value, "CacheSeconds must be between 0 and 3600.");
                _CacheSeconds = value;
            }
        }

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ConcurrentDictionary<string, CaptainFreeSlotEstimate> _Cache = new ConcurrentDictionary<string, CaptainFreeSlotEstimate>(StringComparer.Ordinal);
        private int _SampleSize = 50;
        private int _MinimumEmployeeSamples = 3;
        private int _CacheSeconds = 30;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public CaptainFreeSlotEstimator(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Estimate when the captain next has a free slot, or null when it cannot be estimated (no completed stages, or
        /// no running mission with a start time).
        /// </summary>
        /// <param name="captain">The captain.</param>
        /// <param name="nowUtc">Current time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The estimate, never earlier than nowUtc, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when captain is null.</exception>
        public async Task<DateTime?> EstimateAsync(Captain captain, DateTime nowUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(captain);
            string signature = String.Join(",", captain.ActiveMissionIds.OrderBy(id => id, StringComparer.Ordinal));
            if (_CacheSeconds > 0 && _Cache.TryGetValue(captain.Id, out CaptainFreeSlotEstimate? cached)
                && cached.Signature == signature && (nowUtc - cached.ComputedUtc).TotalSeconds < _CacheSeconds)
                return Clamp(cached.FreeUtc, nowUtc);

            List<MissionDurationSample> samples = await _Database.Missions.EnumerateRecentDurationsByCaptainAsync(captain.Id, _SampleSize, token).ConfigureAwait(false);
            List<MissionSummary> running = new List<MissionSummary>();
            foreach (string missionId in captain.ActiveMissionIds)
            {
                token.ThrowIfCancellationRequested();
                MissionSummary? summary = await _Database.Missions.ReadSummaryAsync(missionId, token).ConfigureAwait(false);
                if (summary != null) running.Add(summary);
            }

            DateTime? free = Estimate(samples, running, _MinimumEmployeeSamples);
            if (_CacheSeconds > 0)
                _Cache[captain.Id] = new CaptainFreeSlotEstimate { Signature = signature, ComputedUtc = nowUtc, FreeUtc = free };
            return Clamp(free, nowUtc);
        }

        /// <summary>
        /// The pure estimate: for each running mission with a start time, start plus the median duration of the samples
        /// of its employee (when there are at least minimumEmployeeSamples of them) or of all samples; the earliest.
        /// </summary>
        /// <param name="samples">The captain's recent completed stages.</param>
        /// <param name="running">The missions the captain is running.</param>
        /// <param name="minimumEmployeeSamples">Samples of one employee needed to use its own median.</param>
        /// <returns>The earliest expected end, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when samples or running is null.</exception>
        public static DateTime? Estimate(IReadOnlyList<MissionDurationSample> samples, IReadOnlyList<MissionSummary> running, int minimumEmployeeSamples)
        {
            ArgumentNullException.ThrowIfNull(samples);
            ArgumentNullException.ThrowIfNull(running);
            if (samples.Count == 0) return null;
            TimeSpan overall = Median(samples.Select(s => s.Duration));
            DateTime? earliest = null;
            foreach (MissionSummary mission in running)
            {
                if (!mission.StartedUtc.HasValue) continue;
                List<TimeSpan> own = samples.Where(s => !String.IsNullOrEmpty(mission.EmployeeName)
                    && String.Equals(s.EmployeeName, mission.EmployeeName, StringComparison.OrdinalIgnoreCase)).Select(s => s.Duration).ToList();
                TimeSpan typical = own.Count >= minimumEmployeeSamples ? Median(own) : overall;
                DateTime end = mission.StartedUtc.Value + typical;
                if (!earliest.HasValue || end < earliest.Value) earliest = end;
            }

            return earliest;
        }

        /// <summary>
        /// The median of a set of durations (the mean of the two middle values for an even count); zero for none.
        /// </summary>
        /// <param name="durations">Durations.</param>
        /// <returns>The median.</returns>
        /// <exception cref="ArgumentNullException">Thrown when durations is null.</exception>
        public static TimeSpan Median(IEnumerable<TimeSpan> durations)
        {
            ArgumentNullException.ThrowIfNull(durations);
            List<long> ticks = durations.Select(d => d.Ticks).OrderBy(t => t).ToList();
            if (ticks.Count == 0) return TimeSpan.Zero;
            int middle = ticks.Count / 2;
            return ticks.Count % 2 == 1 ? TimeSpan.FromTicks(ticks[middle]) : TimeSpan.FromTicks((ticks[middle - 1] + ticks[middle]) / 2);
        }

        #endregion

        #region Private-Methods

        private static DateTime? Clamp(DateTime? free, DateTime nowUtc)
        {
            if (!free.HasValue) return null;
            return free.Value < nowUtc ? nowUtc : free.Value;
        }

        #endregion
    }
}
