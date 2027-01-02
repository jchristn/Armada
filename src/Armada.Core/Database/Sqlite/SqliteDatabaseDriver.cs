namespace Armada.Core.Database.Sqlite
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Data.Sqlite;
    using Armada.Core.Database.Interfaces;
    using Armada.Core.Database.Sqlite.Implementations;
    using Armada.Core.Database.Sqlite.Queries;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// SQLite implementation of the Armada database driver.
    /// </summary>
    public class SqliteDatabaseDriver : DatabaseDriver
    {
        #region Public-Members

        /// <summary>
        /// Connection string for the SQLite database.
        /// </summary>
        internal string ConnectionString
        {
            get { return _ConnectionString; }
        }

        /// <summary>
        /// Write gate of this database. Every write the provider makes enters it first, so writers queue in order
        /// instead of contending for the SQLite database lock (see <see cref="SqliteWriteGate"/>). Drivers and services
        /// pointing at the same file share one gate.
        /// </summary>
        public SqliteWriteGate WriteGate
        {
            get { return _WriteGate; }
        }

        #endregion

        #region Private-Members

        /// <summary>
        /// Shape of the ADD COLUMN statements in this driver's own migrations (Queries/TableQueries.cs): one
        /// statement, unquoted identifiers. Used only to find the table and column for the schema pre-check.
        /// </summary>
        private static readonly Regex _AddColumnStatementRegex = new Regex(
            @"^\s*ALTER\s+TABLE\s+(?<table>[A-Za-z_][A-Za-z0-9_]*)\s+ADD\s+COLUMN\s+(?<column>[A-Za-z_][A-Za-z0-9_]*)\s",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        private string _Header = "[SqliteDatabaseDriver] ";
        private DatabaseSettings _Settings;
        private string _ConnectionString;
        private LoggingModule _Logging;
        private SqliteWriteGate _WriteGate;
        private bool _Disposed = false;

        private static readonly string _Iso8601Format = "yyyy-MM-ddTHH:mm:ss.fffffffZ";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate the SQLite database driver.
        /// </summary>
        /// <param name="settings">Database settings.</param>
        /// <param name="logging">Logging module.</param>
        public SqliteDatabaseDriver(DatabaseSettings settings, LoggingModule logging)
        {
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _ConnectionString = NormalizeConnectionString(settings.GetConnectionString());
            Storage = new StorageMethods(_ConnectionString);
            _WriteGate = SqliteWriteGate.ForConnectionString(_ConnectionString);

            Fleets = new FleetMethods(this, _Settings, _Logging);
            Vessels = new VesselMethods(this, _Settings, _Logging);
            Captains = new CaptainMethods(this, _Settings, _Logging);
            MissionWaitIntervals = new Armada.Core.Database.MissionWaitIntervalMethods(() => new SqliteProviderConnection(_ConnectionString), WriteGate);
            CaptainSelections = new Armada.Core.Database.CaptainSelectionMethods(() => new SqliteProviderConnection(_ConnectionString), WriteGate);
            Missions = new MissionMethods(this, _Settings, _Logging);
            Voyages = new VoyageMethods(this, _Settings, _Logging);
            Objectives = new ObjectiveMethods(this, _Settings, _Logging);
            Jobs = new JobMethods(this, _Settings, _Logging);
            Docks = new DockMethods(this, _Settings, _Logging);
            Events = new EventMethods(this, _Settings, _Logging);
            RequestHistory = new RequestHistoryMethods(this, _Settings, _Logging);
            MergeEntries = new MergeEntryMethods(this, _Settings, _Logging);
            TokenUsage = new TokenUsageMethods(this, _Settings, _Logging);
            Tenants = new TenantMethods(this, _Settings, _Logging);
            Users = new UserMethods(this, _Settings, _Logging);
            Credentials = new CredentialMethods(this);
            OneTimeCodes = new OneTimeCodeMethods(this);
            Reveals = new RevealMethods(this);
            AccountNotices = new AccountNoticeMethods(this);
            InboxSnoozes = new InboxSnoozeMethods(this);
            PromptTemplates = new PromptTemplateMethods(this, _Settings, _Logging);
            Playbooks = new PlaybookMethods(this, _Settings, _Logging);
            Employees = new EmployeeMethods(this);
            EmployeeRevisions = new EmployeeRevisionMethods(this);
            UpgradeReports = new UpgradeReportMethods(new SqliteBlackBoxSqlDialect(this), DatabaseTypeEnum.Sqlite);
            RunTokens = new RunTokenMethods(new SqliteBlackBoxSqlDialect(this));
            Turns = new TurnMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeInbox = new EmployeeInboxMethods(new SqliteBlackBoxSqlDialect(this));
            AgentTasks = new AgentTaskMethods(new SqliteBlackBoxSqlDialect(this));
            Consults = new ConsultMethods(new SqliteBlackBoxSqlDialect(this));
            AgentMessages = new AgentMessageMethods(new SqliteBlackBoxSqlDialect(this));
            Escalations = new EscalationMethods(new SqliteBlackBoxSqlDialect(this));
            Disputes = new DisputeMethods(new SqliteBlackBoxSqlDialect(this));
            MissionWaits = new MissionWaitMethods(new SqliteBlackBoxSqlDialect(this));
            Findings = new FindingMethods(new SqliteBlackBoxSqlDialect(this));
            A2A = new A2AMethods(new SqliteBlackBoxSqlDialect(this));
            AgentTaskFanOuts = new AgentTaskFanOutMethods(new SqliteBlackBoxSqlDialect(this));
            VesselScaffolds = new VesselScaffoldMethods(new SqliteBlackBoxSqlDialect(this));
            RunSessions = new RunSessionMethods(new SqliteBlackBoxSqlDialect(this));
            AttachDeskTables(new SqliteBlackBoxSqlDialect(this));
            StandingOrders = new StandingOrderMethods(new SqliteBlackBoxSqlDialect(this));
            Wakes = new WakeMethods(new SqliteBlackBoxSqlDialect(this));
            Pipelines = new PipelineMethods(this, _Settings, _Logging);
            WorkflowProfiles = new WorkflowProfileMethods(this, _Settings, _Logging);
            ProjectProfiles = new ProjectProfileMethods(this, _Settings, _Logging);
            Skills = new SkillMethods(this, _Settings, _Logging);
            Environments = new DeploymentEnvironmentMethods(this, _Settings, _Logging);
            CheckRuns = new CheckRunMethods(this, _Settings, _Logging);
            Releases = new ReleaseMethods(this, _Settings, _Logging);
            Deployments = new DeploymentMethods(this, _Settings, _Logging);
            CoordinationLeases = new CoordinationLeaseMethods(this, _Settings, _Logging);
            ModelEndpoints = new ModelEndpointMethods(this, _Settings, _Logging);
            Harbors = new HarborMethods(this, _Settings, _Logging);
            RuntimeLogins = new RuntimeLoginMethods(this, _Settings, _Logging);
            Memories = new MemoryMethods(this, _Settings, _Logging);
            VesselImportBatches = new VesselImportBatchMethods(this, _Settings, _Logging);
            VesselImportItems = new VesselImportItemMethods(this, _Settings, _Logging);
            VesselImportFleetRecommendations = new VesselImportFleetRecommendationMethods(this, _Settings, _Logging);
            Conversations = new ConversationMethods(this, _Settings, _Logging);
            ConversationFolders = new ConversationFolderMethods(new SqliteBlackBoxSqlDialect(this));
            ConversationQuestions = new ConversationQuestionMethods(new SqliteBlackBoxSqlDialect(this));
            ConversationMessages = new ConversationMessageMethods(this, _Settings, _Logging);
            ConversationToolCalls = new ConversationToolCallMethods(this, _Settings, _Logging);
            Proposals = new ProposalMethods(this);
            TrackedWork = new TrackedWorkMethods(this, _Settings, _Logging);
            CliPermissionRequests = new CliPermissionRequestMethods(this, _Settings, _Logging);
            CliPermissionRules = new CliPermissionRuleMethods(this, _Settings, _Logging);
            StageOutcomes = new StageOutcomeMethods(this, _Settings, _Logging);
            BlackBoxEntries = new BlackBoxEntryMethods(this);
            BlackBoxObjects = new BlackBoxObjectMethods(this);
            BlackBoxFiles = new BlackBoxFileMethods(this);
            BlackBoxLinks = new BlackBoxLinkMethods(this);
            BlackBoxNotes = new BlackBoxNoteMethods(this);
            RecoveryState = new RecoveryStateMethods(this);
            Lineages = new LineageMethods(new SqliteBlackBoxSqlDialect(this));
            Freezes = new FreezeMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeSkills = new EmployeeSkillMethods(new SqliteBlackBoxSqlDialect(this));
            AgentCardOverrides = new AgentCardOverrideMethods(new SqliteBlackBoxSqlDialect(this));
            TeamConnections = new TeamConnectionMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeEnvelopes = new EmployeeEnvelopeMethods(new SqliteBlackBoxSqlDialect(this));
            PlanSlices = new PlanSliceMethods(new SqliteBlackBoxSqlDialect(this));
            Budgets = new BudgetMethods(new SqliteBlackBoxSqlDialect(this));
            OrgAlerts = new OrgAlertMethods(new SqliteBlackBoxSqlDialect(this));
            LineageRetrospectives = new LineageRetrospectiveMethods(new SqliteBlackBoxSqlDialect(this));
            ReviewDetections = new ReviewDetectionMethods(new SqliteBlackBoxSqlDialect(this));
            VaultSecrets = new SecretMethods(new SqliteBlackBoxSqlDialect(this));
            Registries = new RegistryMethods(new SqliteBlackBoxSqlDialect(this));
            PublishIntents = new PublishIntentMethods(new SqliteBlackBoxSqlDialect(this));
            ReleaseApprovals = new ReleaseApprovalMethods(new SqliteBlackBoxSqlDialect(this));
            ReleaseRuns = new ReleaseRunMethods(new SqliteBlackBoxSqlDialect(this));
            VesselReleaseSettings = new VesselReleaseSettingsMethods(new SqliteBlackBoxSqlDialect(this));
            Triggers = new TriggerMethods(new SqliteBlackBoxSqlDialect(this));
            TriggerFires = new TriggerFireMethods(new SqliteBlackBoxSqlDialect(this));
            SecretRevealScopes = new SecretRevealScopeMethods(new SqliteBlackBoxSqlDialect(this));
            ScratchWorkspaces = new ScratchWorkspaceMethods(new SqliteBlackBoxSqlDialect(this));
            Artifacts = new ArtifactMethods(new SqliteBlackBoxSqlDialect(this));
            OutboundAllowedNetworks = new OutboundAllowedNetworkMethods(new SqliteBlackBoxSqlDialect(this));
            ToolServers = new ToolServerMethods(new SqliteBlackBoxSqlDialect(this));
            SecretGrants = new SecretGrantMethods(new SqliteBlackBoxSqlDialect(this));
            SecretUses = new SecretUseMethods(new SqliteBlackBoxSqlDialect(this));

            FleetDependencies = new FleetDependencyMethods(new SqliteBlackBoxSqlDialect(this));
            Propagations = new PropagationMethods(new SqliteBlackBoxSqlDialect(this));
            OutwardPosts = new OutwardPostMethods(new SqliteBlackBoxSqlDialect(this));
            ReleaseWorkflows = new ReleaseWorkflowMethods(new SqliteBlackBoxSqlDialect(this));
            HostToolchains = new HostToolchainMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeToolGrants = new EmployeeToolGrantMethods(new SqliteBlackBoxSqlDialect(this));
            ManifestApplies = new ManifestApplyMethods(new SqliteBlackBoxSqlDialect(this));
            Organization = new OrganizationReadMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeTemplates = new EmployeeTemplateMethods(new SqliteBlackBoxSqlDialect(this));
            A2APeers = new A2APeerMethods(new SqliteBlackBoxSqlDialect(this));
            ChatConnections = new ChatConnectionMethods(new SqliteBlackBoxSqlDialect(this));
            ChatLinks = new ChatLinkMethods(new SqliteBlackBoxSqlDialect(this));
            ChatPeople = new ChatPersonMethods(new SqliteBlackBoxSqlDialect(this));
            ChatThreads = new ChatThreadMethods(new SqliteBlackBoxSqlDialect(this));
            ChatEvents = new ChatEventMethods(new SqliteBlackBoxSqlDialect(this));
            ChatPosts = new ChatPostMethods(new SqliteBlackBoxSqlDialect(this));
            RemoteAgents = new RemoteAgentMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeTools = new EmployeeToolMethods(new SqliteBlackBoxSqlDialect(this));
            DispatchTerms = new DispatchTermsMethods(new SqliteBlackBoxSqlDialect(this));
            GuardEvents = new GuardEventMethods(new SqliteBlackBoxSqlDialect(this));
            GuardLimits = new GuardLimitMethods(new SqliteBlackBoxSqlDialect(this));
            AuthorityItems = new AuthorityItemMethods(new SqliteBlackBoxSqlDialect(this));
            RetuneTrials = new RetuneTrialMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeLocks = new EmployeeLockMethods(new SqliteBlackBoxSqlDialect(this));
            CredentialApprovals = new CredentialApprovalMethods(new SqliteBlackBoxSqlDialect(this));
            StandingApprovals = new StandingApprovalMethods(new SqliteBlackBoxSqlDialect(this));
            OfficeMembers = new OfficeMemberMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeTrackRecords = new EmployeeTrackRecordMethods(new SqliteBlackBoxSqlDialect(this));
            AgentActs = new AgentActMethods(new SqliteBlackBoxSqlDialect(this));
            AttentionEvents = new AttentionEventMethods(new SqliteBlackBoxSqlDialect(this));
            Insights = new InsightsMethods(new SqliteBlackBoxSqlDialect(this));
            IdempotencyKeys = new IdempotencyMethods(new SqliteBlackBoxSqlDialect(this));
            StageSubmissions = new StageSubmissionMethods(this);
            BlackBoxMigrations = new BlackBoxMigrationMethods(this);
            BlackBoxSuccesses = new BlackBoxSuccessMethods(this);
            BlackBoxRecoveryOutcomes = new BlackBoxRecoveryOutcomeMethods(this);
            HandoffArtifacts = new HandoffArtifactMethods(this, _Settings, _Logging);
            FailureCauseRules = new FailureCauseRuleMethods(this, _Settings, _Logging);
            ModelProbeRuns = new ModelProbeRunMethods(this, _Settings, _Logging);
            ModelProfiles = new ModelProfileMethods(this, _Settings, _Logging);
            ModelAlerts = new ModelAlertMethods(this, _Settings, _Logging);
            ModelProbeResults = new ModelProbeResultMethods(this, _Settings, _Logging);
            BatteryRuns = new BatteryRunMethods(this, _Settings, _Logging);
            BatteryTaskResults = new BatteryTaskResultMethods(this, _Settings, _Logging);
            PushDevices = new PushDeviceMethods(this, _Settings, _Logging);
            Incidents = new IncidentMethods(this, _Settings, _Logging);
            RunbookExecutions = new RunbookExecutionMethods(this, _Settings, _Logging);
            Runbooks = new RunbookMethods(this, _Settings, _Logging);
            HarborJobs = new HarborJobMethods(this, _Settings, _Logging);
            HarborLinkSamples = new HarborLinkSampleMethods(this, _Settings, _Logging);
            HarborLinkEvents = new HarborLinkEventMethods(this, _Settings, _Logging);
            FleetActions = new FleetActionMethods(this, _Settings, _Logging);
            FleetActionRuns = new FleetActionRunMethods(this, _Settings, _Logging);
            FleetActionRunTargets = new FleetActionRunTargetMethods(this, _Settings, _Logging);
            VesselHealth = new VesselHealthMethods(this, _Settings, _Logging);
            VesselHealthFindings = new VesselHealthFindingMethods(this, _Settings, _Logging);
            VesselDependencies = new VesselDependencyMethods(this, _Settings, _Logging);
            VesselHealthOverrides = new VesselHealthOverrideMethods(this, _Settings, _Logging);
            UsageSnapshots = new UsageSnapshotMethods(this, _Settings, _Logging);
            UsageMemberships = new UsageAccountMembershipMethods(this, _Settings, _Logging);
            UsageRollups = new UsageHourlyRollupMethods(this, _Settings, _Logging);
        }

        /// <summary>
        /// Instantiate the SQLite database driver with a raw connection string.
        /// </summary>
        /// <param name="connectionString">SQLite connection string.</param>
        /// <param name="logging">Logging module.</param>
        public SqliteDatabaseDriver(string connectionString, LoggingModule logging)
        {
            if (connectionString == null) throw new ArgumentNullException(nameof(connectionString));
            _ConnectionString = NormalizeConnectionString(connectionString);
            Storage = new StorageMethods(_ConnectionString);
            _WriteGate = SqliteWriteGate.ForConnectionString(_ConnectionString);
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Settings = new DatabaseSettings();

            Fleets = new FleetMethods(this, _Settings, _Logging);
            Vessels = new VesselMethods(this, _Settings, _Logging);
            Captains = new CaptainMethods(this, _Settings, _Logging);
            MissionWaitIntervals = new Armada.Core.Database.MissionWaitIntervalMethods(() => new SqliteProviderConnection(_ConnectionString), WriteGate);
            CaptainSelections = new Armada.Core.Database.CaptainSelectionMethods(() => new SqliteProviderConnection(_ConnectionString), WriteGate);
            Missions = new MissionMethods(this, _Settings, _Logging);
            Voyages = new VoyageMethods(this, _Settings, _Logging);
            Objectives = new ObjectiveMethods(this, _Settings, _Logging);
            Jobs = new JobMethods(this, _Settings, _Logging);
            Docks = new DockMethods(this, _Settings, _Logging);
            Events = new EventMethods(this, _Settings, _Logging);
            RequestHistory = new RequestHistoryMethods(this, _Settings, _Logging);
            MergeEntries = new MergeEntryMethods(this, _Settings, _Logging);
            TokenUsage = new TokenUsageMethods(this, _Settings, _Logging);
            Tenants = new TenantMethods(this, _Settings, _Logging);
            Users = new UserMethods(this, _Settings, _Logging);
            Credentials = new CredentialMethods(this);
            OneTimeCodes = new OneTimeCodeMethods(this);
            Reveals = new RevealMethods(this);
            AccountNotices = new AccountNoticeMethods(this);
            InboxSnoozes = new InboxSnoozeMethods(this);
            PromptTemplates = new PromptTemplateMethods(this, _Settings, _Logging);
            Playbooks = new PlaybookMethods(this, _Settings, _Logging);
            Employees = new EmployeeMethods(this);
            EmployeeRevisions = new EmployeeRevisionMethods(this);
            UpgradeReports = new UpgradeReportMethods(new SqliteBlackBoxSqlDialect(this), DatabaseTypeEnum.Sqlite);
            RunTokens = new RunTokenMethods(new SqliteBlackBoxSqlDialect(this));
            Turns = new TurnMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeInbox = new EmployeeInboxMethods(new SqliteBlackBoxSqlDialect(this));
            AgentTasks = new AgentTaskMethods(new SqliteBlackBoxSqlDialect(this));
            Consults = new ConsultMethods(new SqliteBlackBoxSqlDialect(this));
            AgentMessages = new AgentMessageMethods(new SqliteBlackBoxSqlDialect(this));
            Escalations = new EscalationMethods(new SqliteBlackBoxSqlDialect(this));
            Disputes = new DisputeMethods(new SqliteBlackBoxSqlDialect(this));
            MissionWaits = new MissionWaitMethods(new SqliteBlackBoxSqlDialect(this));
            Findings = new FindingMethods(new SqliteBlackBoxSqlDialect(this));
            A2A = new A2AMethods(new SqliteBlackBoxSqlDialect(this));
            AgentTaskFanOuts = new AgentTaskFanOutMethods(new SqliteBlackBoxSqlDialect(this));
            VesselScaffolds = new VesselScaffoldMethods(new SqliteBlackBoxSqlDialect(this));
            RunSessions = new RunSessionMethods(new SqliteBlackBoxSqlDialect(this));
            AttachDeskTables(new SqliteBlackBoxSqlDialect(this));
            StandingOrders = new StandingOrderMethods(new SqliteBlackBoxSqlDialect(this));
            Wakes = new WakeMethods(new SqliteBlackBoxSqlDialect(this));
            Pipelines = new PipelineMethods(this, _Settings, _Logging);
            WorkflowProfiles = new WorkflowProfileMethods(this, _Settings, _Logging);
            ProjectProfiles = new ProjectProfileMethods(this, _Settings, _Logging);
            Skills = new SkillMethods(this, _Settings, _Logging);
            Environments = new DeploymentEnvironmentMethods(this, _Settings, _Logging);
            CheckRuns = new CheckRunMethods(this, _Settings, _Logging);
            Releases = new ReleaseMethods(this, _Settings, _Logging);
            Deployments = new DeploymentMethods(this, _Settings, _Logging);
            CoordinationLeases = new CoordinationLeaseMethods(this, _Settings, _Logging);
            ModelEndpoints = new ModelEndpointMethods(this, _Settings, _Logging);
            Harbors = new HarborMethods(this, _Settings, _Logging);
            RuntimeLogins = new RuntimeLoginMethods(this, _Settings, _Logging);
            Memories = new MemoryMethods(this, _Settings, _Logging);
            VesselImportBatches = new VesselImportBatchMethods(this, _Settings, _Logging);
            VesselImportItems = new VesselImportItemMethods(this, _Settings, _Logging);
            VesselImportFleetRecommendations = new VesselImportFleetRecommendationMethods(this, _Settings, _Logging);
            Conversations = new ConversationMethods(this, _Settings, _Logging);
            ConversationFolders = new ConversationFolderMethods(new SqliteBlackBoxSqlDialect(this));
            ConversationQuestions = new ConversationQuestionMethods(new SqliteBlackBoxSqlDialect(this));
            ConversationMessages = new ConversationMessageMethods(this, _Settings, _Logging);
            ConversationToolCalls = new ConversationToolCallMethods(this, _Settings, _Logging);
            Proposals = new ProposalMethods(this);
            TrackedWork = new TrackedWorkMethods(this, _Settings, _Logging);
            CliPermissionRequests = new CliPermissionRequestMethods(this, _Settings, _Logging);
            CliPermissionRules = new CliPermissionRuleMethods(this, _Settings, _Logging);
            StageOutcomes = new StageOutcomeMethods(this, _Settings, _Logging);
            BlackBoxEntries = new BlackBoxEntryMethods(this);
            BlackBoxObjects = new BlackBoxObjectMethods(this);
            BlackBoxFiles = new BlackBoxFileMethods(this);
            BlackBoxLinks = new BlackBoxLinkMethods(this);
            BlackBoxNotes = new BlackBoxNoteMethods(this);
            RecoveryState = new RecoveryStateMethods(this);
            Lineages = new LineageMethods(new SqliteBlackBoxSqlDialect(this));
            Freezes = new FreezeMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeSkills = new EmployeeSkillMethods(new SqliteBlackBoxSqlDialect(this));
            AgentCardOverrides = new AgentCardOverrideMethods(new SqliteBlackBoxSqlDialect(this));
            TeamConnections = new TeamConnectionMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeEnvelopes = new EmployeeEnvelopeMethods(new SqliteBlackBoxSqlDialect(this));
            PlanSlices = new PlanSliceMethods(new SqliteBlackBoxSqlDialect(this));
            Budgets = new BudgetMethods(new SqliteBlackBoxSqlDialect(this));
            OrgAlerts = new OrgAlertMethods(new SqliteBlackBoxSqlDialect(this));
            LineageRetrospectives = new LineageRetrospectiveMethods(new SqliteBlackBoxSqlDialect(this));
            ReviewDetections = new ReviewDetectionMethods(new SqliteBlackBoxSqlDialect(this));
            VaultSecrets = new SecretMethods(new SqliteBlackBoxSqlDialect(this));
            Registries = new RegistryMethods(new SqliteBlackBoxSqlDialect(this));
            PublishIntents = new PublishIntentMethods(new SqliteBlackBoxSqlDialect(this));
            ReleaseApprovals = new ReleaseApprovalMethods(new SqliteBlackBoxSqlDialect(this));
            ReleaseRuns = new ReleaseRunMethods(new SqliteBlackBoxSqlDialect(this));
            VesselReleaseSettings = new VesselReleaseSettingsMethods(new SqliteBlackBoxSqlDialect(this));
            Triggers = new TriggerMethods(new SqliteBlackBoxSqlDialect(this));
            TriggerFires = new TriggerFireMethods(new SqliteBlackBoxSqlDialect(this));
            SecretRevealScopes = new SecretRevealScopeMethods(new SqliteBlackBoxSqlDialect(this));
            ScratchWorkspaces = new ScratchWorkspaceMethods(new SqliteBlackBoxSqlDialect(this));
            Artifacts = new ArtifactMethods(new SqliteBlackBoxSqlDialect(this));
            OutboundAllowedNetworks = new OutboundAllowedNetworkMethods(new SqliteBlackBoxSqlDialect(this));
            ToolServers = new ToolServerMethods(new SqliteBlackBoxSqlDialect(this));
            SecretGrants = new SecretGrantMethods(new SqliteBlackBoxSqlDialect(this));
            SecretUses = new SecretUseMethods(new SqliteBlackBoxSqlDialect(this));

            FleetDependencies = new FleetDependencyMethods(new SqliteBlackBoxSqlDialect(this));
            Propagations = new PropagationMethods(new SqliteBlackBoxSqlDialect(this));
            OutwardPosts = new OutwardPostMethods(new SqliteBlackBoxSqlDialect(this));
            ReleaseWorkflows = new ReleaseWorkflowMethods(new SqliteBlackBoxSqlDialect(this));
            HostToolchains = new HostToolchainMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeToolGrants = new EmployeeToolGrantMethods(new SqliteBlackBoxSqlDialect(this));
            ManifestApplies = new ManifestApplyMethods(new SqliteBlackBoxSqlDialect(this));
            Organization = new OrganizationReadMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeTemplates = new EmployeeTemplateMethods(new SqliteBlackBoxSqlDialect(this));
            A2APeers = new A2APeerMethods(new SqliteBlackBoxSqlDialect(this));
            ChatConnections = new ChatConnectionMethods(new SqliteBlackBoxSqlDialect(this));
            ChatLinks = new ChatLinkMethods(new SqliteBlackBoxSqlDialect(this));
            ChatPeople = new ChatPersonMethods(new SqliteBlackBoxSqlDialect(this));
            ChatThreads = new ChatThreadMethods(new SqliteBlackBoxSqlDialect(this));
            ChatEvents = new ChatEventMethods(new SqliteBlackBoxSqlDialect(this));
            ChatPosts = new ChatPostMethods(new SqliteBlackBoxSqlDialect(this));
            RemoteAgents = new RemoteAgentMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeTools = new EmployeeToolMethods(new SqliteBlackBoxSqlDialect(this));
            DispatchTerms = new DispatchTermsMethods(new SqliteBlackBoxSqlDialect(this));
            GuardEvents = new GuardEventMethods(new SqliteBlackBoxSqlDialect(this));
            GuardLimits = new GuardLimitMethods(new SqliteBlackBoxSqlDialect(this));
            AuthorityItems = new AuthorityItemMethods(new SqliteBlackBoxSqlDialect(this));
            RetuneTrials = new RetuneTrialMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeLocks = new EmployeeLockMethods(new SqliteBlackBoxSqlDialect(this));
            CredentialApprovals = new CredentialApprovalMethods(new SqliteBlackBoxSqlDialect(this));
            StandingApprovals = new StandingApprovalMethods(new SqliteBlackBoxSqlDialect(this));
            OfficeMembers = new OfficeMemberMethods(new SqliteBlackBoxSqlDialect(this));
            EmployeeTrackRecords = new EmployeeTrackRecordMethods(new SqliteBlackBoxSqlDialect(this));
            AgentActs = new AgentActMethods(new SqliteBlackBoxSqlDialect(this));
            AttentionEvents = new AttentionEventMethods(new SqliteBlackBoxSqlDialect(this));
            Insights = new InsightsMethods(new SqliteBlackBoxSqlDialect(this));
            IdempotencyKeys = new IdempotencyMethods(new SqliteBlackBoxSqlDialect(this));
            StageSubmissions = new StageSubmissionMethods(this);
            BlackBoxMigrations = new BlackBoxMigrationMethods(this);
            BlackBoxSuccesses = new BlackBoxSuccessMethods(this);
            BlackBoxRecoveryOutcomes = new BlackBoxRecoveryOutcomeMethods(this);
            HandoffArtifacts = new HandoffArtifactMethods(this, _Settings, _Logging);
            FailureCauseRules = new FailureCauseRuleMethods(this, _Settings, _Logging);
            ModelProbeRuns = new ModelProbeRunMethods(this, _Settings, _Logging);
            ModelProfiles = new ModelProfileMethods(this, _Settings, _Logging);
            ModelAlerts = new ModelAlertMethods(this, _Settings, _Logging);
            ModelProbeResults = new ModelProbeResultMethods(this, _Settings, _Logging);
            BatteryRuns = new BatteryRunMethods(this, _Settings, _Logging);
            BatteryTaskResults = new BatteryTaskResultMethods(this, _Settings, _Logging);
            PushDevices = new PushDeviceMethods(this, _Settings, _Logging);
            Incidents = new IncidentMethods(this, _Settings, _Logging);
            RunbookExecutions = new RunbookExecutionMethods(this, _Settings, _Logging);
            Runbooks = new RunbookMethods(this, _Settings, _Logging);
            HarborJobs = new HarborJobMethods(this, _Settings, _Logging);
            HarborLinkSamples = new HarborLinkSampleMethods(this, _Settings, _Logging);
            HarborLinkEvents = new HarborLinkEventMethods(this, _Settings, _Logging);
            FleetActions = new FleetActionMethods(this, _Settings, _Logging);
            FleetActionRuns = new FleetActionRunMethods(this, _Settings, _Logging);
            FleetActionRunTargets = new FleetActionRunTargetMethods(this, _Settings, _Logging);
            VesselHealth = new VesselHealthMethods(this, _Settings, _Logging);
            VesselHealthFindings = new VesselHealthFindingMethods(this, _Settings, _Logging);
            VesselDependencies = new VesselDependencyMethods(this, _Settings, _Logging);
            VesselHealthOverrides = new VesselHealthOverrideMethods(this, _Settings, _Logging);
            UsageSnapshots = new UsageSnapshotMethods(this, _Settings, _Logging);
            UsageMemberships = new UsageAccountMembershipMethods(this, _Settings, _Logging);
            UsageRollups = new UsageHourlyRollupMethods(this, _Settings, _Logging);
        }

        /// <summary>
        /// Normalize a SQLite connection string so every connection opened from it enforces
        /// foreign keys and honors a sane default command timeout. SQLite's foreign_keys pragma
        /// is per-connection (not persistent), so relying on a one-time PRAGMA at init leaves
        /// enforcement dependent on connection-pool reuse. Setting it on the connection string
        /// applies it deterministically on every open.
        /// </summary>
        /// <param name="connectionString">Raw connection string.</param>
        /// <returns>Connection string with foreign keys enabled and a default timeout floor.</returns>
        private static string NormalizeConnectionString(string connectionString)
        {
            SqliteConnectionStringBuilder builder = new SqliteConnectionStringBuilder(connectionString);
            builder.ForeignKeys = true;
            if (builder.DefaultTimeout < 30) builder.DefaultTimeout = 30;
            return builder.ConnectionString;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Initialize the database, running any pending schema migrations.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public override async Task InitializeAsync(CancellationToken token = default)
        {
            _Logging.Debug(_Header + "initializing database");

            using (SqliteWriteLease writeLease = await _WriteGate.EnterAsync(token).ConfigureAwait(false))
            using (SqliteConnection conn = new SqliteProviderConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                using (SqliteCommand walCmd = conn.CreateCommand())
                {
                    walCmd.CommandText = "PRAGMA journal_mode=WAL;";
                    await walCmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }

                using (SqliteCommand fkCmd = conn.CreateCommand())
                {
                    fkCmd.CommandText = "PRAGMA foreign_keys=ON;";
                    await fkCmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }

                // An upgrade moves secrets out of columns. What it frees is overwritten, or the file would still hold them.
                await ExecutePragmaAsync(conn, "secure_delete=ON", token).ConfigureAwait(false);

                // Create migration tracking table
                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"CREATE TABLE IF NOT EXISTS schema_migrations (
                        version INTEGER PRIMARY KEY,
                        description TEXT NOT NULL,
                        applied_utc TEXT NOT NULL
                    );";
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }

                // Read every applied version. The maximum remains the current schema version.
                List<int> appliedVersions = new List<int>();
                int currentVersion = 0;
                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT version FROM schema_migrations;";
                    using (SqliteDataReader reader = await cmd.ExecuteReaderAsync(token).ConfigureAwait(false))
                    {
                        while (await reader.ReadAsync(token).ConfigureAwait(false))
                        {
                            int version = Convert.ToInt32(reader.GetValue(0));
                            appliedVersions.Add(version);
                            if (version > currentVersion) currentVersion = version;
                        }
                    }
                }

                // Apply pending migrations
                List<SchemaMigration> migrations = Migrations();
                RecordMigrationLedger("SQLite", migrations, appliedVersions, _Logging, _Header);
                int applied = 0;

                foreach (SchemaMigration migration in migrations)
                {
                    if (migration.Version <= currentVersion) continue;

                    _Logging.Info(_Header + "applying migration v" + migration.Version + ": " + migration.Description);

                    using (SqliteTransaction tx = conn.BeginTransaction())
                    {
                        await ExecuteMigrationAsync(conn, tx, migration, token).ConfigureAwait(false);

                        // Record migration
                        using (SqliteCommand cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tx;
                            cmd.CommandText = "INSERT INTO schema_migrations (version, description, applied_utc) VALUES (@v, @d, @t);";
                            cmd.Parameters.AddWithValue("@v", migration.Version);
                            cmd.Parameters.AddWithValue("@d", migration.Description);
                            cmd.Parameters.AddWithValue("@t", ToIso8601(DateTime.UtcNow));
                            await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                        }

                        tx.Commit();
                        applied++;
                    }
                }

                // The end of the upgrade (AG-1.6): verify, then drop what SchemaRemovals lists, all of it or nothing. A
                // database that a newer build migrated is left alone.
                if (currentVersion <= migrations[migrations.Count - 1].Version
                    && (await SchemaClosingPhase.FindPendingAsync(new SchemaStepContext(conn, null, DatabaseTypeEnum.Sqlite) { Secrets = Secrets }, SchemaPlan.Removals, token).ConfigureAwait(false)).Count > 0)
                {
                    using (SqliteTransaction tx = conn.BeginTransaction())
                    {
                        List<SchemaRemoval> dropped = await SchemaClosingPhase.RunAsync(new SchemaStepContext(conn, tx, DatabaseTypeEnum.Sqlite) { Secrets = Secrets }, SchemaPlan.Removals, token).ConfigureAwait(false);
                        tx.Commit();
                        _Logging.Info(_Header + "upgrade verified, dropped: " + String.Join(", ", dropped.Select(r => r.Label)));
                    }

                    // The write-ahead log holds the pages as they were.
                    await ExecutePragmaAsync(conn, "wal_checkpoint(TRUNCATE)", token).ConfigureAwait(false);
                }

                await ExecutePragmaAsync(conn, "secure_delete=OFF", token).ConfigureAwait(false);

                if (applied > 0)
                    _Logging.Info(_Header + "applied " + applied + " migration(s), schema now at v" + migrations[migrations.Count - 1].Version);
                else
                    _Logging.Debug(_Header + "schema is up to date at v" + currentVersion);
            }

            _Logging.Debug(_Header + "database initialized successfully");

            // Seed default data on first boot (or after migration that created tenant but not user)
            bool anyTenants = await Tenants.ExistsAnyAsync(token).ConfigureAwait(false);
            if (!anyTenants)
            {
                _Logging.Info(_Header + "first boot detected, seeding the default tenant and its administrator");

                TenantMetadata defaultTenant = new TenantMetadata();
                defaultTenant.Id = Constants.DefaultTenantId;
                defaultTenant.Name = Constants.DefaultTenantName;
                defaultTenant.IsProtected = true;
                await Tenants.CreateAsync(defaultTenant, token).ConfigureAwait(false);
            }

            // Ensure the default user exists (migration may have seeded tenant without user)
            UserMaster? existingUser = await Users.ReadByIdAsync(Constants.DefaultUserId, token).ConfigureAwait(false);
            if (existingUser == null)
            {
                _Logging.Info(_Header + "seeding the default administrator");

                UserMaster defaultUser = new UserMaster();
                defaultUser.Id = Constants.DefaultUserId;
                defaultUser.TenantId = Constants.DefaultTenantId;
                defaultUser.Email = Constants.DefaultUserEmail;
                // Nobody can sign in with this; the Admiral gives the account its first password (FirstCredentialService).
                defaultUser.PasswordSha256 = UserMaster.PasswordNeverSet;
                defaultUser.IsAdmin = true;
                defaultUser.IsTenantAdmin = true;
                defaultUser.IsProtected = true;
                await Users.CreateAsync(defaultUser, token).ConfigureAwait(false);

                _Logging.Info(_Header + "default data seeded successfully");
            }
        }

        /// <summary>
        /// Get the current schema version.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Current schema version number, or 0 if no migrations have been applied.</returns>
        public override async Task<int> GetSchemaVersionAsync(CancellationToken token = default)
        {
            using (SqliteConnection conn = new SqliteProviderConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);

                // Check if schema_migrations table exists
                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='schema_migrations';";
                    object? result = await cmd.ExecuteScalarAsync(token).ConfigureAwait(false);
                    if (result == null || result == DBNull.Value) return 0;
                }

                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(MAX(version), 0) FROM schema_migrations;";
                    object? result = await cmd.ExecuteScalarAsync(token).ConfigureAwait(false);
                    if (result != null && result != DBNull.Value) return Convert.ToInt32(result);
                    return 0;
                }
            }
        }

        /// <inheritdoc />
        public override int GetLatestSchemaVersion()
        {
            List<SchemaMigration> migrations = Migrations();
            return migrations.Count == 0 ? 0 : migrations[migrations.Count - 1].Version;
        }

        /// <summary>
        /// Dispose of resources.
        /// </summary>
        public override void Dispose()
        {
            if (_Disposed) return;
            _Disposed = true;
            _Logging.Debug(_Header + "disposed");
        }

        #endregion

        #region Internal-Methods

        /// <inheritdoc />
        internal override IReadOnlyList<SchemaMigration> GetMigrationsForVerification()
        {
            return Migrations();
        }

        /// <inheritdoc />
        internal override Task ApplyMigrationAsync(System.Data.Common.DbConnection connection, System.Data.Common.DbTransaction transaction, SchemaMigration migration, CancellationToken token)
        {
            return ExecuteMigrationAsync((SqliteConnection)connection, (SqliteTransaction)transaction, migration, token);
        }

        private static async Task ExecutePragmaAsync(SqliteConnection connection, string pragma, CancellationToken token)
        {
            using (SqliteCommand command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA " + pragma + ";";
                await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        internal override async Task<List<SchemaRemoval>> GetPendingRemovalsAsync(CancellationToken token = default)
        {
            if (SchemaPlan.Removals.Count == 0) return new List<SchemaRemoval>();
            int version = await GetSchemaVersionAsync(token).ConfigureAwait(false);
            if (version <= 0 || version > GetLatestSchemaVersion()) return new List<SchemaRemoval>();
            using (SqliteConnection conn = new SqliteProviderConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                return await SchemaClosingPhase.FindPendingAsync(new SchemaStepContext(conn, null, DatabaseTypeEnum.Sqlite) { Secrets = Secrets }, SchemaPlan.Removals, token).ConfigureAwait(false);
            }
        }

        /// <inheritdoc />
        internal override async Task ReplayMigrationsAsync(CancellationToken token = default)
        {
            int version = await GetSchemaVersionAsync(token).ConfigureAwait(false);
            using (SqliteWriteLease writeLease = await _WriteGate.EnterAsync(token).ConfigureAwait(false))
            using (SqliteConnection conn = new SqliteProviderConnection(_ConnectionString))
            {
                await conn.OpenAsync(token).ConfigureAwait(false);
                List<SchemaMigration> migrations = Migrations();
                SchemaReplayFilter filter = await SchemaReplayFilter.CreateAsync(new SchemaStepContext(conn, null, DatabaseTypeEnum.Sqlite), migrations, SchemaPlan.Removals, token).ConfigureAwait(false);
                foreach (SchemaMigration migration in migrations)
                {
                    if (filter.Skips(migration)) continue;

                    // v121 is a destructive boundary: verify historical migrations on an upgrade fixture, never recreate removed columns.
                    if (version >= 121 && migration.Version < 119) continue;
                    using (SqliteTransaction tx = conn.BeginTransaction())
                    {
                        await ExecuteMigrationAsync(conn, tx, migration, token).ConfigureAwait(false);
                        tx.Commit();
                    }
                }
            }
        }

        /// <summary>
        /// Convert a DateTime to an ISO 8601 UTC string.
        /// A value with no kind keeps its clock and is written as UTC.
        /// A local value is converted to UTC. A UTC value is unchanged.
        /// </summary>
        /// <param name="dt">DateTime value.</param>
        /// <returns>ISO 8601 formatted string.</returns>
        internal static string ToIso8601(DateTime dt)
        {
            return UtcClock.Format(dt, _Iso8601Format);
        }

        /// <summary>
        /// Parse an ISO 8601 string to DateTime.
        /// </summary>
        /// <param name="value">ISO 8601 string.</param>
        /// <returns>DateTime value.</returns>
        internal static DateTime FromIso8601(string value)
        {
            // Every stored timestamp is UTC. Text without a zone (SQLite's datetime('now'), used by the default tenant seed)
            // is UTC too, never the host's local time, or the value would shift by the host's UTC offset.
            return DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
        }

        /// <summary>
        /// Parse an ISO 8601 string to nullable DateTime.
        /// </summary>
        /// <param name="value">Object value to parse.</param>
        /// <returns>Nullable DateTime value.</returns>
        internal static DateTime? FromIso8601Nullable(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            string str = value.ToString()!;
            if (string.IsNullOrEmpty(str)) return null;
            return FromIso8601(str);
        }

        /// <summary>
        /// Convert an object value to a nullable string, handling DBNull.
        /// </summary>
        /// <param name="value">Object value.</param>
        /// <returns>String value or null.</returns>
        internal static string? NullableString(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            string str = value.ToString()!;
            return string.IsNullOrEmpty(str) ? null : str;
        }

        /// <summary>
        /// Read a nullable boolean from a SqliteDataReader column.
        /// </summary>
        /// <param name="reader">Data reader.</param>
        /// <param name="column">Column name.</param>
        /// <returns>Nullable boolean value.</returns>
        internal static bool? NullableBool(SqliteDataReader reader, string column)
        {
            try
            {
                object value = reader[column];
                if (value == null || value == DBNull.Value) return null;
                return Convert.ToInt64(value) == 1;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Read a column that switches a protection on or off. A value that cannot be read is an error, never "off".
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <param name="column">Column name.</param>
        /// <param name="entity">What the row is, for the error, such as vessel.</param>
        /// <param name="id">Row id, for the error.</param>
        /// <returns>The stored flag.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the column is missing or its value cannot be converted.</exception>
        internal static bool ReadSafetyFlag(SqliteDataReader reader, string column, string entity, string id)
        {
            try
            {
                long value = Convert.ToInt64(reader[column]);
                if (value != 0 && value != 1) throw new FormatException("The stored value is " + value + ", not 0 or 1.");
                return value == 1;
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException("Cannot read " + column + " for " + entity + " " + id + ".", exception);
            }
        }

        // The patterns of a protection. NULL and empty text are an empty list; anything else that cannot be read is an error.
        private static List<string> ReadSafetyPatterns(SqliteDataReader reader, string column, string vesselId)
        {
            try
            {
                string? json = NullableString(reader[column]);
                if (String.IsNullOrWhiteSpace(json)) return new List<string>();
                return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException("Invalid JSON in " + column + " for vessel " + vesselId + ".", exception);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException("Cannot read " + column + " for vessel " + vesselId + ".", exception);
            }
        }

        /// <summary>
        /// Convert an object value to a nullable int, handling DBNull.
        /// </summary>
        /// <param name="value">Object value.</param>
        /// <returns>Nullable int value.</returns>
        internal static int? NullableInt(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            return Convert.ToInt32(value);
        }

        /// <summary>
        /// Convert an object value to a nullable long, handling DBNull.
        /// </summary>
        /// <param name="value">Object value.</param>
        /// <returns>Nullable long value.</returns>
        internal static long? NullableLong(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            return Convert.ToInt64(value);
        }

        /// <summary>
        /// Convert a SqliteDataReader row to a Fleet model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Fleet instance.</returns>
        internal static Fleet FleetFromReader(SqliteDataReader reader)
        {
            Fleet fleet = new Fleet();
            fleet.Id = reader["id"].ToString()!;
            fleet.TenantId = NullableString(reader["tenant_id"]);
            fleet.UserId = NullableString(reader["user_id"]);
            fleet.Name = reader["name"].ToString()!;
            fleet.Description = NullableString(reader["description"]);
            try { fleet.DefaultPipelineId = NullableString(reader["default_pipeline_id"]); } catch { }
            fleet.Active = Convert.ToInt64(reader["active"]) == 1;
            fleet.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            fleet.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            return fleet;
        }

        /// <summary>
        /// Convert a SqliteDataReader row to a Vessel model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Vessel instance.</returns>
        internal static Vessel VesselFromReader(SqliteDataReader reader)
        {
            Vessel vessel = new Vessel();
            vessel.Id = reader["id"].ToString()!;
            vessel.TenantId = NullableString(reader["tenant_id"]);
            vessel.UserId = NullableString(reader["user_id"]);
            vessel.FleetId = NullableString(reader["fleet_id"]);
            vessel.Name = reader["name"].ToString()!;
            vessel.RepoUrl = NullableString(reader["repo_url"]);
            vessel.LocalPath = NullableString(reader["local_path"]);
            vessel.WorkingDirectory = NullableString(reader["working_directory"]);
            vessel.PreferredHarborId = NullableString(reader["preferred_harbor_id"]);
            vessel.RequiredCapabilities = NullableString(reader["required_capabilities"]);
            vessel.ProjectContext = NullableString(reader["project_context"]);
            vessel.StyleGuide = NullableString(reader["style_guide"]);
            try { vessel.EnableModelContext = Convert.ToInt64(reader["enable_model_context"]) == 1; }
            catch { vessel.EnableModelContext = true; }
            vessel.ModelContext = NullableString(reader["model_context"]);
            try
            {
                vessel.GitHubTokenSecretId = NullableString(reader["github_token_secret_id"]);
            }
            catch { }
            string? landingModeStr = NullableString(reader["landing_mode"]);
            if (!String.IsNullOrEmpty(landingModeStr) && Enum.TryParse<LandingModeEnum>(landingModeStr, out LandingModeEnum lm))
                vessel.LandingMode = lm;
            string? branchCleanupStr = NullableString(reader["branch_cleanup_policy"]);
            if (!String.IsNullOrEmpty(branchCleanupStr) && Enum.TryParse<BranchCleanupPolicyEnum>(branchCleanupStr, out BranchCleanupPolicyEnum bcp))
                vessel.BranchCleanupPolicy = bcp;
            vessel.RequirePassingChecksToLand = ReadSafetyFlag(reader, "require_passing_checks_to_land", "vessel", vessel.Id);
            vessel.MaxParallelVoyages = Convert.ToInt32(reader["max_parallel_voyages"]);
            vessel.MaxParallelMissionsPerVoyage = Convert.ToInt32(reader["max_parallel_missions_per_voyage"]);
            try { vessel.DefaultPipelineId = NullableString(reader["default_pipeline_id"]); } catch { }
            vessel.ProtectedBranchPatterns = ReadSafetyPatterns(reader, "protected_branch_patterns_json", vessel.Id);
            vessel.SecretScanEnabled = ReadSafetyFlag(reader, "secret_scan_enabled", "vessel", vessel.Id);
            vessel.ProtectedPathPatterns = ReadSafetyPatterns(reader, "protected_path_patterns_json", vessel.Id);
            vessel.PrivateIdentifierDenylist = ReadSafetyPatterns(reader, "private_identifier_denylist_json", vessel.Id);
            try { vessel.AutoLandEnabled = Convert.ToInt64(reader["auto_land_enabled"]) == 1; } catch { }
            try { vessel.AutoLandMaxFiles = Convert.ToInt32(reader["auto_land_max_files"]); } catch { }
            try { vessel.AutoLandMaxLines = Convert.ToInt32(reader["auto_land_max_lines"]); } catch { }
            try
            {
                string? allowGlobsJson = NullableString(reader["auto_land_path_allow_globs_json"]);
                if (!String.IsNullOrWhiteSpace(allowGlobsJson))
                    vessel.AutoLandPathAllowGlobs = JsonSerializer.Deserialize<List<string>>(allowGlobsJson) ?? new List<string>();
            }
            catch (JsonException exception) { throw new InvalidOperationException("Invalid JSON in auto_land_path_allow_globs_json for vessel " + vessel.Id + ".", exception); }
            catch { }
            try
            {
                string? denyGlobsJson = NullableString(reader["auto_land_path_deny_globs_json"]);
                if (!String.IsNullOrWhiteSpace(denyGlobsJson))
                    vessel.AutoLandPathDenyGlobs = JsonSerializer.Deserialize<List<string>>(denyGlobsJson) ?? new List<string>();
            }
            catch (JsonException exception) { throw new InvalidOperationException("Invalid JSON in auto_land_path_deny_globs_json for vessel " + vessel.Id + ".", exception); }
            catch { }
            try { vessel.DefinitionOfDoneEnabled = Convert.ToInt64(reader["definition_of_done_enabled"]) == 1; } catch { }
            try { vessel.DefinitionOfDoneBuildCommand = NullableString(reader["definition_of_done_build_command"]); } catch { }
            try { vessel.DefinitionOfDoneTestCommand = NullableString(reader["definition_of_done_test_command"]); } catch { }
            try { vessel.TestCommand = NullableString(reader["test_command"]); } catch { }
            try { vessel.LintCommand = NullableString(reader["lint_command"]); } catch { }
            try { vessel.AuditCommand = NullableString(reader["audit_command"]); } catch { }
            try { vessel.WorkerEnvelope = Armada.Core.Services.WorkerEnvelopeRules.FromJson(NullableString(reader["worker_envelope_json"])); } catch { }
            try { vessel.BlackBoxRetentionDays = reader["blackbox_retention_days"] == DBNull.Value ? null : Convert.ToInt32(reader["blackbox_retention_days"]); } catch { }
            try { vessel.SerializeOverlappingMissions = Convert.ToInt64(reader["serialize_overlapping_missions"]) == 1; } catch { vessel.SerializeOverlappingMissions = false; }
            try { vessel.DefinitionOfDoneTimeoutSeconds = Convert.ToInt32(reader["definition_of_done_timeout_seconds"]); } catch { }
            try { vessel.ReleaseBranchPrefix = NullableString(reader["release_branch_prefix"]) ?? "release/"; } catch { vessel.ReleaseBranchPrefix = "release/"; }
            try { vessel.HotfixBranchPrefix = NullableString(reader["hotfix_branch_prefix"]) ?? "hotfix/"; } catch { vessel.HotfixBranchPrefix = "hotfix/"; }
            vessel.RequirePullRequestForProtectedBranches = ReadSafetyFlag(reader, "require_pull_request_for_protected_branches", "vessel", vessel.Id);
            vessel.RequireMergeQueueForReleaseBranches = ReadSafetyFlag(reader, "require_merge_queue_for_release_branches", "vessel", vessel.Id);
            vessel.ReleasePublisher = Enum.TryParse(NullableString(reader["release_publisher"]), out ReleasePublisherEnum publisher) ? publisher : ReleasePublisherEnum.Agent;
            vessel.ReleaseWorkflow = NullableString(reader["release_workflow"]);
            vessel.DefaultBranch = reader["default_branch"].ToString()!;
            vessel.Active = Convert.ToInt64(reader["active"]) == 1;
            vessel.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            vessel.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            return vessel;
        }

        /// <summary>
        /// Convert a SqliteDataReader row to a Captain model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Captain instance.</returns>
        internal static Captain CaptainFromReader(SqliteDataReader reader)
        {
            Captain captain = new Captain();
            captain.Id = reader["id"].ToString()!;
            captain.TenantId = NullableString(reader["tenant_id"]);
            captain.UserId = NullableString(reader["user_id"]);
            captain.Name = reader["name"].ToString()!;
            captain.Runtime = Enum.Parse<AgentRuntimeEnum>(reader["runtime"].ToString()!);
            captain.MaxConcurrency = Convert.ToInt32(reader["max_concurrency"]);
            captain.ActiveMissionCount = Convert.ToInt32(reader["active_mission_count"]);
            captain.CurrentSessionId = reader["current_session_id"] == DBNull.Value ? null : reader["current_session_id"].ToString();
            try { captain.ActiveMissionIds = System.Text.Json.JsonSerializer.Deserialize<List<string>>(reader["active_mission_ids"].ToString() ?? "[]") ?? new List<string>(); } catch (IndexOutOfRangeException) { }

            try { captain.Model = NullableString(reader["model"]); } catch { }
            try { captain.ModelEndpointId = NullableString(reader["model_endpoint_id"]); } catch { }
            try { captain.LoginId = NullableString(reader["login_id"]); } catch { }
            try { captain.ModelProfileId = NullableString(reader["model_profile_id"]); } catch { }
            captain.SystemInstructions = NullableString(reader["system_instructions"]);
            captain.State = Enum.Parse<CaptainStateEnum>(reader["state"].ToString()!);
            captain.ProcessId = NullableInt(reader["process_id"]);
            captain.RecoveryAttempts = Convert.ToInt32(reader["recovery_attempts"]);
            try { captain.QuarantineUntilUtc = FromIso8601Nullable(reader["quarantine_until_utc"]); } catch { }
            try { captain.QuarantineReason = NullableString(reader["quarantine_reason"]); } catch { }
            captain.LastHeartbeatUtc = FromIso8601Nullable(reader["last_heartbeat_utc"]);
            try { captain.LastProcessAliveUtc = FromIso8601Nullable(reader["last_process_alive_utc"]); } catch { }
            captain.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            captain.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            CaptainAllowedDutiesSchema.Read(reader, captain);
            try
            {
                string? reasoningEffort = NullableString(reader["reasoning_effort"]);
                if (!String.IsNullOrEmpty(reasoningEffort) && Enum.TryParse<ReasoningEffortEnum>(reasoningEffort, out ReasoningEffortEnum parsedEffort))
                    captain.ReasoningEffort = parsedEffort;
            }
            catch { }
            try
            {
                string? tier = NullableString(reader["tier"]);
                if (!String.IsNullOrEmpty(tier) && Enum.TryParse<CaptainTierEnum>(tier, out CaptainTierEnum parsedTier))
                    captain.Tier = parsedTier;
            }
            catch { }
            try { captain.RuntimeOptionsJson = NullableString(reader["runtime_options_json"]); } catch { }
            try
            {
                string? cliPolicy = NullableString(reader["cli_permission_policy"]);
                captain.CliPermissionPolicy = !String.IsNullOrEmpty(cliPolicy) && Enum.TryParse<CliPermissionPolicyEnum>(cliPolicy, out CliPermissionPolicyEnum parsedPolicy) ? parsedPolicy : (CliPermissionPolicyEnum?)null;
            }
            catch { captain.CliPermissionPolicy = null; }
            try { captain.UsageCaptureEnabled = reader["usage_capture_enabled"] == DBNull.Value ? null : Convert.ToInt64(reader["usage_capture_enabled"]) == 1; } catch { }
            try { captain.UsageCaptureIntervalSeconds = Convert.ToInt32(reader["usage_capture_interval_seconds"]); } catch { }
            try
            {
                string? captureMode = NullableString(reader["usage_capture_mode"]);
                if (!String.IsNullOrEmpty(captureMode) && Enum.TryParse<UsageCaptureModeEnum>(captureMode, out UsageCaptureModeEnum parsedMode))
                    captain.UsageCaptureMode = parsedMode;
            }
            catch { }
            try { captain.UsageCaptureCommand = NullableString(reader["usage_capture_command"]); } catch { }
            captain.UsageCaptureHarborId = NullableString(reader["usage_capture_harbor_id"]);
            try { captain.Active = Convert.ToBoolean(reader["active"]); } catch { }
            Armada.Core.Database.StageTimeColumns.ReadCaptain(reader, captain);
            return captain;
        }

        /// <summary>
        /// Convert a SqliteDataReader row to a Mission model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Mission instance.</returns>
        internal static Mission MissionFromReader(SqliteDataReader reader)
        {
            Mission mission = new Mission();
            mission.Id = reader["id"].ToString()!;
            try { mission.UsageAdmissionExecutionKey = NullableString(reader["usage_execution_key"]); } catch (IndexOutOfRangeException) { }
            Armada.Core.Database.ProcessLaunchSchema.Read(reader, mission);
            mission.TenantId = NullableString(reader["tenant_id"]);
            mission.UserId = NullableString(reader["user_id"]);
            mission.VoyageId = NullableString(reader["voyage_id"]);
            mission.VesselId = NullableString(reader["vessel_id"]);
            mission.CaptainId = NullableString(reader["captain_id"]);
            try { mission.RequestedCaptainId = NullableString(reader["requested_captain_id"]); } catch { }
            Armada.Core.Database.CaptainTargetColumns.ReadMission(reader, mission);
            Armada.Core.Database.LineageColumns.ReadMission(reader, mission);
            Armada.Core.Database.DispatchTermsColumns.ReadMission(reader, mission);
            Armada.Core.Database.StageTimeColumns.ReadMission(reader, mission);
            Armada.Core.Database.PromptSizeColumns.ReadMission(reader, mission);
            try { mission.AssignedHarborId = NullableString(reader["assigned_harbor_id"]); } catch { }
            mission.Title = reader["title"].ToString()!;
            mission.Description = NullableString(reader["description"]);
            mission.Status = Enum.Parse<MissionStatusEnum>(reader["status"].ToString()!);
            try
            {
                string? missionMode = NullableString(reader["mode"]);
                if (!String.IsNullOrEmpty(missionMode) && Enum.TryParse<MissionModeEnum>(missionMode, out MissionModeEnum parsedMissionMode))
                    mission.Mode = parsedMissionMode;
            }
            catch { }
            try
            {
                string? workspaceKind = NullableString(reader["workspace_kind"]);
                if (!String.IsNullOrEmpty(workspaceKind) && Enum.TryParse<WorkspaceKindEnum>(workspaceKind, out WorkspaceKindEnum parsedWorkspaceKind))
                    mission.WorkspaceKind = parsedWorkspaceKind;
            }
            catch { }
            mission.Priority = Convert.ToInt32(reader["priority"]);
            mission.ParentMissionId = NullableString(reader["parent_mission_id"]);
            mission.BranchName = NullableString(reader["branch_name"]);
            mission.DockId = NullableString(reader["dock_id"]);
            mission.ProcessId = NullableInt(reader["process_id"]);
            mission.PrUrl = NullableString(reader["pr_url"]);
            mission.CommitHash = NullableString(reader["commit_hash"]);
            try { object v = reader["redispatch_attempts"]; if (v != DBNull.Value) mission.RedispatchAttempts = Convert.ToInt32(v); } catch { }
            try { object v = reader["output_repair_attempts"]; if (v != DBNull.Value) mission.OutputRepairAttempts = Convert.ToInt32(v); } catch { }
            try { object v = reader["noop_redispatch_attempts"]; if (v != DBNull.Value) mission.NoOpRedispatchAttempts = Convert.ToInt32(v); } catch { }
            try { object v = reader["model_timeout_recoveries"]; if (v != DBNull.Value) mission.ModelTimeoutRecoveries = Convert.ToInt32(v); } catch { }
            try { object v = reader["process_exit_recoveries"]; if (v != DBNull.Value) mission.ProcessExitRecoveries = Convert.ToInt32(v); } catch { }
            try { object v = reader["admiral_restart_recoveries"]; if (v != DBNull.Value) mission.AdmiralRestartRecoveries = Convert.ToInt32(v); } catch { }
            try { object v = reader["host_lost_recoveries"]; if (v != DBNull.Value) mission.HostLostRecoveries = Convert.ToInt32(v); } catch { }
            try { mission.IsRescue = reader["is_rescue"] != DBNull.Value && Convert.ToInt64(reader["is_rescue"]) == 1; } catch { }
            try { mission.IsEvaluation = reader["is_evaluation"] != DBNull.Value && Convert.ToInt64(reader["is_evaluation"]) == 1; } catch { }
            try { mission.WorkerEnvelope = Armada.Core.Services.WorkerEnvelopeRules.FromJson(NullableString(reader["worker_envelope_json"])); } catch { }
            try { mission.ReworkRound = reader["rework_round"] != DBNull.Value ? Convert.ToInt32(reader["rework_round"]) : 0; } catch { }
            try { mission.ReworkTieredUp = reader["rework_tiered_up"] != DBNull.Value && Convert.ToInt64(reader["rework_tiered_up"]) == 1; } catch { }
            try
            {
                string? missionTier = NullableString(reader["tier"]);
                if (!String.IsNullOrEmpty(missionTier) && Enum.TryParse<CaptainTierEnum>(missionTier, out CaptainTierEnum parsedMissionTier))
                    mission.Tier = parsedMissionTier;
            }
            catch { }
            mission.DiffSnapshot = NullableString(reader["diff_snapshot"]);
            try { mission.AgentOutput = NullableString(reader["agent_output"]); } catch { }
            mission.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            mission.StartedUtc = FromIso8601Nullable(reader["started_utc"]);
            mission.RescueOfMissionId = reader["rescue_of_mission_id"] == DBNull.Value ? null : reader["rescue_of_mission_id"].ToString();
            mission.TierUpCount = reader["tier_up_count"] == DBNull.Value ? 0 : Convert.ToInt32(reader["tier_up_count"]);
            mission.TieredUpFromCaptainId = reader["tiered_up_from_captain_id"] == DBNull.Value ? null : reader["tiered_up_from_captain_id"].ToString();
            mission.TieredUpFromModel = reader["tiered_up_from_model"] == DBNull.Value ? null : reader["tiered_up_from_model"].ToString();
            mission.FanOutCompletedUtc = FromIso8601Nullable(reader["fan_out_completed_utc"]);
            mission.ArchitectSourceMissionId = reader["architect_source_mission_id"] == DBNull.Value ? null : reader["architect_source_mission_id"].ToString();
            mission.ArchitectPlanIndex = reader["architect_plan_index"] == DBNull.Value ? null : Convert.ToInt32(reader["architect_plan_index"]);
            mission.LaunchIntentUtc = FromIso8601Nullable(reader["launch_intent_utc"]);
            mission.LaunchJobId = reader["launch_job_id"] == DBNull.Value ? null : reader["launch_job_id"].ToString();
            mission.Notes = Armada.Core.Services.MissionNotes.FromJson(reader["notes_json"] == DBNull.Value ? null : reader["notes_json"].ToString());
            mission.BaseBranchName = reader["base_branch_name"] == DBNull.Value ? null : reader["base_branch_name"].ToString();
            mission.OwnedPathsJson = reader["owned_paths_json"] == DBNull.Value ? null : reader["owned_paths_json"].ToString();
            mission.ReadsPathsJson = reader["reads_paths_json"] == DBNull.Value ? null : reader["reads_paths_json"].ToString();
            mission.Depth = Math.Clamp(Convert.ToInt32(reader["depth"]), 0, 16);
            mission.BranchStrategy = Enum.TryParse(reader["branch_strategy"].ToString(), out MissionBranchStrategyEnum strategy) ? strategy : MissionBranchStrategyEnum.New;
            mission.ReadyUtc = FromIso8601Nullable(reader["ready_utc"]);
            mission.AssignedUtc = FromIso8601Nullable(reader["assigned_utc"]);
            mission.CompletedUtc = FromIso8601Nullable(reader["completed_utc"]);
            try { mission.TotalRuntimeMs = NullableLong(reader["total_runtime_ms"]); } catch { }
            mission.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            mission.StallRecoveryAttempts = Convert.ToInt32(reader["stall_recovery_attempts"]);
            try { mission.LastHeartbeatUtc = reader["last_heartbeat_utc"] == DBNull.Value ? null : FromIso8601(reader["last_heartbeat_utc"].ToString()!); } catch (IndexOutOfRangeException) { }
            try { mission.EmployeeName = NullableString(reader["employee_name"]); } catch { }
            try { mission.DependsOnMissionId = NullableString(reader["depends_on_mission_id"]); } catch { }
            try { mission.FailureReason = NullableString(reader["failure_reason"]); } catch { }
            try { mission.FailureKind = MissionFailureKindColumn.FromDbValue(reader["failure_kind"]); } catch { }
            try { mission.LastBlackBoxEntryId = NullableString(reader["last_blackbox_entry_id"]); } catch { }
            try { mission.StartCommit = NullableString(reader["start_commit"]); } catch { }
            try { mission.WaitForVoyageWorkers = reader["wait_for_voyage_workers"] != DBNull.Value && Convert.ToInt64(reader["wait_for_voyage_workers"]) == 1; } catch { }
            mission.RequiresReview = ReadSafetyFlag(reader, "requires_review", "mission", mission.Id);
            try
            {
                string? reviewDenyAction = NullableString(reader["review_deny_action"]);
                if (!String.IsNullOrEmpty(reviewDenyAction) && Enum.TryParse(reviewDenyAction, true, out ReviewDenyActionEnum parsed))
                {
                    mission.ReviewDenyAction = parsed;
                }
            }
            catch { }
            try { mission.ReviewComment = NullableString(reader["review_comment"]); } catch { }
            try { mission.ReviewedByUserId = NullableString(reader["reviewed_by_user_id"]); } catch { }
            try { mission.ReviewRequestedUtc = FromIso8601Nullable(reader["review_requested_utc"]); } catch { }
            try { mission.ReviewedUtc = FromIso8601Nullable(reader["reviewed_utc"]); } catch { }
            try { mission.ReviewDeadlineUtc = FromIso8601Nullable(reader["review_deadline_utc"]); } catch { }
            return mission;
        }

        /// <summary>
        /// Convert a SqliteDataReader row to a Voyage model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Voyage instance.</returns>
        internal static Voyage VoyageFromReader(SqliteDataReader reader)
        {
            Voyage voyage = new Voyage();
            voyage.Id = reader["id"].ToString()!;
            voyage.TenantId = NullableString(reader["tenant_id"]);
            voyage.UserId = NullableString(reader["user_id"]);
            voyage.Title = reader["title"].ToString()!;
            voyage.Description = NullableString(reader["description"]);
            voyage.Status = Enum.Parse<VoyageStatusEnum>(reader["status"].ToString()!);
            voyage.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            voyage.CompletedUtc = FromIso8601Nullable(reader["completed_utc"]);
            voyage.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            voyage.AutoMergePullRequests = NullableBool(reader, "auto_merge_pull_requests");
            string? voyageLandingModeStr = NullableString(reader["landing_mode"]);
            if (!String.IsNullOrEmpty(voyageLandingModeStr) && Enum.TryParse<LandingModeEnum>(voyageLandingModeStr, out LandingModeEnum vlm))
                voyage.LandingMode = vlm;
            try { voyage.SourceConversationId = NullableString(reader["source_conversation_id"]); } catch { }
            try { voyage.SourceMessageId = NullableString(reader["source_message_id"]); } catch { }
            voyage.ApprovalOptions = RunApprovalOptions.FromJson(NullableString(reader["approval_options_json"]));
            try { voyage.IsEvaluation = reader["is_evaluation"] != DBNull.Value && Convert.ToInt64(reader["is_evaluation"]) == 1; } catch { }
            try { voyage.JudgeStrength = Armada.Core.Services.JudgeStrengthRule.Parse(reader["judge_strength"]); } catch { }
            try { voyage.MaxArchitectSlices = reader["max_architect_slices"] == DBNull.Value ? null : Convert.ToInt32(reader["max_architect_slices"], System.Globalization.CultureInfo.InvariantCulture); } catch { }
            try { voyage.MaxParallelSlices = reader["max_parallel_slices"] == DBNull.Value ? null : Convert.ToInt32(reader["max_parallel_slices"], System.Globalization.CultureInfo.InvariantCulture); } catch { }
            voyage.PipelineId = Armada.Core.Database.CaptainTargetColumns.Text(reader, "pipeline_id");
            Armada.Core.Database.LineageColumns.ReadVoyage(reader, voyage);
            Armada.Core.Database.DispatchTermsColumns.ReadVoyage(reader, voyage);
            try { voyage.LastBlackBoxEntryId = NullableString(reader["last_blackbox_entry_id"]); } catch { }
            return voyage;
        }

        /// <summary>
        /// Convert a SqliteDataReader row to a Dock model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>Dock instance.</returns>
        internal static Dock DockFromReader(SqliteDataReader reader)
        {
            Dock dock = new Dock();
            dock.Id = reader["id"].ToString()!;
            dock.TenantId = NullableString(reader["tenant_id"]);
            dock.UserId = NullableString(reader["user_id"]);
            dock.VesselId = reader["vessel_id"].ToString()!;
            dock.CaptainId = NullableString(reader["captain_id"]);
            dock.WorktreePath = NullableString(reader["worktree_path"]);
            dock.HarborId = NullableString(reader["harbor_id"]);
            dock.BranchName = NullableString(reader["branch_name"]);
            dock.Active = Convert.ToInt64(reader["active"]) == 1;
            dock.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            dock.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            try
            {
                string? dockStateStr = NullableString(reader["state"]);
                if (!String.IsNullOrEmpty(dockStateStr) && Enum.TryParse<DockStateEnum>(dockStateStr, out DockStateEnum dockState))
                    dock.State = dockState;
            }
            catch { }
            try { dock.LeaseExpiresUtc = FromIso8601Nullable(reader["lease_expires_utc"]); } catch { }
            try { dock.OwnerToken = NullableString(reader["owner_token"]); } catch { }
            try { dock.GitAnchorsJson = NullableString(reader["git_anchors_json"]); } catch { }
            try { dock.RepositoryPath = NullableString(reader["repository_path"]); } catch { }
            try { dock.CheckoutPath = NullableString(reader["checkout_path"]); } catch { }
            dock.ReclaimRequestedUtc = FromIso8601Nullable(reader["reclaim_requested_utc"]);
            dock.ReclaimReason = NullableString(reader["reclaim_reason"]);
            dock.ReclaimAttempts = reader["reclaim_attempts"] is DBNull ? 0 : Convert.ToInt32(reader["reclaim_attempts"]);
            dock.ReclaimLastError = NullableString(reader["reclaim_last_error"]);
            return dock;
        }

        /// <summary>
        /// Convert a SqliteDataReader row to an ArmadaEvent model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>ArmadaEvent instance.</returns>
        internal static ArmadaEvent EventFromReader(SqliteDataReader reader)
        {
            ArmadaEvent evt = new ArmadaEvent();
            evt.Id = reader["id"].ToString()!;
            evt.TenantId = NullableString(reader["tenant_id"]);
            evt.UserId = NullableString(reader["user_id"]);
            evt.EventType = reader["event_type"].ToString()!;
            evt.EntityType = NullableString(reader["entity_type"]);
            evt.EntityId = NullableString(reader["entity_id"]);
            evt.CaptainId = NullableString(reader["captain_id"]);
            evt.MissionId = NullableString(reader["mission_id"]);
            evt.VesselId = NullableString(reader["vessel_id"]);
            evt.VoyageId = NullableString(reader["voyage_id"]);
            evt.Message = reader["message"].ToString()!;
            evt.Payload = NullableString(reader["payload"]);
            evt.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            AttributionColumns.Read(reader, AttributionColumns.All, evt);
            return evt;
        }

        /// <summary>
        /// Convert a SqliteDataReader row to a MergeEntry model.
        /// </summary>
        /// <param name="reader">Data reader positioned on a row.</param>
        /// <returns>MergeEntry instance.</returns>
        internal static MergeEntry MergeEntryFromReader(SqliteDataReader reader)
        {
            MergeEntry entry = new MergeEntry();
            entry.Id = reader["id"].ToString()!;
            entry.TenantId = NullableString(reader["tenant_id"]);
            entry.UserId = NullableString(reader["user_id"]);
            entry.MissionId = NullableString(reader["mission_id"]);
            entry.VesselId = NullableString(reader["vessel_id"]);
            entry.BranchName = reader["branch_name"].ToString()!;
            entry.TargetBranch = reader["target_branch"].ToString()!;
            entry.Status = Enum.Parse<MergeStatusEnum>(reader["status"].ToString()!);
            entry.Priority = Convert.ToInt32(reader["priority"]);
            entry.BatchId = NullableString(reader["batch_id"]);
            entry.TestCommand = NullableString(reader["test_command"]);
            entry.TestOutput = NullableString(reader["test_output"]);
            entry.TestExitCode = NullableInt(reader["test_exit_code"]);
            entry.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            entry.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            entry.TestStartedUtc = FromIso8601Nullable(reader["test_started_utc"]);
            entry.CompletedUtc = FromIso8601Nullable(reader["completed_utc"]);
            try { entry.RetryCount = Convert.ToInt32(reader["retry_count"]); } catch { }
            try { entry.LeaseExpiresUtc = FromIso8601Nullable(reader["lease_expires_utc"]); } catch { }
            return entry;
        }

        internal static TenantMetadata TenantFromReader(SqliteDataReader reader)
        {
            TenantMetadata tenant = new TenantMetadata();
            tenant.Id = reader["id"].ToString()!;
            tenant.Name = reader["name"].ToString()!;
            tenant.Active = Convert.ToInt64(reader["active"]) == 1;
            tenant.IsProtected = Convert.ToInt64(reader["is_protected"]) == 1;
            tenant.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            tenant.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            TenantHostingStore.ReadState(reader, tenant);
            return tenant;
        }

        internal static UserMaster UserFromReader(SqliteDataReader reader)
        {
            UserMaster user = new UserMaster();
            user.Id = reader["id"].ToString()!;
            user.TenantId = reader["tenant_id"].ToString()!;
            user.Email = reader["email"].ToString()!;
            user.PasswordSha256 = reader["password_sha256"].ToString()!;
            user.FirstName = NullableString(reader["first_name"]);
            user.LastName = NullableString(reader["last_name"]);
            user.Locale = NullableString(reader["locale"]);
            user.IsAdmin = Convert.ToInt64(reader["is_admin"]) == 1;
            user.IsTenantAdmin = Convert.ToInt64(reader["is_tenant_admin"]) == 1;
            user.IsProtected = Convert.ToInt64(reader["is_protected"]) == 1;
            user.Active = Convert.ToInt64(reader["active"]) == 1;
            user.CreatedUtc = FromIso8601(reader["created_utc"].ToString()!);
            user.LastUpdateUtc = FromIso8601(reader["last_update_utc"].ToString()!);
            return user;
        }

        #endregion

        #region Private-Methods

        private List<SchemaMigration> Migrations()
        {
            return SchemaPlan.Extend(DatabaseTypeEnum.Sqlite, TableQueries.GetMigrations());
        }

        private async Task ExecuteMigrationAsync(SqliteConnection conn, SqliteTransaction tx, SchemaMigration migration, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(migration.AlreadyAppliedCheckSql))
            {
                using (SqliteCommand check = conn.CreateCommand())
                {
                    check.Transaction = tx;
                    check.CommandText = migration.AlreadyAppliedCheckSql;
                    object? found = await check.ExecuteScalarAsync(token).ConfigureAwait(false);
                    if (found != null && found != DBNull.Value && Convert.ToInt64(found) != 0)
                    {
                        _Logging.Debug(_Header + "migration v" + migration.Version + ": schema already contains this change, skipping statements");
                        return;
                    }
                }
            }

            SchemaStepContext context = new SchemaStepContext(conn, tx, DatabaseTypeEnum.Sqlite) { Secrets = Secrets };
            for (int i = 0; i < migration.Statements.Count; i++)
            {
                string sql = migration.Statements[i];
                if (await SchemaStepRunner.TryRunAsync(context, migration, i, token).ConfigureAwait(false)) continue;

                // Columns that a migration adds may already exist: later CREATE TABLE definitions include them, and a
                // migration can be re-run against a schema that already contains it. Check the schema instead of
                // matching the provider's error text.
                if (TryParseAddColumn(sql, out string addTable, out string addColumn) &&
                    await ColumnExistsAsync(conn, tx, addTable, addColumn, token).ConfigureAwait(false))
                {
                    _Logging.Debug(_Header + "migration v" + migration.Version + ": column " + addTable + "." + addColumn + " already exists, skipping");
                    continue;
                }

                using (SqliteCommand cmd = conn.CreateCommand())
                {
                    cmd.Transaction = tx;
                    cmd.CommandText = sql;
                    await cmd.ExecuteNonQueryAsync(token).ConfigureAwait(false);
                }
            }
        }

        /// <summary>
        /// Table and column of an ALTER TABLE ... ADD COLUMN statement in this driver's migrations.
        /// </summary>
        internal static bool TryParseAddColumn(string sql, out string table, out string column)
        {
            table = String.Empty;
            column = String.Empty;
            if (String.IsNullOrEmpty(sql)) return false;
            Match match = _AddColumnStatementRegex.Match(sql);
            if (!match.Success) return false;
            table = match.Groups["table"].Value;
            column = match.Groups["column"].Value;
            return true;
        }

        /// <summary>
        /// Whether a table has a column, from pragma_table_info.
        /// </summary>
        internal static async Task<bool> ColumnExistsAsync(SqliteConnection conn, SqliteTransaction? tx, string table, string column, CancellationToken token = default)
        {
            using (SqliteCommand check = conn.CreateCommand())
            {
                check.Transaction = tx;
                check.CommandText = "SELECT COUNT(*) FROM pragma_table_info(@table) WHERE name = @column COLLATE NOCASE;";
                check.Parameters.AddWithValue("@table", table);
                check.Parameters.AddWithValue("@column", column);
                object? found = await check.ExecuteScalarAsync(token).ConfigureAwait(false);
                return found != null && found != DBNull.Value && Convert.ToInt64(found, CultureInfo.InvariantCulture) > 0;
            }
        }

        #endregion
    }
}


