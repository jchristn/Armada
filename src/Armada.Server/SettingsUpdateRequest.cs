namespace Armada.Server
{
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Runtime.InteropServices;
    using System.Text.Json;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Database.Sqlite;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Server.Mcp;
    using Armada.Server.WebSocket;
    using ArmadaConstants = Armada.Core.Constants;
    using SyslogLogging;
    using Voltaic;

    /// <summary>
    /// Request model for partial update of server settings.
    /// </summary>
    public class SettingsUpdateRequest
    {
        /// <summary>
        /// Optional usage capture group replacement. Omission or null preserves the group;
        /// omitted members use UsageCaptureSettings defaults and numeric bounds are clamped.
        /// </summary>
        public UsageCaptureSettings? UsageCapture { get; set; }

        /// <summary>Optional usage selection policy update; only the members sent change and omitted members keep their current values.</summary>
        public UsageSelectionSettings? UsageSelection { get; set; }

        /// <summary>Optional optimistic revision required to replace UsageSelection; stale updates return conflict.</summary>
        public long? ExpectedUsageSelectionRevision { get; set; }

        /// <summary>
        /// Optional Concurrency group update. Only the members sent change; values are clamped to their bounds and
        /// applied live to admission, hierarchy validation and wait retention.
        /// </summary>
        public ConcurrencyPatch? Concurrency { get; set; }

        /// <summary>Optional optimistic revision required to change Concurrency; stale updates return conflict.</summary>
        public long? ExpectedConcurrencyRevision { get; set; }


        /// <summary>Optional completed mission/event retention in days; zero disables expiry.</summary>
        public int? DataRetentionDays { get; set; }

        /// <summary>Optional API request-history retention in days; zero disables expiry.</summary>
        public int? RequestHistoryRetentionDays { get; set; }

        /// <summary>
        /// Admiral REST API port (1-65535).
        /// </summary>
        public int? AdmiralPort { get; set; }

        /// <summary>
        /// MCP server port (1-65535).
        /// </summary>
        public int? McpPort { get; set; }

        /// <summary>
        /// Maximum captains allowed (0 = unlimited).
        /// </summary>
        public int? MaxCaptains { get; set; }

        /// <summary>
        /// Heartbeat check interval in seconds (>= 5).
        /// </summary>
        public int? HeartbeatIntervalSeconds { get; set; }

        /// <summary>
        /// Stall detection threshold in minutes (>= 1).
        /// </summary>
        public int? StallThresholdMinutes { get; set; }

        /// <summary>
        /// Time limit in minutes for each stage-check command (1 to 240).
        /// </summary>
        public int? StageCheckTimeoutMinutes { get; set; }

        /// <summary>
        /// Global (default) landing mode for completed missions; vessels and voyages can override it.
        /// </summary>
        public Armada.Core.Enums.LandingModeEnum? LandingMode { get; set; }

        /// <summary>
        /// Identifier (vsl_ prefix) of the vessel holding Armada's own source, used by the "Rebuild Armada"
        /// feature. Send an empty string to clear it.
        /// </summary>
        public string? SelfVesselId { get; set; }

        /// <summary>
        /// Number of published rebuild slots to retain for rollback (minimum 1).
        /// </summary>
        public int? RebuildSlotRetentionCount { get; set; }

        /// <summary>
        /// When true, missions wait for an eligible Harbor instead of falling back to running on the Admiral host.
        /// Null leaves the stored value unchanged.
        /// </summary>
        public bool? RequireHarborForLaunch { get; set; }

        /// <summary>
        /// When true, stages waiting on a failed stage are marked Blocked (keeping the voyage open until the failed stage
        /// is restarted) instead of Cancelled. Null leaves the stored value unchanged.
        /// </summary>
        public bool? BlockDependentsOfFailedStages { get; set; }

        /// <summary>
        /// Captain that runs the format-only repair turn. An empty string clears it (the stage's own captain is used); null
        /// leaves the stored value unchanged.
        /// </summary>
        public string? OutputRepairNormalizerCaptainId { get; set; }

        /// <summary>
        /// Optional remote-control tunnel settings update.
        /// When supplied, replaces the full remoteControl settings object.
        /// </summary>
        public RemoteControlSettings? RemoteControl { get; set; }

        /// <summary>
        /// Optional vessel import settings update (allowedRoots, maxDepth, excludedDirectoryNames, inlineBatchLimit).
        /// When supplied, replaces the full import settings object; values are clamped by VesselImportSettings.
        /// </summary>
        public VesselImportSettings? Import { get; set; }

        /// <summary>
        /// Optional fleet action settings update (MaxConcurrency, DefaultTimeoutSeconds, MaxOutputBytes,
        /// RunRetentionDays). When supplied, replaces the full fleetActions object; omitted fields take their
        /// defaults and out-of-range values are clamped. Applied live.
        /// </summary>
        public FleetActionSettings? FleetActions { get; set; }

        /// <summary>
        /// Optional vessel health settings update. When supplied, replaces the full repositoryHealth settings object
        /// (values are clamped by the settings setters).
        /// </summary>
        public RepositoryHealthSettings? RepositoryHealth { get; set; }

        /// <summary>
        /// Optional retention settings update (ConversationArchiveAfterDays, ConversationDeleteAfterDays, JobRetentionDays,
        /// ImportBatchRetentionDays, CliPermissionRequestRetentionDays, AgentAuditRetentionDays, InboxItemRetentionDays,
        /// WakeRetentionDays, TriggerFireRetentionDays, NotificationDeliveryRetentionDays, ReportArchiveAfterDays,
        /// ReportDeleteAfterDays). When supplied, replaces the full retention object; an omitted field of 1.x takes its default,
        /// and an omitted field from AgentAuditRetentionDays on (added in 2.0.0) stays as it is. Out-of-range values are clamped to 0..3650 (0 means never; AgentAuditRetentionDays is at least 1). Applied live.
        /// </summary>
        public RetentionSettings? Retention { get; set; }

        /// <summary>Optional background storage inventory settings. Replaces the full group.</summary>
        public StorageSettings? Storage { get; set; }

        /// <summary>
        /// Black box settings (capture, storage, retention, sweeper), or null to leave unchanged. Storage secrets read back
        /// masked from GET keep their stored values when written back masked.
        /// </summary>
        public BlackBoxSettings? BlackBox { get; set; }

        /// <summary>
        /// Optional CLI tool permission settings update (TurnDefaultPolicy, MissionDefaultPolicy, AllowOwnerApproval,
        /// PromptParkSeconds). When supplied, replaces the full permissions object; omitted fields take their defaults
        /// and PromptParkSeconds is clamped to 10..3600. Applied live to the next launch.
        /// </summary>
        public CliPermissionSettings? Permissions { get; set; }

        /// <summary>
        /// Optional Ask Armada settings update (HistoryTurns, TrackerIntervalSeconds,
        /// NarrateMilestones, ReportResultsOnCompletion, NarrationTimeoutSeconds, TurnTimeoutMinutes,
        /// ResumeSessions, CaptainPriorities, PriorityExhaustion). Omitted fields keep their values and out-of-range numbers are
        /// clamped. CaptainPriorities replaces the whole list; an entry that is not valid, or names a captain or login that does
        /// not exist, is refused. Applied live.
        /// </summary>
        public ExecutiveSettings? Executives { get; set; }

        /// <summary>
        /// Conversation settings (the idle time of a reading dock). Null leaves them as they are.
        /// </summary>
        public ConversationSettings? Conversations { get; set; }

        /// <summary>
        /// Optional push notification settings update (Enabled, ExpoAccessToken, Categories, MaxPerUserPerMinute,
        /// DedupeWindowSeconds, MaxDevicesPerUser). When supplied, replaces the full push object; omitted fields take their defaults and
        /// out-of-range values are clamped. ExpoAccessToken sent back as the redacted value from GET keeps the stored
        /// token. Applied live.
        /// </summary>
        public PushSettings? Push { get; set; }

        /// <summary>
        /// Optional Weathertop pricing settings update (Enabled, BaseUrl, RefreshIntervalMinutes, RequestTimeoutSeconds).
        /// When supplied, replaces the full weathertop object; omitted fields take their defaults, BaseUrl must be an
        /// absolute http or https URL and the numbers are clamped. Applied live.
        /// </summary>
        public WeathertopSettings? Weathertop { get; set; }
    

        /// <summary>
        /// Output rate, in tokens per second, at or above which a model keeps the global timeouts; slower measured models get scaled timeouts (at most four times). 0 turns scaling off. 0 to 1000 (400 otherwise). Null leaves it unchanged.
        /// </summary>
        public int? TimeoutScaleReferenceTokensPerSecond { get; set; }

        /// <summary>
        /// Served context at or below which a mission renders the Compact prompt variant when nothing else chooses one. 0 turns it off. 0 to 2097152 (400 otherwise). Null leaves it unchanged.
        /// </summary>
        public int? PromptVariantCompactMaxContextTokens { get; set; }

        /// <summary>
        /// Served context at or below which a mission renders the Lean prompt variant when nothing else chooses one and Compact does not apply. 0 turns it off. 0 to 2097152 (400 otherwise). Null leaves it unchanged.
        /// </summary>
        public int? PromptVariantLeanMaxContextTokens { get; set; }

        /// <summary>
        /// Times landing work is requeued (a non-fast-forward push retried from a fresh fetch, a lost landing handoff enqueued again) before it fails. Clamped to 0..10. Null leaves it unchanged.
        /// </summary>
        public int? MergeQueueRequeueLimit { get; set; }

        /// <summary>
        /// Queued entries of one vessel and branch merged, verified and pushed together (1 is off). Clamped to 1..20. Null leaves it unchanged.
        /// </summary>
        public int? MergeQueueBatchSize { get; set; }

        /// <summary>
        /// Lifetime in seconds of the merge queue processing lease. Clamped to 5..14400. Null leaves it unchanged.
        /// </summary>
        public int? MergeQueueLeaseSeconds { get; set; }

        /// <summary>
        /// In-place resumes after an Unclassified exit before the mission goes to tier-up. Clamped to 0..3. Null leaves it unchanged.
        /// </summary>
        public int? UnclassifiedResumeLimit { get; set; }

        /// <summary>
        /// Automatic Judge rework rounds for one implementation slice before a different Worker captain is tried. Clamped to 1..5. Null leaves it unchanged.
        /// </summary>
        public int? JudgeReworkRounds { get; set; }

        /// <summary>
        /// Tier-up hops one mission may take (0 turns automatic tier-up off). Clamped to 0..5. Null leaves it unchanged.
        /// </summary>
        public int? MaxTierUps { get; set; }

        /// <summary>
        /// Recoveries one mission gets for model timeouts (R17-2.4). Must be in range [0, 10]; out of range is refused with 400. Null leaves it unchanged.
        /// </summary>
        public int? MaxModelTimeoutRecoveries { get; set; }

        /// <summary>
        /// Recoveries one mission gets for process exits (R17-2.4). Must be in range [0, 10]; out of range is refused with 400. Null leaves it unchanged.
        /// </summary>
        public int? MaxProcessExitRecoveries { get; set; }

        /// <summary>
        /// Recoveries one mission gets for Admiral restarts (R17-2.4). Must be in range [1, 20]; out of range is refused with 400. Null leaves it unchanged.
        /// </summary>
        public int? MaxAdmiralRestartRecoveries { get; set; }

        /// <summary>
        /// Recoveries one mission gets for host losses (R17-2.4). Must be in range [0, 10]; out of range is refused with 400. Null leaves it unchanged.
        /// </summary>
        public int? MaxHostLostRecoveries { get; set; }

        /// <summary>
        /// Server default first-response timeout in milliseconds for every stage (R17-4.1). Must be 0 (clear: no default,
        /// as in 1.6.0) or in range [1000, 1800000]; out of range is refused with 400. Null leaves it unchanged; reads back
        /// null when unset.
        /// </summary>
        public int? FirstResponseTimeoutMs { get; set; }

        /// <summary>
        /// Server default stage budget in minutes (R17-4.1). Must be 0 (clear) or in range [1, 1440]; out of range is
        /// refused with 400. Null leaves it unchanged; reads back null when unset.
        /// </summary>
        public int? StageBudgetMinutes { get; set; }

        /// <summary>
        /// Server default overrun action (R17-4.1): RerouteThenTierUp, WarnOnly or Fail. Null leaves it unchanged.
        /// </summary>
        public Armada.Core.Enums.StageOverrunActionEnum? StageOverrunAction { get; set; }

        /// <summary>
        /// What a dispatch does with work meant for another employee: RerouteAndWarn, WarnOnly or Off.
        /// </summary>
        public Armada.Core.Enums.DispatchRoutingModeEnum? DispatchRouting { get; set; }

        /// <summary>
        /// First-response timeouts on one captain for one stage that count as an overrun (R17-4.5). Must be in range
        /// [1, 10]; out of range is refused with 400. Null leaves it unchanged.
        /// </summary>
        public int? FirstResponseTimeoutsPerOverrun { get; set; }

        /// <summary>
        /// Stage attempts the observed first-response p50 and p95 cover (R17-4.7). Must be in range [5, 1000]; out of
        /// range is refused with 400. Null leaves it unchanged.
        /// </summary>
        public int? FirstResponseObservationWindow { get; set; }

        /// <summary>
        /// Completed stages the observed stage duration per captain and employee covers (R17-5.17). Must be in range
        /// [5, 1000]; out of range is refused with 400. Null leaves it unchanged.
        /// </summary>
        public int? StageDurationObservationWindow { get; set; }

        /// <summary>
        /// Slice cap for a request the size probe classes Small, when the pipeline sets no MaxArchitectSlices (R17-5.2,
        /// default 1). Must be in range [1, 50]; out of range is refused with 400. Null leaves it unchanged.
        /// </summary>
        public int? ArchitectSliceCapSmall { get; set; }

        /// <summary>
        /// Slice cap for a request the size probe classes Medium, when the pipeline sets no MaxArchitectSlices (R17-5.2,
        /// default 2). Must be in range [1, 50]; out of range is refused with 400. Null leaves it unchanged.
        /// </summary>
        public int? ArchitectSliceCapMedium { get; set; }

        /// <summary>
        /// Slice cap for a request the size probe classes Large, when the pipeline sets no MaxArchitectSlices (R17-5.2,
        /// default 4). Must be in range [1, 50]; out of range is refused with 400. Null leaves it unchanged.
        /// </summary>
        public int? ArchitectSliceCapLarge { get; set; }

        /// <summary>
        /// Whether Worker, Test Engineer and Judge stages whose captain can read files get the prior stage, the diff and
        /// the repository context as files under .armada/ instead of pasted into the prompt (R17-5.7, default true).
        /// Null leaves it unchanged.
        /// </summary>
        public bool? StageInstructionsByReference { get; set; }

        /// <summary>
        /// Most slices of one Architect's plan that run at once when the pipeline sets no MaxParallelSlices (R17-5.14,
        /// default 2; 0 is no slice limit). Must be in range [0, 20]; out of range is refused with 400. Null leaves it
        /// unchanged.
        /// </summary>
        public int? MaxParallelSlices { get; set; }

        /// <summary>
        /// When true, a transient failure on a captain whose endpoint circuit breaker is open tiers up right away. Null leaves it unchanged.
        /// </summary>
        public bool? TierUpOnOpenEndpointBreaker { get; set; }

        /// <summary>
        /// Routing from outcome data (RankByOutcomes, SuggestTiers, MinimumSamples 5..1000, HalfLifeDays 1..365). When supplied, replaces the full object; omitted fields take their defaults and out-of-range values are clamped. Applied live.
        /// </summary>
        public RoutingDataSettings? RoutingData { get; set; }

        /// <summary>
        /// What Armada asks of verifying employees (MinDetectionRate for each tier, 0 to 1, null unset). Only a person may send it. When supplied, replaces the full object. Applied live.
        /// </summary>
        public VerificationSettings? Verification { get; set; }

        /// <summary>
        /// Runtime login settings (ManagedRoot, VerificationEnabled, RenewalEnabled, AdmiralOpensSignInTerminal, VerifyIntervalMinutes 5..1440, ProbeTimeoutSeconds 5..120, ExpiryWarningDays
        /// 1..90, IdentityDisplay, RenewalLeadMinutes 5..240, UsageRefreshMinutes 5..120, Launch, AntigravityMinimumVersion,
        /// AntigravityKnownGoodVersions, AntigravityProbeTimeoutSeconds 1..120). When supplied, only the members sent
        /// change (Launch likewise, member by member; a sent list or ApiKeyVariables map replaces the current one); omitted
        /// members keep their current values and out-of-range values are clamped. Applies to launches on the Admiral host
        /// at once; a Harbor reads its own copy at startup.
        /// </summary>
        public RuntimeLoginSettings? RuntimeLogins { get; set; }
    }
}
