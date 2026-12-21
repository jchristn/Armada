namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Observed stage duration per captain and employee (R17-5.17): p50 and p95 (nearest rank) over each captain's most
    /// recent completed stages of an employee (<see cref="ArmadaSettings.StageDurationObservationWindow"/>, default 50), the
    /// fleet median per employee, and which captains are slow. Routing uses it as a tie-break and for the Fastest strategy
    /// (R17-5.18); the captain surfaces show it (R17-5.20). Read only. Results are cached per tenant for
    /// <see cref="CacheSeconds"/> seconds. Thread safe.
    /// </summary>
    public sealed class StageSpeedService
    {
        #region Public-Members

        /// <summary>Completed stages of an employee a captain needs before routing compares its speed (3).</summary>
        public const int MinimumSamples = 3;

        /// <summary>A captain is slow for an employee when its p50 is more than this many times the fleet median (5).</summary>
        public const int SlowFactor = 5;

        /// <summary>Seconds a computed report is reused (60).</summary>
        public const int CacheSeconds = 60;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly ConcurrentDictionary<string, StageSpeedReport> _Cache = new ConcurrentDictionary<string, StageSpeedReport>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Server settings (the window size).</param>
        /// <exception cref="ArgumentNullException">Thrown when any argument is null.</exception>
        public StageSpeedService(DatabaseDriver database, ArmadaSettings settings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The report for a tenant, from the cache when fresh.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant (a tenantless installation).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report.</returns>
        public async Task<StageSpeedReport> ReadAsync(string? tenantId, CancellationToken token = default)
        {
            string key = tenantId ?? "";
            int window = _Settings.StageDurationObservationWindow;
            DateTime now = DateTime.UtcNow;
            if (_Cache.TryGetValue(key, out StageSpeedReport? cached) && cached.Window == window && (now - cached.ComputedUtc).TotalSeconds < CacheSeconds)
                return cached;
            List<StageDurationSample> samples = await _Database.StageOutcomes.ReadRecentStageDurationsAsync(tenantId, window, token).ConfigureAwait(false);
            StageSpeedReport report = Compute(samples, window, now);
            _Cache[key] = report;
            return report;
        }

        /// <summary>
        /// One captain's observed speed, per employee; empty when it has no completed stages.
        /// </summary>
        /// <param name="tenantId">The captain's tenant, or null.</param>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The captain's speed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when captainId is null or empty.</exception>
        public async Task<CaptainStageSpeed> ReadCaptainAsync(string? tenantId, string captainId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            StageSpeedReport report = await ReadAsync(tenantId, token).ConfigureAwait(false);
            return report.Captains.FirstOrDefault(c => String.Equals(c.CaptainId, captainId, StringComparison.Ordinal))
                ?? new CaptainStageSpeed { CaptainId = captainId, Window = report.Window, ComputedUtc = report.ComputedUtc };
        }

        /// <summary>
        /// The report narrowed to one employee, one duty, or both. The medians and slow flags stay those of the whole report.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="employee">Employee id or name, or null.</param>
        /// <param name="duty">Duty, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report. Captains with no such stages are left out.</returns>
        public async Task<StageSpeedReport> ReadAsync(string? tenantId, string? employee, DutyEnum? duty, CancellationToken token = default)
        {
            StageSpeedReport report = await ReadAsync(tenantId, token).ConfigureAwait(false);
            if (String.IsNullOrWhiteSpace(employee) && !duty.HasValue) return report;
            Employee? definition = String.IsNullOrWhiteSpace(employee) || tenantId == null ? null : await EmployeeScopeLookup.ReadAsync(_Database, tenantId, employee.Trim(), null, token).ConfigureAwait(false);
            EmployeeSelector selector = new EmployeeSelector(employee, duty, definition);
            return new StageSpeedReport
            {
                Window = report.Window,
                MinimumSamples = report.MinimumSamples,
                SlowFactor = report.SlowFactor,
                ComputedUtc = report.ComputedUtc,
                Captains = report.Captains.Select(c => Narrow(c, selector)).Where(c => c.Employees.Count > 0).ToList()
            };
        }

        /// <summary>
        /// One captain's observed speed for one employee, one duty, or both.
        /// </summary>
        /// <param name="tenantId">The captain's tenant, or null.</param>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="employee">Employee id or name, or null.</param>
        /// <param name="duty">Duty, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The captain's speed.</returns>
        /// <exception cref="ArgumentNullException">Thrown when captainId is null or empty.</exception>
        public async Task<CaptainStageSpeed> ReadCaptainAsync(string? tenantId, string captainId, string? employee, DutyEnum? duty, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(captainId)) throw new ArgumentNullException(nameof(captainId));
            StageSpeedReport report = await ReadAsync(tenantId, employee, duty, token).ConfigureAwait(false);
            return report.Captains.FirstOrDefault(c => String.Equals(c.CaptainId, captainId, StringComparison.Ordinal))
                ?? new CaptainStageSpeed { CaptainId = captainId, Window = report.Window, ComputedUtc = report.ComputedUtc };
        }

        private static CaptainStageSpeed Narrow(CaptainStageSpeed captain, EmployeeSelector selector)
        {
            List<StageDurationObservation> employees = captain.Employees.Where(o => selector.Matches(o.EmployeeId, o.EmployeeName, o.Duty)).ToList();
            return new CaptainStageSpeed { CaptainId = captain.CaptainId, Window = captain.Window, Employees = employees, Slow = employees.Any(o => o.Slow), ComputedUtc = captain.ComputedUtc };
        }

        /// <summary>
        /// Drop every cached report (tests).
        /// </summary>
        public void Invalidate()
        {
            _Cache.Clear();
        }

        /// <summary>
        /// Compute a report from samples. Employees are compared without case.
        /// </summary>
        /// <param name="samples">Completed stage durations, at most the window per captain and employee.</param>
        /// <param name="window">The window size.</param>
        /// <param name="nowUtc">Computation time.</param>
        /// <returns>The report.</returns>
        /// <exception cref="ArgumentNullException">Thrown when samples is null.</exception>
        public static StageSpeedReport Compute(IReadOnlyCollection<StageDurationSample> samples, int window, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(samples);
            StageSpeedReport report = new StageSpeedReport { Window = window, MinimumSamples = MinimumSamples, SlowFactor = SlowFactor, ComputedUtc = nowUtc };
            List<StageDurationObservation> observations = new List<StageDurationObservation>();
            foreach (IGrouping<string, StageDurationSample> group in samples.Where(s => s != null && !String.IsNullOrEmpty(s.CaptainId) && !String.IsNullOrEmpty(s.EmployeeName))
                .GroupBy(s => s.CaptainId + "\n" + LegacyPersonaDuties.KeyOf(s.EmployeeName), StringComparer.Ordinal))
            {
                List<long> sorted = group.Select(s => s.DurationMs).OrderBy(d => d).ToList();
                StageDurationSample first = group.First();
                observations.Add(new StageDurationObservation
                {
                    CaptainId = first.CaptainId,
                    EmployeeName = first.EmployeeName,
                    EmployeeId = first.EmployeeId,
                    Duty = first.Duty ?? DutyResolver.OfName(first.EmployeeName),
                    Samples = sorted.Count,
                    P50Ms = NearestRank(sorted, 50),
                    P95Ms = NearestRank(sorted, 95),
                    Ranked = sorted.Count >= MinimumSamples
                });
            }

            foreach (IGrouping<string, StageDurationObservation> employee in observations.GroupBy(o => LegacyPersonaDuties.KeyOf(o.EmployeeName), StringComparer.Ordinal))
            {
                List<long> p50s = employee.Where(o => o.Ranked && o.P50Ms.HasValue).Select(o => o.P50Ms!.Value).OrderBy(p => p).ToList();
                if (p50s.Count < 2) continue;
                long median = NearestRank(p50s, 50);
                foreach (StageDurationObservation observation in employee)
                {
                    observation.FleetMedianMs = median;
                    observation.Slow = observation.Ranked && observation.P50Ms.HasValue && observation.P50Ms.Value > (long)SlowFactor * median;
                }
            }

            foreach (IGrouping<string, StageDurationObservation> captain in observations.GroupBy(o => o.CaptainId, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Take(CollectionLimits.MaxSummaryBuckets))
            {
                report.Captains.Add(new CaptainStageSpeed
                {
                    CaptainId = captain.Key,
                    Window = window,
                    Employees = captain.OrderBy(o => o.EmployeeName, StringComparer.OrdinalIgnoreCase).Take(CollectionLimits.MaxConfigItems).ToList(),
                    Slow = captain.Any(o => o.Slow),
                    ComputedUtc = nowUtc
                });
            }

            return report;
        }

        /// <summary>
        /// The ranked p50 of each captain for an employee: only captains with at least <see cref="MinimumSamples"/> completed
        /// stages of it.
        /// </summary>
        /// <param name="report">The report.</param>
        /// <param name="employee">Employee.</param>
        /// <returns>p50 in milliseconds by captain identifier.</returns>
        /// <exception cref="ArgumentNullException">Thrown when report is null.</exception>
        public static Dictionary<string, long> RankedP50(StageSpeedReport report, string? employee)
        {
            ArgumentNullException.ThrowIfNull(report);
            Dictionary<string, long> result = new Dictionary<string, long>(StringComparer.Ordinal);
            if (String.IsNullOrEmpty(employee)) return result;
            foreach (CaptainStageSpeed captain in report.Captains)
            {
                StageDurationObservation? observation = captain.Employees.FirstOrDefault(o => LegacyPersonaDuties.Matches(o.EmployeeName, employee));
                if (observation != null && observation.Ranked && observation.P50Ms.HasValue) result[captain.CaptainId] = observation.P50Ms.Value;
            }

            return result;
        }

        /// <summary>
        /// A duration for an explanation: seconds under a minute, minutes with one decimal under an hour, then hours.
        /// </summary>
        /// <param name="milliseconds">Duration in milliseconds.</param>
        /// <returns>For example "45 s", "1.2 min" or "2.5 h".</returns>
        public static string Describe(long milliseconds)
        {
            System.Globalization.CultureInfo invariant = System.Globalization.CultureInfo.InvariantCulture;
            if (milliseconds < 60000) return Math.Max(0, (long)Math.Round(milliseconds / 1000.0)).ToString(invariant) + " s";
            if (milliseconds < 3600000) return (milliseconds / 60000.0).ToString("0.#", invariant) + " min";
            return (milliseconds / 3600000.0).ToString("0.#", invariant) + " h";
        }

        #endregion

        #region Private-Methods

        private static long NearestRank(List<long> sorted, int percentile)
        {
            int rank = (int)Math.Ceiling(percentile / 100.0 * sorted.Count);
            return sorted[Math.Clamp(rank, 1, sorted.Count) - 1];
        }

        #endregion
    }
}
