namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// An atomic unit of work assigned to a captain.
    /// </summary>
    public class Mission
    {
        // Bound to the locally owned launch/cleanup operation, never serialized or used to select an account.
        internal string? UsageAdmissionExecutionKey { get; set; }

        // Monitoring may resolve scalar routing preferences without persisting or changing the caller's mission.
        internal Mission AdmissionView() => (Mission)MemberwiseClone();

        /// <summary>Transient admission-only recovery authorization, resolved from the scoped audit ledger.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        internal UsageSelectionRecovery? UsageRecovery { get; set; }

        /// <summary>
        /// Transient preview-only scope: a mission-less preview asked for by a tenant administrator sees every captain in
        /// the tenant, whoever owns it. Never set on a real mission, never stored or serialized.
        /// </summary>
        [System.Text.Json.Serialization.JsonIgnore]
        internal bool PreviewAnyUser { get; set; }

        #region Public-Members

        /// <summary>
        /// Unique identifier.
        /// </summary>
        public string Id
        {
            get => _Id;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Id));
                _Id = value;
            }
        }

        /// <summary>
        /// Tenant identifier.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Owning user identifier.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Parent voyage identifier.
        /// </summary>
        public string? VoyageId { get; set; } = null;

        /// <summary>
        /// Target vessel identifier.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Assigned captain identifier. Set by dispatch when the mission is actually assigned to a captain;
        /// this is the captain that ran (or is running) the mission, which may differ from
        /// <see cref="RequestedCaptainId"/> when the preferred captain was busy and dispatch fell back by tier.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Optional preferred (dictated) captain identifier for this mission, referenced by captain id
        /// (cpt_ prefix). Resolved at creation from the dispatch payload, the voyage override, or the employee
        /// default. When set and that captain is idle, dispatch assigns it (bypassing the employee fence);
        /// when it is busy, dispatch falls back to an idle captain at or above <see cref="Tier"/>. Null means
        /// no preference (normal employee/tier routing).
        /// </summary>
        public string? RequestedCaptainId { get; set; } = null;

        /// <summary>
        /// Optional captain target: a specific captain, any captain on a runtime login, or any captain of a runtime, with
        /// an optional selection strategy and whether to wait for a match. Null routes exactly as before (requested
        /// captain, voyage assignment, employee, general buckets). A Captain target is equivalent to
        /// <see cref="RequestedCaptainId"/>; when both are sent the target wins. Stored in typed columns, never in the
        /// description.
        /// </summary>
        public CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// Where <see cref="CaptainTarget"/> came from: <see cref="CaptainTargetSourceEnum.Mission"/> for a dispatch
        /// target, <see cref="CaptainTargetSourceEnum.Stage"/> for a copy of the pipeline stage's target made when the
        /// mission was created. A stage target ranks below the voyage assignment for the mission's employee. Null when
        /// there is no target.
        /// </summary>
        public CaptainTargetSourceEnum? CaptainTargetSource { get; set; } = null;

        /// <summary>
        /// Identifier of the Harbor (host runner) this mission was routed to when its dock was provisioned,
        /// or null when it runs on the Admiral's own host (Local mode) or has not yet been routed.
        /// </summary>
        public string? AssignedHarborId { get; set; } = null;

        /// <summary>
        /// Mission title.
        /// </summary>
        public string Title
        {
            get => _Title;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Title));
                _Title = value;
            }
        }

        /// <summary>
        /// Detailed mission description and instructions.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Current mission status.
        /// </summary>
        public MissionStatusEnum Status { get; set; } = MissionStatusEnum.Pending;

        /// <summary>
        /// Execution mode. Implementation (default) is a write mission that lands its diff; Audit and
        /// Research are read-only modes that produce a written report and whose empty diff is treated as
        /// success rather than a no-op failure.
        /// </summary>
        public MissionModeEnum Mode { get; set; } = MissionModeEnum.Implementation;

        /// <summary>
        /// Where the mission works (AG-6.7): a Dock (a git worktree of its vessel, the default), a Scratch directory, or
        /// None (the work is done through tools). Only a Dock needs a vessel, and only a Dock lands: a mission of the other
        /// two kinds finishes when its output contract is met.
        /// </summary>
        public WorkspaceKindEnum WorkspaceKind { get; set; } = WorkspaceKindEnum.Dock;

        /// <summary>
        /// How a Scratch workspace is prepared (AG-6.8), read when the mission is created and kept on its scratch workspace
        /// record, not on the mission. Null for an empty scratch directory, and ignored for the other kinds.
        /// </summary>
        public ScratchWorkspaceRequest? Workspace { get; set; } = null;

        /// <summary>
        /// Mission priority (lower is higher priority).
        /// </summary>
        public int Priority { get; set; } = 100;

        /// <summary>
        /// Number of automatic re-dispatches or attempted process recovery launches, including interruptions
        /// and no-op completions. Reattaching a still-running Harbor job does not increment this count.
        /// </summary>
        public int RedispatchAttempts { get; set; } = 0;

        /// <summary>
        /// Number of output-contract repair turns used: the stage ran again, with the exact contract errors quoted,
        /// after it finished with output that broke its contract (an invalid or missing Architect plan, a missing or
        /// conflicting Judge verdict, an unsubstantiated PASS, or a block without an affected case). Bounded by
        /// <c>ArmadaSettings.MaxOutputRepairAttempts</c>; counted separately from <see cref="RedispatchAttempts"/>.
        /// </summary>
        public int OutputRepairAttempts { get; set; } = 0;

        /// <summary>
        /// Number of re-dispatches after a detected no-op completion (finished with no changes). Bounded by
        /// <c>ArmadaSettings.MaxNoOpRedispatchAttempts</c> and counted separately from <see cref="RedispatchAttempts"/>, so
        /// earlier resumes or interruptions do not use up the no-op budget.
        /// </summary>
        public int NoOpRedispatchAttempts { get; set; } = 0;

        /// <summary>
        /// Recoveries spent on model timeouts (a first-response timeout, a stall with no output, a transient provider timeout) (R17-2.4), bounded by <c>ArmadaSettings.MaxModelTimeoutRecoveries</c> and counted apart from
        /// every other cause.
        /// </summary>
        public int ModelTimeoutRecoveries { get; set; } = 0;

        /// <summary>
        /// Recoveries spent on agent process exits or crashes without a result (R17-2.4), bounded by <c>ArmadaSettings.MaxProcessExitRecoveries</c> and counted apart from
        /// every other cause.
        /// </summary>
        public int ProcessExitRecoveries { get; set; } = 0;

        /// <summary>
        /// Recoveries spent on Admiral restarts that interrupted the stage or its landing (R17-2.4), bounded by <c>ArmadaSettings.MaxAdmiralRestartRecoveries</c> and counted apart from
        /// every other cause.
        /// </summary>
        public int AdmiralRestartRecoveries { get; set; } = 0;

        /// <summary>
        /// Recoveries spent on losses of the host (a Harbor) running the stage (R17-2.4), bounded by <c>ArmadaSettings.MaxHostLostRecoveries</c> and counted apart from
        /// every other cause.
        /// </summary>
        public int HostLostRecoveries { get; set; } = 0;

        /// <summary>
        /// Recoveries spent on a remote employee whose agent was not reached, bounded by <c>RemoteEmployees.MaxRecoveries</c>
        /// and counted apart from every other cause. Not stored here: the tasks sent for the stage are the record, and the
        /// remote stage runner counts them into this before it decides.
        /// </summary>
        [JsonIgnore]
        public int RemoteUnavailableRecoveries { get; set; } = 0;

        /// <summary>
        /// The pipeline stage's first-response timeout in milliseconds, copied when the voyage was created so a later
        /// pipeline edit does not change running work (R17-4.1); null when the stage set none.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside [1000, 1800000].</exception>
        public int? StageFirstResponseTimeoutMs
        {
            get => _StageFirstResponseTimeoutMs;
            set => _StageFirstResponseTimeoutMs = StageTimeLimits.CheckFirstResponseTimeoutMs(value, nameof(StageFirstResponseTimeoutMs));
        }

        /// <summary>
        /// The pipeline stage's budget in minutes, copied when the voyage was created (R17-4.1); null when the stage set none.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside [1, 1440].</exception>
        public int? StageBudgetMinutes
        {
            get => _StageBudgetMinutes;
            set => _StageBudgetMinutes = StageTimeLimits.CheckStageBudgetMinutes(value, nameof(StageBudgetMinutes));
        }

        /// <summary>
        /// The pipeline stage's overrun action, copied when the voyage was created (R17-4.1); null when the stage set none.
        /// </summary>
        public StageOverrunActionEnum? StageOverrunAction { get; set; } = null;

        /// <summary>
        /// Milliseconds this stage has run in finished segments (R17-4.4): every time it left Assigned, InProgress,
        /// Testing or Verifying, the segment was added. Time spent Pending is never counted.
        /// </summary>
        public long StageElapsedMs { get; set; } = 0;

        /// <summary>
        /// When the current running segment of this stage started, or null when it is not running (R17-4.4).
        /// </summary>
        public DateTime? StageSegmentStartedUtc { get; set; } = null;

        /// <summary>
        /// First-response timeouts on the current captain for this stage (R17-4.5); reset when the stage is rerouted.
        /// </summary>
        public int FirstResponseTimeouts { get; set; } = 0;

        /// <summary>
        /// Times this stage was rerouted to another captain for time (R17-4.5); routing reads the excluded captains only
        /// when this is above zero.
        /// </summary>
        public int StageReroutes { get; set; } = 0;

        /// <summary>
        /// When the current run produced its first output (R17-4.7), stamped by the heartbeat write and reset by a new
        /// launch; null until then. Read only: a mission update never writes it.
        /// </summary>
        public DateTime? FirstOutputUtc { get; set; } = null;

        /// <summary>
        /// Characters in the instructions the stage was last launched with (R17-5.6), or null before its first launch.
        /// Written only by <c>RecordPromptSizeAsync</c>, never by a full mission update.
        /// </summary>
        public int? PromptChars { get; set; } = null;

        /// <summary>
        /// Estimated tokens of those instructions (R17-5.6), or null before the first launch.
        /// </summary>
        public long? PromptTokens { get; set; } = null;

        /// <summary>
        /// Copy the stage time settings (not the clock) from the stage this one was cloned from: an architect's worker,
        /// a planned chained stage, or a rework round (R17-4.1).
        /// </summary>
        /// <param name="source">The stage copied from.</param>
        /// <exception cref="ArgumentNullException">Thrown when source is null.</exception>
        public void CopyStageTimeSettingsFrom(Mission source)
        {
            ArgumentNullException.ThrowIfNull(source);
            StageFirstResponseTimeoutMs = source.StageFirstResponseTimeoutMs;
            StageBudgetMinutes = source.StageBudgetMinutes;
            StageOverrunAction = source.StageOverrunAction;
        }

        /// <summary>
        /// Give this mission the employee and duty of another, as a repeated or cloned stage has. The revision is set when
        /// the mission launches.
        /// </summary>
        /// <param name="source">The mission copied from.</param>
        /// <exception cref="ArgumentNullException">Thrown when source is null.</exception>
        public void CopyEmployeeFrom(Mission source)
        {
            ArgumentNullException.ThrowIfNull(source);
            EmployeeId = source.EmployeeId;
            EmployeeName = source.EmployeeName;
            Duty = source.Duty;
            RevisionId = null;
        }

        /// <summary>
        /// The stage's run time so far: finished segments plus the current one (R17-4.4).
        /// </summary>
        /// <param name="utcNow">Current time.</param>
        /// <returns>Elapsed time.</returns>
        public TimeSpan StageElapsed(DateTime utcNow)
        {
            long ms = StageElapsedMs;
            if (StageSegmentStartedUtc.HasValue && utcNow > StageSegmentStartedUtc.Value)
                ms += (long)(utcNow - StageSegmentStartedUtc.Value).TotalMilliseconds;
            return TimeSpan.FromMilliseconds(ms);
        }

        /// <summary>
        /// True for a mission that autonomous recovery dispatched to rescue a failed one. A rescue's failure is handled by
        /// the incident that dispatched it and never opens a rescue of its own, even after that incident or the original
        /// mission is purged.
        /// </summary>
        public bool IsRescue { get; set; } = false;

        /// <summary>
        /// True for evaluation work (fixture battery tasks and other model evaluations). Set at dispatch, inherited from
        /// the owning voyage and by every mission derived from this one. Stage outcomes of evaluation missions are tagged
        /// IsEvaluation and never count as production data.
        /// </summary>
        public bool IsEvaluation { get; set; } = false;

        /// <summary>
        /// Worker eligibility envelope tightened for this mission (for example by the Architect), or null to use the
        /// vessel default. It can only tighten the vessel's default; dispatch combines both and uses the tightest.
        /// </summary>
        public WorkerEnvelope? WorkerEnvelope { get; set; } = null;

        /// <summary>
        /// For a Worker the Judge sent back for rework, its rework round (1 for the first); 0 for any other mission. Stored
        /// so rework state never depends on the title, which an operator can change.
        /// </summary>
        public int ReworkRound
        {
            get => _ReworkRound;
            set => _ReworkRound = value < 0 ? 0 : value;
        }

        /// <summary>
        /// True for a rework Worker that went to a different captain because the earlier rounds did not resolve the Judge's
        /// findings (the tiered-up attempt, after which the rework budget is spent).
        /// </summary>
        public bool ReworkTieredUp { get; set; } = false;

        /// <summary>
        /// Optional required capability tier. Dispatch routes the mission to an idle captain at or above
        /// this tier (preferring the lowest eligible tier). Null means Standard.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// Parent mission identifier for sub-tasks.
        /// </summary>
        public string? ParentMissionId { get; set; } = null;

        /// <summary>Original failed mission this rescue addresses; distinct from hierarchy ancestry.</summary>
        public string? RescueOfMissionId { get; set; }

        /// <summary>
        /// Number of times this mission was tiered up to a stronger captain after its captain could not finish it.
        /// Routing reads this column, never the description.
        /// </summary>
        public int TierUpCount { get; set; } = 0;

        /// <summary>Captain that held the mission when it was last tiered up; null when it was never tiered up.</summary>
        public string? TieredUpFromCaptainId { get; set; } = null;

        /// <summary>Model that held the mission when it was last tiered up; null when it was never tiered up or unknown.</summary>
        public string? TieredUpFromModel { get; set; } = null;

        /// <summary>Runtime login (rlg_ prefix) of the captain that held the mission when it was last tiered up; null when it was never tiered up or that captain used its host default login.</summary>
        public string? TieredUpFromLoginId { get; set; } = null;

        /// <summary>
        /// When this Architect's fan-out finished writing every slice and dependency; null while it has not, or for any
        /// other employee.
        /// </summary>
        public DateTime? FanOutCompletedUtc { get; set; } = null;

        /// <summary>Architect mission whose plan created this Worker slice; null for a mission that is not a slice.</summary>
        public string? ArchitectSourceMissionId { get; set; } = null;

        /// <summary>Zero-based index of this slice in its Architect's plan; null for a mission that is not a slice.</summary>
        public int? ArchitectPlanIndex { get; set; } = null;

        /// <summary>
        /// When the Admiral recorded its intent to launch this mission's captain, before the process started; null when no
        /// launch is in flight.
        /// </summary>
        public DateTime? LaunchIntentUtc { get; set; } = null;

        /// <summary>Identifier of the in-flight launch job named by <see cref="LaunchIntentUtc"/>; null when none.</summary>
        public string? LaunchJobId { get; set; } = null;

        /// <summary>
        /// Notes Armada attached after the mission was created (handoffs, review feedback, repair, resume and tier-up
        /// notes), at most one per kind. The description never changes; captains receive it followed by these notes
        /// (<see cref="Armada.Core.Services.MissionNotes.EffectiveDescription"/>).
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<MissionNote> Notes { get; set; } = new List<MissionNote>();

        /// <summary>Branch strategy for hierarchy dispatch.</summary>
        public MissionBranchStrategyEnum BranchStrategy { get; set; } = MissionBranchStrategyEnum.New;
        /// <summary>Recorded base branch for a forked mission.</summary>
        public string? BaseBranchName { get; set; }
        /// <summary>First capacity-ready observation.</summary>
        public DateTime? ReadyUtc { get; set; }
        /// <summary>Time execution capacity was last assigned.</summary>
        public DateTime? AssignedUtc { get; set; }
        /// <summary>Stored hierarchy depth, zero for roots.</summary>
        public int Depth { get; set; }
        /// <summary>Declared writable paths, serialized as JSON.</summary>
        public string? OwnedPathsJson { get; set; }
        /// <summary>Declared read-only paths, serialized as JSON.</summary>
        public string? ReadsPathsJson { get; set; }



        /// <summary>
        /// Git branch name for this mission's work.
        /// </summary>
        public string? BranchName { get; set; } = null;

        /// <summary>
        /// Assigned dock identifier for this mission's worktree.
        /// </summary>
        public string? DockId { get; set; } = null;

        /// <summary>
        /// Operating system process identifier for the agent working this mission.
        /// </summary>
        public int? ProcessId { get; set; } = null;

        /// <summary>
        /// Process id that <see cref="ProcessStartedUtc"/> was recorded for at a local launch, or null. The start time
        /// applies to <see cref="ProcessId"/> only while the two ids are equal. Written only by
        /// <c>IMissionMethods.SetProcessLaunchAsync</c>; not serialized.
        /// </summary>
        [JsonIgnore]
        public int? ProcessStartedPid { get; set; } = null;

        /// <summary>
        /// Exact UTC start time of the local agent process launched for this mission, read from the operating system right
        /// after launch and checked before a local stop and in liveness decisions, so a reused process id is never
        /// mistaken for the agent. Null for Harbor and in-process launches and for missions launched before it was
        /// recorded (those fall back to the approximate launch-time check). Not serialized.
        /// </summary>
        [JsonIgnore]
        public DateTime? ProcessStartedUtc { get; set; } = null;

        /// <summary>Last actual output heartbeat of this mission, independent of sibling output.</summary>
        public DateTime? LastHeartbeatUtc { get; set; } = null;

        /// <summary>Stall recovery attempts for this mission, independent of siblings.</summary>
        public int StallRecoveryAttempts { get; set; }

        /// <summary>
        /// Pull request URL if created.
        /// </summary>
        public string? PrUrl { get; set; } = null;

        /// <summary>
        /// Git commit hash (HEAD) captured when the mission completed.
        /// </summary>
        public string? CommitHash { get; set; } = null;

        /// <summary>
        /// Saved git diff snapshot captured at mission completion, before worktree reclamation.
        /// </summary>
        public string? DiffSnapshot { get; set; } = null;

        /// <summary>
        /// Accumulated agent stdout output captured during mission execution.
        /// Used to read an architect's plan block and by pipeline handoff to pass context to the next stage.
        /// </summary>
        public string? AgentOutput { get; set; } = null;

        /// <summary>
        /// Employee assigned to this mission (e.g. "Worker", "Architect", "Judge").
        /// Null defaults to "Worker" for backward compatibility.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// Duty of the work, or null for the duty the employee name stands for.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Employee that does this mission (emp_ prefix). Null until the mission is given to an employee, and for a mission
        /// whose employee name resolved to none.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Revision of the employee's definition that the mission ran under (erv_ prefix), or null.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// Lineage the mission belongs to (lin_ prefix), or null for one created before 2.0.0. The server sets it when the mission is
        /// created and nothing changes it afterward.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Hand-offs between what started the lineage and this mission. 0 when a person asked for it.
        /// </summary>
        public int Hop { get; set; } = 0;

        /// <summary>
        /// Runs of employees between what started the lineage and this mission. 0 when a person asked for it.
        /// </summary>
        public int LineageDepth { get; set; } = 0;

        /// <summary>
        /// Employee whose run asked for this mission (emp_ prefix), or null when a person or Armada itself did. Set by the server.
        /// </summary>
        public string? RequestedByEmployeeId { get; set; } = null;

        /// <summary>
        /// Set of the only captains that may take this mission, or null for no limit. Written by the server when an employee
        /// dispatches it, and kept by every stage, rework round and rescue that follows.
        /// </summary>
        public string? AllowedCaptainSetId { get; set; } = null;

        /// <summary>
        /// True when the finished work does not land by itself, because the employee that asked for it has no authority to land
        /// it. Set by the server. <see cref="LandingReleasedUtc"/> says whether someone allowed the landing since.
        /// </summary>
        public bool LandingHeld { get; set; } = false;

        /// <summary>
        /// When a held landing was released, or null. A release is for the run whose work was seen, so it stops counting when the
        /// mission starts again.
        /// </summary>
        public DateTime? LandingReleasedUtc { get; set; } = null;

        /// <summary>
        /// User (usr_ prefix) or employee (emp_ prefix) that released the landing, or null.
        /// </summary>
        public string? LandingReleasedBy { get; set; } = null;

        /// <summary>
        /// When the held landing was last put before its approvers, or null.
        /// </summary>
        public DateTime? LandingProposedUtc { get; set; } = null;

        /// <summary>
        /// Mission ID that this mission depends on.
        /// When set, this mission cannot be assigned until the dependency completes successfully.
        /// Used by pipelines to chain employee stages.
        /// </summary>
        public string? DependsOnMissionId { get; set; } = null;

        /// <summary>
        /// Human-readable reason for failure or landing failure.
        /// Set when a mission transitions to Failed or LandingFailed status.
        /// </summary>
        public string? FailureReason { get; set; } = null;

        /// <summary>
        /// Structured classification of the failure, set at the point the mission fails (null while the mission
        /// has not failed, or for failures recorded before the column existed). Recovery decisions switch on this
        /// value; <see cref="FailureReason"/> is human-readable text only and is never parsed.
        /// </summary>
        public MissionFailureKindEnum? FailureKind { get; set; } = null;

        /// <summary>
        /// The mission's current black box entry (bbx_ prefix), or null when it has none. Set when a failure is captured
        /// and kept when a restart clears <see cref="FailureReason"/> and <see cref="FailureKind"/>, so the evidence of
        /// the earlier failure stays reachable.
        /// </summary>
        public string? LastBlackBoxEntryId { get; set; } = null;

        /// <summary>
        /// Overlap warnings found when this mission was dispatched (black box prevention, at most 50), or null. Returned by
        /// the dispatch responses only; never stored.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [CollectionBound(Armada.Core.BlackBox.BlackBoxInsightLimits.MaxOverlapWarnings, Reason = "Dispatch keeps the strongest 50")]
        public List<MissionOverlapWarning>? OverlapWarnings { get; set; } = null;

        /// <summary>
        /// Brief lint findings found when this mission was dispatched (at most 50), or null. Returned by the dispatch
        /// responses only; never stored. Lint never blocks a dispatch.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [CollectionBound(Armada.Core.BlackBox.BlackBoxInsightLimits.MaxLintFindings, Reason = "Lint stops at 50")]
        public List<BriefLintFinding>? BriefLintWarnings { get; set; } = null;

        /// <summary>
        /// Where the dispatch sent this mission, or should have been sent, because of what its text asks for, or null. Returned by the dispatch responses only; never stored.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public RoutingAdvice? RoutingAdvice { get; set; } = null;

        /// <summary>
        /// Set by Armada for missions of its own (releases, scaffolds), whose employee is not a matter of their text. Never sent or stored.
        /// </summary>
        [JsonIgnore]
        public bool SkipRoutingCheck { get; set; } = false;

        /// <summary>
        /// The target-branch commit the mission's dock started from (recorded at assignment), or null when unknown.
        /// The base for "what moved on the target since this mission started".
        /// </summary>
        public string? StartCommit { get; set; } = null;

        /// <summary>
        /// When true, a Worker mission waits for other implementation pipelines in the voyage, including reviews
        /// and checks, to settle (Complete, WorkProduced, Failed, Cancelled, or LandingFailed). Its own downstream
        /// stages and the Architect are excluded to avoid a circular wait. Reworks inherit this barrier. Set from
        /// the structured architect plan (waitForOtherMissions), not inferred from description wording.
        /// </summary>
        public bool WaitForVoyageWorkers { get; set; } = false;

        /// <summary>
        /// Whether this mission requires an explicit review approval before the pipeline may continue.
        /// Copied from the owning pipeline stage when the mission is created.
        /// </summary>
        public bool RequiresReview { get; set; } = false;

        /// <summary>
        /// Action to take if the review gate for this mission is denied.
        /// </summary>
        public ReviewDenyActionEnum ReviewDenyAction { get; set; } = ReviewDenyActionEnum.RetryStage;

        /// <summary>
        /// Reviewer comment from the most recent review decision.
        /// </summary>
        public string? ReviewComment { get; set; } = null;

        /// <summary>
        /// User identifier for the most recent reviewer.
        /// </summary>
        public string? ReviewedByUserId { get; set; } = null;

        /// <summary>
        /// Timestamp when this mission most recently entered the review gate.
        /// </summary>
        public DateTime? ReviewRequestedUtc { get; set; } = null;

        /// <summary>
        /// UTC deadline by which a mission parked in Review must be actioned. When elapsed, the
        /// review watchdog escalates and frees the retained dock and captain so a forgotten
        /// review cannot pin capacity indefinitely. Null when the mission is not awaiting review.
        /// </summary>
        public DateTime? ReviewDeadlineUtc { get; set; } = null;

        /// <summary>
        /// Timestamp when this mission's most recent review decision was made.
        /// </summary>
        public DateTime? ReviewedUtc { get; set; } = null;

        /// <summary>
        /// Selected playbooks supplied when creating or updating the mission.
        /// This is request metadata and is not stored directly on the mission row. At most
        /// <see cref="CollectionLimits.MaxConfigItems"/>; dispatch rejects more.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<SelectedPlaybook> SelectedPlaybooks { get; set; } = new List<SelectedPlaybook>();

        /// <summary>
        /// Immutable snapshots of playbooks used for this mission: one per selected playbook.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems, Reason = "One snapshot per selected playbook; selections are limited to MaxConfigItems on every dispatch path")]
        public List<MissionPlaybookSnapshot> PlaybookSnapshots { get; set; } = new List<MissionPlaybookSnapshot>();

        /// <summary>
        /// Why this Pending mission is still waiting for a captain. Computed by the server when a single mission or a
        /// voyage's missions are read (not stored); null for missions that are not Pending and in list responses.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public MissionAssignmentBlocker? AssignmentBlocker { get; set; } = null;

        /// <summary>
        /// Why this unfinished mission stands still, what comes next and the command for it. Computed by the server when a
        /// single mission is read (not stored); null for finished missions and in list responses.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public MissionStanding? Standing { get; set; } = null;

        /// <summary>
        /// What the mission's captain is doing right now (its latest tool call, text, or reasoning, read from its
        /// runtime's structured output). Computed by the server when a single mission is read and carried by the
        /// mission.changed and mission.activity WebSocket events (not stored); null when the captain is not running, its
        /// runtime has no structured output, and in list responses.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public RuntimeActivity? Activity { get; set; } = null;

        /// <summary>
        /// The mission's recorded scheduling waits, oldest first. Returned only when a single mission is read with
        /// waits requested (MCP mission_status includeWaits; REST GET /api/v1/missions/{id}/waits); not stored here.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [CollectionBound(100, Reason = "The 100 most recent waits; page the rest through GET /api/v1/missions/{id}/waits")]
        public List<MissionWaitInterval>? Waits { get; set; } = null;

        /// <summary>
        /// Missions a restart returned to Pending along with this one: later pipeline stages and dependents cancelled
        /// because it failed, and descendants cancelled with ParentFailed. Set only on a restart response; not stored.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [CollectionBound(CollectionLimits.MaxLinkedIds)]
        public List<string>? RestoredMissionIds { get; set; } = null;

        /// <summary>
        /// Creation timestamp in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Timestamp when work started in UTC.
        /// </summary>
        public DateTime? StartedUtc
        {
            get => _StartedUtc;
            set
            {
                _StartedUtc = value;
                RecalculateTotalRuntimeMs();
            }
        }

        /// <summary>
        /// Timestamp when work completed in UTC.
        /// </summary>
        public DateTime? CompletedUtc
        {
            get => _CompletedUtc;
            set
            {
                _CompletedUtc = value;
                RecalculateTotalRuntimeMs();
            }
        }

        /// <summary>
        /// Total runtime in milliseconds, computed from StartedUtc and CompletedUtc.
        /// </summary>
        public long? TotalRuntimeMs
        {
            get => _TotalRuntimeMs;
            set => _TotalRuntimeMs = value;
        }

        /// <summary>
        /// Last update timestamp in UTC.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Private-Members

        private int? _StageFirstResponseTimeoutMs = null;
        private int? _StageBudgetMinutes = null;

        private int _ReworkRound = 0;
        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.MissionIdPrefix, 24);
        private string _Title = "New Mission";
        private DateTime? _StartedUtc = null;
        private DateTime? _CompletedUtc = null;
        private long? _TotalRuntimeMs = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public Mission()
        {
        }

        /// <summary>
        /// Instantiate with title.
        /// </summary>
        /// <param name="title">Mission title.</param>
        /// <param name="description">Mission description.</param>
        public Mission(string title, string? description = null)
        {
            Title = title;
            Description = description;
        }

        #endregion

        #region Private-Methods

        private void RecalculateTotalRuntimeMs()
        {
            if (_StartedUtc.HasValue && _CompletedUtc.HasValue)
            {
                double totalMilliseconds = (_CompletedUtc.Value - _StartedUtc.Value).TotalMilliseconds;
                _TotalRuntimeMs = totalMilliseconds >= 0 ? Convert.ToInt64(totalMilliseconds) : null;
            }
            else
            {
                _TotalRuntimeMs = null;
            }
        }

        #endregion
    }
}
