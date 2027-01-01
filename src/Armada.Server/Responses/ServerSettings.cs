namespace Armada.Server.Responses
{
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Settings of the Admiral that the API shows. Secrets are masked.
    /// </summary>
    public class ServerSettings
    {
        /// <summary>
        /// Data retention period in days for completed voyages, missions, and events.
        /// </summary>
        public int DataRetentionDays { get; set; } = 0;

        /// <summary>
        /// Retention period in days for stored request history.
        /// </summary>
        public int RequestHistoryRetentionDays { get; set; } = 0;

        /// <summary>
        /// Account usage capture settings (server switch, interval floor, probe concurrency and timeouts, excerpt cap, raw/rollup retention days).
        /// </summary>
        public UsageCaptureSettings UsageCapture { get; set; } = new UsageCaptureSettings();

        /// <summary>
        /// Usage-aware selection policy.
        /// </summary>
        public UsageSelectionSettings UsageSelection { get; set; } = new UsageSelectionSettings();

        /// <summary>
        /// Persisted optimistic-update revision.
        /// </summary>
        public long UsageSelectionRevision { get; set; } = 0;

        /// <summary>
        /// What usage selection this server can enforce.
        /// </summary>
        public UsageSelectionCapabilities UsageSelectionCapabilities { get; set; } = new UsageSelectionCapabilities();

        /// <summary>
        /// v1.3 concurrency defaults and bounds: vessel and captain slot defaults, hierarchy depth, starvation, admission lock timeout and wait retention.
        /// </summary>
        public ConcurrencySettings Concurrency { get; set; } = new ConcurrencySettings();

        /// <summary>
        /// Persisted optimistic-update revision of <see cref="Concurrency"/>.
        /// </summary>
        public long ConcurrencyRevision { get; set; } = 0;

        /// <summary>
        /// Admiral REST API port.
        /// </summary>
        public int AdmiralPort { get; set; } = 0;

        /// <summary>
        /// MCP server port.
        /// </summary>
        public int McpPort { get; set; } = 0;

        /// <summary>
        /// Maximum total captains allowed.
        /// </summary>
        public int MaxCaptains { get; set; } = 0;

        /// <summary>
        /// Heartbeat check interval in seconds.
        /// </summary>
        public int HeartbeatIntervalSeconds { get; set; } = 0;

        /// <summary>
        /// Stall detection threshold in minutes.
        /// </summary>
        public int StallThresholdMinutes { get; set; } = 0;

        /// <summary>
        /// Shared execution time limit, in minutes, for the stage-check commands and baseline checks a vessel's workflow profile defines (its build and unit-test commands, run in the dock after a stage's agent exits).
        /// </summary>
        public int StageCheckTimeoutMinutes { get; set; } = 0;

        /// <summary>
        /// Idle captain timeout in seconds before auto-removal.
        /// </summary>
        public int IdleCaptainTimeoutSeconds { get; set; } = 0;

        /// <summary>
        /// Global (default) landing mode for completed missions.
        /// </summary>
        public LandingModeEnum LandingMode { get; set; }

        /// <summary>
        /// Root data directory for Armada.
        /// </summary>
        public string DataDirectory { get; set; } = "";

        /// <summary>
        /// Database file path.
        /// </summary>
        public string DatabasePath { get; set; } = "";

        /// <summary>
        /// Log directory path.
        /// </summary>
        public string LogDirectory { get; set; } = "";

        /// <summary>
        /// Directory for git worktree docks.
        /// </summary>
        public string DocksDirectory { get; set; } = "";

        /// <summary>
        /// Directory for bare repository clones.
        /// </summary>
        public string ReposDirectory { get; set; } = "";

        /// <summary>
        /// Identifier (vsl_ prefix) of the vessel that holds Armada's own source, used by the dashboard "Rebuild Armada" feature to know which repository to build from.
        /// </summary>
        public string? SelfVesselId { get; set; } = null;

        /// <summary>
        /// Number of published rebuild "slots" to retain on disk for rollback.
        /// </summary>
        public int RebuildSlotRetentionCount { get; set; } = 0;

        /// <summary>
        /// When true, a mission is only assigned when an eligible Harbor owned by the requesting user (the mission's user) is connected; the Admiral never falls back to running the captain in-process or on another user's Harbor.
        /// </summary>
        public bool RequireHarborForLaunch { get; set; } = false;

        /// <summary>
        /// When true, the stages waiting on a stage that failed (and a final integration slice whose sibling slice failed) are marked Blocked instead of Cancelled.
        /// </summary>
        public bool BlockDependentsOfFailedStages { get; set; } = false;

        /// <summary>
        /// Captain that runs the format-only repair turn (RS-6.4): a tool-less call that restates a stage's own output in its contract's format when the work is done but the report broke the contract.
        /// </summary>
        public string OutputRepairNormalizerCaptainId { get; set; } = "";

        /// <summary>
        /// Output rate, in tokens per second, at or above which a model keeps the global timeouts (RS-8.8).
        /// </summary>
        public int TimeoutScaleReferenceTokensPerSecond { get; set; } = 0;

        /// <summary>
        /// Served context, in tokens, at or below which a mission renders the Compact employee prompt variant when nothing else chooses one (no voyage override, captain <c>promptVariant</c> option, or model profile rendering template).
        /// </summary>
        public int PromptVariantCompactMaxContextTokens { get; set; } = 0;

        /// <summary>
        /// Served context, in tokens, at or below which a mission renders the Lean employee prompt variant when nothing else chooses one and the Compact threshold (<see cref="PromptVariantCompactMaxContextTokens"/>) does not apply.
        /// </summary>
        public int PromptVariantLeanMaxContextTokens { get; set; } = 0;

        /// <summary>
        /// How many times landing work is requeued before it fails: a merge queue push the remote refuses because the target branch moved (not a fast-forward) is retried from a fresh fetch up to this many times per processing run, and a WorkProduced mission whose landing handoff was lost is enqueued again (merge queue) or landed again (other publishing modes) up to this many times before it is flagged LandingFailed.
        /// </summary>
        public int MergeQueueRequeueLimit { get; set; } = 0;

        /// <summary>
        /// Batched landing: the merge queue merges up to this many queued entries of one vessel and target branch into one integration worktree, verifies the result once, and publishes it with one push.
        /// </summary>
        public int MergeQueueBatchSize { get; set; } = 0;

        /// <summary>
        /// Lifetime in seconds of the merge queue's processing lease.
        /// </summary>
        public int MergeQueueLeaseSeconds { get; set; } = 0;

        /// <summary>
        /// In-place resumes a captain gets after an Unclassified exit (non-zero, no provider error Armada recognizes, not an abnormal death) before the mission goes to tier-up.
        /// </summary>
        public int UnclassifiedResumeLimit { get; set; } = 0;

        /// <summary>
        /// Automatic Judge rework rounds for one implementation slice before Armada tries a different Worker captain and then stops.
        /// </summary>
        public int JudgeReworkRounds { get; set; } = 0;

        /// <summary>
        /// Tier-up hops one mission may take up its employee's tier-up ladder (or, with no ladder, to a captain with a strictly higher effective tier) after its captain could not finish (RS-5.6).
        /// </summary>
        public int MaxTierUps { get; set; } = 0;

        /// <summary>
        /// Recoveries one mission gets for model timeouts (a first-response timeout, a stall with no output, a transient provider timeout), before the recovery table tiers up or fails it (R17-2.4).
        /// </summary>
        public int MaxModelTimeoutRecoveries { get; set; } = 0;

        /// <summary>
        /// Recoveries one mission gets for agent process exits or crashes without a result, before the recovery table tiers up or fails it (R17-2.4).
        /// </summary>
        public int MaxProcessExitRecoveries { get; set; } = 0;

        /// <summary>
        /// Recoveries one mission gets for Admiral restarts that interrupt it.
        /// </summary>
        public int MaxAdmiralRestartRecoveries { get; set; } = 0;

        /// <summary>
        /// Recoveries one mission gets for losses of the host (a Harbor) running it, before the recovery table tiers up or fails it (R17-2.4).
        /// </summary>
        public int MaxHostLostRecoveries { get; set; } = 0;

        /// <summary>
        /// Server default first-response timeout for every stage, in milliseconds (R17-4.1), used when no stage, employee, captain or endpoint sets one.
        /// </summary>
        public int? FirstResponseTimeoutMs { get; set; } = null;

        /// <summary>
        /// Server default stage budget in minutes (R17-4.1), used when no stage, employee or captain sets one.
        /// </summary>
        public int? StageBudgetMinutes { get; set; } = null;

        /// <summary>
        /// Server default overrun action (R17-4.1, decision D2).
        /// </summary>
        public StageOverrunActionEnum StageOverrunAction { get; set; }

        /// <summary>
        /// What a dispatch does with work meant for another employee: RerouteAndWarn, WarnOnly or Off.
        /// </summary>
        public DispatchRoutingModeEnum DispatchRouting { get; set; }

        /// <summary>
        /// First-response timeouts on one captain for one stage that count as an overrun (R17-4.5).
        /// </summary>
        public int FirstResponseTimeoutsPerOverrun { get; set; } = 0;

        /// <summary>
        /// Stage attempts the observed first-response p50 and p95 are computed over, per captain and per endpoint (R17-4.7).
        /// </summary>
        public int FirstResponseObservationWindow { get; set; } = 0;

        /// <summary>
        /// Completed stages the observed stage duration p50 and p95 are computed over, per captain and employee (R17-5.17).
        /// </summary>
        public int StageDurationObservationWindow { get; set; } = 0;

        /// <summary>
        /// Slice cap an Architect is held to when the size probe classes its request Small and the pipeline sets no MaxArchitectSlices (R17-5.2).
        /// </summary>
        public int ArchitectSliceCapSmall { get; set; } = 0;

        /// <summary>
        /// Slice cap an Architect is held to when the size probe classes its request Medium and the pipeline sets no MaxArchitectSlices (R17-5.2).
        /// </summary>
        public int ArchitectSliceCapMedium { get; set; } = 0;

        /// <summary>
        /// Slice cap an Architect is held to when the size probe classes its request Large and the pipeline sets no MaxArchitectSlices (R17-5.2).
        /// </summary>
        public int ArchitectSliceCapLarge { get; set; } = 0;

        /// <summary>
        /// Whether Worker, Test Engineer and Judge stages whose captain can read files get the prior stage, the diff and the repository context as files under .armada/ in the dock, named in the instructions with the diff stat, the changed files and the relevant tests, instead of pasted into the prompt (R17-5.7).
        /// </summary>
        public bool StageInstructionsByReference { get; set; } = false;

        /// <summary>
        /// Most slices of one Architect's plan that run at once when the pipeline sets no MaxParallelSlices (R17-5.14).
        /// </summary>
        public int MaxParallelSlices { get; set; } = 0;

        /// <summary>
        /// When true, a transient failure on a captain whose managed endpoint's circuit breaker is open tiers up right away (when a tier-up captain exists) instead of riding out the outage on resumes (RS-5.6).
        /// </summary>
        public bool TierUpOnOpenEndpointBreaker { get; set; } = false;

        /// <summary>
        /// Routing from outcome data (RS-8.5, RS-8.6): ranking within a tier and profile tier suggestions.
        /// </summary>
        public RoutingDataSettings RoutingData { get; set; } = new RoutingDataSettings();

        /// <summary>
        /// What Armada asks of verifying employees (AG-7.15): the minimum detection rate for each tier, null where it is unset.
        /// </summary>
        public VerificationSettings Verification { get; set; } = new VerificationSettings();

        /// <summary>
        /// Runtime login settings: managed login root, verification and usage refresh intervals, idle sign-in renewal lead time and identity display.
        /// </summary>
        public RuntimeLoginSettings RuntimeLogins { get; set; } = new RuntimeLoginSettings();

        /// <summary>
        /// Remote-control tunnel settings.
        /// </summary>
        public RemoteControlSettings RemoteControl { get; set; } = new RemoteControlSettings();

        /// <summary>
        /// Bulk vessel import settings (discovery roots, depth, excluded directory names, inline batch limit).
        /// </summary>
        public VesselImportSettings Import { get; set; } = new VesselImportSettings();

        /// <summary>
        /// Fleet action settings (concurrency cap, default timeout, output cap, run retention).
        /// </summary>
        public FleetActionSettings FleetActions { get; set; } = new FleetActionSettings();

        /// <summary>
        /// Vessel health evaluation settings (schedule, concurrency, freshness, scored criteria, thresholds).
        /// </summary>
        public RepositoryHealthSettings RepositoryHealth { get; set; } = new RepositoryHealthSettings();

        /// <summary>
        /// Retention for conversations, finished background jobs, and finished import batches, pruned on the health-check loop's slow cadence.
        /// </summary>
        public RetentionSettings Retention { get; set; } = new RetentionSettings();

        /// <summary>
        /// Background storage inventory configuration.
        /// </summary>
        public StorageSettings Storage { get; set; } = new StorageSettings();

        /// <summary>
        /// Mission and voyage black box: capture, storage target, retention and sweeper (docs/BLACKBOX.md).
        /// </summary>
        public BlackBoxSettings BlackBox { get; set; } = new BlackBoxSettings();

        /// <summary>
        /// CLI tool permission settings (server default policies for conversation turns and missions, owner approval, prompt timeout).
        /// </summary>
        public CliPermissionSettings Permissions { get; set; } = new CliPermissionSettings();

        /// <summary>
        /// Conversation settings (history window, proposal expiry, work tracker interval, milestone narration, turn timeout).
        /// </summary>
        public ExecutiveSettings Executives { get; set; } = new ExecutiveSettings();

        /// <summary>
        /// Warning that conversations wait because no captain matches <c>Executives.CaptainPriorities</c>, or null.
        /// </summary>
        public string? ExecutiveCaptainsWarning { get; set; } = null;

        /// <summary>
        /// Conversation settings (the idle time of a reading dock).
        /// </summary>
        public ConversationSettings Conversations { get; set; } = new ConversationSettings();

        /// <summary>
        /// Push notification settings for the mobile apps (enabled, optional Expo access token, default categories, per-user rate limit, dedupe window).
        /// </summary>
        public PushSettings Push { get; set; } = new PushSettings();

        /// <summary>
        /// Optional Weathertop rate cards for API-equivalent cost of token usage (enabled, base URL, refresh interval, request timeout).
        /// </summary>
        public WeathertopSettings Weathertop { get; set; } = new WeathertopSettings();

        /// <summary>
        /// The A2A server: whether it is on, the address outside callers use, its bindings and limits. Read from settings.json at start; the settings route does not change it.
        /// </summary>
        public A2ASettings A2A { get; set; } = new A2ASettings();
    }
}
