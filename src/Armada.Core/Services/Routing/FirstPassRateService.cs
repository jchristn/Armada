namespace Armada.Core.Services.Routing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// First-pass rate by employee, captain, tier and size band (AG-6.5), from the stage outcomes of the last
    /// <see cref="WindowDays"/> days. A mission counts when its work was verified (a stage check passed, or a verifier gave a
    /// verdict on it), and it passed first time when its first attempt passed its check and every verdict on it, with no rework
    /// round and no tier-up after it.
    /// </summary>
    public sealed class FirstPassRateService
    {
        /// <summary>
        /// Days of outcomes read.
        /// </summary>
        public const int WindowDays = 90;

        /// <summary>
        /// How many recent missions the recent counts cover.
        /// </summary>
        public const int RecentCount = 10;

        private const int _PageSize = 1000;
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public FirstPassRateService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// The rates of a tenant, or of one employee in it.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One row per employee, duty, captain, tier and size band.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId is null or empty.</exception>
        public async Task<List<FirstPassRate>> ComputeAsync(string tenantId, string? employeeId, CancellationToken token = default)
        {
            List<FirstPassRate> rates = Compute(await ReadOutcomesAsync(tenantId, token).ConfigureAwait(false));
            return employeeId == null ? rates : rates.Where(r => String.Equals(r.EmployeeId, employeeId, StringComparison.Ordinal)).ToList();
        }

        /// <summary>
        /// The attempts of one employee the measured envelope reads (AG-6.1), newest first: each finished mission with a size band
        /// whose work was verified, or that ended without a result.
        /// </summary>
        internal async Task<List<EnvelopeAttempt>> ReadAttemptsAsync(string tenantId, string employeeId, int limit, CancellationToken token)
        {
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            return Judge(await ReadOutcomesAsync(tenantId, token).ConfigureAwait(false))
                .Where(j => String.Equals(j.First.EmployeeId, employeeId, StringComparison.Ordinal) && j.SizeBand.HasValue && (j.Verified || !j.Succeeded))
                .OrderByDescending(j => j.EndedUtc).Take(limit)
                .Select(j => new EnvelopeAttempt
                {
                    MissionId = j.First.MissionId, Duty = DutyResolver.Of(j.First), Tier = j.First.CaptainTier, SizeBand = j.SizeBand!.Value, FirstPass = j.FirstPass, EndedUtc = j.EndedUtc
                }).ToList();
        }

        // The missions whose stage outcomes fall between two times, judged.
        internal async Task<List<JudgedMission>> ReadJudgedAsync(string tenantId, DateTime fromUtc, DateTime toUtc, CancellationToken token)
        {
            return Judge(await ReadOutcomesAsync(tenantId, fromUtc, toUtc, token).ConfigureAwait(false));
        }

        private Task<List<StageOutcome>> ReadOutcomesAsync(string tenantId, CancellationToken token)
        {
            DateTime now = DateTime.UtcNow;
            return ReadOutcomesAsync(tenantId, now.AddDays(-WindowDays), now, token);
        }

        private async Task<List<StageOutcome>> ReadOutcomesAsync(string tenantId, DateTime fromUtc, DateTime toUtc, CancellationToken token)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            Dictionary<string, StageOutcome> outcomes = new Dictionary<string, StageOutcome>(StringComparer.Ordinal);
            StageOutcomeQuery query = new StageOutcomeQuery { TenantId = tenantId, IsEvaluation = false, FromUtc = fromUtc, ToUtc = toUtc, MaxResults = _PageSize };
            while (true)
            {
                EnumerationResult<StageOutcome> result = await _Database.StageOutcomes.EnumerateAsync(query, token).ConfigureAwait(false);
                foreach (StageOutcome outcome in result.Objects) outcomes[outcome.Id] = outcome;
                if (!query.MoveNext(result)) break;
            }

            return outcomes.Values.ToList();
        }

        /// <summary>
        /// The rates of a set of outcomes.
        /// </summary>
        /// <param name="outcomes">Stage outcomes, verdicts included.</param>
        /// <returns>One row per employee, duty, captain, tier and size band.</returns>
        /// <exception cref="ArgumentNullException">Thrown when outcomes is null.</exception>
        public static List<FirstPassRate> Compute(IReadOnlyCollection<StageOutcome> outcomes)
        {
            if (outcomes == null) throw new ArgumentNullException(nameof(outcomes));
            Dictionary<string, FirstPassRate> rows = new Dictionary<string, FirstPassRate>(StringComparer.Ordinal);
            Dictionary<string, List<KeyValuePair<DateTime, bool>>> recent = new Dictionary<string, List<KeyValuePair<DateTime, bool>>>(StringComparer.Ordinal);
            foreach (JudgedMission judged in Judge(outcomes).Where(j => j.Verified))
            {
                StageOutcome o = judged.First;
                SizeBandEnum? band = judged.SizeBand;
                string key = String.Join("\n", o.EmployeeId, DutyResolver.Of(o), o.CaptainId, o.CaptainTier, band);
                if (!rows.TryGetValue(key, out FirstPassRate? row))
                {
                    row = new FirstPassRate { EmployeeId = o.EmployeeId!, Duty = DutyResolver.Of(o), CaptainId = o.CaptainId, Tier = o.CaptainTier, SizeBand = band };
                    rows[key] = row;
                    recent[key] = new List<KeyValuePair<DateTime, bool>>();
                }

                row.Verified++;
                if (judged.FirstPass) row.FirstPass++;
                recent[key].Add(new KeyValuePair<DateTime, bool>(judged.EndedUtc, judged.FirstPass));
            }

            foreach (KeyValuePair<string, FirstPassRate> pair in rows)
            {
                FirstPassRate row = pair.Value;
                row.Rate = row.Verified == 0 ? null : (double)row.FirstPass / row.Verified;
                List<KeyValuePair<DateTime, bool>> last = recent[pair.Key].OrderByDescending(r => r.Key).Take(RecentCount).ToList();
                row.RecentVerified = last.Count;
                row.RecentFirstPass = last.Count(r => r.Value);
            }

            return rows.Values.OrderBy(r => r.EmployeeId, StringComparer.Ordinal).ThenBy(r => r.Duty).ThenBy(r => r.CaptainId, StringComparer.Ordinal)
                .ThenBy(r => r.Tier).ThenBy(r => r.SizeBand).ToList();
        }

        /// <summary>
        /// Judge each mission whose stage is work: whether it was verified, and whether its first attempt was enough.
        /// </summary>
        internal static List<JudgedMission> Judge(IReadOnlyCollection<StageOutcome> outcomes)
        {
            List<JudgedMission> judged = new List<JudgedMission>();
            foreach (IGrouping<string, AttributedOutcome> mission in AttributedOutcome.From(outcomes)
                .Where(a => !String.IsNullOrEmpty(a.Outcome.EmployeeId) && DutyCatalog.For(DutyResolver.Of(a.Outcome)).RecoveryKind == RecoveryDutyKindEnum.Work)
                .GroupBy(a => a.Outcome.MissionId, StringComparer.Ordinal))
            {
                List<AttributedOutcome> attempts = mission.OrderBy(a => a.Outcome.Attempt).ThenBy(a => a.Outcome.EndedUtc).ToList();
                AttributedOutcome first = attempts[0];
                judged.Add(new JudgedMission(first.Outcome)
                {
                    Verified = attempts.Any(a => a.Outcome.StageCheckStatus == StageCheckStatusEnum.Passed || a.Reviews.Count > 0),
                    Succeeded = attempts[attempts.Count - 1].Success,
                    FirstPass = attempts.Count == 1 && first.Outcome.Attempt <= 1 && first.Outcome.ReworkRound == 0 && first.Success && first.Reviews.All(AttributedOutcome.Passed),
                    SizeBand = attempts.Select(a => a.Outcome.SizeBand).FirstOrDefault(b => b.HasValue),
                    EndedUtc = attempts[attempts.Count - 1].Outcome.EndedUtc
                });
            }

            return judged;
        }
    }
}
