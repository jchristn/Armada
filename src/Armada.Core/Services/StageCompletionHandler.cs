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
    using Armada.Core.Services.Releases;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Handles a captain's mission completion: stage checks, boundary and Definition-of-Done failures, auto-land, and status.
    /// </summary>
    internal sealed class StageCompletionHandler
    {
        #region Private-Members

        private readonly MissionService _Service;
        private readonly MissionServiceContext _Context;
        private readonly CompletionRunTracker _CompletionRuns;
        private readonly DatabaseDriver _Database;
        private readonly IDefinitionOfDoneGate? _DefinitionOfDone;
        private readonly IDockService _Docks;
        private readonly IRepositoryInspector? _Git;
        private readonly string _Header;
        private readonly MissionFlagSet _LeftoverCommitted;
        private readonly LoggingModule _Logging;
        private readonly ArmadaSettings _Settings;
        private readonly UsageSelectionBlockerStore _UsageSelection;

        // Stands in for a stored diff when Git reports files changed since the dock start commit but no diff was captured.
        private const string _ChangedSinceDockStartEvidence = "changed since dock start";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="service">The mission service facade.</param>
        /// <param name="context">State and services shared by the mission services.</param>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        internal StageCompletionHandler(MissionService service, MissionServiceContext context)
        {
            _Service = service ?? throw new ArgumentNullException(nameof(service));
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _CompletionRuns = context.CompletionRuns;
            _Database = context.Database;
            _DefinitionOfDone = context.DefinitionOfDone;
            _Docks = context.Docks;
            _Git = context.Git;
            _Header = context.Header;
            _LeftoverCommitted = context.LeftoverCommitted;
            _Logging = context.Logging;
            _Settings = context.Settings;
            _UsageSelection = context.UsageSelection;
        }

        #endregion

        #region Internal-Methods

        /// <inheritdoc />
        internal async Task<AutoLandDecision?> EvaluateAutoLandAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(missionId)) throw new ArgumentNullException(nameof(missionId));

            Mission? mission = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (mission == null || String.IsNullOrEmpty(mission.VesselId)) return null;

            Vessel? vessel = await _Database.Vessels.ReadAsync(mission.VesselId!, token).ConfigureAwait(false);
            if (vessel == null) return null;

            Dock? dock = null;
            if (!String.IsNullOrEmpty(mission.DockId))
                dock = !String.IsNullOrEmpty(mission.TenantId)
                    ? await _Database.Docks.ReadAsync(mission.TenantId, mission.DockId!, token).ConfigureAwait(false)
                    : await _Database.Docks.ReadAsync(mission.DockId!, token).ConfigureAwait(false);

            DiffChangeSummary changes = await ResolveDiffChangeSummaryAsync(mission, vessel, dock, token).ConfigureAwait(false);
            AutoLandPolicy policy = new AutoLandPolicy
            {
                Enabled = vessel.AutoLandEnabled,
                MaxFiles = vessel.AutoLandMaxFiles,
                MaxLines = vessel.AutoLandMaxLines,
                PathAllowGlobs = vessel.AutoLandPathAllowGlobs ?? new List<string>(),
                PathDenyGlobs = vessel.AutoLandPathDenyGlobs ?? new List<string>(),
            };

            return AutoLandPredicate.Evaluate(changes.FileCount, changes.ChangedLineCount, changes.ChangedPaths, policy);
        }

        internal async Task<RunApprovalOptions?> ReadApprovalOptionsAsync(Mission mission, CancellationToken token)
        {
            Voyage? voyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
            return voyage?.ApprovalOptions;
        }

        internal async Task HandleCompletionCoreAsync(Captain captain, string missionId, CancellationToken token, DateTime? expectedVersion = null)
        {
            if (await CompleteAsync(captain, missionId, expectedVersion, false, token).ConfigureAwait(false)) await _Context.InterruptedCompletions.EndAsync(missionId).ConfigureAwait(false);
        }

        /// <summary>
        /// Run the checks of a WorkProduced mission whose completion was cut off.
        /// </summary>
        internal async Task ResumeCompletionAsync(Captain captain, string missionId, CancellationToken token)
        {
            _CompletionRuns.Enter(missionId);
            try
            {
                if (await CompleteAsync(captain, missionId, null, true, token).ConfigureAwait(false)) await _Context.InterruptedCompletions.EndAsync(missionId).ConfigureAwait(false);
            }
            finally
            {
                _CompletionRuns.Exit(missionId);
                await _Context.ReviewResumption.OnCompletionEndedAsync(missionId, token).ConfigureAwait(false);
                await _Context.MissionHandoffService.SettleAfterCompletionAsync(missionId, token).ConfigureAwait(false);
            }
        }

        // Returns false when there was nothing to complete, or another run completes it.
        private async Task<bool> CompleteAsync(Captain captain, string missionId, DateTime? expectedVersion, bool resumed, CancellationToken token)
        {
            Mission? mission = null;
            if (!String.IsNullOrEmpty(captain.TenantId))
            {
                mission = await _Database.Missions.ReadAsync(captain.TenantId, missionId, token).ConfigureAwait(false);
            }
            if (mission == null)
            {
                mission = await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            }
            if (mission == null) return false;
            captain = captain.ForMission(mission);
            if (expectedVersion.HasValue && (mission.LastUpdateUtc != expectedVersion.Value
                || mission.ProcessId.HasValue || (mission.Status != MissionStatusEnum.InProgress && mission.Status != MissionStatusEnum.Testing && mission.Status != MissionStatusEnum.Verifying)))
            {
                _Logging.Info(_Header + "ignoring stale claimed completion for " + missionId);
                return false;
            }

            // Idempotency guard: if the mission has already been processed (e.g. by a concurrent
            // health check or process exit handler), skip to avoid double-processing.
            if ((mission.Status == MissionStatusEnum.WorkProduced && !resumed) ||
                mission.Status == MissionStatusEnum.Complete ||
                mission.Status == MissionStatusEnum.Failed ||
                mission.Status == MissionStatusEnum.Cancelled ||
                mission.Status == MissionStatusEnum.LandingFailed ||
                mission.Status == MissionStatusEnum.PullRequestOpen)
            {
                _Logging.Debug(_Header + "mission " + missionId + " already in post-work state " + mission.Status + " -- skipping completion handler");
                return false;
            }

            // Completion callers must not bypass the last mechanical check, including orphan recovery and
            // a stale completion that arrives after a failed check has started an in-place resume.
            EnumerationResult<ArmadaEvent> checks = await _Database.Events.EnumerateAsync(new EnumerationQuery
            {
                MissionId = mission.Id,
                EventType = StageCheckEvents.EventType,
                MaxResults = 1,
                Order = EnumerationOrderEnum.CreatedDescending
            }, token).ConfigureAwait(false);
            StageCheckResult? lastCheck = StageCheckEvents.Read(checks.Objects.FirstOrDefault());
            if (checks.Objects.Count > 0 && (lastCheck == null || lastCheck.IsBlocking))
            {
                _Logging.Warn(_Header + "mission " + mission.Id + " cannot complete while its stage check is unverified");
                return false;
            }

            RunApprovalOptions? completionApproval = await ReadApprovalOptionsAsync(mission, token).ConfigureAwait(false);
            if (completionApproval?.ApproveAll == true) mission.RequiresReview = false;

            // Read-only modes (Audit/Research) produce a written report, not a commit. Their empty diff is a
            // successful outcome, so they skip no-op rejection and never attempt landing.
            bool isReadOnlyMission = MissionModeContract.IsReadOnly(mission.Mode);

            // AG-6.7: a mission without a dock has no branch and nothing to land, whatever its mode. It finishes when its
            // output contract is met, and only an answer that left nothing at all (no output, no artifact) is a no-op.
            bool usesDock = mission.WorkspaceKind == WorkspaceKindEnum.Dock;
            bool landsNothing = isReadOnlyMission || !usesDock;

            // Mark mission as work produced (agent finished, landing not yet attempted). Conditional on the status read
            // above, so exactly one completion wins and a concurrent handler that moved the mission (an interruption
            // re-dispatch, a cancel, a second completion) is never overwritten by this one.
            MissionStatusEnum observedStatus = mission.Status;
            DateTime observedVersion = mission.LastUpdateUtc;
            if (!resumed)
            {
                if (!MissionStateMachine.IsValidInternalTransition(observedStatus, MissionStatusEnum.WorkProduced))
                {
                    _Logging.Debug(_Header + "mission " + missionId + " is " + observedStatus + ", which cannot produce work -- skipping completion handler");
                    return false;
                }
                // Stored before the work is: the mode may change while the checks run, or while the Admiral is down.
                if (!landsNothing) await ParkedWork.RecordAsync(_Database, mission.Id, await ReadLandingModeAsync(mission, token).ConfigureAwait(false), token).ConfigureAwait(false);
                mission.FailureReason = null;
                mission.FailureKind = null;
                mission.ProcessId = null;
                await _Context.InterruptedCompletions.BeginAsync(mission.Id, 0, token).ConfigureAwait(false);
                MissionTransitionRequest produced = new MissionTransitionRequest { To = MissionStatusEnum.WorkProduced, ExpectedLastUpdateUtc = observedVersion };
                produced.AllowedFrom.Add(observedStatus);
                if (!await _Service.Transitions.TryTransitionAsync(mission, produced, token).ConfigureAwait(false))
                {
                    _Logging.Debug(_Header + "mission " + missionId + " left " + observedStatus + " before its completion was recorded -- skipping completion handler");
                    return false;
                }
                CrashPoints.Hit(CrashPointNames.CompletionRecorded);
            }

            _Logging.Info(_Header + "mission " + mission.Id + " work produced by captain " + captain.Id);

            // A captain may own several worktrees; only this mission's recorded dock belongs to its completion.
            Dock? dock = await MissionDockResolver.ReadAsync(_Database, mission, token).ConfigureAwait(false);

            if (dock != null && String.IsNullOrEmpty(mission.BranchName) && !String.IsNullOrEmpty(dock.BranchName))
            {
                mission.BranchName = dock.BranchName;
                mission.LastUpdateUtc = DateTime.UtcNow;
                await _Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
                _Logging.Debug(_Header + "backfilled branch " + dock.BranchName + " onto mission " + mission.Id +
                    " from dock " + dock.Id + " before pipeline handoff");
            }

            // A captain that edited files but never ran git commit (common for smaller local models) would otherwise
            // produce an empty diff, and the edits would be deleted with the dock. Commit them first.
            if (dock != null) await _Context.StageCheckRunner.CommitLeftoverWorkAsync(mission, captain, dock, token).ConfigureAwait(false);
            bool leftoverCommitted = _LeftoverCommitted.TryTake(mission.Id);

            // Record the exact commit this stage produced. The next stage verifies its dock starts from it, and rework
            // stagnation detection compares it across rounds. Landing later replaces it with the landed commit.
            if (dock != null)
            {
                string? producedCommit = await ReadDockHeadAsync(dock, token).ConfigureAwait(false);
                if (!String.IsNullOrEmpty(producedCommit) && !String.Equals(producedCommit, mission.CommitHash, StringComparison.Ordinal))
                {
                    mission.CommitHash = producedCommit;
                    mission.LastUpdateUtc = DateTime.UtcNow;
                    await _Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
                }

                // The branch, not the dock directory, is the durable copy of the work landing and repair rebuild from.
                await _Context.BranchDurabilityService.EnsureBranchHoldsCommitAsync(mission, dock, token).ConfigureAwait(false);
            }

            // Capture diff BEFORE pipeline handoff so the next stage gets the actual diff
            if (dock != null && _Service.OnCaptureDiff != null)
            {
                try
                {
                    await _Service.OnCaptureDiff.Invoke(mission, dock).ConfigureAwait(false);
                    // Re-read mission to get the persisted DiffSnapshot
                    Mission? refreshed = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                    if (refreshed != null && !String.IsNullOrEmpty(refreshed.DiffSnapshot))
                    {
                        mission.DiffSnapshot = refreshed.DiffSnapshot;
                    }
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "error capturing diff for mission " + mission.Id + ": " + ex.ToString());
                }
            }

            // AG-7.11: a change the lineage has not held before starts the exchanges counted in it over.
            if (dock != null && DutyResolver.Of(mission) == DutyEnum.Build && !String.IsNullOrEmpty(mission.LineageId) && !String.IsNullOrWhiteSpace(mission.DiffSnapshot))
                await _Context.Lineages.Guard.RecordCommitAsync(mission.TenantId, mission.LineageId, mission.DiffSnapshot, token).ConfigureAwait(false);

            bool failedForScopeViolation = false;
            if (dock != null)
            {
                failedForScopeViolation = await _Context.MissionScopeGuard.TryFailMissionForScopeViolationAsync(mission, dock, token).ConfigureAwait(false);
            }

            // Capture accumulated agent stdout output before pipeline handoff
            if (_Service.OnGetMissionOutput != null || _Service.OnTakeMissionTelemetry != null)
            {
                string? agentOutput = _Service.OnGetMissionOutput?.Invoke(mission.Id);
                ChatTurnTelemetryRecorder? reported = _Service.OnTakeMissionTelemetry?.Invoke(mission.Id);
                // A completion that was cut off may have stored and counted the output already.
                if (!String.IsNullOrEmpty(agentOutput) && !(resumed && !String.IsNullOrEmpty(mission.AgentOutput)))
                {
                    mission.AgentOutput = agentOutput;
                    await _Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);

                    // The runtime's own usage report (mux contract 2 run_completed, a Claude Code / Codex / OpenCode / pi
                    // usage event), read from its raw output as it arrived; without one (an older lifecycle handler),
                    // from the collected output; otherwise both counts are estimated from text length and flagged.
                    if (reported == null)
                    {
                        reported = new ChatTurnTelemetryRecorder();
                        foreach (string line in agentOutput.Split('\n'))
                            reported.ObserveLine(captain.Runtime, line.TrimEnd('\r'));
                    }

                    await TokenUsageCapture.CaptureAsync(
                        _Database, _Logging, "mission",
                        model: reported.Model ?? captain.Model,
                        runtime: captain.Runtime.ToString(),
                        tenantId: mission.TenantId,
                        userId: null,
                        vesselId: String.IsNullOrEmpty(mission.VesselId) ? null : mission.VesselId,
                        captainId: captain.Id,
                        sourceId: mission.Id,
                        inputTokens: reported.InputTokens,
                        outputTokens: reported.OutputTokens,
                        cachedTokens: reported.CachedTokens,
                        inputText: mission.Description,
                        outputText: agentOutput,
                        token: token,
                        harborId: mission.AssignedHarborId,
                        partial: reported.IsPartial).ConfigureAwait(false);
                }
                await _Context.MissionUsageSelector.RecordSelectionModelReportAsync(mission, reported?.Model, token).ConfigureAwait(false);
            }

            // RS-6.2: the latest submission of this attempt (a submit tool call) decides the stage. It is appended to the
            // output once, and every check below reads StageSubmissionText.EffectiveOutput, so it wins over any marker line.
            if (await new StageSubmissionService(_Database, _Logging, _Settings.Concurrency.MaxHierarchyDepth).ApplyToOutputAsync(mission, token).ConfigureAwait(false))
                await _Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);

            // Reject a no-op false-complete (fast exit, empty diff, trivial output): re-dispatch to a
            // fresh captain up to a bounded number of times, then fail to the operator inbox. Skipped
            // when the mission already failed scope validation.
            bool mayBeNoOp = usesDock ? !isReadOnlyMission : await LeftNothingAsync(mission, token).ConfigureAwait(false);
            if (!failedForScopeViolation && mayBeNoOp &&
                !await _Context.Findings.AnsweredWithoutFixAsync(mission, token).ConfigureAwait(false) &&
                await TryRejectNoOpCompletionAsync(mission, dock, token).ConfigureAwait(false))
            {
                await ReleaseCaptainAfterCompletionAsync(captain, mission.Id).ConfigureAwait(false);
                _Context.MissionWaitCoordinator.RequestDispatch();
                return true;
            }

            // Pre-land dock-boundary scan: secrets, protected paths, private-identifier leaks. A finding
            // blocks landing and surfaces the mission (with a redaction-safe reason) in the operator inbox.
            if (!failedForScopeViolation &&
                await TryFailMissionForBoundaryViolationAsync(mission, dock, token).ConfigureAwait(false))
            {
                await ReleaseCaptainAfterCompletionAsync(captain, mission.Id).ConfigureAwait(false);
                _Context.MissionWaitCoordinator.RequestDispatch();
                return true;
            }

            // The work stage left work on its branch: a missing or malformed completion line, or a missing commit, is
            // repaired from the repository and recorded.
            if (!failedForScopeViolation && !landsNothing)
                await _Context.OutputRepairService.RecordWorkStageRepairsAsync(mission, captain, dock, leftoverCommitted, token).ConfigureAwait(false);

            // AG-7.2: a rework answers every finding about its work, and an amendment run the findings it was started for.
            if (!failedForScopeViolation && mission.Status == MissionStatusEnum.WorkProduced)
            {
                string? unanswered = await _Context.Findings.SettleOwedAsync(mission, token).ConfigureAwait(false);
                if (unanswered != null && !mission.RequiresReview)
                {
                    if (await _Context.OutputRepairService.TryScheduleOutputRepairAsync(mission, unanswered, token).ConfigureAwait(false))
                    {
                        await _Context.OutputRepairService.FinishOutputRepairScheduledAsync(mission, captain, dock, token).ConfigureAwait(false);
                        return true;
                    }

                    mission.CompletedUtc = DateTime.UtcNow;
                    mission.FailureReason = _Context.OutputRepairService.AppendRepairHistory("The result leaves findings unanswered. " + unanswered, mission);
                    mission.FailureKind = MissionFailureKindEnum.InvalidOutput;
                    await _Service.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.WorkProduced }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false);
                    _Logging.Warn(_Header + "mission " + mission.Id + " left findings unanswered: " + unanswered);
                    foreach (Finding finding in DutyResolver.Of(mission) == DutyEnum.Plan ? await _Context.Findings.Contract.OwedAsync(mission, token).ConfigureAwait(false) : new List<Finding>())
                        await _Context.Findings.NoteAmendmentAsync(finding, null, "The planner's run " + mission.Id + " ended without an answer.", token).ConfigureAwait(false);
                    await _Context.MissionFailureCapture.RecordFailureAsync(mission, MissionStatusEnum.WorkProduced, BlackBoxStepEnum.Unknown, dock, context =>
                    {
                        context.Captain = captain;
                        context.Note = "Findings left unanswered.";
                    }, token).ConfigureAwait(false);
                }
            }

            string? judgeBlockReason = null;
            string? outputReviewNote = null;
            bool verifiesRelease = false;
            if (!failedForScopeViolation && DutyResolver.Of(mission) == DutyEnum.Judge)
            {
                // AG-8.39: a release runs in no voyage, so a blocked Verify gets the advice of a release, not of a voyage.
                verifiesRelease = await ReleasePipeline.VerifiesAsync(_Database, mission, token).ConfigureAwait(false);
                // Only the structured [ARMADA:VERDICT] protocol line counts; a missing or conflicting verdict is no
                // verdict, which blocks landing. A single unambiguous verdict in a nearby non-canonical form is repaired
                // (the canonical line is appended below the original output); anything ambiguous stays no verdict.
                JudgeVerdictEnum verdict = JudgeVerdictParser.Parse(StageSubmissionText.EffectiveOutput(mission));
                if (verdict == JudgeVerdictEnum.None)
                    verdict = await _Context.OutputRepairService.TryRepairJudgeVerdictAsync(mission, captain, token).ConfigureAwait(false);
                string? verdictFailureReason = null;
                bool rejectedPass = false;

                // A PASS must be substantiated (three lenses + real narrative). A rejected PASS is not
                // silently re-run: it is downgraded to a blocking verdict and the mission fails terminally
                // with an explicit reason so an operator sees it rather than a quiet re-dispatch.
                if (verdict == JudgeVerdictEnum.Pass && !TryValidateJudgePassOutput(StageSubmissionText.EffectiveOutput(mission), out verdictFailureReason))
                {
                    verdict = JudgeVerdictEnum.NeedsRevision;
                    rejectedPass = true;
                }

                // A specification conflict is not a defect a Worker can fix, so it never consumes the rework budget. The
                // stage goes to a person, who approves the work as is, restarts the Judge, or stops the pipeline; nothing is
                // waived automatically. A SPEC_CONFLICT without the quoted criterion is a contract violation (repaired below).
                if (verdict == JudgeVerdictEnum.SpecConflict)
                {
                    string? conflict = JudgeContract.ExtractSpecConflict(StageSubmissionText.EffectiveOutput(mission));
                    if (conflict != null)
                    {
                        mission.RequiresReview = true;
                        judgeBlockReason = "Judge reported a specification conflict (a person must decide; no criterion was waived): " + conflict;
                        _Logging.Warn(_Header + "judge mission " + mission.Id + " reported a specification conflict; sending it to review");
                    }
                    else
                    {
                        verdict = JudgeVerdictEnum.None;
                    }
                }

                // RS-6.4: a format failure (no verdict, an unsubstantiated PASS, a block without an affected case) first gets
                // one format-only turn that restates the existing review without tools. The restatement counts only when it
                // parses and adds no verdict, evidence or finding the original lacked; the full rerun below is the last
                // resort. A PASS that cites no evidence has nothing to restate, so it goes straight to the rerun.
                string? judgeFormatProblem = OutputRepairService.JudgeFormatProblem(verdict, rejectedPass, verdictFailureReason, mission.AgentOutput);
                if (judgeFormatProblem != null && !mission.RequiresReview
                    && !(rejectedPass && String.Equals(verdictFailureReason, JudgeEvidence.MissingEvidenceReason, StringComparison.Ordinal))
                    && await _Context.OutputRepairService.TryFormatRepairJudgeAsync(mission, captain, judgeFormatProblem, token).ConfigureAwait(false))
                {
                    verdict = JudgeVerdictParser.Parse(mission.AgentOutput);
                    verdictFailureReason = null;
                    rejectedPass = false;
                    if (verdict == JudgeVerdictEnum.Pass && !TryValidateJudgePassOutput(mission.AgentOutput, out verdictFailureReason))
                    {
                        verdict = JudgeVerdictEnum.NeedsRevision;
                        rejectedPass = true;
                    }
                    if (verdict == JudgeVerdictEnum.SpecConflict) verdict = JudgeVerdictEnum.None;
                }

                if (verdict != JudgeVerdictEnum.Pass && verdict != JudgeVerdictEnum.SpecConflict)
                {
                    // To block, the Judge must exhibit a concrete affected case. A block without one is a
                    // contract violation: the mission still fails terminally, but the reason makes clear the
                    // Judge did not substantiate the block rather than the work being definitively wrong.
                    bool isBlockingVerdict = verdict == JudgeVerdictEnum.Fail || verdict == JudgeVerdictEnum.NeedsRevision;
                    bool exhibitsAffectedCase = JudgeContract.ExhibitsAffectedCase(StageSubmissionText.EffectiveOutput(mission));

                    string blockingReason;
                    if (rejectedPass)
                    {
                        blockingReason = "Judge PASS rejected (" + (verdictFailureReason ?? "unsubstantiated approval") + ")";
                    }
                    else if (isBlockingVerdict && !exhibitsAffectedCase)
                    {
                        blockingReason = "Judge verdict: " + (verdict == JudgeVerdictEnum.Fail ? "FAIL" : "NEEDS_REVISION") +
                            " but did not exhibit a concrete affected case; a block must cite a real affected file, line, or scenario";
                    }
                    else
                    {
                        blockingReason = verdict switch
                        {
                            JudgeVerdictEnum.Fail => "Judge verdict: FAIL",
                            JudgeVerdictEnum.NeedsRevision => "Judge verdict: NEEDS_REVISION",
                            _ => "Judge mission did not emit an explicit PASS verdict"
                        };
                    }

                    string? reworkUnavailableReason = null;
                    if (!mission.RequiresReview && !rejectedPass && isBlockingVerdict && exhibitsAffectedCase
                        && await _Context.MissionReworkService.TryScheduleReworkAsync(mission, token, reason => reworkUnavailableReason = reason).ConfigureAwait(false))
                    {
                        // The Judge asked for concrete changes: the work goes back to a Worker on the same branch with
                        // the review, then to a new Judge. The rest of the pipeline now waits on that Judge.
                        _Logging.Info(_Header + "judge mission " + mission.Id + " asked for revisions (" + blockingReason + "); sent back for rework");
                    }
                    else if (mission.RequiresReview)
                    {
                        // The stage has a review gate: a person decides. Approving overrides the Judge and lands the
                        // work; denying with FailPipeline stops the pipeline, RetryStage runs the Judge again.
                        judgeBlockReason = blockingReason;
                        _Logging.Warn(_Header + "judge mission " + mission.Id + " blocked landing, sent to review: " + blockingReason);
                    }
                    else if (!rejectedPass && isBlockingVerdict && exhibitsAffectedCase
                        && await _Context.ReviewResumption.HoldAsync(mission, captain.Id, token).ConfigureAwait(false))
                    {
                        // A blocking finding of this review is in dispute: the review waits for the decision instead of failing
                        // the voyage. Upheld sends the work back to its builder; overruled runs the review again.
                        _Logging.Info(_Header + "judge mission " + mission.Id + " (" + blockingReason + ") waits for the decision of a dispute");
                    }
                    else if ((rejectedPass || !isBlockingVerdict || !exhibitsAffectedCase)
                        && await _Context.OutputRepairService.TryScheduleOutputRepairAsync(mission, blockingReason, token).ConfigureAwait(false))
                    {
                        // The Judge broke its output contract (no verdict, conflicting verdicts, an unsubstantiated
                        // PASS, or a block without an affected case). That is a formatting failure, not a review
                        // outcome: the same Judge runs again with the exact problem quoted before anything fails.
                        await _Context.OutputRepairService.FinishOutputRepairScheduledAsync(mission, captain, dock, token).ConfigureAwait(false);
                        return true;
                    }
                    else
                    {
                        if (rejectedPass || !isBlockingVerdict || !exhibitsAffectedCase)
                            blockingReason = _Context.OutputRepairService.AppendRepairHistory(blockingReason, mission);
                        mission.CompletedUtc = DateTime.UtcNow;
                        mission.FailureReason = blockingReason + (verifiesRelease ? "\n" + ReleasePipeline.VerifyFailedAdvice
                            : reworkUnavailableReason == null ? String.Empty
                            : reworkUnavailableReason == MissionReworkService.InDispute ? "\n" + reworkUnavailableReason
                            : "\n" + reworkUnavailableReason + "\nRemediation: Read this Judge's affected-case report and correct the identified code or configuration defects. Dispatch a follow-up mission using the preserved work branch and an independent Judge; keep strict selection unless you explicitly choose a different captain. Rejected work has not been approved for landing.");
                        mission.FailureKind = MissionFailureKindEnum.JudgeRejected;
                        await _Service.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.WorkProduced }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false);
                        _Logging.Warn(_Header + "judge mission " + mission.Id + " blocked landing: " + blockingReason);
                        await _Context.MissionFailureCapture.RecordFailureAsync(mission, MissionStatusEnum.WorkProduced, BlackBoxStepEnum.JudgeRejected, dock, context =>
                        {
                            context.Captain = captain;
                            context.Note = "Judge verdict: " + verdict + (rejectedPass ? " (PASS rejected)" : "") + (exhibitsAffectedCase ? "; affected case exhibited." : "; no affected case exhibited.");
                        }, token).ConfigureAwait(false);
                    }
                }
            }

            // A verifier stage that found a product defect it may not fix sends the work back to the Worker now, as a Judge's
            // NEEDS_REVISION does, instead of passing a known blocker down the chain (HF-25).
            if (!failedForScopeViolation && mission.Status == MissionStatusEnum.WorkProduced
                && VerifierContract.Applies(DutyResolver.Of(mission)) && VerifierContract.IsBlocked(StageSubmissionText.EffectiveOutput(mission)))
            {
                string? reworkUnavailableReason = null;
                bool reworkScheduled = false;
                // RS-6.4: a block without an affected case first gets a format-only turn that restates it from the stage's
                // own output; only when that is rejected does the stage run again.
                string verifierProblem = mission.EmployeeName + " reported " + VerifierContract.BlockedMarker + " without a concrete affected case; a block must cite a real affected file, line, or scenario";
                bool verifierCaseShown = JudgeContract.ExhibitsAffectedCase(StageSubmissionText.EffectiveOutput(mission))
                    || (!mission.RequiresReview && await _Context.OutputRepairService.TryFormatRepairVerifierBlockAsync(mission, captain, verifierProblem, token).ConfigureAwait(false));
                if (!verifierCaseShown)
                {
                    string problem = verifierProblem;
                    if (await _Context.OutputRepairService.TryScheduleOutputRepairAsync(mission, problem, token).ConfigureAwait(false))
                    {
                        await _Context.OutputRepairService.FinishOutputRepairScheduledAsync(mission, captain, dock, token).ConfigureAwait(false);
                        return true;
                    }
                    reworkUnavailableReason = problem;
                }
                else if (!mission.RequiresReview
                    && await _Context.MissionReworkService.TryScheduleReworkAsync(mission, token, reason => reworkUnavailableReason = reason).ConfigureAwait(false))
                {
                    reworkScheduled = true;
                    _Logging.Info(_Header + mission.EmployeeName + " mission " + mission.Id + " reported a blocking defect; sent back to the Worker for rework");
                }

                // A block whose finding is in dispute waits for the decision, as a Judge's does.
                if (!reworkScheduled && verifierCaseShown && !mission.RequiresReview
                    && await _Context.ReviewResumption.HoldAsync(mission, captain.Id, token).ConfigureAwait(false))
                {
                    reworkScheduled = true;
                    _Logging.Info(_Header + mission.EmployeeName + " mission " + mission.Id + " reported a blocking defect that is in dispute; it waits for the decision");
                }

                // A block that can be neither repaired nor sent back fails the stage. A review-gated stage whose block shows no
                // case goes to its person instead, as before; with no repair left an ungated one never passes on as finished.
                if (!reworkScheduled && (verifierCaseShown || !mission.RequiresReview))
                {
                    mission.CompletedUtc = DateTime.UtcNow;
                    mission.FailureReason = mission.EmployeeName + " reported a blocking defect (see its Affected Case)."
                        + (reworkUnavailableReason == null ? String.Empty : "\n" + reworkUnavailableReason)
                        + "\nRemediation: read the stage's affected case, then restart this mission (restart_mission " + mission.Id + "): the restart sends the work back to its Worker for one more rework round on the preserved branch, followed by a fresh " + mission.EmployeeName + " check; it does not re-run this stage on the unchanged product code. Unverified work has not been approved for landing.";
                    mission.FailureKind = MissionFailureKindEnum.JudgeRejected;
                    await _Service.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.WorkProduced }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false);
                    _Logging.Warn(_Header + mission.EmployeeName + " mission " + mission.Id + " reported a blocking defect and no rework could be scheduled");
                    await _Context.MissionFailureCapture.RecordFailureAsync(mission, MissionStatusEnum.WorkProduced, BlackBoxStepEnum.JudgeRejected, dock, context =>
                    {
                        context.Captain = captain;
                        context.Note = mission.EmployeeName + " reported " + VerifierContract.BlockedMarker + "; no rework could be scheduled.";
                    }, token).ConfigureAwait(false);
                }
            }

            // AG-6.13: the checks an employee declares on its results need no repository. A failure gets the one repair turn of
            // an output contract, then fails the stage.
            if (!failedForScopeViolation && mission.Status == MissionStatusEnum.WorkProduced)
            {
                List<string> outputProblems = await _Context.StageOutputCheckRunner.CheckAsync(mission, token).ConfigureAwait(false);
                // An operations stage that never said it finished may have stopped between two commands, and nothing on its
                // branch would show that.
                if (RecoveryDecisionTable.RunsOnce(mission) && ContractRepair.ClassifyCompletionLine(StageSubmissionText.EffectiveOutput(mission)) == ContractRepairKindEnum.CompletionLineMissing)
                    outputProblems.Add("it ended without its completion line, so what it did is not confirmed");
                // A result that came through the submit tool was checked there; one written as text is checked here.
                if (DutyCatalog.For(DutyResolver.OfOrBuild(mission)).ChecksSectionsInText)
                {
                    List<string> missingSections = StageOutputContract.MissingSections(mission.AgentOutput, DutyResolver.OfOrBuild(mission));
                    if (missingSections.Count > 0) outputProblems.Add("it lacks the required sections (with text): " + String.Join(", ", missingSections));
                }
                if (outputProblems.Count > 0)
                {
                    string problem = "its result failed the employee's output checks: " + String.Join("; ", outputProblems);
                    if (await _Context.OutputRepairService.TryScheduleOutputRepairAsync(mission, problem, token).ConfigureAwait(false))
                    {
                        await _Context.OutputRepairService.FinishOutputRepairScheduledAsync(mission, captain, dock, token).ConfigureAwait(false);
                        return true;
                    }

                    if (mission.RequiresReview)
                    {
                        // A person decides a stage with a review gate, so the problems go to the review.
                        outputReviewNote = problem;
                        _Logging.Warn(_Header + "mission " + mission.Id + " failed its output checks, sent to review: " + problem);
                    }
                    else
                    {
                        mission.CompletedUtc = DateTime.UtcNow;
                        mission.FailureReason = _Context.OutputRepairService.AppendRepairHistory("Output checks failed: " + String.Join("; ", outputProblems), mission);
                        mission.FailureKind = MissionFailureKindEnum.InvalidOutput;
                        await _Service.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.WorkProduced }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false);
                        _Logging.Warn(_Header + "mission " + mission.Id + " failed its output checks: " + String.Join("; ", outputProblems));
                        await _Context.MissionFailureCapture.RecordFailureAsync(mission, MissionStatusEnum.WorkProduced, BlackBoxStepEnum.StageFailed, dock, context =>
                        {
                            context.Captain = captain;
                            context.Note = "Output checks: " + String.Join("; ", outputProblems);
                        }, token).ConfigureAwait(false);
                    }
                }
            }

            bool hasDependentPipelineStages = await _Context.ArchitectFanOutService.HasDependentPipelineStages(mission.VoyageId, mission.Id, token).ConfigureAwait(false);
            bool awaitingManualReview = false;
            if (!failedForScopeViolation &&
                mission.Status == MissionStatusEnum.WorkProduced &&
                mission.RequiresReview)
            {
                mission.CompletedUtc = DateTime.UtcNow;
                mission.ReviewRequestedUtc = DateTime.UtcNow;
                mission.ReviewDeadlineUtc = await ReviewDeadlineAsync(mission, token).ConfigureAwait(false);
                mission.ReviewComment = judgeBlockReason != null && verifiesRelease
                    ? "Judge blocked the release: " + judgeBlockReason + ". " + ReleasePipeline.VerifyReviewAdvice
                    : judgeBlockReason != null
                    ? "Judge blocked landing: " + judgeBlockReason + ". Approve to land the work anyway, or deny: FailPipeline stops the pipeline, RetryStage runs the Judge again."
                    : outputReviewNote != null ? "Its result failed the employee's output checks: " + outputReviewNote + ". Approve to accept it anyway, or deny." : null;
                mission.ReviewedByUserId = null;
                mission.ReviewedUtc = null;
                if (await _Service.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.WorkProduced }, MissionStatusEnum.Review, null, token).ConfigureAwait(false))
                {
                    _Service.OnReviewRequested?.Invoke(mission);
                    awaitingManualReview = true;
                }
            }

            // Pipeline handoff: if missions in the same voyage depend on this one, prepare them
            bool preparedDownstreamStages = false;
            if (!failedForScopeViolation && !awaitingManualReview && !MissionStateMachine.IsWaiting(mission.Status))
            {
                preparedDownstreamStages = await _Context.MissionHandoffService.TryHandoffToNextStageAsync(mission, token).ConfigureAwait(false);
            }

            Mission? missionAfterHandoff = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
            if (missionAfterHandoff != null)
            {
                mission = missionAfterHandoff;
            }

            // A review that no stage reads is settled here too, so its findings are up to date when the voyage ends. The
            // recorder of the attempt adds the outcome to this artifact.
            if ((mission.Status == MissionStatusEnum.WorkProduced || mission.Status == MissionStatusEnum.Failed || mission.Status == MissionStatusEnum.AwaitingAnswer)
                && FindingContract.Reviews(DutyResolver.OfOrBuild(mission)))
                await new HandoffArtifactService(_Database, _Logging, _Context.Findings).RecordAttemptAsync(mission, null, captain, null, token).ConfigureAwait(false);

            if (mission.Status == MissionStatusEnum.Failed ||
                mission.Status == MissionStatusEnum.Cancelled ||
                mission.Status == MissionStatusEnum.LandingFailed)
            {
                await _Context.MissionHandoffService.CancelDependentPipelineStagesAsync(mission, token).ConfigureAwait(false);
                await _Context.MissionHandoffService.UpdateVoyageTerminalStatusAsync(mission.VoyageId, token).ConfigureAwait(false);
            }

            await _Context.MissionOutcomeTelemetry.EmitMissionOutcomeTelemetryAsync(mission, captain, token).ConfigureAwait(false);

            bool shouldAttemptLanding =
                !awaitingManualReview &&
                !preparedDownstreamStages &&
                !hasDependentPipelineStages &&
                !landsNothing &&
                (mission.Status == MissionStatusEnum.WorkProduced ||
                mission.Status == MissionStatusEnum.PullRequestOpen);

            // Read-only missions (Audit/Research) and missions without a dock that are not held for review or feeding a
            // pipeline stage complete directly: there is nothing to land, and an empty diff is the expected outcome.
            if (landsNothing &&
                !awaitingManualReview &&
                !preparedDownstreamStages &&
                !hasDependentPipelineStages &&
                mission.Status == MissionStatusEnum.WorkProduced)
            {
                mission.CompletedUtc = DateTime.UtcNow;
                bool finished = await _Service.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.WorkProduced }, MissionStatusEnum.Complete, null, token).ConfigureAwait(false);
                _Logging.Info(_Header + (usesDock ? "read-only " + mission.Mode : mission.WorkspaceKind.ToString() + "-workspace") + " mission " + mission.Id +
                    " completed without landing (no commit expected)");
                if (finished && !usesDock) await RecordFinishedWithoutLandingAsync(mission, token).ConfigureAwait(false);
            }

            // In-dock Definition-of-Done gate: run the vessel's build + unit tests inside the mission's own
            // checkout before acceptance. A classified failure (Compile/TestFail/Timeout/Infra) blocks
            // landing and fails the mission so it surfaces (and can be recovered).
            if (shouldAttemptLanding && await TryFailForDefinitionOfDoneAsync(mission, dock, token).ConfigureAwait(false))
            {
                shouldAttemptLanding = false;
                // The outcome recorded above was work produced; this is the one that counts, with its reason.
                if (mission.Status == MissionStatusEnum.Failed) await _Context.MissionOutcomeTelemetry.EmitMissionOutcomeTelemetryAsync(mission, captain, token).ConfigureAwait(false);
            }

            // Per-vessel auto-land predicate: a change that is too large or touches denied/out-of-scope
            // paths holds for review instead of landing unattended.
            if (shouldAttemptLanding && await TryHoldForAutoLandAsync(mission, dock, token).ConfigureAwait(false))
            {
                shouldAttemptLanding = false;
                awaitingManualReview = true;
            }

            if (!shouldAttemptLanding)
            {
                _Logging.Debug(_Header + "skipping landing for mission " + mission.Id +
                    " because it is not a terminal landed stage yet (status: " + mission.Status + ")");
            }

            if (shouldAttemptLanding && await StaysParkedAsync(mission, token).ConfigureAwait(false)) shouldAttemptLanding = false;

            // Invoke OnMissionComplete synchronously (Phase A: push branch, create PR, or enqueue).
            // Captain stays in Working state until the handoff completes, preventing the captain
            // from being reassigned while git operations are still in progress.
            if (shouldAttemptLanding && dock != null && _Service.OnMissionComplete != null)
            {
                _Logging.Debug(_Header + "executing synchronous landing handoff for mission " + mission.Id);
                // Every check passed: from here the recovery of lost landings takes over.
                await _Context.InterruptedCompletions.EndAsync(mission.Id).ConfigureAwait(false);
                try
                {
                    await _Service.OnMissionComplete.Invoke(mission, dock).ConfigureAwait(false);
                    // The landing handler can return after logging an enqueue error. Require durable
                    // evidence of the MergeQueue handoff rather than treating that return as success.
                    Vessel? landingVessel = String.IsNullOrEmpty(mission.VesselId) ? null
                        : await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
                    Voyage? landingVoyage = String.IsNullOrEmpty(mission.VoyageId) ? null
                        : await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
                    Mission landed = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false) ?? mission;
                    if (EffectiveLanding.For(landed, landingVoyage, landingVessel, _Settings) == LandingModeEnum.MergeQueue
                        && !await ParkedWork.IsParkedAsync(_Database, landed, token).ConfigureAwait(false))
                    {
                        EnumerationResult<MergeEntry> entries = await _Database.MergeEntries.EnumerateAsync(
                            new EnumerationQuery { MissionId = mission.Id, MaxResults = 1 }, token).ConfigureAwait(false);
                        // A landing the handler itself settled (LandingFailed with its own reason) has no entry by design.
                        Mission? handedOff = entries.Objects.Count > 0 ? null : await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                        // Nor has one that a freeze holds: it lands when the freeze is released.
                        if (handedOff?.Status == MissionStatusEnum.WorkProduced
                            && await _Database.RecoveryState.ReadAsync(LandingHolds.StateKind, mission.Id, token).ConfigureAwait(false) == null)
                            throw new MergeQueueEntryNotFoundException(mission.Id);
                    }
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "error in mission complete handler for " + mission.Id + ": " + ex.ToString());
                    // Persist the failed handoff instead of leaving an idempotently skipped WorkProduced mission.
                    Mission? stranded = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                    if (stranded?.Status == MissionStatusEnum.WorkProduced)
                    {
                        DateTime version = stranded.LastUpdateUtc;
                        stranded.FailureKind = FailureKindMapper.FromLandingException(ex);
                        stranded.FailureReason = "Landing handoff failed: " + ex.Message;
                        MissionTransitionRequest strandedFailure = new MissionTransitionRequest { To = MissionStatusEnum.LandingFailed, ExpectedLastUpdateUtc = version };
                        strandedFailure.AllowedFrom.Add(MissionStatusEnum.WorkProduced);
                        if (await _Service.Transitions.TryTransitionAsync(stranded, strandedFailure, token).ConfigureAwait(false))
                        {
                            mission = stranded;
                            bool queueHandoffMissing = ex is MergeQueueEntryNotFoundException;
                            BlackBoxStepEnum strandedStep = queueHandoffMissing ? BlackBoxStepEnum.MissingMergeHandoff
                                : BlackBoxSiteFacts.LandingStepOf(ex, stranded.FailureKind == MissionFailureKindEnum.LandingConflict ? BlackBoxStepEnum.TargetIntegration : BlackBoxStepEnum.Unknown);
                            await _Context.MissionFailureCapture.RecordFailureAsync(stranded, MissionStatusEnum.WorkProduced, strandedStep, dock, context =>
                            {
                                context.Captain = captain;
                                BlackBoxSiteFacts.ApplyException(context, ex);
                            }, token).ConfigureAwait(false);
                            await _Context.MissionOutcomeTelemetry.EmitMissionOutcomeTelemetryAsync(stranded, captain, token).ConfigureAwait(false);
                        }
                    }
                }
            }

            // The handler may persist a new instance rather than mutate the supplied mission.
            mission = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false) ?? mission;
            // Retain worktrees needed by retry_landing and manual review.
            string? completionDockId = dock?.Id;
            bool cleanupArchitectBranch =
                preparedDownstreamStages &&
                DutyResolver.Of(mission) == DutyEnum.Plan;
            bool retainDockForReview =
                awaitingManualReview &&
                !hasDependentPipelineStages &&
                !String.IsNullOrEmpty(completionDockId);

            if (!String.IsNullOrEmpty(completionDockId) && !retainDockForReview
                && mission.Status != MissionStatusEnum.LandingFailed
                && !(mission.Status == MissionStatusEnum.WorkProduced
                    && !hasDependentPipelineStages && !preparedDownstreamStages))
            {
                // The dock lease (DockService) keeps a worktree that still has unlanded work. This path only forces the
                // cases it decided on: a pipeline handoff moves the branch to the next stage (which needs it checked out
                // in its own dock), and an opened pull request has already published the branch.
                string? completionForceReason = hasDependentPipelineStages || preparedDownstreamStages
                    ? "pipeline handoff: the next stage takes over branch " + (mission.BranchName ?? dock?.BranchName)
                    : mission.Status == MissionStatusEnum.PullRequestOpen ? "pull request opened: the branch is published" : null;
                try
                {
                    await _Docks.ReclaimAsync(completionDockId, token: token, forceReason: completionForceReason, caller: "MissionCompletion").ConfigureAwait(false);
                }
                catch (Exception reclaimEx)
                {
                    _Logging.Warn(_Header + "error reclaiming dock " + completionDockId + " after mission " + mission.Id + ": " + reclaimEx.Message);
                }
            }

            if (cleanupArchitectBranch)
            {
                await _Context.ArchitectFanOutService.CleanupArchitectBranchAsync(mission, dock, token).ConfigureAwait(false);
            }

            if (!usesDock && MissionStateMachine.IsTerminal(mission.Status)) await ReleaseWorkspaceAsync(mission, token).ConfigureAwait(false);

            // Release the captain to idle only AFTER the handoff and dock reclaim are done,
            // and only if the captain is still assigned to this mission. Orphan recovery can
            // finalize an older mission using a captain record that has already moved on.
            await ReleaseCaptainAfterCompletionAsync(captain, mission.Id).ConfigureAwait(false);

            _Context.MissionWaitCoordinator.RequestDispatch();
            return true;
        }

        /// <inheritdoc />
        internal async Task HandleClaimedCompletionAsync(Captain captain, string missionId, DateTime expectedVersion, CancellationToken token = default)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (String.IsNullOrEmpty(missionId)) return;

            // Deduplication is not keyed by mission id here: a mission-id gate (held past the handler) also swallowed
            // the completion of a later attempt of the same mission. Each process exit is claimed once by its caller
            // (IMissionMethods.TryClaimProcessExitAsync), and the core's first write is a compare-and-set on the status
            // it read, so a duplicate for the same attempt loses that write and stops.
            _CompletionRuns.Enter(missionId);
            try
            {
                await HandleCompletionCoreAsync(captain, missionId, token, expectedVersion).ConfigureAwait(false);
            }
            finally
            {
                _CompletionRuns.Exit(missionId);
                await _Context.ReviewResumption.OnCompletionEndedAsync(missionId, token).ConfigureAwait(false);
                await _Context.MissionHandoffService.SettleAfterCompletionAsync(missionId, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Whether the landing mode was None when the work was produced and is another one now, so that only a person lands it.
        /// While it is still None the landing handler may run: it lands nothing and tells the clients.
        /// </summary>
        internal async Task<bool> StaysParkedAsync(Mission mission, CancellationToken token)
        {
            if (await ReadLandingModeAsync(mission, token).ConfigureAwait(false) == LandingModeEnum.None
                || !await ParkedWork.IsParkedAsync(_Database, mission, token).ConfigureAwait(false)) return false;
            _Logging.Info(_Header + "not landing mission " + mission.Id + ": the landing mode was None when its work was produced");
            return true;
        }

        private async Task<LandingModeEnum> ReadLandingModeAsync(Mission mission, CancellationToken token)
        {
            Vessel? vessel = String.IsNullOrEmpty(mission.VesselId) ? null : await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
            Voyage? voyage = String.IsNullOrEmpty(mission.VoyageId) ? null : await _Database.Voyages.ReadAsync(mission.VoyageId, token).ConfigureAwait(false);
            return EffectiveLanding.Configured(voyage, vessel, _Settings);
        }

        internal async Task<string?> ReadDockHeadAsync(Dock dock, CancellationToken token)
        {
            if (String.IsNullOrEmpty(dock.WorktreePath)) return null;
            DockHost? harborHost = _Context.StageCheckRunner.HarborHostFor(dock);
            IRepositoryInspector? git = harborHost != null ? harborHost.Git : _Git;
            if (git == null) return null;
            try
            {
                return await git.GetHeadCommitHashAsync(dock.WorktreePath!, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not read HEAD of dock " + dock.Id + ": " + ex.Message);
                return null;
            }
        }

        internal async Task<string?> CheckStageCommitContinuityAsync(Mission mission, Dock dock, CancellationToken token)
        {
            if (String.IsNullOrEmpty(mission.DependsOnMissionId) || String.IsNullOrEmpty(dock.WorktreePath)) return null;
            Mission? upstream = await _Database.Missions.ReadAsync(mission.DependsOnMissionId!, token).ConfigureAwait(false);
            if (upstream == null || String.IsNullOrEmpty(upstream.CommitHash)) return null;
            if (!String.Equals(upstream.BranchName, mission.BranchName, StringComparison.Ordinal)) return null;

            DockHost? harborHost = _Context.StageCheckRunner.HarborHostFor(dock);
            IRepositoryInspector? git = harborHost != null ? harborHost.Git : _Git;
            if (git == null) return null;

            string? head = await ReadDockHeadAsync(dock, token).ConfigureAwait(false);
            if (String.IsNullOrEmpty(head)) return null;
            if (String.Equals(head, upstream.CommitHash, StringComparison.OrdinalIgnoreCase)) return null;

            bool? contained;
            try
            {
                contained = await git.IsAncestorAsync(dock.WorktreePath!, upstream.CommitHash!, head!, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not verify commit continuity for mission " + mission.Id + ": " + ex.Message);
                return null;
            }

            if (contained == true) return null;

            string where = harborHost != null ? "Harbor " + harborHost.HarborId : "the Admiral host";
            return "Commit continuity check failed: branch " + mission.BranchName + " on " + where + " starts at " + head
                + ", which does not contain commit " + upstream.CommitHash + " produced by the previous stage " + upstream.Id + ". "
                + "The previous stage ran on a different host and its commits are not in this repository, so this stage would have started without them. "
                + "Remediation: run the stage where the previous stage ran (connect that Harbor, or turn off Require Harbor for launch if it ran on the Admiral), "
                + "or push branch " + mission.BranchName + " to the vessel's remote, then restart this mission.";
        }

        internal async Task ReleaseCaptainAfterCompletionAsync(Captain captain, string missionId)
        {
            // Compare-and-set: release only while the captain still holds this mission. Orphan recovery can finalize an
            // older mission using a captain record that has already moved on, and that newer assignment must survive.
            try
            {
                bool released = await _Database.Captains.TryReleaseFromMissionAsync(captain.Id, missionId, CancellationToken.None).ConfigureAwait(false);
                if (released)
                    _Logging.Info(_Header + "released captain " + captain.Id + " after mission " + missionId);
                else
                    _Logging.Debug(_Header + "skipping captain release for mission " + missionId + " because captain " + captain.Id + " no longer holds it");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not release captain " + captain.Id + " after mission " + missionId + ": " + ex.Message);
            }
        }

        internal bool TryValidateJudgePassOutput(string? agentOutput, out string? failureReason)
        {
            // Delegate the bounded three-lens PASS contract to the pure JudgeContract so the prompt builders,
            // this gate, and the tests share one definition.
            string narrative = ExtractJudgeNarrative(agentOutput ?? String.Empty);
            if (JudgeContract.ValidatePass(agentOutput, narrative, out failureReason))
            {
                return true;
            }

            return false;
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// Core completion logic, called under in-flight deduplication guard.
        /// </summary>
        /// <summary>
        /// If a completion looks like a no-op false-complete, re-dispatch the mission to a fresh captain
        /// (bounded by <see cref="ArmadaSettings.MaxNoOpRedispatchAttempts"/>) or, once exhausted, fail it
        /// so it surfaces in the operator inbox. Returns true when the completion was handled as a no-op
        /// (the caller must not proceed to landing).
        /// </summary>
        /// <summary>
        /// Run the pre-land dock-boundary scanner for the mission's vessel. On a finding, fail the mission
        /// with a redaction-safe reason (which surfaces it in the operator inbox) and return true so the
        /// caller does not land. Returns false when the vessel has no boundary rules or the dock is clean.
        /// </summary>
        private async Task<bool> TryFailMissionForBoundaryViolationAsync(Mission mission, Dock? dock, CancellationToken token)
        {
            if (String.IsNullOrEmpty(mission.VesselId)) return false;
            Vessel? vessel = await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
            if (vessel == null) return false;

            DockBoundaryPolicy policy = new DockBoundaryPolicy
            {
                SecretScanEnabled = vessel.SecretScanEnabled,
                ProtectedPathGlobs = vessel.ProtectedPathPatterns ?? new List<string>(),
                PrivateIdentifiers = vessel.PrivateIdentifierDenylist ?? new List<string>(),
            };
            List<BoundaryFinding> findings = await new Armada.Core.Services.Releases.VersionDiffGuard(_Database).ScanAsync(mission, token).ConfigureAwait(false);
            if (policy.HasAnyRule())
            {
                DiffChangeSummary changes = await ResolveDiffChangeSummaryAsync(mission, vessel, dock, token).ConfigureAwait(false);
                findings.AddRange(DockBoundaryScanner.Scan(mission.DiffSnapshot, changes.ChangedPaths, policy));
            }

            if (findings.Count == 0) return false;

            if (dock != null)
            {
                try { await _Context.MissionReviewService.ReclaimMissionDockAsync(dock.Id, token, "boundary violation fails the mission").ConfigureAwait(false); }
                catch (Exception ex) { _Logging.Warn(_Header + "boundary reclaim error for mission " + mission.Id + ": " + ex.ToString()); }
            }

            MissionStatusEnum boundaryStatusBefore = mission.Status;
            string? boundaryCaptainId = mission.CaptainId;
            mission.FailureReason = DockBoundaryScanner.Summarize(findings);
            mission.FailureKind = MissionFailureKindEnum.Boundary;
            mission.CaptainId = null;
            mission.DockId = null;
            mission.ProcessId = null;
            mission.CompletedUtc = DateTime.UtcNow;
            if (!await _Service.Transitions.TryTransitionAsync(mission, new[] { boundaryStatusBefore }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false)) return true;
            _Logging.Warn(_Header + "mission " + mission.Id + " blocked by dock-boundary scanner (" + findings.Count + " finding(s))");
            await _Context.MissionFailureCapture.RecordFailureAsync(mission, boundaryStatusBefore, BlackBoxStepEnum.BoundaryViolation, dock, context =>
            {
                context.Vessel = vessel;
                context.CaptainId = boundaryCaptainId;
                // Private identifiers are never named (the finding's rule is the identifier itself).
                foreach (BoundaryFinding finding in findings)
                    context.BoundaryFindings.Add(finding.Kind + (finding.Kind == "private-identifier" ? "" : " " + finding.RuleId) + " " + finding.Path + (finding.Line.HasValue ? ":" + finding.Line.Value : ""));
            }, token).ConfigureAwait(false);
            await _Context.MissionHandoffService.CancelDependentPipelineStagesAsync(mission, token).ConfigureAwait(false);
            await _Context.MissionHandoffService.UpdateVoyageTerminalStatusAsync(mission.VoyageId, token).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Size and path facts for a mission's change. Parses the persisted diff snapshot by its hunk ranges and,
        /// when the dock's worktree is still on disk, combines it with git's --name-status / --numstat output for
        /// the branch (union of paths, larger counts), so a missing or partial snapshot cannot hide a change.
        /// </summary>
        private async Task<DiffChangeSummary> ResolveDiffChangeSummaryAsync(Mission mission, Vessel vessel, Dock? dock, CancellationToken token)
        {
            DiffChangeSummary summary = DiffChangeSummary.FromUnifiedDiff(mission.DiffSnapshot);
            DockHost? harborHost = _Context.StageCheckRunner.HarborHostFor(dock);
            IRepositoryInspector? git = harborHost != null ? harborHost.Git : _Git;
            if (git == null || dock == null || String.IsNullOrEmpty(dock.WorktreePath) || !await _Context.StageCheckRunner.DockDirectoryExistsAsync(harborHost, dock.WorktreePath!, token).ConfigureAwait(false))
                return summary;

            string baseBranch = String.IsNullOrEmpty(vessel.DefaultBranch) ? "main" : vessel.DefaultBranch;
            try
            {
                IReadOnlyList<GitChangedFile> gitChanges = await git.GetBranchChangesAsync(dock.WorktreePath!, baseBranch, token).ConfigureAwait(false);
                return DiffChangeSummary.Combine(summary, DiffChangeSummary.FromGitChanges(gitChanges));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is TimeoutException)
            {
                _Logging.Warn(_Header + "could not list branch changes for mission " + mission.Id + " in " + dock.WorktreePath + ": " + ex.Message);
                return summary;
            }
        }

        /// <summary>
        /// Evaluate the vessel's auto-land predicate against a mission that would otherwise land. When the
        /// change violates the vessel's file/line/path rules, route the mission to Review and return true so
        /// the caller holds instead of landing. Returns false when auto-land is disabled or the change is
        /// within the rules.
        /// </summary>
        /// <summary>
        /// Run the vessel's in-dock Definition-of-Done gate for a mission about to land. On a classified
        /// failure (Compile/TestFail/Timeout/Infra), fail the mission with the classified reason, cancel
        /// dependent pipeline stages, and return true so the caller does not land. Returns false when the
        /// gate is disabled/unconfigured or the change passed. A mission cancelled while its gate runs stops the
        /// gate's command (<see cref="MissionService.StopCompletionCommands"/>) and returns true without recording a failure.
        /// </summary>
        private async Task<bool> TryFailForDefinitionOfDoneAsync(Mission mission, Dock? dock, CancellationToken token)
        {
            if (_DefinitionOfDone == null) return false;
            if (String.IsNullOrEmpty(mission.VesselId)) return false;
            if (dock == null || String.IsNullOrEmpty(dock.WorktreePath)) return false;

            Vessel? vessel = await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
            if (vessel == null || !vessel.DefinitionOfDoneEnabled) return false;

            DockHost? harborHost = _Context.StageCheckRunner.HarborHostFor(dock);
            DefinitionOfDoneResult result;
            using (CancellationTokenSource missionRun = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                _CompletionRuns.RegisterCommand(missionRun, mission.Id);
                try
                {
                    // A cancel that landed before the run was registered is read here; a later one cancels missionRun.
                    Mission? current = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
                    if (current == null || current.Status == MissionStatusEnum.Cancelled) return true;

                    result = harborHost != null
                        ? await _DefinitionOfDone.EvaluateOnHostAsync(vessel, dock.WorktreePath!, harborHost.Commands, missionRun.Token).ConfigureAwait(false)
                        : await _DefinitionOfDone.EvaluateAsync(vessel, dock.WorktreePath!, missionRun.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (missionRun.IsCancellationRequested && !token.IsCancellationRequested)
                {
                    _Logging.Info(_Header + "mission " + mission.Id + " was cancelled during its Definition-of-Done gate; the gate command was stopped");
                    return true;
                }
                finally
                {
                    _CompletionRuns.UnregisterCommand(missionRun);
                }

                // Cancelled after the gate finished: neither land nor fail the cancelled mission.
                if (missionRun.IsCancellationRequested && !token.IsCancellationRequested) return true;
            }

            if (result.Passed) return false;

            MissionStatusEnum dodStatusBefore = mission.Status;
            mission.FailureReason = "Definition-of-Done gate failed (" + result.Outcome + "): " + result.Detail;
            mission.FailureKind = FailureKindMapper.FromDefinitionOfDone(result.Outcome);
            mission.CompletedUtc = DateTime.UtcNow;
            if (!await _Service.Transitions.TryTransitionAsync(mission, new[] { dodStatusBefore }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false)) return true;
            _Logging.Warn(_Header + "mission " + mission.Id + " failed the Definition-of-Done gate (" + result.Outcome + ")");
            await _Context.MissionFailureCapture.RecordFailureAsync(mission, dodStatusBefore, BlackBoxStepEnum.DefinitionOfDone, dock, context =>
            {
                context.Vessel = vessel;
                context.FailingCommand = vessel.DefinitionOfDoneBuildCommand ?? vessel.DefinitionOfDoneTestCommand;
                context.CommandOutput = result.Detail;
                context.Note = "Definition-of-Done outcome: " + result.Outcome + ".";
            }, token).ConfigureAwait(false);

            await _Context.MissionHandoffService.CancelDependentPipelineStagesAsync(mission, token).ConfigureAwait(false);
            await _Context.MissionHandoffService.UpdateVoyageTerminalStatusAsync(mission.VoyageId, token).ConfigureAwait(false);
            return true;
        }

        private async Task<DateTime?> ReviewDeadlineAsync(Mission mission, CancellationToken token)
        {
            RunApprovalOptions? options = await ReadApprovalOptionsAsync(mission, token).ConfigureAwait(false);
            return options != null ? DateTime.UtcNow.AddSeconds(options.TimeoutSeconds)
                : _Settings.ReviewTimeoutMinutes > 0 ? DateTime.UtcNow.AddMinutes(_Settings.ReviewTimeoutMinutes) : (DateTime?)null;
        }

        private async Task<bool> TryHoldForAutoLandAsync(Mission mission, Dock? dock, CancellationToken token)
        {
            RunApprovalOptions? holdApproval = await ReadApprovalOptionsAsync(mission, token).ConfigureAwait(false);
            if (holdApproval?.ApproveAll == true) return false;
            if (String.IsNullOrEmpty(mission.VesselId)) return false;
            Vessel? vessel = await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
            if (vessel == null || !vessel.AutoLandEnabled) return false;

            DiffChangeSummary changes = await ResolveDiffChangeSummaryAsync(mission, vessel, dock, token).ConfigureAwait(false);
            List<string> changedPaths = changes.ChangedPaths;
            int filesChanged = changes.FileCount;
            int linesChanged = changes.ChangedLineCount;

            AutoLandPolicy policy = new AutoLandPolicy
            {
                Enabled = true,
                MaxFiles = vessel.AutoLandMaxFiles,
                MaxLines = vessel.AutoLandMaxLines,
                PathAllowGlobs = vessel.AutoLandPathAllowGlobs ?? new List<string>(),
                PathDenyGlobs = vessel.AutoLandPathDenyGlobs ?? new List<string>(),
            };

            AutoLandDecision decision = AutoLandPredicate.Evaluate(filesChanged, linesChanged, changedPaths, policy);
            if (decision.Land) return false;

            MissionStatusEnum holdStatusBefore = mission.Status;
            mission.CompletedUtc = DateTime.UtcNow;
            mission.ReviewRequestedUtc = DateTime.UtcNow;
            mission.ReviewDeadlineUtc = await ReviewDeadlineAsync(mission, token).ConfigureAwait(false);
            // Every hold waits for a person's decision, so review/approve and review/deny answer it (issue 124).
            mission.RequiresReview = true;
            mission.ReviewComment = "Auto-land held: " + (decision.HoldReason ?? "change exceeds auto-land rules") + ". Approve to land the change, or deny.";
            mission.ReviewedByUserId = null;
            mission.ReviewedUtc = null;
            if (!await _Service.Transitions.TryTransitionAsync(mission, new[] { holdStatusBefore }, MissionStatusEnum.Review, null, token).ConfigureAwait(false)) return true;
            _Service.OnReviewRequested?.Invoke(mission);
            _Logging.Info(_Header + "auto-land held mission " + mission.Id + " for review: " + (decision.HoldReason ?? "rules"));
            return true;
        }

        /// <summary>
        /// Finish a mission without a dock that produced its work but was never settled (an Admiral restart between the two),
        /// as the completion path would have (AG-6.7). Nothing is landed.
        /// </summary>
        internal async Task<bool> FinishWithoutLandingAsync(Mission mission, CancellationToken token)
        {
            if (mission.WorkspaceKind == WorkspaceKindEnum.Dock || mission.Status != MissionStatusEnum.WorkProduced) return false;
            mission.CompletedUtc = DateTime.UtcNow;
            if (!await _Service.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.WorkProduced }, MissionStatusEnum.Complete, null, token).ConfigureAwait(false)) return false;
            await RecordFinishedWithoutLandingAsync(mission, token).ConfigureAwait(false);
            await ReleaseWorkspaceAsync(mission, token).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Whether a mission lands nothing: a read-only mode (Audit, Research) writes a report, and a mission without a dock has no branch.
        /// </summary>
        internal static bool LandsNothing(Mission mission)
        {
            return MissionModeContract.IsReadOnly(mission.Mode) || mission.WorkspaceKind != WorkspaceKindEnum.Dock;
        }

        /// <summary>
        /// Finish an approved review of a mission that lands nothing, as the completion path finishes one that needed no review
        /// (AG-8.39). A Judge has no diff, so sending it to landing would leave it WorkProduced for ever.
        /// </summary>
        internal async Task<bool> FinishApprovedWithoutLandingAsync(Mission mission, CancellationToken token)
        {
            if (!LandsNothing(mission) || mission.Status != MissionStatusEnum.WorkProduced) return false;
            mission.CompletedUtc = DateTime.UtcNow;
            if (!await _Service.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.WorkProduced }, MissionStatusEnum.Complete, null, token).ConfigureAwait(false)) return false;
            _Logging.Info(_Header + "approved review of mission " + mission.Id + " completed without landing (no commit expected)");
            if (mission.WorkspaceKind != WorkspaceKindEnum.Dock)
            {
                await RecordFinishedWithoutLandingAsync(mission, token).ConfigureAwait(false);
                await ReleaseWorkspaceAsync(mission, token).ConfigureAwait(false);
            }
            return true;
        }

        private async Task RecordFinishedWithoutLandingAsync(Mission mission, CancellationToken token)
        {
            _Service.OnFinishedWithoutLanding?.Invoke(mission);
            try
            {
                await _Database.Events.CreateAsync(new ArmadaEvent(WorkspaceEvents.FinishedWithoutLanding,
                    "Mission " + mission.Title + " finished in a " + mission.WorkspaceKind + " workspace: its output contract was met and there was nothing to land.")
                {
                    TenantId = mission.TenantId,
                    UserId = mission.UserId,
                    EntityType = "mission",
                    EntityId = mission.Id,
                    MissionId = mission.Id,
                    VoyageId = mission.VoyageId,
                    VesselId = mission.VesselId,
                    CaptainId = mission.CaptainId
                }, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _Logging.Warn(_Header + "could not record that mission " + mission.Id + " finished without landing: " + ex.Message);
            }
        }

        private async Task ReleaseWorkspaceAsync(Mission mission, CancellationToken token)
        {
            try
            {
                await _Context.ScratchWorkspaces.FinishMissionAsync(mission, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The workspace sweep removes what this could not.
                _Logging.Warn(_Header + "could not release the scratch workspace of mission " + mission.Id + ": " + ex.Message);
            }
        }

        private async Task<bool> LeftNothingAsync(Mission mission, CancellationToken token)
        {
            if (!String.IsNullOrWhiteSpace(StageSubmissionText.EffectiveOutput(mission))) return false;
            return (await _Database.Artifacts.EnumerateAttachedToMissionsAsync(new[] { mission.Id }, token).ConfigureAwait(false)).Count == 0;
        }

        private async Task<bool> TryRejectNoOpCompletionAsync(Mission mission, Dock? dock, CancellationToken token)
        {
            // A captain that reported BLOCKED and left nothing on its branch is not unfinished: re-dispatching it reruns the
            // same blocked analysis. Verifier stages keep their own BLOCKED meaning (back to the Worker).
            if (await TryFailCaptainBlockedAsync(mission, dock, token).ConfigureAwait(false)) return true;

            // A work stage that ended without a commit, a diff or its completion line stopped early (a model ending its
            // turn mid-task), however long it ran. Review and planning stages never commit, so they are exempt. The
            // repository decides, not the transcript: a missing or malformed completion line with nothing on the branch is
            // unfinished work, and one with work on the branch is repaired later (RecordWorkStageRepairsAsync). A Test
            // Engineer that reported a blocking defect ends with the blocked marker instead and is not unfinished.
            // The stored diff is against the vessel default branch and can predate this dock, so when the dock start
            // commit is known, the files changed since that commit are the work signal. When it is unknown, or Git cannot
            // answer, the stored diff is the evidence as before; the check always runs. The stored diff itself is left
            // unchanged for landing display.
            bool workStage = OutputRepairService.IsRepositoryWorkStage(mission)
                && !(DutyResolver.Of(mission) == DutyEnum.Test && VerifierContract.IsBlocked(StageSubmissionText.EffectiveOutput(mission)));
            string? startCommit = dock == null ? null : _Context.MissionScopeGuard.TryReadDockStartCommit(dock, mission);
            string? changeEvidence = mission.DiffSnapshot;
            if (dock != null && !String.IsNullOrWhiteSpace(startCommit))
            {
                bool? changedSinceStart = await TryReadFilesChangedSinceDockStartAsync(dock, startCommit, token).ConfigureAwait(false);
                if (changedSinceStart == null)
                {
                    _Logging.Warn(_Header + "no-op check for mission " + mission.Id + " falls back to the stored diff because changes since dock " +
                        dock.Id + " start commit " + startCommit + " are unknown");
                }
                else if (changedSinceStart.Value)
                {
                    if (String.IsNullOrWhiteSpace(changeEvidence)) changeEvidence = _ChangedSinceDockStartEvidence;
                }
                else
                {
                    changeEvidence = null;
                }
            }

            // A mission without a dock reaches this only when it left neither output nor an artifact.
            bool unfinished = mission.WorkspaceKind != WorkspaceKindEnum.Dock || workStage && dock != null
                && NoOpCompletionDetector.IsUnfinishedWork(changeEvidence, StageSubmissionText.EffectiveOutput(mission), startCommit, mission.CommitHash);
            if (!unfinished && !NoOpCompletionDetector.IsNoOp(changeEvidence, StageSubmissionText.EffectiveOutput(mission), mission.TotalRuntimeMs))
                return false;

            // UnlandedWorkRecovery owns the decision (rows no_op_*): a work stage is re-dispatched while its no-op allowance
            // lasts, then tiered up, then failed. A review, planning, release or operations stage that changed nothing is not a
            // no-op (a release may already have published and a deployment has run, so neither is started again here).
            WorkRecoveryVerdict noOpVerdict = new UnlandedWorkRecovery(_Settings).Decide(mission, RecoveryCauseEnum.NoOp);
            if (noOpVerdict.Action == WorkRecoveryActionEnum.NoAction) return false;

            // Release the dock/captain before re-dispatching or failing.
            if (dock != null)
            {
                try { await _Context.MissionReviewService.ReclaimMissionDockAsync(dock.Id, token, "no-op completion is re-dispatched or failed").ConfigureAwait(false); }
                catch (Exception ex) { _Logging.Warn(_Header + "no-op reclaim error for mission " + mission.Id + ": " + ex.ToString()); }
            }

            int maxAttempts = noOpVerdict.Limit;
            if (noOpVerdict.Action == WorkRecoveryActionEnum.Requeue)
            {
                // The retry takes over this attempt's usage reservation instead of adding a second one (in memory only:
                // after a restart the retry simply reserves again, which over-reserves but never under-reserves).
                if (!String.IsNullOrEmpty(mission.UsageAdmissionExecutionKey)) _UsageSelection.SetCarry(mission.Id, mission.UsageAdmissionExecutionKey);
                MissionStatusEnum noOpRetryFrom = mission.Status;
                UnlandedWorkRecovery.Spend(mission, RecoveryCauseEnum.NoOp);
                mission.CaptainId = null;
                mission.DockId = null;
                mission.ProcessId = null;
                mission.PrUrl = null;
                mission.CommitHash = null;
                mission.DiffSnapshot = null;
                mission.AgentOutput = null;
                mission.FailureReason = null;
                mission.FailureKind = null;
                mission.StartedUtc = null;
                mission.CompletedUtc = null;
                mission.TotalRuntimeMs = null;
                if (!await _Service.Transitions.TryTransitionAsync(mission, new[] { noOpRetryFrom }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false)) return true;
                _Logging.Warn(_Header + (unfinished ? "unfinished completion (no commit, no diff, no completion line)" : "no-op completion") + " detected for mission " + mission.Id +
                    "; re-dispatching (attempt " + mission.NoOpRedispatchAttempts + "/" + maxAttempts + ")");

                if (!String.IsNullOrEmpty(mission.VesselId))
                {
                    Vessel? vessel = await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
                    if (vessel != null) await _Context.MissionLauncher.TryAssignAsync(mission, vessel, token).ConfigureAwait(false);
                }
                return true;
            }

            // Retries exhausted. RS-5.6: a repeated no-op or unfinished run tiers up to the next captain on the ladder,
            // which gets its own re-dispatches; past the last hop it fails to the operator inbox.
            string? noOpCaptainId = mission.CaptainId;
            Captain? noOpCaptain = String.IsNullOrEmpty(noOpCaptainId) ? null : await _Database.Captains.ReadAsync(noOpCaptainId!, token).ConfigureAwait(false);
            TierUpChoice? noOpTierUp = noOpCaptain == null || noOpVerdict.Action != WorkRecoveryActionEnum.TierUp ? null : await _Context.MissionTierUpService.ChooseTierUpAsync(mission, noOpCaptainId, token).ConfigureAwait(false);
            if (noOpCaptain != null && noOpTierUp != null)
            {
                int spent = mission.NoOpRedispatchAttempts;
                mission.NoOpRedispatchAttempts = 0;
                mission.PrUrl = null;
                mission.CommitHash = null;
                mission.TotalRuntimeMs = null;
                string noOpReason = (unfinished ? "it repeatedly ended its run without a commit, a diff or the completion line" : "it repeatedly completed with no changes")
                    + " after " + spent + " re-dispatch attempt(s)";
                TierUpMemory noOpMemory = new TierUpMemory(noOpReason, unfinished ? BlackBoxStepEnum.Unfinished : BlackBoxStepEnum.NoOp, MissionFailureKindEnum.NoOp);
                if (!await _Context.MissionTierUpService.ApplyTierUpAsync(mission, noOpCaptain, noOpTierUp, noOpMemory, token).ConfigureAwait(false)) return true;
                if (!String.IsNullOrEmpty(mission.VesselId))
                {
                    Vessel? vessel = await _Database.Vessels.ReadAsync(mission.VesselId, token).ConfigureAwait(false);
                    if (vessel != null) await _Context.MissionLauncher.TryAssignAsync(mission, vessel, token).ConfigureAwait(false);
                }
                return true;
            }

            MissionStatusEnum noOpStatusBefore = mission.Status;
            mission.FailureReason = unfinished
                ? (CaptainBlockedContract.HasResultLine(StageSubmissionText.EffectiveOutput(mission)) || CaptainBlockedContract.IsReported(StageSubmissionText.EffectiveOutput(mission))
                    ? "Unfinished completion: the captain repeatedly ended its run without a commit or a diff, after "
                        + mission.NoOpRedispatchAttempts + " re-dispatch attempt(s), although its output carried a result or blocking line. Read its output: the brief may ask for a change that is impossible or already present."
                    : "Unfinished completion: the captain repeatedly ended its run without a commit, a diff or the completion line, after "
                        + mission.NoOpRedispatchAttempts + " re-dispatch attempt(s). The model is stopping mid-task; check its context window and output limits, or use a stronger captain.")
                : "No-op completion: the captain repeatedly completed with no changes after " +
                    mission.NoOpRedispatchAttempts + " re-dispatch attempt(s). Likely an impossible or mis-specified mission.";
            mission.FailureKind = MissionFailureKindEnum.NoOp;
            mission.CaptainId = null;
            mission.DockId = null;
            mission.ProcessId = null;
            mission.CompletedUtc = DateTime.UtcNow;
            if (!await _Service.Transitions.TryTransitionAsync(mission, new[] { noOpStatusBefore }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false)) return true;
            _Logging.Warn(_Header + "no-op completion for mission " + mission.Id +
                " exhausted re-dispatch attempts; failing to operator inbox");
            await _Context.MissionFailureCapture.RecordFailureAsync(mission, noOpStatusBefore, unfinished ? BlackBoxStepEnum.Unfinished : BlackBoxStepEnum.NoOp, dock, context =>
            {
                context.CaptainId = noOpCaptainId;
                context.Note = "Re-dispatch attempts used: " + mission.NoOpRedispatchAttempts + " of " + maxAttempts + ".";
            }, token).ConfigureAwait(false);
            await _Context.MissionHandoffService.CancelDependentPipelineStagesAsync(mission, token).ConfigureAwait(false);
            await _Context.MissionHandoffService.UpdateVoyageTerminalStatusAsync(mission.VoyageId, token).ConfigureAwait(false);
            return true;
        }

        // Whether any file other than a scratch file changed in the dock after startCommit. Null means the start commit or
        // worktree is missing or Git could not answer; callers must not read that unknown as an empty change list.
        private async Task<bool?> TryReadFilesChangedSinceDockStartAsync(Dock dock, string? startCommit, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(dock.WorktreePath) || String.IsNullOrWhiteSpace(startCommit))
                return null;

            DockHost? harborHost = _Context.StageCheckRunner.HarborHostFor(dock);
            IRepositoryInspector? git = harborHost != null ? harborHost.Git : _Git;
            if (git == null)
                return null;

            try
            {
                IReadOnlyList<string> changedFiles = await git.GetChangedFilesSinceAsync(dock.WorktreePath, startCommit, token).ConfigureAwait(false);
                return changedFiles.Any(path => !ScratchFileMatcher.IsScratchFile(path));
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not read files changed since dock " + dock.Id + " started: " + ex.Message);
                return null;
            }
        }

        private async Task<bool> TryFailCaptainBlockedAsync(Mission mission, Dock? dock, CancellationToken token)
        {
            if (VerifierContract.Applies(DutyResolver.Of(mission))) return false;
            string? output = StageSubmissionText.EffectiveOutput(mission);
            if (!CaptainBlockedContract.IsReported(output) || CaptainBlockedContract.HasCompletionOrVerdict(output)) return false;

            string? startCommit = dock != null ? _Context.MissionScopeGuard.TryReadDockStartCommit(dock, mission) : null;
            if (ContractRepair.HasNewWork(mission.DiffSnapshot, startCommit, mission.CommitHash)) return false;

            if (dock != null)
            {
                try { await _Context.MissionReviewService.ReclaimMissionDockAsync(dock.Id, token).ConfigureAwait(false); }
                catch (Exception ex) { _Logging.Warn(_Header + "blocked reclaim error for mission " + mission.Id + ": " + ex.ToString()); }
            }

            string? captainId = mission.CaptainId;
            MissionStatusEnum blockedStatusBefore = mission.Status;
            mission.FailureReason = CaptainBlockedContract.FailureReason(output);
            mission.FailureKind = MissionFailureKindEnum.Blocked;
            mission.CaptainId = null;
            mission.DockId = null;
            mission.ProcessId = null;
            mission.CompletedUtc = DateTime.UtcNow;
            if (!await _Service.Transitions.TryTransitionAsync(mission, new[] { blockedStatusBefore }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false)) return true;
            _Logging.Warn(_Header + "captain reported BLOCKED for mission " + mission.Id + " with no work on its branch; failing to operator inbox without re-dispatch");
            await _Context.MissionFailureCapture.RecordFailureAsync(mission, blockedStatusBefore, BlackBoxStepEnum.CaptainBlocked, dock, context => context.CaptainId = captainId, token).ConfigureAwait(false);

            try
            {
                ArmadaEvent blockedEvent = new ArmadaEvent(CaptainBlockedContract.EventType, "Captain reported BLOCKED: " + mission.Title);
                blockedEvent.TenantId = mission.TenantId;
                blockedEvent.UserId = mission.UserId;
                blockedEvent.EntityType = "mission";
                blockedEvent.EntityId = mission.Id;
                blockedEvent.CaptainId = captainId;
                blockedEvent.MissionId = mission.Id;
                blockedEvent.VesselId = mission.VesselId;
                blockedEvent.VoyageId = mission.VoyageId;
                blockedEvent.Payload = JsonSerializer.Serialize(new MissionBlockedByCaptainPayload
                {
                    MissionId = mission.Id,
                    CaptainId = captainId,
                    EmployeeName = mission.EmployeeName,
                    Reason = CaptainBlockedContract.ExtractReason(output)
                });
                await _Database.Events.CreateAsync(blockedEvent, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                _Logging.Warn(_Header + "could not record " + CaptainBlockedContract.EventType + " for mission " + mission.Id + ": " + ex.Message);
            }

            await _Context.MissionHandoffService.CancelDependentPipelineStagesAsync(mission, token).ConfigureAwait(false);
            await _Context.MissionHandoffService.UpdateVoyageTerminalStatusAsync(mission.VoyageId, token).ConfigureAwait(false);
            return true;
        }

        private static string ExtractJudgeNarrative(string agentOutput)
        {
            if (String.IsNullOrWhiteSpace(agentOutput)) return String.Empty;

            List<string> lines = new List<string>();
            string[] split = agentOutput.Replace("\r\n", "\n").Split('\n');

            foreach (string rawLine in split)
            {
                string line = rawLine.Trim();
                if (String.IsNullOrWhiteSpace(line)) continue;
                if (ArchitectPlanText.IsAgentTelemetryLine(line)) continue;
                if (JudgeVerdictParser.ParseLine(line).HasValue) continue;

                lines.Add(line);
            }

            return String.Join(" ", lines);
        }

        #endregion
    }
}
