namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The guards on the rounds between a reviewer and a builder (AG-7.11): rounds that change nothing, and more rounds than allowed.
    /// They apply to work that an executive runs or an agent handed on, as every guard does.
    /// </summary>
    internal sealed class ReviewRoundGuard
    {
        private readonly DatabaseDriver _Database;
        private readonly LoopGuard _Guard;
        private readonly HandoffArtifactService _Artifacts;

        internal ReviewRoundGuard(DatabaseDriver database, LoopGuard guard, HandoffArtifactService artifacts)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Guard = guard ?? throw new ArgumentNullException(nameof(guard));
            _Artifacts = artifacts ?? throw new ArgumentNullException(nameof(artifacts));
        }

        // The review rounds a person set for the tenant or a team, or null when only the server's setting applies.
        internal async Task<int?> RoundsSetAsync(Mission judge, CancellationToken token)
        {
            GuardLimitInForce limit = (await _Guard.Policy.ReadAsync(judge.TenantId, judge.EmployeeId, null, token).ConfigureAwait(false)).Find(l => l.Setting == GuardSettingCatalog.ReviewRounds)!;
            return limit.Source == GuardLimitScopeEnum.Server ? null : (int)limit.Limit;
        }

        // A trip when the newest rounds of this review have the same fingerprint.
        internal async Task<GuardEvent?> TestProgressAsync(Mission judge, Mission worker, Dictionary<string, Mission> byId, CancellationToken token)
        {
            if (!await AppliesAsync(judge, token).ConfigureAwait(false)) return null;
            string? newest = await FingerprintAsync(judge, worker, token).ConfigureAwait(false);
            if (newest == null) return null;
            int same = 1;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal) { judge.Id };
            for (Mission? at = worker; at != null && IntegrationBarrier.IsRework(at);)
            {
                // A rework depends on the review that asked for it, which judged an earlier builder.
                Mission? review = Before(at, byId, seen);
                Mission? built = review;
                while (built != null && DutyResolver.Of(built) != DutyEnum.Build) built = Before(built, byId, seen);
                if (review == null || built == null || await FingerprintAsync(review, built, token).ConfigureAwait(false) != newest) break;
                same++;
                at = built;
            }

            if (same < 2) return null;
            await _Artifacts.StoreForHandoffAsync(judge, token).ConfigureAwait(false);
            return await _Guard.TestAsync(Check(GuardEnum.NoProgress, judge, worker, same, "The last " + same + " review rounds found the same and judged the same diff."), token).ConfigureAwait(false);
        }

        // Whether this review objects only to answers that it turned into disputes, and finds nothing else that blocks.
        internal async Task<bool> OnlyDisputesLeftAsync(Mission judge, CancellationToken token)
        {
            FindingContract contract = new FindingContract(_Database);
            List<Finding> argued = await contract.ToVerifyAsync(judge, token).ConfigureAwait(false);
            if (!argued.Any(f => f.Severity == HandoffFindingSeverityEnum.Blocking && FindingStates.AfterObjection(f.Disposition) == FindingStateEnum.Disputed)) return false;
            await _Artifacts.StoreForHandoffAsync(judge, token).ConfigureAwait(false);
            List<Finding> left = (await contract.RaisedAboutSameWorkAsync(judge, token).ConfigureAwait(false)).Where(f => f.Severity == HandoffFindingSeverityEnum.Blocking).ToList();
            return left.Any(f => f.State == FindingStateEnum.Disputed) && !left.Any(f => FindingStates.AwaitsAnswer(f.State));
        }

        // Records the trip when the work has had every round it gets. With stuck, the rounds ended before the limit because the review
        // keeps finding the same and nobody else can take the work, which is as much an end.
        internal async Task RoundsSpentAsync(Mission judge, Mission worker, int rounds, bool stuck, CancellationToken token)
        {
            if (!await AppliesAsync(judge, token).ConfigureAwait(false)) return;
            // The findings of this last round are what the dispute is about.
            await _Artifacts.StoreForHandoffAsync(judge, token).ConfigureAwait(false);
            GuardCheck check = Check(GuardEnum.ReviewRounds, judge, worker, rounds + 1, "The work was reworked " + rounds + " times and " + (judge.EmployeeName ?? "its reviewer") + " still rejects it."
                + (stuck ? " No other captain can take it." : ""));
            check.Always = stuck;
            await _Guard.TestAsync(check, token).ConfigureAwait(false);
        }

        private static GuardCheck Check(GuardEnum guard, Mission judge, Mission worker, long used, string detail)
        {
            return new GuardCheck
            {
                Guard = guard, TenantId = judge.TenantId, EmployeeId = worker.EmployeeId, OtherEmployeeId = judge.EmployeeId, LineageId = judge.LineageId, Subject = worker.Id, Used = used, Detail = detail
            };
        }

        private static Mission? Before(Mission mission, Dictionary<string, Mission> byId, HashSet<string> seen)
        {
            return !String.IsNullOrEmpty(mission.DependsOnMissionId) && seen.Add(mission.DependsOnMissionId) && byId.TryGetValue(mission.DependsOnMissionId, out Mission? before) ? before : null;
        }

        private async Task<bool> AppliesAsync(Mission judge, CancellationToken token)
        {
            if (String.IsNullOrEmpty(judge.LineageId)) return false;
            return judge.Hop > 0 || (await _Database.Lineages.ReadAsync(judge.LineageId, token).ConfigureAwait(false))?.RootEmployeeId != null;
        }

        private async Task<string?> FingerprintAsync(Mission review, Mission built, CancellationToken token)
        {
            HandoffArtifact found = await _Artifacts.ReadForLaunchAsync(review, token).ConfigureAwait(false);
            return ReviewRoundFingerprint.Of(found.Findings, StageSubmissionText.EffectiveOutput(review), String.IsNullOrWhiteSpace(built.DiffSnapshot) ? built.CommitHash : built.DiffSnapshot);
        }
    }
}
