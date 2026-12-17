namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// A stage outcome that counts for the employee and the model that produced it, with what it counts as and the Judge
    /// verdicts on its work. Routing scores and the track record both come from here, so they agree on what counts.
    /// </summary>
    internal sealed class AttributedOutcome
    {
        internal StageOutcome Outcome { get; }

        internal string ProfileKey { get; }

        internal bool Success { get; }

        internal bool NoOp { get; }

        internal bool ToolValid { get; }

        internal bool Repair { get; }

        /// <summary>
        /// Reviews by a Judge that passed, need a revision or failed the work.
        /// </summary>
        internal List<StageOutcome> Reviews { get; } = new List<StageOutcome>();

        private AttributedOutcome(StageOutcome outcome, string profileKey)
        {
            Outcome = outcome;
            ProfileKey = profileKey;
            Success = outcome.Disposition == StageDispositionEnum.Completed && outcome.StageCheckStatus != StageCheckStatusEnum.Failed;
            NoOp = outcome.FailureKind == MissionFailureKindEnum.NoOp;
            ToolValid = outcome.SuspectedCause != FailureCauseEnum.ToolUse;
            Repair = outcome.Disposition == StageDispositionEnum.OutputRepair
                || (outcome.ContractRepairKind.HasValue && outcome.ContractRepairKind.Value != ContractRepairKindEnum.None);
        }

        internal static bool Passed(StageOutcome review)
        {
            return ModelScorecardService.ParseVerdict(review.JudgeVerdict) == JudgeVerdictEnum.Pass;
        }

        /// <summary>
        /// The outcomes that count, in the order given.
        /// </summary>
        /// <param name="outcomes">Stage outcomes of one tenant, of every employee, so Judge verdicts can be charged.</param>
        /// <returns>The outcomes that count.</returns>
        internal static List<AttributedOutcome> From(IReadOnlyCollection<StageOutcome> outcomes)
        {
            Dictionary<string, List<StageOutcome>> byMission = outcomes.GroupBy(o => o.MissionId, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
            List<AttributedOutcome> counted = new List<AttributedOutcome>();
            Dictionary<string, AttributedOutcome> byId = new Dictionary<string, AttributedOutcome>(StringComparer.Ordinal);
            foreach (StageOutcome outcome in outcomes)
            {
                if (String.IsNullOrWhiteSpace(outcome.EmployeeName)) continue;
                if (ModelScorecardService.ExclusionOf(outcome, null) != null) continue;
                string? profileKey = EmployeeOutcomeStats.ProfileKeyOf(outcome);
                if (profileKey == null) continue;
                AttributedOutcome attempt = new AttributedOutcome(outcome, profileKey);
                counted.Add(attempt);
                byId[outcome.Id] = attempt;
            }

            foreach (StageOutcome judge in outcomes)
            {
                if (DutyResolver.Of(judge) != DutyEnum.Judge) continue;
                if (judge.Disposition != StageDispositionEnum.Completed || String.IsNullOrWhiteSpace(judge.JudgeVerdict)) continue;
                if (judge.IsEvaluation || judge.SuspectedCause == FailureCauseEnum.NotTheModel) continue;
                if (String.IsNullOrEmpty(judge.ReviewedMissionId) || !byMission.TryGetValue(judge.ReviewedMissionId, out List<StageOutcome>? reviewedMission)) continue;
                JudgeVerdictEnum verdict = ModelScorecardService.ParseVerdict(judge.JudgeVerdict);
                if (verdict != JudgeVerdictEnum.Pass && verdict != JudgeVerdictEnum.NeedsRevision && verdict != JudgeVerdictEnum.Fail) continue;
                StageOutcome? reviewed = ModelScorecardService.ReviewedAttempt(reviewedMission, judge);
                if (reviewed != null && byId.TryGetValue(reviewed.Id, out AttributedOutcome? attempt)) attempt.Reviews.Add(judge);
            }
            return counted;
        }
    }
}
