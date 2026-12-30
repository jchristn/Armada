namespace Armada.Core
{
    /// <summary>
    /// Application-wide constants.
    /// </summary>
    public static class Constants
    {
        /// <summary>Prefix for mission wait interval identifiers.</summary>
        public const string MissionWaitIntervalIdPrefix = "mwi_";
        #region Public-Members

        /// <summary>
        /// Shared ID generator instance.
        /// </summary>
        public static readonly PrettyId.IdGenerator IdGenerator = new PrettyId.IdGenerator();

        /// <summary>
        /// Product name.
        /// </summary>
        public static readonly string ProductName = "Armada";

        /// <summary>
        /// Product version.
        /// </summary>
        public static readonly string ProductVersion = "2.1.0";

        /// <summary>
        /// Version (major.minor) of the client contract reported by GET /api/v1/status/health as ContractVersion. Clients
        /// that are not served by the Admiral (the VS Code extension) compare the major part with their own: a different
        /// major means one side is too old. The minor part grows with compatible additions; the major part changes only
        /// with a breaking change in a major release (docs/COMPATIBILITY.md).
        /// </summary>
        public const string ContractVersion = "2.1";

        /// <summary>
        /// Request header that carries a client's contract version (major.minor). The Admiral reads it on every REST request
        /// and on the WebSocket handshake and refuses another major with the code ContractMismatch; a request without it is
        /// served.
        /// </summary>
        public const string ContractHeader = "X-Armada-Contract";

        /// <summary>
        /// Environment variable that overrides the default data directory. When set to a non-empty path it is
        /// used verbatim as the data directory (holding settings.json, the database, logs, docks, and repos),
        /// which enables isolated/ephemeral instances, side-by-side servers, and containerized deployments.
        /// When unset, the data directory defaults to <c>~/.armada</c>.
        /// </summary>
        public const string DataDirectoryEnvVar = "ARMADA_DATA_DIR";

        /// <summary>
        /// Default data directory. Honors the <see cref="DataDirectoryEnvVar"/> environment variable when set,
        /// otherwise <c>~/.armada</c> under the current user's profile.
        /// </summary>
        public static readonly string DefaultDataDirectory = ResolveDefaultDataDirectory();

        private static string ResolveDefaultDataDirectory()
        {
            string? overrideDir = Environment.GetEnvironmentVariable(DataDirectoryEnvVar);
            if (!String.IsNullOrWhiteSpace(overrideDir)) return overrideDir;
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".armada");
        }

        /// <summary>
        /// Default database filename.
        /// </summary>
        public static readonly string DefaultDatabaseFilename = "armada.db";

        /// <summary>
        /// Default Admiral port.
        /// </summary>
        public static readonly int DefaultAdmiralPort = 7890;

        /// <summary>
        /// Default MCP port.
        /// </summary>
        public static readonly int DefaultMcpPort = 7891;

        /// <summary>
        /// Default proxy port.
        /// </summary>
        public static readonly int DefaultProxyPort = 7893;

        /// <summary>
        /// Default remote tunnel URL.
        /// </summary>
        public static readonly string DefaultRemoteTunnelUrl = "http://proxy.armadago.ai:7893/tunnel";

        /// <summary>
        /// Environment variable set on a replacement Admiral process during an in-place restart. Its value
        /// is the process id of the outgoing Admiral; the replacement waits for that process to exit (which
        /// frees the listening port) before it binds, so a self-triggered restart cannot race the old
        /// instance for the port.
        /// </summary>
        public static readonly string RestartWaitPidEnvVar = "ARMADA_RESTART_WAIT_PID";

        /// <summary>
        /// Default heartbeat interval in seconds. Drives the Admiral health-check loop, which is the cadence
        /// on which pending missions are assigned to idle captains, stalls are detected, the merge queue is
        /// processed, and dangling handoffs are re-driven.
        /// </summary>
        public static readonly int DefaultHeartbeatIntervalSeconds = 10;

        /// <summary>
        /// Default stall detection threshold in minutes.
        /// </summary>
        public static readonly int DefaultStallThresholdMinutes = 10;

        /// <summary>
        /// Default time limit, in minutes, for each stage-check command (a vessel's build and unit-test commands).
        /// </summary>
        public static readonly int DefaultStageCheckTimeoutMinutes = 15;

        /// <summary>
        /// Default token budget for a prior stage's handoff when the reader's served context is not known.
        /// </summary>
        public static readonly int DefaultHandoffBudgetTokens = 4000;

        /// <summary>
        /// Most log lines one log read returns (REST, MCP, and WebSocket); larger requests are clamped. Page with the offset.
        /// </summary>
        public static readonly int MaxLogLinesPerRequest = 5000;

        /// <summary>
        /// Default maximum number of auto-recovery attempts per captain.
        /// </summary>
        public static readonly int DefaultMaxRecoveryAttempts = 3;

        /// <summary>
        /// Default hard ceiling, in minutes, on how long a single mission may run before it is
        /// force-failed as a runaway. A generous backstop; set to 0 to disable.
        /// </summary>
        public static readonly int DefaultMaxMissionRuntimeMinutes = 240;

        /// <summary>
        /// Default minutes a mission may sit awaiting human review before the review watchdog
        /// tiers up and releases the held captain (the mission and its dock are preserved for the
        /// reviewer). 0 disables the timeout.
        /// </summary>
        public static readonly int DefaultReviewTimeoutMinutes = 1440;

        /// <summary>
        /// Default global ceiling on the number of missions (working captains) that may run
        /// simultaneously. 0 means unlimited.
        /// </summary>
        public static readonly int DefaultMaxConcurrentMissions = 0;

        /// <summary>Concurrency configuration hard ceiling.</summary>
        public const int CaptainConcurrencyCeiling = 256;

        /// <summary>Concurrency configuration hard ceiling.</summary>
        public const int VesselConcurrencyCeiling = 1000;

        /// <summary>Concurrency configuration hard ceiling.</summary>
        public const int GlobalMissionConcurrencyCeiling = 10000;

        /// <summary>Concurrency configuration hard ceiling.</summary>
        public const int HierarchyDepthCeiling = 16;

        /// <summary>Concurrency configuration hard ceiling.</summary>
        public const int StarvationWarningMinutesCeiling = 10080;

        /// <summary>Concurrency configuration hard ceiling.</summary>
        public const int AdmissionLockTimeoutSecondsCeiling = 600;

        /// <summary>Concurrency configuration hard ceiling.</summary>
        public const int WaitIntervalRetentionDaysCeiling = 3650;

        /// <summary>Concurrency configuration default.</summary>
        public const int DefaultVesselMaxParallelVoyages = 1;

        /// <summary>Concurrency configuration default.</summary>
        public const int DefaultVesselMaxParallelMissionsPerVoyage = 4;

        /// <summary>Concurrency configuration default.</summary>
        public const int DefaultCliCaptainMaxConcurrency = 1;

        /// <summary>Concurrency configuration default.</summary>
        public const int DefaultEndpointCaptainMaxConcurrency = 4;

        /// <summary>Concurrency configuration default.</summary>
        public const int DefaultMaxHierarchyDepth = 4;

        /// <summary>Concurrency configuration default.</summary>
        public const int DefaultStarvationWarningMinutes = 60;

        /// <summary>Concurrency configuration default.</summary>
        public const int DefaultAdmissionLockTimeoutSeconds = 30;

        /// <summary>Concurrency configuration default.</summary>
        public const int DefaultWaitIntervalRetentionDays = 90;

        /// <summary>
        /// Default maximum log file size in bytes (10 MB).
        /// </summary>
        public static readonly long DefaultMaxLogFileSizeBytes = 10 * 1024 * 1024;

        /// <summary>
        /// Default maximum number of rotated log files to keep.
        /// </summary>
        public static readonly int DefaultMaxLogFileCount = 5;

        /// <summary>
        /// Objective ID prefix.
        /// </summary>
        public static readonly string ObjectiveIdPrefix = "obj_";

        /// <summary>
        /// ID prefix for background jobs.
        /// </summary>
        public static readonly string JobIdPrefix = "job_";

        /// <summary>
        /// ID prefix for Admiral self-rebuild records.
        /// </summary>
        public static readonly string RebuildIdPrefix = "rbd_";

        /// <summary>
        /// Token-usage record ID prefix.
        /// </summary>
        public static readonly string TokenUsageIdPrefix = "tku_";

        /// <summary>
        /// Model endpoint ID prefix.
        /// </summary>
        public static readonly string ModelEndpointIdPrefix = "mep_";

        /// <summary>
        /// Runtime login ID prefix.
        /// </summary>
        public static readonly string RuntimeLoginIdPrefix = "rlg_";

        /// <summary>
        /// Harbor (host runner) ID prefix.
        /// </summary>
        public static readonly string HarborIdPrefix = "hbr_";

        /// <summary>
        /// Harbor job record ID prefix (one row per captain launch delegated to a Harbor).
        /// </summary>
        public static readonly string HarborJobIdPrefix = "hjb_";

        /// <summary>
        /// Harbor link-health sample ID prefix (one row per Harbor per minute of heartbeats).
        /// </summary>
        public static readonly string HarborLinkSampleIdPrefix = "hls_";

        /// <summary>
        /// Harbor link event ID prefix (connected, reconnecting, and disconnected transitions).
        /// </summary>
        public static readonly string HarborLinkEventIdPrefix = "hle_";

        /// <summary>
        /// Memory (durable agent memory) ID prefix.
        /// </summary>
        public static readonly string MemoryIdPrefix = "mem_";

        /// <summary>
        /// Vessel import batch ID prefix.
        /// </summary>
        public static readonly string VesselImportBatchIdPrefix = "vib_";

        /// <summary>
        /// Vessel import item (candidate) ID prefix.
        /// </summary>
        public static readonly string VesselImportItemIdPrefix = "vii_";

        /// <summary>
        /// Vessel import fleet recommendation ID prefix.
        /// </summary>
        public static readonly string VesselImportFleetRecommendationIdPrefix = "vfr_";

        /// <summary>
        /// Fleet action definition ID prefix.
        /// </summary>
        public static readonly string FleetActionIdPrefix = "fac_";

        /// <summary>
        /// Fleet action run ID prefix.
        /// </summary>
        public static readonly string FleetActionRunIdPrefix = "far_";

        /// <summary>
        /// Fleet action run target ID prefix.
        /// </summary>
        public static readonly string FleetActionRunTargetIdPrefix = "fat_";

        /// <summary>
        /// Vessel health row ID prefix.
        /// </summary>
        public static readonly string VesselHealthIdPrefix = "vhl_";

        /// <summary>
        /// Vessel health finding ID prefix.
        /// </summary>
        public static readonly string VesselHealthFindingIdPrefix = "vhf_";

        /// <summary>
        /// Vessel dependency ID prefix.
        /// </summary>
        public static readonly string VesselDependencyIdPrefix = "vdp_";

        /// <summary>
        /// Vessel health override ID prefix.
        /// </summary>
        public static readonly string VesselHealthOverrideIdPrefix = "vho_";

        /// <summary>
        /// ID prefix for conversations.
        /// </summary>
        public static readonly string ConversationIdPrefix = "ath_";

        /// <summary>
        /// ID prefix for folders of conversations.
        /// </summary>
        public static readonly string ConversationFolderIdPrefix = "cfl_";

        /// <summary>
        /// ID prefix for sets of questions an employee asks the person in a conversation (ask_user).
        /// </summary>
        public static readonly string ConversationQuestionSetIdPrefix = "cqs_";

        /// <summary>
        /// ID prefix for CLI permission requests (a CLI captain's permission prompt routed to Armada).
        /// </summary>
        public static readonly string CliPermissionRequestIdPrefix = "cpr_";

        /// <summary>
        /// ID prefix for CLI permission rules.
        /// </summary>
        public static readonly string CliPermissionRuleIdPrefix = "cpl_";

        /// <summary>
        /// ID prefix for stage outcomes (one stage attempt with its provenance and suspected cause).
        /// </summary>
        public static readonly string StageOutcomeIdPrefix = "sto_";

        /// <summary>
        /// ID prefix for stage submissions (a plan, verdict or result submitted through a submit tool).
        /// </summary>
        public static readonly string StageSubmissionIdPrefix = "sbm_";

        /// <summary>
        /// ID prefix for handoff artifacts (the structured, versioned record one stage attempt hands to the next stage).
        /// </summary>
        public static readonly string HandoffArtifactIdPrefix = "hoa_";

        /// <summary>
        /// ID prefix for failure-cause rules (map an attempt's signals to a suspected cause).
        /// </summary>
        public static readonly string FailureCauseRuleIdPrefix = "fcr_";

        /// <summary>
        /// ID prefix for model probe runs (one probe-only Evaluate of a captain or model endpoint).
        /// </summary>
        public static readonly string ModelProbeRunIdPrefix = "mpr_";

        /// <summary>
        /// ID prefix for model probe results (one probe's observation within a model probe run).
        /// </summary>
        public static readonly string ModelProbeResultIdPrefix = "mpo_";

        /// <summary>
        /// ID prefix for model profiles (the model as served: runtime, provider, model and served context; mpr_ is taken by
        /// model probe runs).
        /// </summary>
        public static readonly string ModelProfileIdPrefix = "mdl_";

        /// <summary>
        /// ID prefix for model profile revisions (one immutable runtime version, model digest and sampling of a profile).
        /// </summary>
        public static readonly string ModelProfileRevisionIdPrefix = "mdv_";

        /// <summary>
        /// ID prefix for model alerts (one scorecard threshold crossed for a profile, revision group, employee and vessel).
        /// </summary>
        public static readonly string ModelAlertIdPrefix = "mal_";

        /// <summary>
        /// ID prefix for battery runs (one run of the fixture battery against a captain).
        /// </summary>
        public static readonly string BatteryRunIdPrefix = "bat_";

        /// <summary>
        /// ID prefix for battery task results (one graded attempt of one battery task).
        /// </summary>
        public static readonly string BatteryTaskResultIdPrefix = "btr_";

        /// <summary>
        /// ID prefix for push notification devices (a mobile app installation registered for push).
        /// </summary>
        public static readonly string PushDeviceIdPrefix = "pdv_";

        /// <summary>
        /// ID prefix for conversation messages.
        /// </summary>
        public static readonly string ConversationMessageIdPrefix = "amg_";

        /// <summary>
        /// ID prefix for tool calls recorded on conversation messages.
        /// </summary>
        public static readonly string AskToolCallIdPrefix = "atc_";

        /// <summary>
        /// ID prefix for proposals.
        /// </summary>
        public static readonly string AskActionProposalIdPrefix = "aap_";

        /// <summary>
        /// ID prefix for work tracked by conversations.
        /// </summary>
        public static readonly string AskTrackedWorkIdPrefix = "atw_";

        /// <summary>
        /// ID prefix for usage snapshots (one row per capture attempt against an account on a host).
        /// </summary>
        public static readonly string UsageSnapshotIdPrefix = "usg_";

        /// <summary>
        /// ID prefix for usage snapshot-captain links (the members an account group covered at capture time).
        /// </summary>
        public static readonly string UsageSnapshotCaptainIdPrefix = "usl_";

        /// <summary>
        /// ID prefix for usage account memberships (effective-dated captain/account/host attribution periods).
        /// </summary>
        public static readonly string UsageMembershipIdPrefix = "usm_";

        /// <summary>
        /// ID prefix for usage hourly rollups (bounded per-account utilization aggregates per UTC hour).
        /// </summary>
        public static readonly string UsageRollupIdPrefix = "ush_";

        /// <summary>
        /// ID prefix for usage latest-state rows (per-account last-good and last-error summary).
        /// </summary>
        public static readonly string UsageLatestStateIdPrefix = "ust_";

        /// <summary>
        /// Default per-phase timeout, in seconds, for the in-dock Definition-of-Done gate (30 minutes).
        /// </summary>
        public const int DefaultDefinitionOfDoneTimeoutSeconds = 1800;

        /// <summary>
        /// Default minimum available physical memory, in bytes, required to launch a captain. 0 disables the
        /// resource-pressure admission gate (the default: opt in by raising it).
        /// </summary>
        public const long DefaultMinAvailableMemoryBytesForLaunch = 0;

        /// <summary>
        /// Most changed files listed per commit in vessel history (VesselCommit.Files); the rest are counted only.
        /// </summary>
        public const int VesselHistoryMaxFilesPerCommit = 200;

        /// <summary>
        /// Most parent SHAs listed per commit in vessel history (VesselCommit.ParentShas); VesselCommit.ParentCount
        /// carries the full count, so an octopus merge with more parents is reported, not hidden.
        /// </summary>
        public const int VesselHistoryMaxParentsPerCommit = 64;

        /// <summary>
        /// Most issues listed in a vessel readiness report (VesselReadinessResult.Issues). IssueCount, ErrorCount, and
        /// WarningCount count every issue; when there are more, the most severe are listed.
        /// </summary>
        public const int VesselReadinessMaxIssues = 200;

        /// <summary>
        /// Default page size for vessel commit history.
        /// </summary>
        public const int VesselHistoryDefaultPageSize = 50;

        /// <summary>
        /// Largest page size for vessel commit history.
        /// </summary>
        public const int VesselHistoryMaxPageSize = 200;

        /// <summary>
        /// Longest vessel commit activity range, in days between From and To.
        /// </summary>
        public const int VesselHistoryMaxActivityRangeDays = 1830;

        /// <summary>
        /// Largest absolute UTC offset, in minutes, accepted for vessel commit activity bucketing (UTC-14 to UTC+14).
        /// </summary>
        public const int VesselHistoryMaxUtcOffsetMinutes = 840;

        /// <summary>
        /// Fleet ID prefix.
        /// </summary>
        public static readonly string FleetIdPrefix = "flt_";

        /// <summary>
        /// Vessel ID prefix.
        /// </summary>
        public static readonly string VesselIdPrefix = "vsl_";

        /// <summary>
        /// Captain ID prefix.
        /// </summary>
        public static readonly string CaptainIdPrefix = "cpt_";

        /// <summary>
        /// Mission ID prefix.
        /// </summary>
        public static readonly string MissionIdPrefix = "msn_";

        /// <summary>
        /// Merge entry ID prefix.
        /// </summary>
        public static readonly string MergeEntryIdPrefix = "mrg_";

        /// <summary>
        /// Voyage ID prefix.
        /// </summary>
        public static readonly string VoyageIdPrefix = "vyg_";

        /// <summary>
        /// Playbook ID prefix.
        /// </summary>
        public static readonly string PlaybookIdPrefix = "pbk_";

        /// <summary>
        /// Environment ID prefix.
        /// </summary>
        public static readonly string EnvironmentIdPrefix = "env_";

        /// <summary>
        /// Request history ID prefix.
        /// </summary>
        public static readonly string RequestHistoryIdPrefix = "req_";

        /// <summary>
        /// Workflow profile ID prefix.
        /// </summary>
        public static readonly string WorkflowProfileIdPrefix = "wfp_";

        /// <summary>
        /// ID prefix for project profiles.
        /// </summary>
        public static readonly string ProjectProfileIdPrefix = "ppf_";

        /// <summary>
        /// ID prefix for skills.
        /// </summary>
        public static readonly string SkillIdPrefix = "skl_";

        /// <summary>
        /// Check run ID prefix.
        /// </summary>
        public static readonly string CheckRunIdPrefix = "chk_";

        /// <summary>
        /// Release ID prefix.
        /// </summary>
        public static readonly string ReleaseIdPrefix = "rel_";

        /// <summary>
        /// Deployment ID prefix.
        /// </summary>
        public static readonly string DeploymentIdPrefix = "dpl_";

        /// <summary>
        /// Incident ID prefix.
        /// </summary>
        public static readonly string IncidentIdPrefix = "inc_";

        /// <summary>
        /// Runbook execution ID prefix.
        /// </summary>
        public static readonly string RunbookExecutionIdPrefix = "rbx_";

        /// <summary>
        /// Dock ID prefix.
        /// </summary>
        public static readonly string DockIdPrefix = "dck_";

        /// <summary>
        /// Agent runtime ID prefix.
        /// </summary>
        public static readonly string AgentRuntimeIdPrefix = "art_";

        /// <summary>
        /// Black box entry ID prefix (blackbox_entries).
        /// </summary>
        public static readonly string BlackBoxEntryIdPrefix = "bbx_";

        /// <summary>
        /// Black box object ID prefix (blackbox_objects).
        /// </summary>
        public static readonly string BlackBoxObjectIdPrefix = "bbo_";

        /// <summary>
        /// Black box file row ID prefix (blackbox_files).
        /// </summary>
        public static readonly string BlackBoxFileIdPrefix = "bbf_";

        /// <summary>
        /// Black box link row ID prefix (blackbox_links).
        /// </summary>
        public static readonly string BlackBoxLinkIdPrefix = "bbl_";

        /// <summary>
        /// Black box note ID prefix (blackbox_notes).
        /// </summary>
        public static readonly string BlackBoxNoteIdPrefix = "bbn_";

        /// <summary>
        /// Black box storage migration job ID prefix.
        /// </summary>
        public static readonly string BlackBoxStorageMigrationIdPrefix = "bbm_";

        /// <summary>
        /// Black box success record ID prefix (blackbox_successes).
        /// </summary>
        public static readonly string BlackBoxSuccessIdPrefix = "bbs_";

        /// <summary>
        /// Black box recovery outcome ID prefix (blackbox_recovery_outcomes).
        /// </summary>
        public static readonly string BlackBoxRecoveryOutcomeIdPrefix = "bro_";

        /// <summary>
        /// Default data retention period in days for completed records.
        /// </summary>
        public static readonly int DefaultDataRetentionDays = 30;

        /// <summary>
        /// Default request-history retention period in days.
        /// </summary>
        public static readonly int DefaultRequestHistoryRetentionDays = 30;

        /// <summary>
        /// Default maximum number of request/response body bytes to persist.
        /// </summary>
        public static readonly int DefaultRequestHistoryMaxBodyBytes = 32768;

        /// <summary>
        /// Branch prefix for Armada-managed branches.
        /// </summary>
        public static readonly string BranchPrefix = "armada/";

        /// <summary>
        /// Default fleet name created automatically on first use.
        /// </summary>
        public static readonly string DefaultFleetName = "default";

        /// <summary>
        /// Default maximum captains for auto-scaling. 0 = unlimited.
        /// </summary>
        public static readonly int DefaultMaxCaptains = 5;

        /// <summary>
        /// Default remote tunnel connect timeout in seconds.
        /// </summary>
        public static readonly int DefaultRemoteConnectTimeoutSeconds = 15;

        /// <summary>
        /// Default remote tunnel heartbeat interval in seconds.
        /// </summary>
        public static readonly int DefaultRemoteHeartbeatIntervalSeconds = 30;

        /// <summary>
        /// Default base reconnect delay in seconds for the remote tunnel.
        /// </summary>
        public static readonly int DefaultRemoteReconnectBaseDelaySeconds = 5;

        /// <summary>
        /// Default maximum reconnect delay in seconds for the remote tunnel.
        /// </summary>
        public static readonly int DefaultRemoteReconnectMaxDelaySeconds = 60;

        /// <summary>
        /// Current remote tunnel protocol version.
        /// </summary>
        public static readonly string RemoteTunnelProtocolVersion = "2026-04-04";

        /// <summary>
        /// Default shared password for proxy/tunnel authentication.
        /// </summary>
        public static readonly string DefaultRemoteTunnelPassword = "armadaadmin";

        /// <summary>
        /// Default proxy handshake timeout in seconds.
        /// </summary>
        public static readonly int DefaultProxyHandshakeTimeoutSeconds = 15;

        /// <summary>
        /// Default proxy stale-instance threshold in seconds.
        /// </summary>
        public static readonly int DefaultProxyStaleAfterSeconds = 90;

        /// <summary>
        /// Default proxy tunnel request timeout in seconds.
        /// </summary>
        public static readonly int DefaultProxyRequestTimeoutSeconds = 20;

        /// <summary>
        /// Maximum request or response body size supported by the generic dashboard relay.
        /// Bodies larger than this are rejected until chunked relay support is intentionally added.
        /// </summary>
        public static readonly int DefaultRemoteRelayMaxBodyBytes = 8 * 1024 * 1024;

        /// <summary>
        /// Tenant ID prefix.
        /// </summary>
        public static readonly string TenantIdPrefix = "ten_";

        /// <summary>
        /// User ID prefix.
        /// </summary>
        public static readonly string UserIdPrefix = "usr_";

        /// <summary>
        /// Credential ID prefix.
        /// </summary>
        public static readonly string CredentialIdPrefix = "crd_";

        /// <summary>
        /// One-time code ID prefix (2.0.0).
        /// </summary>
        public static readonly string OneTimeCodeIdPrefix = "otc_";

        /// <summary>
        /// Reveal record ID prefix (2.0.0).
        /// </summary>
        public static readonly string RevealIdPrefix = "rvl_";

        /// <summary>
        /// Account notice ID prefix (2.0.0).
        /// </summary>
        public static readonly string AccountNoticeIdPrefix = "acn_";

        /// <summary>
        /// Tenant data export ID prefix (2.0.0).
        /// </summary>
        public static readonly string TenantExportIdPrefix = "tex_";

        /// <summary>
        /// ID prefix for employee records.
        /// </summary>
        public static readonly string EmployeeIdPrefix = "emp_";

        /// <summary>
        /// ID prefix for authority items of employees.
        /// </summary>
        public static readonly string AuthorityItemIdPrefix = "aui_";

        /// <summary>
        /// ID prefix for employee revision records.
        /// </summary>
        public static readonly string EmployeeRevisionIdPrefix = "erv_";

        /// <summary>
        /// ID prefix for employee templates (job descriptions an employee is hired from).
        /// </summary>
        public static readonly string EmployeeTemplateIdPrefix = "etp_";

        /// <summary>
        /// ID prefix for upgrade report records.
        /// </summary>
        public static readonly string UpgradeReportIdPrefix = "upr_";

        /// <summary>
        /// ID prefix for run tokens.
        /// </summary>
        public static readonly string RunTokenIdPrefix = "rtk_";

        /// <summary>
        /// ID prefix for turns.
        /// </summary>
        public static readonly string TurnIdPrefix = "trn_";

        /// <summary>
        /// ID prefix for items in the inbox of an employee.
        /// </summary>
        public static readonly string EmployeeInboxItemIdPrefix = "eib_";

        /// <summary>
        /// ID prefix for lineage records.
        /// </summary>
        public static readonly string LineageIdPrefix = "lin_";

        /// <summary>
        /// ID prefix for freeze records.
        /// </summary>
        public static readonly string FreezeIdPrefix = "frz_";

        /// <summary>
        /// ID prefix for sets of allowed captains.
        /// </summary>
        public static readonly string AllowedCaptainSetIdPrefix = "acs_";

        /// <summary>
        /// ID prefix for guard event records.
        /// </summary>
        public static readonly string GuardEventIdPrefix = "gev_";

        /// <summary>
        /// ID prefix for rows of the agent audit.
        /// </summary>
        public static readonly string AgentActIdPrefix = "aga_";

        /// <summary>
        /// ID prefix for rows of the attention ledger.
        /// </summary>
        public static readonly string AttentionEventIdPrefix = "ate_";

        /// <summary>
        /// ID prefix for agent tasks: one request to an employee, from another employee or from outside.
        /// </summary>
        public static readonly string AgentTaskIdPrefix = "tsk_";

        /// <summary>
        /// ID prefix for the history rows of agent tasks.
        /// </summary>
        public static readonly string AgentTaskEventIdPrefix = "tke_";

        /// <summary>
        /// ID prefix for fan-outs: several assignments made in one act of assign_work, joined by a policy.
        /// </summary>
        public static readonly string AgentTaskFanOutIdPrefix = "tfo_";

        /// <summary>
        /// ID prefix for vessel scaffolds: a new repository that the Admiral creates, pushes and registers as a vessel.
        /// </summary>
        public static readonly string VesselScaffoldIdPrefix = "vsf_";

        /// <summary>
        /// ID prefix for standing orders (AG-5.5).
        /// </summary>
        public static readonly string StandingOrderIdPrefix = "sor_";

        /// <summary>
        /// ID prefix for standing approvals of commands on hosts (AG-11.1).
        /// </summary>
        public static readonly string StandingApprovalIdPrefix = "sap_";

        /// <summary>
        /// ID prefix for wakes, one activation of an employee that no conversation started (AG-5.6).
        /// </summary>
        public static readonly string WakeIdPrefix = "wak_";

        /// <summary>
        /// ID prefix for consults (AG-7.4).
        /// </summary>
        public static readonly string ConsultIdPrefix = "cns_";

        /// <summary>
        /// ID prefix for message threads (AG-7.5).
        /// </summary>
        public static readonly string MessageThreadIdPrefix = "mth_";

        /// <summary>
        /// ID prefix for messages between employees and people (AG-7.5).
        /// </summary>
        public static readonly string AgentMessageIdPrefix = "emg_";

        /// <summary>
        /// ID prefix for the recipients of a message.
        /// </summary>
        public static readonly string AgentMessageRecipientIdPrefix = "emr_";

        /// <summary>
        /// ID prefix for escalations: a question an employee raises to its manager.
        /// </summary>
        public static readonly string EscalationIdPrefix = "esc_";

        /// <summary>
        /// ID prefix for the history rows of escalations.
        /// </summary>
        public static readonly string EscalationStepIdPrefix = "ess_";

        /// <summary>
        /// ID prefix for team connections (AG-3.11).
        /// </summary>
        public static readonly string TeamConnectionIdPrefix = "tcn_";

        /// <summary>
        /// Budget ID prefix.
        /// </summary>
        public static readonly string BudgetIdPrefix = "bdg_";

        /// <summary>
        /// Organization alert ID prefix (AG-9.11).
        /// </summary>
        public static readonly string OrgAlertIdPrefix = "oal_";

        /// <summary>
        /// Lineage retrospective ID prefix.
        /// </summary>
        public static readonly string RetrospectiveIdPrefix = "rtp_";

        /// <summary>
        /// ID prefix for what a review of a seeded change found (AG-7.15).
        /// </summary>
        public static readonly string ReviewDetectionIdPrefix = "rdt_";

        /// <summary>
        /// ID prefix for registries (AG-8.9).
        /// </summary>
        public static readonly string RegistryIdPrefix = "reg_";

        /// <summary>
        /// ID prefix for publish intents (AG-8.13).
        /// </summary>
        public static readonly string PublishIntentIdPrefix = "pin_";

        /// <summary>
        /// ID prefix for release approvals (AG-8.11).
        /// </summary>
        public static readonly string ReleaseApprovalIdPrefix = "rap_";

        /// <summary>
        /// ID prefix for secrets in the vault (AG-4.1).
        /// </summary>
        public static readonly string SecretIdPrefix = "sec_";

        /// <summary>
        /// ID prefix for secret grants (AG-8.4).
        /// </summary>
        public static readonly string SecretGrantIdPrefix = "sgr_";

        /// <summary>
        /// ID prefix for uses of a secret: its deliveries to runs (AG-8.5).
        /// </summary>
        public static readonly string SecretUseIdPrefix = "sus_";

        /// <summary>
        /// ID prefix for registered tool servers (AG-6.10).
        /// </summary>
        public static readonly string ToolServerIdPrefix = "tls_";

        /// <summary>
        /// ID prefix for applies of an organization manifest.
        /// </summary>
        public static readonly string ManifestApplyIdPrefix = "mfa_";

        /// <summary>
        /// ID prefix for trials and shadow runs of a revision.
        /// </summary>
        public static readonly string RetuneTrialIdPrefix = "trl_";

        /// <summary>
        /// Finding ID prefix.
        /// </summary>
        public static readonly string FindingIdPrefix = "fnd_";

        /// <summary>
        /// Finding history step ID prefix.
        /// </summary>
        public static readonly string FindingEventIdPrefix = "fne_";

        /// <summary>
        /// Prefix for the push notification configurations of A2A tasks (a2a_push_configs).
        /// </summary>
        public static readonly string A2APushConfigIdPrefix = "apc_";

        /// <summary>
        /// Prefix for A2A push delivery attempts (a2a_push_deliveries).
        /// </summary>
        public static readonly string A2APushDeliveryIdPrefix = "apd_";

        /// <summary>
        /// Prefix for the keys that sign Agent Cards (a2a_signing_keys).
        /// </summary>
        public static readonly string A2ASigningKeyIdPrefix = "csk_";

        /// <summary>
        /// ID prefix of the rows of the Insights rollups (employee_daily_rollups, org_daily_rollups, lineage_summaries).
        /// </summary>
        public static readonly string RollupIdPrefix = "rlp_";

        /// <summary>
        /// ID prefix of a peer, an outside caller of A2A (AG-4.12).
        /// </summary>
        public static readonly string PeerIdPrefix = "apr_";

        /// <summary>
        /// ID prefix of one employee or duty a peer may ask for.
        /// </summary>
        public static readonly string PeerScopeIdPrefix = "aps_";

        /// <summary>
        /// ID prefix for scratch workspaces (AG-6.8).
        /// </summary>
        public static readonly string ScratchWorkspaceIdPrefix = "swk_";

        /// <summary>
        /// ID prefix for artifacts (AG-6.9).
        /// </summary>
        public static readonly string ArtifactIdPrefix = "atf_";

        /// <summary>
        /// ID prefix for propagations, the update work a release opens (AG-8.16).
        /// </summary>
        public static readonly string PropagationIdPrefix = "pgn_";

        /// <summary>
        /// ID prefix for outward posts (AG-8.18).
        /// </summary>
        public static readonly string OutwardPostIdPrefix = "owp_";

        /// <summary>
        /// ID prefix for reports and briefs (AG-5.10).
        /// </summary>
        public static readonly string ReportIdPrefix = "rpt_";

        /// <summary>
        /// ID prefix for notification endpoints (AG-5.11).
        /// </summary>
        public static readonly string NotificationEndpointIdPrefix = "nep_";

        /// <summary>
        /// ID prefix for deliveries to notification endpoints (AG-5.11).
        /// </summary>
        public static readonly string NotificationDeliveryIdPrefix = "ndl_";

        /// <summary>
        /// ID prefix for triggers: a webhook, an Armada event or a GitHub delivery that starts work (AG-5.7).
        /// </summary>
        public static readonly string TriggerIdPrefix = "trg_";

        /// <summary>
        /// ID prefix for the fires of a trigger: one delivery it received (AG-5.7).
        /// </summary>
        public static readonly string TriggerFireIdPrefix = "tfr_";

        /// <summary>
        /// ID prefix for chat connections: a Slack workspace or a Teams app (AG-16.2).
        /// </summary>
        public static readonly string ChatConnectionIdPrefix = "chc_";

        /// <summary>
        /// ID prefix for channel links (AG-16.3).
        /// </summary>
        public static readonly string ChatLinkIdPrefix = "chl_";

        /// <summary>
        /// ID prefix for linked chat accounts (AG-16.4).
        /// </summary>
        public static readonly string ChatPersonIdPrefix = "chp_";

        /// <summary>
        /// ID prefix for the one-time codes that link a chat account (AG-16.4).
        /// </summary>
        public static readonly string ChatLinkCodeIdPrefix = "chn_";

        /// <summary>
        /// ID prefix for chat threads (AG-16.5).
        /// </summary>
        public static readonly string ChatThreadIdPrefix = "cht_";

        /// <summary>
        /// ID prefix for events of a chat (AG-16.13).
        /// </summary>
        public static readonly string ChatEventIdPrefix = "che_";

        /// <summary>
        /// ID prefix for posts to a chat (AG-16.13).
        /// </summary>
        public static readonly string ChatPostIdPrefix = "cho_";

        /// <summary>
        /// Request header that names a creating call, so that a repeat does nothing twice.
        /// </summary>
        public const string IdempotencyKeyHeader = "Idempotency-Key";

        /// <summary>
        /// Response header, "true" when the answer is the one of an earlier call with the same key.
        /// </summary>
        public const string IdempotencyReplayedHeader = "Idempotency-Replayed";

        /// <summary>
        /// MCP argument that names a creating call.
        /// </summary>
        public const string IdempotencyKeyArgument = "idempotencyKey";

        /// <summary>
        /// Header name for session tokens.
        /// </summary>
        public static readonly string SessionTokenHeader = "X-Token";

        /// <summary>
        /// Header name for authenticated Armada.Proxy browser sessions.
        /// </summary>
        public static readonly string ProxySessionTokenHeader = "X-Armada-Proxy-Session";

        /// <summary>
        /// Cookie name for authenticated Armada.Proxy browser sessions.
        /// </summary>
        public static readonly string ProxySessionCookieName = "armada_proxy_session";

        /// <summary>
        /// Prefix of a Sec-WebSocket-Protocol entry that carries an Armada.Proxy session token on a <c>/ws</c> upgrade,
        /// as <c>armada-proxy-session.&lt;base64url(token)&gt;</c>. The proxy consumes and strips these entries; they are
        /// never relayed to the Admiral.
        /// </summary>
        public static readonly string ProxySessionProtocolPrefix = "armada-proxy-session.";

        /// <summary>
        /// Default tenant identifier.
        /// </summary>
        public static readonly string DefaultTenantId = "default";

        /// <summary>
        /// Default tenant name.
        /// </summary>
        public static readonly string DefaultTenantName = "Default Tenant";

        /// <summary>
        /// Default user email address.
        /// </summary>
        public static readonly string DefaultUserEmail = "admin@armada";

        /// <summary>
        /// Default user password.
        /// </summary>
        public static readonly string DefaultUserPassword = "password";

        /// <summary>
        /// Default user identifier.
        /// </summary>
        public static readonly string DefaultUserId = "default";

        /// <summary>
        /// Default credential identifier.
        /// </summary>
        public static readonly string DefaultCredentialId = "default";

        /// <summary>
        /// Display name for the credential seeded during first-boot setup.
        /// </summary>
        public static readonly string DefaultCredentialName = "Default Admin Credential";

        /// <summary>
        /// Default bearer token.
        /// </summary>
        public static readonly string DefaultBearerToken = "default";

        /// <summary>
        /// Session token lifetime in hours.
        /// </summary>
        public static readonly int SessionTokenLifetimeHours = 24;

        /// <summary>
        /// Lifetime in days of the session armada login and the terminal UI keep in the credential store (2.0.0). It answers
        /// ordinary calls only: an act a person does themselves needs their password again.
        /// </summary>
        public static readonly int StoredSessionLifetimeDays = 30;

        /// <summary>
        /// System tenant identifier for synthetic admin identity.
        /// </summary>
        public static readonly string SystemTenantId = "ten_system";

        /// <summary>
        /// System tenant name.
        /// </summary>
        public static readonly string SystemTenantName = "System";

        /// <summary>
        /// System user identifier for synthetic admin identity.
        /// </summary>
        public static readonly string SystemUserId = "usr_system";

        /// <summary>
        /// System user email.
        /// </summary>
        public static readonly string SystemUserEmail = "system@armada";

        #endregion
    }
}
