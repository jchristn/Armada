namespace Armada.Core.Services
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
    /// Keeps each employee's track record per duty, captain, model and revision. It counts the stage outcomes that are kept,
    /// from the beginning every time, so the first pass after an upgrade fills in the history and a reclassified outcome
    /// moves with the next pass.
    /// </summary>
    public class EmployeeTrackRecordService
    {
        private const int _PageSize = 1000;

        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">The database is null.</exception>
        public EmployeeTrackRecordService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// Recompute the records of every tenant.
        /// </summary>
        /// <param name="halfLifeDays">Days after which an outcome counts half.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task RefreshAllAsync(int halfLifeDays, CancellationToken token = default)
        {
            foreach (TenantMetadata tenant in await _Database.Tenants.EnumerateAsync(token).ConfigureAwait(false))
                await RefreshAsync(tenant.Id, halfLifeDays, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Recompute the records of one tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="halfLifeDays">Days after which an outcome counts half.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">The tenant is missing.</exception>
        public async Task RefreshAsync(string tenantId, int halfLifeDays, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            DateTime now = DateTime.UtcNow;
            Dictionary<string, StageOutcome> outcomes = new Dictionary<string, StageOutcome>(StringComparer.Ordinal);
            StageOutcomeQuery query = new StageOutcomeQuery { TenantId = tenantId, IsEvaluation = false, ToUtc = now, MaxResults = _PageSize };
            while (true)
            {
                EnumerationResult<StageOutcome> result = await _Database.StageOutcomes.EnumerateAsync(query, token).ConfigureAwait(false);
                foreach (StageOutcome outcome in result.Objects) outcomes[outcome.Id] = outcome;
                if (!query.MoveNext(result)) break;
            }
            await _Database.EmployeeTrackRecords.ReplaceAsync(tenantId, Compute(tenantId, outcomes.Values, now, halfLifeDays), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Compute the records the outcomes of one tenant make. An outcome that names no employee id is left out.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="outcomes">Stage outcomes of every employee, so Judge verdicts can be charged to the reviewed work.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="halfLifeDays">Days after which an outcome counts half.</param>
        /// <returns>The records.</returns>
        /// <exception cref="ArgumentNullException">The outcomes are null.</exception>
        public static List<EmployeeTrackRecord> Compute(string tenantId, IReadOnlyCollection<StageOutcome> outcomes, DateTime nowUtc, int halfLifeDays)
        {
            if (outcomes == null) throw new ArgumentNullException(nameof(outcomes));
            int halfLife = Math.Max(1, halfLifeDays);
            Dictionary<string, EmployeeTrackRecord> records = new Dictionary<string, EmployeeTrackRecord>(StringComparer.Ordinal);
            foreach (AttributedOutcome attempt in AttributedOutcome.From(outcomes))
            {
                StageOutcome outcome = attempt.Outcome;
                if (String.IsNullOrEmpty(outcome.EmployeeId)) continue;
                DutyEnum duty = DutyResolver.Of(outcome);
                string key = String.Join("\n", outcome.EmployeeId, duty, outcome.CaptainId, attempt.ProfileKey, outcome.RevisionId);
                if (!records.TryGetValue(key, out EmployeeTrackRecord? record))
                {
                    record = new EmployeeTrackRecord
                    {
                        EmployeeId = outcome.EmployeeId, Duty = duty, CaptainId = outcome.CaptainId, ProfileKey = attempt.ProfileKey, RevisionId = outcome.RevisionId,
                        TenantId = tenantId, HalfLifeDays = halfLife, WeightedAtUtc = nowUtc, FirstOutcomeUtc = outcome.EndedUtc, LastOutcomeUtc = outcome.EndedUtc
                    };
                    records[key] = record;
                }
                Count(record, attempt, nowUtc, halfLife);
            }
            return records.Values.ToList();
        }

        private static void Count(EmployeeTrackRecord record, AttributedOutcome attempt, DateTime nowUtc, int halfLifeDays)
        {
            double weight = EmployeeOutcomeStats.Weight(attempt.Outcome.EndedUtc, nowUtc, halfLifeDays);
            record.Model ??= attempt.Outcome.Model;
            record.SampleCount++;
            record.SampleWeight += weight;
            if (attempt.Success) { record.SuccessCount++; record.SuccessWeight += weight; }
            if (attempt.NoOp) { record.NoOpCount++; record.NoOpWeight += weight; }
            if (attempt.ToolValid) { record.ToolValidCount++; record.ToolValidWeight += weight; }
            if (attempt.Repair) { record.RepairCount++; record.RepairWeight += weight; }
            foreach (StageOutcome review in attempt.Reviews)
            {
                double reviewWeight = EmployeeOutcomeStats.Weight(review.EndedUtc, nowUtc, halfLifeDays);
                record.JudgedCount++;
                record.JudgedWeight += reviewWeight;
                if (AttributedOutcome.Passed(review)) { record.JudgePassCount++; record.JudgePassWeight += reviewWeight; }
            }
            if (attempt.Outcome.EndedUtc < record.FirstOutcomeUtc) record.FirstOutcomeUtc = attempt.Outcome.EndedUtc;
            if (attempt.Outcome.EndedUtc > record.LastOutcomeUtc) record.LastOutcomeUtc = attempt.Outcome.EndedUtc;
        }
    }
}
