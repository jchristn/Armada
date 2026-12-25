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
    /// Hands a finished pipeline stage to the next stage and settles voyages and dependent stages.
    /// </summary>
    internal sealed class MissionHandoffService
    {
        #region Private-Members

        private readonly MissionService _Service;
        private readonly MissionServiceContext _Context;
        private readonly DatabaseDriver _Database;
        private readonly IGitService? _Git;
        private readonly string _Header;
        private readonly LoggingModule _Logging;
        private readonly ArmadaSettings _Settings;

        // Produced missions whose refused handoff was already warned about, so each warns once.
        private readonly MissionFlagSet _RefusedHandoffWarnings = new MissionFlagSet();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="service">The mission service facade.</param>
        /// <param name="context">State and services shared by the mission services.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        internal MissionHandoffService(MissionService service, MissionServiceContext context)
        {
            _Service = service ?? throw new ArgumentNullException(nameof(service));
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Database = context.Database;
            _Git = context.Git;
            _Header = context.Header;
            _Logging = context.Logging;
            _Settings = context.Settings;
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Determine whether a dependent pipeline mission has had upstream handoff context applied.
        /// The handoff path stamps the downstream mission with the dependency's branch name,
        /// so branch equality is used as the minimum readiness signal before launch.
        /// </summary>
        internal static bool IsPipelineHandoffPrepared(Mission mission, Mission dependency)
        {
            if (mission == null || dependency == null) return false;
            if (String.IsNullOrEmpty(mission.DependsOnMissionId)) return true;

            if (DutyResolver.Of(dependency) == DutyEnum.Plan)
            {
                return String.Equals(mission.ArchitectSourceMissionId, dependency.Id, StringComparison.Ordinal);
            }

            // If the dependency never had a branch, there is no stronger handoff signal
            // available here; fall back to allowing assignment.
            if (String.IsNullOrEmpty(dependency.BranchName)) return true;

            return String.Equals(mission.BranchName, dependency.BranchName, StringComparison.Ordinal);
        }

        /// <inheritdoc />
        internal async Task<int> SettleStagesBehindFailedDependenciesAsync(CancellationToken token = default)
        {
            List<Mission> pending = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.Pending, token).ConfigureAwait(false);
            HashSet<string> settled = new HashSet<string>(StringComparer.Ordinal);
            foreach (Mission stage in pending.Where(m => !String.IsNullOrEmpty(m.DependsOnMissionId) && !String.IsNullOrEmpty(m.VoyageId)))
            {
                if (settled.Contains(stage.DependsOnMissionId!)) continue;
                Mission? dependency = await _Database.Missions.ReadAsync(stage.DependsOnMissionId!, token).ConfigureAwait(false);
                if (dependency == null) continue;
                // Work of another voyage is not a stage of this pipeline; EndedDependencyRelease settles it.
                if (!String.Equals(dependency.VoyageId, stage.VoyageId, StringComparison.Ordinal)) continue;
                if (dependency.Status != MissionStatusEnum.Failed && dependency.Status != MissionStatusEnum.LandingFailed && dependency.Status != MissionStatusEnum.Cancelled) continue;
                settled.Add(dependency.Id);
                _Logging.Warn(_Header + "mission " + dependency.Id + " ended " + dependency.Status + " without settling the stages after it; settling them now");
                await CancelDependentPipelineStagesAsync(dependency, token).ConfigureAwait(false);
                await UpdateVoyageTerminalStatusAsync(dependency.VoyageId, token).ConfigureAwait(false);
            }
            return settled.Count;
        }

        /// <summary>
        /// Recover pipeline handoffs that dangled: a mission reached WorkProduced but its Pending downstream stage was never
        /// prepared (branch and context not copied), so it could never be dispatched. Re-drives the handoff for any such
        /// mission. An Architect is reconciled against its own plan instead (an interrupted fan-out is finished without
        /// creating anything twice). Returns the number re-driven.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Count of missions whose handoff was re-driven.</returns>
        internal async Task<int> RecoverDanglingHandoffsAsync(CancellationToken token = default)
        {
            int redriven = 0;
            List<Mission> workProduced = await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.WorkProduced, token).ConfigureAwait(false);

            foreach (Mission produced in workProduced)
            {
                if (String.IsNullOrEmpty(produced.VoyageId)) continue;
                // Its checks are not over: InterruptedCompletions runs them, and the handoff after them.
                if (await _Context.InterruptedCompletions.IsOpenAsync(produced.Id, token).ConfigureAwait(false)) continue;
                if (DutyResolver.Of(produced) == DutyEnum.Plan)
                {
                    try
                    {
                        if (await _Context.ArchitectFanOutService.TryRecoverArchitectFanOutAsync(produced, token).ConfigureAwait(false)) redriven++;
                    }
                    catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                    {
                        _Logging.Warn(_Header + "error recovering the fan-out of Architect mission " + produced.Id + ": " + ex.ToString());
                    }
                    continue;
                }

                // A completion still being processed prepares its own handoff; re-driving it here would run the handoff twice.
                if (_Service.IsCompletionInFlight(produced.Id)) continue;

                List<Mission> voyageMissions = await _Database.Missions.EnumerateByVoyageAsync(produced.VoyageId, token).ConfigureAwait(false);
                List<Mission> pendingDependents = voyageMissions
                    .Where(m => m.DependsOnMissionId == produced.Id && m.Status == MissionStatusEnum.Pending)
                    .ToList();
                if (pendingDependents.Count == 0) continue;

                bool anyUnprepared = pendingDependents.Any(dep => !IsPipelineHandoffPrepared(dep, produced));
                if (!anyUnprepared) continue;

                // Recovery never bypasses the gates completion applies: a Judge's work moves on only with a substantiated PASS.
                // The rework of a rejected review is no step forward: it is how the work goes back, and it needs the branch too.
                // A person who approved the stage decided over its verdict.
                if (DutyResolver.Of(produced) == DutyEnum.Judge
                    && !(produced.RequiresReview && produced.ReviewedUtc.HasValue)
                    && !pendingDependents.All(m => m.ReworkRound > 0 && DutyResolver.Of(m) == DutyEnum.Build)
                    && (JudgeVerdictParser.Parse(StageSubmissionText.EffectiveOutput(produced)) != JudgeVerdictEnum.Pass || !_Context.StageCompletionHandler.TryValidateJudgePassOutput(StageSubmissionText.EffectiveOutput(produced), out _)))
                {
                    // Recovery runs every health cycle; say this once per mission, not every few seconds.
                    if (_RefusedHandoffWarnings.TrySetFirst(produced.Id))
                        _Logging.Warn(_Header + "not re-driving handoff for Judge mission " + produced.Id + ": its recorded output is not a substantiated PASS");
                    continue;
                }

                _Logging.Warn(_Header + "re-driving dangling pipeline handoff for WorkProduced mission " + produced.Id +
                    " (" + pendingDependents.Count + " pending dependent(s) not prepared)");
                try
                {
                    await TryHandoffToNextStageAsync(produced, token).ConfigureAwait(false);
                    Mission? afterHandoff = await _Database.Missions.ReadAsync(produced.Id, token).ConfigureAwait(false);
                    if (afterHandoff?.Status == MissionStatusEnum.Failed)
                    {
                        await CancelDependentPipelineStagesAsync(afterHandoff, token).ConfigureAwait(false);
                        await UpdateVoyageTerminalStatusAsync(afterHandoff.VoyageId, token).ConfigureAwait(false);
                    }
                    redriven++;
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "error re-driving handoff for mission " + produced.Id + ": " + ex.ToString());
                }
            }

            return redriven;
        }

        internal async Task<bool> TryHandoffToNextStageAsync(Mission completedMission, CancellationToken token)
        {
            if (String.IsNullOrEmpty(completedMission.VoyageId)) return false;

            // Find missions that depend on this completed mission
            List<Mission> voyageMissions = await _Database.Missions.EnumerateByVoyageAsync(completedMission.VoyageId, token).ConfigureAwait(false);
            List<Mission> dependentMissions = voyageMissions.Where(m =>
                m.DependsOnMissionId == completedMission.Id &&
                m.Status == MissionStatusEnum.Pending).ToList();

            if (dependentMissions.Count == 0) return false;

            // Special handling for Architect stage: parse output into new missions
            if (DutyResolver.Of(completedMission) == DutyEnum.Plan)
            {
                // A single valid plan outside a closed armada-plan fence is re-fenced (appended below the original output)
                // instead of being sent back for a format repair; two plan blocks or an invalid plan are never repaired.
                // RS-6.2: the plan is read once, from a submitted plan when there is one, and handed to the fan-out.
                ArchitectPlanParseResult planResult = ArchitectPlanParser.Parse(StageSubmissionText.EffectiveOutput(completedMission), _Settings.Concurrency.MaxHierarchyDepth);
                if (planResult.Status == ArchitectPlanParseStatusEnum.NoPlanFound
                    && await _Context.OutputRepairService.TryRepairArchitectPlanAsync(completedMission, token).ConfigureAwait(false))
                    planResult = ArchitectPlanParser.Parse(StageSubmissionText.EffectiveOutput(completedMission), _Settings.Concurrency.MaxHierarchyDepth);

                string? planError = planResult.Error;
                List<ParsedArchitectMission> parsed = planError == null ? _Context.ArchitectFanOutService.ParseArchitectOutput(completedMission, planResult.Plan) : new List<ParsedArchitectMission>();
                planError ??= _Context.ArchitectFanOutService.ValidateArchitectHierarchy(parsed);

                // RS-6.4: a plan that exists but breaks the contract (invalid JSON, a rejected field, a bad hierarchy) first
                // gets one format-only turn that restates it with the parser's errors. A missing plan is never restated
                // (narration is not inferred into missions), and an oversized plan must be split, not reformatted.
                if (planError != null && planResult.Status != ArchitectPlanParseStatusEnum.NoPlanFound
                    && planResult.Status != ArchitectPlanParseStatusEnum.TooLarge
                    && await _Context.OutputRepairService.TryFormatRepairArchitectPlanAsync(completedMission, null, planError,
                        planResult.Errors.Count > 0 ? planResult.Errors : new List<string> { planError }, token).ConfigureAwait(false))
                {
                    planResult = ArchitectPlanParser.Parse(completedMission.AgentOutput, _Settings.Concurrency.MaxHierarchyDepth);
                    planError = planResult.Error;
                    parsed = planError == null ? _Context.ArchitectFanOutService.ParseArchitectOutput(completedMission) : new List<ParsedArchitectMission>();
                    planError ??= _Context.ArchitectFanOutService.ValidateArchitectHierarchy(parsed);
                }

                if (planError != null)
                {
                    if (await _Context.OutputRepairService.TryScheduleOutputRepairAsync(completedMission, planError, token).ConfigureAwait(false))
                        return false;

                    await FailPlanAsync(completedMission, planError, "Architect plan error: " + planError, token).ConfigureAwait(false);
                    return false;
                }
                // R17-5.4: a plan over its slice cap goes back once through output repair with the reason; a second
                // over-cap plan (or one that cannot be sent back) is accepted with a warning event, because refusing work
                // over a size guess would be worse than a slow voyage.
                if (parsed.Count > 0)
                {
                    SliceCapVerdict capVerdict = await _Context.ArchitectSizingService.CheckPlanAsync(completedMission, Math.Max(planResult.SliceCount, parsed.Count), token).ConfigureAwait(false);
                    if (capVerdict.Decision == SliceCapDecisionEnum.Bounce)
                    {
                        if (await _Context.OutputRepairService.TryScheduleOutputRepairAsync(completedMission, capVerdict.Reason!, token).ConfigureAwait(false))
                        {
                            _Logging.Info(_Header + "architect mission " + completedMission.Id + " sent back once: " + capVerdict.Reason);
                            return false;
                        }
                        if (capVerdict.Probe != null) capVerdict.Probe.CapBounces = 0;
                        capVerdict.Decision = SliceCapDecisionEnum.AcceptOverCap;
                    }
                    if (capVerdict.Decision == SliceCapDecisionEnum.AcceptOverCap)
                        await _Context.ArchitectSizingService.RecordOverCapAcceptedAsync(completedMission, capVerdict, token).ConfigureAwait(false);
                }

                // AG-6.3: then each slice's estimate is checked against the employee it goes to. A plan that does not fit
                // goes back once with every finding; a second one fails the stage and tells the dispatching executive.
                PlanFitReport? fit = parsed.Count > 0 && planResult.Plan != null
                    ? await _Context.PlanFit.CheckArchitectPlanAsync(completedMission, planResult.Plan, token).ConfigureAwait(false) : null;
                if (fit != null && !fit.Fits)
                {
                    string problem = PlanFitService.RepairNote(fit);
                    if (!await _Context.PlanFit.WasSentBackAsync(completedMission, token).ConfigureAwait(false)
                        && await _Context.OutputRepairService.TryScheduleOutputRepairAsync(completedMission, problem, true, token).ConfigureAwait(false))
                    {
                        await _Context.PlanFit.RecordEventAsync(completedMission, fit, PlanFitService.SentBackOutcome, token).ConfigureAwait(false);
                        _Logging.Info(_Header + "architect mission " + completedMission.Id + " sent back once: " + fit.Summary);
                        return false;
                    }

                    if (!await FailPlanAsync(completedMission, problem, "The plan did not fit: " + fit.Summary, token).ConfigureAwait(false)) return false;
                    bool told = await _Context.PlanFit.EscalateAsync(completedMission, fit, token).ConfigureAwait(false);
                    await _Context.PlanFit.RecordEventAsync(completedMission, fit, PlanFitService.EscalatedOutcome, token).ConfigureAwait(false);
                    _Logging.Warn(_Header + "architect mission " + completedMission.Id + " failed: its plan does not fit (" + fit.Summary + ")"
                        + (told ? "; its dispatching executive was told" : "; a person decides what happens next"));
                    return false;
                }

                if (parsed.Count > 0)
                {
                    await _Context.ArchitectFanOutService.ProjectArchitectMissionsToLogAsync(completedMission, parsed, token).ConfigureAwait(false);
                    _Logging.Debug(_Header + "architect produced " + parsed.Count + " mission definitions");

                    // RS-4.3: the whole fan-out (the first slice written into the waiting Worker, every further slice
                    // with its stage chain, ownership, envelopes and the plan's dependencies) is computed in memory and
                    // written in one transaction with the Architect's completion mark.
                    ArchitectFanOutWork work = new ArchitectFanOutWork(voyageMissions);
                    foreach (Mission nextMission in dependentMissions)
                    {
                        if (DutyResolver.Of(nextMission) != DutyEnum.Build) continue;
                        ParsedArchitectMission first = parsed[0];
                        nextMission.Title = first.Title + " [" + (nextMission.EmployeeName ?? LegacyPersonaDuties.Worker) + "]";
                        nextMission.ArchitectSourceMissionId = completedMission.Id;
                        nextMission.ArchitectPlanIndex = 0;
                        nextMission.Description = first.Description + await _Context.ArchitectFanOutService.BuildArchitectSliceContextAsync(completedMission, parsed, 0, token).ConfigureAwait(false);
                        nextMission.WaitForVoyageWorkers = first.WaitForOtherMissions;
                        nextMission.BranchName = null;
                        work.Changed(nextMission);
                        ArchitectFanOutService.RetitleDependentChain(work, nextMission, first.Title, first.Description);
                        await _Context.WorkerEnvelopeService.ApplyArchitectWorkerEnvelopeAsync(completedMission, nextMission, first, work, token).ConfigureAwait(false);

                        // The Worker slot and its stages are the template for every further slice.
                        for (int i = 1; i < parsed.Count; i++)
                            await _Context.ArchitectFanOutService.CreateArchitectSliceAsync(completedMission, nextMission, work, parsed, i, token).ConfigureAwait(false);
                    }

                    if (fit != null) await _Context.PlanFit.ApplyToFanOutAsync(completedMission, fit, work, token).ConfigureAwait(false);
                    _Context.ArchitectFanOutService.ApplyArchitectMissionDependencies(completedMission, parsed, work);
                    bool written = await _Context.ArchitectFanOutService.CommitArchitectFanOutAsync(completedMission, work, token).ConfigureAwait(false);
                    if (written && fit != null)
                    {
                        await _Context.PlanFit.RecordFanOutAsync(completedMission, work, token).ConfigureAwait(false);
                        await _Context.PlanFit.RecordEventAsync(completedMission, fit, PlanFitService.DispatchedOutcome, token).ConfigureAwait(false);
                    }
                    return true; // Architect special handling complete, skip normal handoff
                }

                string failureReason = "Architect produced no ```" + ArchitectPlanParser.FenceInfo + " plan block in output";

                // An absent plan is a format failure, not a judgment about the work: run the Architect again with the
                // exact contract before failing the voyage. Narration is never inferred into missions.
                if (await _Context.OutputRepairService.TryScheduleOutputRepairAsync(completedMission, failureReason, token).ConfigureAwait(false))
                    return false;

                _Logging.Warn(_Header + "architect mission " + completedMission.Id +
                    " produced no valid mission definitions -- marking as failed");
                await FailPlanAsync(completedMission, failureReason, "The output had no plan block.", token).ConfigureAwait(false);
                return false;
            }

            // Stage-lag hardening: the just-completed stage's dock may have committed on a detached HEAD,
            // leaving its produced commit off the shared branch ref. The next stage reuses that same branch,
            // so safely advance the branch before handing off. An explicit refusal fails the handoff;
            // transport exceptions retain the existing best-effort logging behavior.
            if (!await HardenStageBranchAsync(completedMission, token).ConfigureAwait(false)) return false;

            // RS-4.3: every dependent stage is prepared in one transaction, each only while it is still Pending, so a
            // restart never leaves some stages on the branch and others without it.
            MissionWriteBatch batch = new MissionWriteBatch();
            foreach (Mission nextMission in dependentMissions)
            {
                // The employee template supplies role instructions; keep the persisted handoff concise.
                MissionNotes.Set(nextMission, MissionNoteKindEnum.PipelineHandoff, PipelineHandoffContext.Build(completedMission));
                nextMission.BranchName = completedMission.BranchName;
                nextMission.LastUpdateUtc = DateTime.UtcNow;
                batch.Updated.Add(new MissionGuardedWrite(nextMission, new[] { MissionStatusEnum.Pending }));
            }

            // RS-6.9: the completed stage's handoff artifact is created once, here, in the transaction that prepares the
            // stages reading it, so none of them can launch before it exists.
            HandoffArtifact? handoffArtifact = await new HandoffArtifactService(_Database, _Logging, _Context.Findings).PrepareForHandoffAsync(completedMission, token).ConfigureAwait(false);
            if (handoffArtifact != null) batch.HandoffArtifacts.Add(handoffArtifact);

            CrashPoints.Hit(CrashPointNames.HandoffPlanned);
            if (!await _Database.Missions.WriteBatchAsync(batch, token).ConfigureAwait(false))
            {
                _Logging.Warn(_Header + "pipeline handoff from mission " + completedMission.Id + " was not written: a dependent stage left Pending meanwhile; recovery will prepare the rest");
                return false;
            }
            CrashPoints.Hit(CrashPointNames.HandoffWritten);

            foreach (Mission nextMission in dependentMissions)
                _Logging.Debug(_Header + "pipeline handoff: prepared mission " + nextMission.Id +
                    " (" + nextMission.EmployeeName + ") with context from " + completedMission.Id +
                    " (" + completedMission.EmployeeName + ")");

            return true;
        }

        internal async Task CancelDependentPipelineStagesAsync(Mission failedMission, CancellationToken token)
        {
            if (failedMission == null) throw new ArgumentNullException(nameof(failedMission));
            if (String.IsNullOrEmpty(failedMission.VoyageId)) return;

            // A failed slice also stops the voyage's final integration, which would otherwise run without its work.
            if (failedMission.Status == MissionStatusEnum.Failed || failedMission.Status == MissionStatusEnum.LandingFailed)
                await _Context.IntegrationBarrierService.CancelIntegrationsBlockedByFailureAsync(failedMission, token).ConfigureAwait(false);

            List<Mission> voyageMissions = await _Database.Missions.EnumerateByVoyageAsync(failedMission.VoyageId, token).ConfigureAwait(false);
            List<Mission> directDependents = voyageMissions.Where(m =>
                m.DependsOnMissionId == failedMission.Id &&
                (m.Status == MissionStatusEnum.Pending ||
                 m.Status == MissionStatusEnum.Assigned ||
                 m.Status == MissionStatusEnum.InProgress ||
                 m.Status == MissionStatusEnum.Testing ||
                 MissionStateMachine.IsWaiting(m.Status) ||
                 m.Status == MissionStatusEnum.Review)).ToList();

            bool block = _Settings.BlockDependentsOfFailedStages;
            foreach (Mission dependent in directDependents)
            {
                // Blocking applies to stages still waiting; one that somehow started is cancelled either way.
                bool blockThis = block && dependent.Status == MissionStatusEnum.Pending;
                MissionStatusEnum dependentStatusBefore = dependent.Status;
                dependent.FailureReason = "Blocked by failed dependency " + failedMission.Id
                    + (blockThis ? ". Restart that mission to continue, or cancel the voyage." : String.Empty);
                dependent.FailureKind = MissionFailureKindEnum.DependencyFailed;
                dependent.CompletedUtc = blockThis ? null : DateTime.UtcNow;
                if (!await _Service.Transitions.TryTransitionAsync(dependent, new[] { dependentStatusBefore }, blockThis ? MissionStatusEnum.Blocked : MissionStatusEnum.Cancelled, null, token).ConfigureAwait(false)) continue;
                _Logging.Info(_Header + (blockThis ? "blocked" : "cancelled") + " dependent mission " + dependent.Id +
                    " because upstream mission " + failedMission.Id + " ended in " + failedMission.Status);
                await _Context.MissionFailureCapture.RecordFailureAsync(dependent, dependentStatusBefore, BlackBoxStepEnum.DependencyCancelled, null, context =>
                {
                    context.Note = (blockThis ? "Non-terminal: held as Blocked" : "Cancelled") + " because upstream mission " + failedMission.Id + " ended "
                        + failedMission.Status + (failedMission.LastBlackBoxEntryId != null ? " (entry " + failedMission.LastBlackBoxEntryId + ")" : "") + ".";
                }, token).ConfigureAwait(false);
                await CancelDependentPipelineStagesAsync(dependent, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Settle a voyage whose missions have all finished; does nothing while any is still running or completing, or
        /// when the voyage is already Complete or Cancelled. A Failed voyage whose failed work was repaired (a landing
        /// retried, a mission completed by hand) takes the state its missions have now.
        /// </summary>
        /// <param name="voyageId">Voyage id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task ReevaluateVoyageAsync(string voyageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(voyageId)) return;
            Voyage? voyage = await _Database.Voyages.ReadAsync(voyageId, token).ConfigureAwait(false);
            if (voyage == null || voyage.Status == VoyageStatusEnum.Complete || voyage.Status == VoyageStatusEnum.Cancelled) return;
            if (voyage.Status == VoyageStatusEnum.Failed && !await HasRecoveredAsync(voyage, token).ConfigureAwait(false)) return;
            await UpdateVoyageTerminalStatusAsync(voyageId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Settle the voyage of a mission whose completion has just ended and left it WorkProduced: a last stage with landing
        /// mode None, or one that had nothing to land (issue 124). While the completion ran the voyage could not settle,
        /// because a completion in flight keeps it open; without this it waited for the next health check.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal async Task SettleAfterCompletionAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId) || _Service.IsCompletionInFlight(missionId)) return;
            Mission? mission = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (mission == null || mission.Status != MissionStatusEnum.WorkProduced || String.IsNullOrEmpty(mission.VoyageId)) return;
            await ReevaluateVoyageAsync(mission.VoyageId, token).ConfigureAwait(false);
        }

        internal async Task UpdateVoyageTerminalStatusAsync(string? voyageId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(voyageId)) return;

            Voyage? voyage = await _Database.Voyages.ReadAsync(voyageId, token).ConfigureAwait(false);
            if (voyage == null || voyage.Status == VoyageStatusEnum.Cancelled) return;

            List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(voyageId, token).ConfigureAwait(false);
            VoyageStatusEnum? settled = await VoyageSettlement.DecideAsync(missions, _Service.IsCompletionInFlight,
                () => MergeQueueMissionActivity.GetMissionIdsWithActiveEntriesAsync(_Database, token),
                held => HeldLandingDenials.IsDeniedAsync(_Database, held, token)).ConfigureAwait(false);
            if (settled == null) return;

            await VoyageSettlement.ApplyAsync(_Database, voyage, settled.Value, missions, token, _Service.BlackBox, _Logging).ConfigureAwait(false);
            _Logging.Info(_Header + "voyage " + voyage.Id + " reached terminal status " + voyage.Status + " during mission completion");
        }

        #endregion

        #region Private-Methods

        // Whether no mission of a Failed voyage is failed any more. The voyage is open again then: it settles at once when all
        // of its missions have finished, and otherwise when the last one does.
        private async Task<bool> HasRecoveredAsync(Voyage voyage, CancellationToken token)
        {
            List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false);
            if (!missions.Any(m => m.Status == MissionStatusEnum.Complete)) return false;
            if (missions.Any(m => m.Status == MissionStatusEnum.Failed || m.Status == MissionStatusEnum.LandingFailed)) return false;
            voyage.Status = VoyageStatusEnum.InProgress;
            voyage.CompletedUtc = null;
            voyage.LastUpdateUtc = DateTime.UtcNow;
            await _Database.Voyages.UpdateAsync(voyage, token).ConfigureAwait(false);
            _Logging.Info(_Header + "voyage " + voyage.Id + " has no failed mission any more; it takes the state of its missions");
            return true;
        }

        // A plan that cannot be dispatched fails its Plan stage, with the repair history behind the reason.
        private async Task<bool> FailPlanAsync(Mission architect, string reason, string note, CancellationToken token)
        {
            MissionStatusEnum before = architect.Status;
            architect.FailureReason = _Context.OutputRepairService.AppendRepairHistory(reason, architect);
            architect.FailureKind = MissionFailureKindEnum.InvalidOutput;
            architect.CompletedUtc = DateTime.UtcNow;
            if (!await _Service.Transitions.TryTransitionAsync(architect, new[] { before }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false)) return false;
            await _Context.MissionFailureCapture.RecordFailureAsync(architect, before, BlackBoxStepEnum.PlanParse, null, context => context.Note = note, token).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Force-advance the shared pipeline branch to the just-completed stage's produced commit. A prior
        /// stage's dock can end on a detached HEAD (its commit is not on the branch ref), so the next stage --
        /// which reuses the same branch -- would otherwise check out stale code. Resolve the dock's live HEAD
        /// and lift it onto the branch ref without rewinding newer work. A refused update blocks downstream
        /// dispatch with a recoverable commit reference and remediation. Transport exceptions retain the existing
        /// best-effort behavior.
        /// </summary>
        private async Task<bool> HardenStageBranchAsync(Mission completedMission, CancellationToken token)
        {
            if (_Git == null) return true;
            if (String.IsNullOrEmpty(completedMission.BranchName) || String.IsNullOrEmpty(completedMission.DockId)) return true;

            Dock? dock = !String.IsNullOrEmpty(completedMission.TenantId)
                ? await _Database.Docks.ReadAsync(completedMission.TenantId, completedMission.DockId!, token).ConfigureAwait(false)
                : await _Database.Docks.ReadAsync(completedMission.DockId!, token).ConfigureAwait(false);
            DockHost? harborHost = _Context.StageCheckRunner.HarborHostFor(dock);
            IGitService git = harborHost != null ? harborHost.Git : _Git;
            if (dock == null || String.IsNullOrEmpty(dock.WorktreePath) || !await _Context.StageCheckRunner.DockDirectoryExistsAsync(harborHost, dock.WorktreePath!, token).ConfigureAwait(false)) return true;

            try
            {
                string? headCommit = await git.GetHeadCommitHashAsync(dock.WorktreePath!, token).ConfigureAwait(false);
                if (String.IsNullOrEmpty(headCommit)) return true;

                // This also prevents rewinds when talking to an older Harbor implementation.
                if (await git.IsAncestorAsync(dock.WorktreePath!, headCommit!, completedMission.BranchName!, token).ConfigureAwait(false) == true) return true;
                bool advanced = await git.ForceAdvanceBranchAsync(dock.WorktreePath!, completedMission.BranchName!, headCommit!, token).ConfigureAwait(false);
                if (!advanced)
                {
                    MissionStatusEnum hardenStatusBefore = completedMission.Status;
                    completedMission.CommitHash = headCommit;
                    completedMission.FailureKind = MissionFailureKindEnum.LandingConflict;
                    completedMission.FailureReason = "Pipeline handoff could not safely advance branch " + completedMission.BranchName
                        + " to stage commit " + headCommit + ". No downstream stage was dispatched. "
                        + "Remediation: inspect the branch and saved stage commit; integrate any divergent work without resetting newer commits, then restart the failed stage. Check Harbor/git availability if the update itself failed.";
                    completedMission.CompletedUtc = DateTime.UtcNow;
                    await _Service.Transitions.TryTransitionAsync(completedMission, new[] { hardenStatusBefore }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false);
                    await _Context.MissionFailureCapture.RecordFailureAsync(completedMission, hardenStatusBefore, BlackBoxStepEnum.StageBranchHarden, dock, context =>
                    {
                        context.GitFacts = new BlackBoxGitFacts { BranchTip = headCommit, GitOperation = "update-ref refs/heads/" + completedMission.BranchName, WorktreeExisted = true };
                    }, token).ConfigureAwait(false);
                    return false;
                }
                if (advanced)
                {
                    _Logging.Debug(_Header + "stage-lag hardening: advanced branch " + completedMission.BranchName +
                        " to " + headCommit + " from dock " + dock.Id + " before handoff from mission " + completedMission.Id);
                }
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "stage-lag hardening failed for mission " + completedMission.Id + ": " + ex.ToString());
            }
            return true;
        }

        #endregion
    }
}
