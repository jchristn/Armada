namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Per model profile and employee results from stage outcomes, each attempt weighted by its age with a half-life
    /// (RS-8.6). Uses the scorecard's attribution rules: evaluation attempts, attempts marked NotTheModel, infrastructure,
    /// operator and runtime environment failures and unsettled attempts are not counted, and a Judge verdict is charged to
    /// the attempt whose work it reviewed. Side-effect free.
    /// </summary>
    public static class EmployeeOutcomeStats
    {
        #region Public-Methods

        /// <summary>
        /// The dictionary key of a profile and employee.
        /// </summary>
        /// <param name="profileKey">Model profile identity key.</param>
        /// <param name="employee">Employee name.</param>
        /// <returns>The key.</returns>
        public static string Key(string profileKey, string? employee)
        {
            return (profileKey ?? "") + "\n" + LegacyPersonaDuties.NormalizeName(employee).ToLowerInvariant();
        }

        /// <summary>
        /// The weight of an attempt that ended at a time: 1 now, one half after one half-life.
        /// </summary>
        /// <param name="endedUtc">When the attempt ended.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="halfLifeDays">Half-life in days (at least 1).</param>
        /// <returns>The weight, 0 to 1.</returns>
        public static double Weight(DateTime endedUtc, DateTime nowUtc, int halfLifeDays)
        {
            double age = (nowUtc.ToUniversalTime() - endedUtc.ToUniversalTime()).TotalDays;
            if (age < 0) age = 0;
            return Math.Pow(0.5, age / Math.Max(1, halfLifeDays));
        }

        /// <summary>
        /// Compute the scores of every (profile, employee) pair the outcomes cover.
        /// </summary>
        /// <param name="outcomes">Stage outcomes of one tenant (every employee, so Judge verdicts can be charged).</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="halfLifeDays">Half-life in days.</param>
        /// <returns>Scores by <see cref="Key"/>.</returns>
        /// <exception cref="ArgumentNullException">The outcomes are null.</exception>
        public static Dictionary<string, EmployeeOutcomeScore> Compute(IEnumerable<StageOutcome> outcomes, DateTime nowUtc, int halfLifeDays)
        {
            if (outcomes == null) throw new ArgumentNullException(nameof(outcomes));
            List<StageOutcome> all = outcomes.Where(o => o != null).ToList();
            Dictionary<string, Accumulator> sums = new Dictionary<string, Accumulator>(StringComparer.Ordinal);
            foreach (AttributedOutcome attempt in AttributedOutcome.From(all))
            {
                string employee = LegacyPersonaDuties.NormalizeName(attempt.Outcome.EmployeeName);
                string key = Key(attempt.ProfileKey, employee);
                if (!sums.TryGetValue(key, out Accumulator? sum))
                {
                    sum = new Accumulator { ProfileKey = attempt.ProfileKey, EmployeeName = employee };
                    sums[key] = sum;
                }
                double w = Weight(attempt.Outcome.EndedUtc, nowUtc, halfLifeDays);
                sum.Samples++;
                sum.Weight += w;
                if (attempt.Success) sum.Success += w;
                if (attempt.NoOp) sum.NoOp += w;
                if (attempt.ToolValid) sum.ToolValid += w;
                if (attempt.Repair) sum.Repair += w;
                foreach (StageOutcome review in attempt.Reviews)
                {
                    double reviewWeight = Weight(review.EndedUtc, nowUtc, halfLifeDays);
                    sum.JudgeWeight += reviewWeight;
                    if (AttributedOutcome.Passed(review)) sum.JudgePass += reviewWeight;
                }
            }

            Dictionary<string, EmployeeOutcomeScore> scores = new Dictionary<string, EmployeeOutcomeScore>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, Accumulator> entry in sums)
            {
                Accumulator sum = entry.Value;
                EmployeeOutcomeScore score = new EmployeeOutcomeScore { ProfileKey = sum.ProfileKey, EmployeeName = sum.EmployeeName, Samples = sum.Samples };
                if (sum.Weight > 0)
                {
                    score.SuccessRate = sum.Success / sum.Weight;
                    score.NoOpRate = sum.NoOp / sum.Weight;
                    score.ToolCallValidity = sum.ToolValid / sum.Weight;
                    score.RepairRate = sum.Repair / sum.Weight;
                }
                if (sum.JudgeWeight > 0) score.JudgePassRate = sum.JudgePass / sum.JudgeWeight;
                List<double> parts = new List<double>();
                if (score.SuccessRate.HasValue) parts.Add(score.SuccessRate.Value);
                if (score.JudgePassRate.HasValue) parts.Add(score.JudgePassRate.Value);
                if (score.NoOpRate.HasValue) parts.Add(1 - score.NoOpRate.Value);
                if (score.ToolCallValidity.HasValue) parts.Add(score.ToolCallValidity.Value);
                if (score.RepairRate.HasValue) parts.Add(1 - score.RepairRate.Value);
                score.Score = parts.Count == 0 ? 0 : parts.Average();
                scores[entry.Key] = score;
            }
            return scores;
        }

        /// <summary>
        /// The model profile identity key of an attempt, or null when it records no runtime.
        /// </summary>
        /// <param name="outcome">Stage outcome.</param>
        /// <returns>The key, or null.</returns>
        public static string? ProfileKeyOf(StageOutcome outcome)
        {
            ModelProfileObservation? observation = ModelProfileService.ObservationFrom(outcome);
            if (observation == null) return null;
            return ModelProfileRules.IdentityKey(outcome.TenantId, ModelProfileRules.IdentityOf(observation));
        }

        #endregion

        #region Private-Types

        private sealed class Accumulator
        {
            public string ProfileKey { get; set; } = "";
            public string EmployeeName { get; set; } = "";
            public int Samples { get; set; } = 0;
            public double Weight { get; set; } = 0;
            public double Success { get; set; } = 0;
            public double NoOp { get; set; } = 0;
            public double ToolValid { get; set; } = 0;
            public double Repair { get; set; } = 0;
            public double JudgeWeight { get; set; } = 0;
            public double JudgePass { get; set; } = 0;
        }

        #endregion
    }
}
