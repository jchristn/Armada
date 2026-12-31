namespace Armada.Core.Services
{
    using System.Text;
    using System.Text.Json;
    using Armada.Core;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Schedules Judge-requested rework of earlier stages.
    /// </summary>
    internal sealed class MissionReworkService
    {
        /// <summary>
        /// Why no rework round was scheduled for a review whose blocking findings wait for a decision.
        /// </summary>
        internal const string InDispute = "Every blocking finding of this review is in dispute. The work goes on when a manager or a person has decided them.";

        #region Private-Members

        private readonly MissionServiceContext _Context;
        private readonly DatabaseDriver _Database;
        private readonly string _Header;
        private readonly LoggingModule _Logging;
        private readonly ArmadaSettings _Settings;

        /// <summary>Event recorded when a plan slice's landing conflict is sent back for rework (R17-5.13).</summary>
        internal const string LandingConflictReworkEvent = "mission.landing_conflict_rework";

        private const string _ReworkTitlePrefix = IntegrationBarrier.ReworkTitlePrefix;

        private const string _TieredUpMarker = IntegrationBarrier.TieredUpMarker;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="service">The mission service facade.</param>
        /// <param name="context">State and services shared by the mission services.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        internal MissionReworkService(MissionService service, MissionServiceContext context)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Database = context.Database;
            _Header = context.Header;
            _Logging = context.Logging;
            _Settings = context.Settings;
        }

        #endregion

        #region Internal-Methods

        internal async Task<bool> TryScheduleReworkAsync(Mission judge, CancellationToken token, Action<string>? onUnavailable = null,
            bool operatorRestart = false, Action<string>? onReviewerCreated = null, string? operatorGuidance = null, LandingConflictRework? landingConflict = null)
        {
            bool Unavailable(string reason) { onUnavailable?.Invoke(reason); return false; }
            if (String.IsNullOrEmpty(judge.VoyageId))
                return Unavailable("Automatic Judge rework is unavailable because the review is in no voyage. Dispatch the review in one voyage with the work, with parentKey naming it.");
            if (UpstreamId(judge) == null)
                return Unavailable("Automatic Judge rework is unavailable because the review names no work that it reviews. Dispatch it with parentKey naming the mission that did the work.");
            List<Mission> voyageMissions = await _Database.Missions.EnumerateByVoyageAsync(judge.VoyageId!, token).ConfigureAwait(false);
            Dictionary<string, Mission> byId = voyageMissions.ToDictionary(m => m.Id, StringComparer.Ordinal);

            // The Worker this Judge reviews, and how many rework rounds this chain has had.
            Mission? worker = null;
            Mission? previousJudge = null;
            int rounds = 0;
            int tierUps = 0;
            HashSet<string> workerChain = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (Mission? cursor = judge; cursor != null && UpstreamId(cursor) != null && seen.Add(cursor.Id);)
            {
                cursor = byId.TryGetValue(UpstreamId(cursor)!, out Mission? up) ? up : null;
                if (cursor == null) break;
                // The earlier review by the same kind of stage (the Judge, or the verifier that blocked), for stagnation.
                if (worker != null && previousJudge == null && LegacyPersonaDuties.Matches(cursor.EmployeeName, judge.EmployeeName)) previousJudge = cursor;
                if (DutyResolver.Of(cursor) != DutyEnum.Build) continue;
                if (worker == null) worker = cursor;
                workerChain.Add(cursor.Id);
                // In-place tier-ups (RS-5.6) and tiered-up rework rounds share the MaxTierUps budget.
                tierUps += cursor.TierUpCount;
                // A fresh Worker is the boundary of this implementation slice. Its dependency may be a
                // passing Judge from another Architect slice, whose rework budget is independent.
                if (!IntegrationBarrier.IsRework(cursor)) break;
                rounds++;
                if (IntegrationBarrier.IsTieredUpRework(cursor)) tierUps++;
            }

            if (worker == null) return Unavailable("Automatic Judge rework is unavailable because the reviewed Worker could not be found in the dependency chain.");

            // A rework repeats every stage between the work and its review. One that runs operations may have taken effect
            // already, so nothing repeats it but a person.
            HashSet<string> repeats = new HashSet<string>(StringComparer.Ordinal);
            for (Mission? stage = judge; stage != null && stage.Id != worker.Id && repeats.Add(stage.Id); stage = UpstreamId(stage) != null && byId.TryGetValue(UpstreamId(stage)!, out Mission? above) ? above : null)
            {
                if (RecoveryDecisionTable.RunsOnce(stage))
                    return Unavailable("Automatic rework is unavailable because it would run the stage of " + stage.EmployeeName + " (" + stage.Id + ") again: " + RecoveryDecisionTable.RunsOnceReason);
            }

            ReviewRoundGuard rounding = new ReviewRoundGuard(_Database, _Context.Lineages.Guard, new HandoffArtifactService(_Database, _Logging, _Context.Findings));
            bool automatic = !operatorRestart && landingConflict == null;
            if (automatic)
            {
                // AG-7.6: what both sides argue over is not worth another round. The decision starts the work again.
                if (await rounding.OnlyDisputesLeftAsync(judge, token).ConfigureAwait(false))
                    return Unavailable(InDispute);

                // AG-7.11: rounds that find the same in the same diff stop here, before another captain repeats them.
                GuardEvent? noProgress = await rounding.TestProgressAsync(judge, worker, byId, token).ConfigureAwait(false);
                if (noProgress != null) return Unavailable(noProgress.Detail);
            }

            // RS-5.5: JudgeReworkRounds, raised (never lowered) by the Worker captain's model profile.
            RecoveryPolicy reworkPolicy = await RecoveryPolicyResolver.ResolveForCaptainIdAsync(_Database, _Settings, worker.CaptainId, token).ConfigureAwait(false);
            reworkPolicy.JudgeReworkRounds = await rounding.RoundsSetAsync(judge, token).ConfigureAwait(false) ?? reworkPolicy.JudgeReworkRounds;

            // Give the Worker bounded rework, then move up the tier-up ladder one captain per round (RS-5.6), up to
            // MaxTierUps hops. Unchanged rejected work, or the same affected case reported again, switches earlier.
            // Tier-up also works in voyages with no planning stage. RS-5.10: RecoveryPolicyEngine makes the choice.
            string? tierUpTo = null;
            Mission? previousWorker = voyageMissions.FirstOrDefault(m => m.Id != worker.Id && DutyResolver.Of(m) == DutyEnum.Build
                && workerChain.Contains(m.Id) && !String.IsNullOrEmpty(m.CommitHash) && m.CommitHash == worker.CommitHash);
            string? currentCase = JudgeContract.AffectedCaseKey(StageSubmissionText.EffectiveOutput(judge));
            bool repeatedCase = previousJudge != null && currentCase != null
                && String.Equals(currentCase, JudgeContract.AffectedCaseKey(StageSubmissionText.EffectiveOutput(previousJudge)), StringComparison.Ordinal);
            RecoveryDecision decision = RecoveryPolicyEngine.Decide(new RecoveryFacts(RecoverySiteEnum.JudgeRejection)
            {
                OperatorRestart = operatorRestart,
                ReworkRounds = rounds,
                TierUps = tierUps,
                MaxTierUps = _Settings.MaxTierUps,
                ReworkSameCommit = previousWorker != null,
                ReworkRepeatedCase = repeatedCase ? currentCase : null,
                WorkerReadOnly = MissionModeContract.IsReadOnly(worker.Mode)
            }, reworkPolicy);
            if (decision.First.Action == RecoveryActionEnum.Fail)
            {
                if (automatic) await rounding.RoundsSpentAsync(judge, worker, rounds, false, token).ConfigureAwait(false);
                return Unavailable(decision.First.Reason ?? "Automatic Judge rework is unavailable.");
            }

            if (decision.First.Action == RecoveryActionEnum.TierUp)
            {
                string tierUpTrigger = decision.First.Reason + " ";
                if (await _Context.MissionCaptainRouter.HasStrictCaptainOverrideAsync(worker, token).ConfigureAwait(false))
                {
                    if (automatic) await rounding.RoundsSpentAsync(judge, worker, rounds, rounds > 0, token).ConfigureAwait(false);
                    return Unavailable(tierUpTrigger + "Strict captain selection prevents automatic tier-up; no captain substitution was made.");
                }

                Captain? alternative = await CaptainTierUpSelector.SelectAsync(_Database, worker, worker.CaptainId, voyageMissions, token).ConfigureAwait(false);
                if (alternative == null && automatic) await rounding.RoundsSpentAsync(judge, worker, rounds, rounds > 0, token).ConfigureAwait(false);
                if (alternative == null) return Unavailable(tierUpTrigger + "No eligible Worker captain is available for Judge-requested tier-up: none on a higher rung of the Worker employee's tier-up ladder or, with no ladder, with a higher tier. Check captain availability, scope, tier, employee priorities and the tier-up ladder.");
                tierUpTo = alternative.Id;
            }

            int round = rounds + 1;
            string baseTitle = worker.Title.Replace(" [" + (worker.EmployeeName ?? LegacyPersonaDuties.Worker) + "]", "", StringComparison.Ordinal);
            if (baseTitle.StartsWith(_ReworkTitlePrefix, StringComparison.Ordinal))
            {
                int colon = baseTitle.IndexOf(": ", StringComparison.Ordinal);
                if (colon > 0) baseTitle = baseTitle.Substring(colon + 2);
            }

            // The task without earlier handoffs or an earlier round's rework section (a later round restates its own).
            string taskSpec = ReworkPromptBuilder.StripSection(worker.Description);
            Mission rework = new Mission(_ReworkTitlePrefix + round + (tierUpTo != null ? _TieredUpMarker : "") + ": " + baseTitle,
                // Numbered demands, one per line; the reviewer's findings are filled in from its handoff artifact at launch.
                taskSpec + (landingConflict != null
                    ? ReworkPromptBuilder.BuildLandingConflictSection(round, landingConflict.TargetBranch, landingConflict.ConflictedFiles)
                    : ReworkPromptBuilder.BuildSection(round, judge.EmployeeName))
                + (String.IsNullOrWhiteSpace(operatorGuidance) ? String.Empty : "\n\n## Operator restart guidance\n" + operatorGuidance!.Trim() + "\n"));
            rework.TenantId = judge.TenantId;
            rework.UserId = judge.UserId;
            rework.VoyageId = judge.VoyageId;
            rework.VesselId = judge.VesselId;
            rework.IsEvaluation = judge.IsEvaluation;
            rework.WorkerEnvelope = worker.WorkerEnvelope ?? judge.WorkerEnvelope;
            await new StageEmployeeResolver(_Database).AssignBuildAsync(rework, worker, token).ConfigureAwait(false);
            rework.ReworkRound = round;
            rework.ReworkTieredUp = tierUpTo != null;
            rework.Tier = worker.Tier;
            rework.WaitForVoyageWorkers = worker.WaitForVoyageWorkers;
            rework.RequestedCaptainId = tierUpTo;
            // A tiered-up rework is pinned to its captain; otherwise it keeps the Worker's target (ML-5.10).
            if (tierUpTo == null) CopyCaptainTarget(worker, rework);
            rework.DependsOnMissionId = judge.Id;
            rework.RequiresReview = false;
            // The whole chain (rework, repeated stages, new reviewer, re-pointed later stages) is written in one
            // transaction, so an interruption can never leave later stages waiting on the rejected review (L8).
            List<Mission> chain = new List<Mission> { rework };

            // Repeat the actual verification stages between this slice's Worker and Judge. Rework must
            // not silently downgrade FullPipeline to Reviewed. Use the original contract, not stale excerpts.
            List<Mission> verificationStages = new List<Mission>();
            Mission? prior = judge;
            HashSet<string> stageIds = new HashSet<string>(StringComparer.Ordinal);
            while (UpstreamId(prior) != null && stageIds.Add(prior.Id)
                && byId.TryGetValue(UpstreamId(prior)!, out Mission? preceding) && preceding.Id != worker.Id)
            {
                verificationStages.Add(preceding);
                prior = preceding;
            }
            verificationStages.Reverse();
            string reworkParentId = rework.Id;
            foreach (Mission original in verificationStages)
            {
                Mission repeated = new Mission("[" + original.EmployeeName + "] Rework " + round + ": " + baseTitle, taskSpec);
                repeated.TenantId = original.TenantId;
                repeated.UserId = original.UserId;
                repeated.VoyageId = original.VoyageId;
                repeated.VesselId = original.VesselId;
                repeated.IsEvaluation = original.IsEvaluation;
                repeated.WorkerEnvelope = original.WorkerEnvelope;
                repeated.CopyEmployeeFrom(original);
                repeated.Mode = original.Mode;
                repeated.WorkspaceKind = original.WorkspaceKind;
                repeated.Tier = original.Tier;
                repeated.RequestedCaptainId = original.RequestedCaptainId;
                CopyCaptainTarget(original, repeated);
                repeated.DependsOnMissionId = reworkParentId;
                repeated.RequiresReview = original.RequiresReview;
                repeated.ReviewDenyAction = original.ReviewDenyAction;
                repeated.CopyStageTimeSettingsFrom(original);
                chain.Add(repeated);
                reworkParentId = repeated.Id;
            }

            bool reviewerIsJudge = DutyResolver.Of(judge) == DutyEnum.Judge;
            Mission nextJudge = new Mission(reviewerIsJudge
                ? "[" + judge.EmployeeName + "] Review rework " + round + ": " + baseTitle
                : "[" + judge.EmployeeName + "] Rework " + round + ": " + baseTitle, taskSpec);
            nextJudge.TenantId = judge.TenantId;
            nextJudge.UserId = judge.UserId;
            nextJudge.VoyageId = judge.VoyageId;
            nextJudge.VesselId = judge.VesselId;
            nextJudge.IsEvaluation = judge.IsEvaluation;
            nextJudge.WorkerEnvelope = judge.WorkerEnvelope;
            nextJudge.CopyEmployeeFrom(judge);
            nextJudge.Tier = judge.Tier;
            CopyCaptainTarget(judge, nextJudge);
            nextJudge.DependsOnMissionId = reworkParentId;
            nextJudge.RequiresReview = judge.RequiresReview;
            nextJudge.ReviewDenyAction = judge.ReviewDenyAction;
            nextJudge.CopyStageTimeSettingsFrom(judge);
            chain.Add(nextJudge);

            // The stages after this reviewer (Recorder, landing) now follow the new one.
            List<MissionDependencyUpdate> repointed = voyageMissions.Where(m => m.DependsOnMissionId == judge.Id)
                .Select(m => new MissionDependencyUpdate(m.Id, nextJudge.Id)).ToList();
            // RS-6.9: the rework Worker reads this review's handoff artifact; store it before the chain can be dispatched.
            await new HandoffArtifactService(_Database, _Logging, _Context.Findings).StoreForHandoffAsync(judge, token).ConfigureAwait(false);
            LineageContext.Inherit(judge, chain);
            await _Database.Missions.CreateChainAsync(chain, repointed, token).ConfigureAwait(false);
            await _Context.Lineages.CountAsync(LineageContext.Of(judge), chain.Count, 0, token).ConfigureAwait(false);
            onReviewerCreated?.Invoke(nextJudge.Id);

            _Logging.Info(_Header + "judge " + judge.Id + ": rework round " + round + " as Worker mission " + rework.Id + ", re-review " + nextJudge.Id
                + (tierUpTo != null ? "; tiering up to " + tierUpTo + ": " + decision.First.Reason : ""));
            if (landingConflict != null) landingConflict.ReworkMissionId = rework.Id;
            return true;
        }

        /// <summary>
        /// R17-5.13: send a plan slice whose landing conflicted in the merge queue back for a rework round on its own
        /// branch (rework Worker, the slice's verification stages again, then a new review), instead of failing it. Only
        /// for the last stage of a slice of an Architect's plan that is WorkProduced and has a reviewed Worker above it;
        /// the rework budget and tier-up ladder are the Judge rework's. Returns false, leaving the caller to fail the
        /// landing, when the mission is not such a slice or no rework round is left.
        /// </summary>
        internal async Task<bool> TryScheduleLandingConflictReworkAsync(Mission mission, LandingConflictRework conflict, CancellationToken token)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (conflict == null) throw new ArgumentNullException(nameof(conflict));
            if (mission.Status != MissionStatusEnum.WorkProduced || String.IsNullOrEmpty(mission.VoyageId)) return false;
            List<Mission> voyageMissions = await _Database.Missions.EnumerateByVoyageAsync(mission.VoyageId!, token).ConfigureAwait(false);
            Mission? root = IntegrationBarrier.SliceRoot(mission, voyageMissions);
            if (root == null || String.IsNullOrEmpty(root.ArchitectSourceMissionId) || root.Id == mission.Id) return false;

            string? unavailable = null;
            bool scheduled = await TryScheduleReworkAsync(mission, token, reason => unavailable = reason, landingConflict: conflict).ConfigureAwait(false);
            if (!scheduled)
            {
                _Logging.Info(_Header + "landing conflict on mission " + mission.Id + " not reworked: " + (unavailable ?? "no rework round available"));
                return false;
            }

            // The stage that tried to land still holds a worktree on the slice's branch, and git checks a branch out in one
            // worktree only, so the rework could never start. Its work is committed on the branch, which the rework continues.
            if (!String.IsNullOrEmpty(mission.DockId))
            {
                try
                {
                    await _Context.Docks.ReclaimAsync(mission.DockId!, mission.TenantId, token,
                        forceReason: "landing conflict sent back for rework " + conflict.ReworkMissionId + "; the commit stays on branch " + mission.BranchName).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "could not release dock " + mission.DockId + " of mission " + mission.Id + " for its conflict rework: " + ex.Message);
                }
            }

            // As after a Judge's rejection: the handoff gives the rework Worker the slice's branch and the review's context.
            await _Context.MissionHandoffService.TryHandoffToNextStageAsync(mission, token).ConfigureAwait(false);
            // No status changed (the slice's last stage stays WorkProduced), so nothing else wakes the dispatcher for the rework.
            _Context.MissionWaitCoordinator.RequestDispatch();

            LandingConflictReworkPayload payload = new LandingConflictReworkPayload
            {
                MergeEntryId = conflict.MergeEntryId,
                TargetBranch = conflict.TargetBranch,
                ConflictedFiles = conflict.ConflictedFiles.Take(CollectionLimits.MaxConfigItems).ToList(),
                ReworkMissionId = conflict.ReworkMissionId
            };
            try
            {
                ArmadaEvent evt = new ArmadaEvent(LandingConflictReworkEvent, "Landing conflict sent back for rework: " + mission.Title);
                evt.TenantId = mission.TenantId;
                evt.UserId = mission.UserId;
                evt.EntityType = "mission";
                evt.EntityId = mission.Id;
                evt.CaptainId = mission.CaptainId;
                evt.MissionId = mission.Id;
                evt.VesselId = mission.VesselId;
                evt.VoyageId = mission.VoyageId;
                evt.Payload = JsonSerializer.Serialize(payload);
                await _Database.Events.CreateAsync(evt, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not record " + LandingConflictReworkEvent + " for mission " + mission.Id + ": " + ex.Message);
            }
            return true;
        }

        #endregion

        #region Private-Methods

        // The stage before it in its pipeline, or the mission it was dispatched under with parentKey.
        private static string? UpstreamId(Mission mission)
        {
            if (!String.IsNullOrEmpty(mission.DependsOnMissionId)) return mission.DependsOnMissionId;
            return String.IsNullOrEmpty(mission.ParentMissionId) ? null : mission.ParentMissionId;
        }

        private static bool IsAncestorOf(Mission candidate, Mission descendant, Dictionary<string, Mission> byId)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (Mission? cursor = descendant; cursor != null && !String.IsNullOrEmpty(cursor.DependsOnMissionId) && seen.Add(cursor.Id);)
            {
                if (cursor.DependsOnMissionId == candidate.Id) return true;
                cursor = byId.TryGetValue(cursor.DependsOnMissionId!, out Mission? up) ? up : null;
            }

            return false;
        }

        private static void CopyCaptainTarget(Mission from, Mission to)
        {
            to.CaptainTarget = from.CaptainTarget?.Copy();
            to.CaptainTargetSource = from.CaptainTarget == null ? null : from.CaptainTargetSource;
        }

        #endregion
    }
}
