namespace Armada.Core.Database
{
    using Armada.Core.Database.Interfaces;

    /// <summary>
    /// Abstract database driver providing access to all entity methods. Every entity accessor is wrapped in a
    /// <see cref="DuplicateEntityTranslationProxy"/> when it is assigned, so a provider unique-constraint violation
    /// from any call surfaces as a typed <see cref="Armada.Core.Services.DuplicateEntityException"/>.
    /// </summary>
    public abstract class DatabaseDriver : IDisposable
    {
        /// <summary>Immutable tenant-scoped captain selection history and usage reservations.</summary>
        public ICaptainSelectionMethods CaptainSelections
        {
            get => _CaptainSelections;
            protected set => _CaptainSelections = DuplicateEntityTranslationProxy.Wrap(value);
        }
        private ICaptainSelectionMethods _CaptainSelections = null!;

        /// <summary>Mission scheduling wait interval persistence.</summary>
        public IMissionWaitIntervalMethods MissionWaitIntervals
        {
            get => _MissionWaitIntervals;
            protected set => _MissionWaitIntervals = DuplicateEntityTranslationProxy.Wrap(value);
        }
        private IMissionWaitIntervalMethods _MissionWaitIntervals = null!;

        #region Public-Members

        /// <summary>
        /// What the last <see cref="InitializeAsync"/> found in the schema_migrations ledger, or null before
        /// initialization. <see cref="MigrationLedgerReport.HasGaps"/> is true when a declared migration below the
        /// applied maximum has no ledger row; startup warns and continues, and the doctor reports it.
        /// </summary>
        public MigrationLedgerReport? MigrationLedger { get; protected set; } = null;

        /// <summary>Read-only storage and record statistics.</summary>
        public IStorageMethods Storage { get; protected set; } = null!;

        /// <summary>
        /// Encrypts the copies of stored tokens during the upgrade from 1.x. Set it before
        /// <see cref="InitializeAsync(CancellationToken)"/>; an upgrade that finds tokens to keep stops without it.
        /// </summary>
        public Armada.Core.Security.ISecretProtector? Secrets { get; set; } = null;


        /// <summary>
        /// Fleet operations.
        /// </summary>
        public IFleetMethods Fleets
        {
            get => _Fleets;
            protected set => _Fleets = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Vessel operations.
        /// </summary>
        public IVesselMethods Vessels
        {
            get => _Vessels;
            protected set => _Vessels = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Captain operations.
        /// </summary>
        public ICaptainMethods Captains
        {
            get => _Captains;
            protected set => _Captains = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Mission operations.
        /// </summary>
        public IMissionMethods Missions
        {
            get => _Missions;
            protected set => _Missions = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Voyage operations.
        /// </summary>
        public IVoyageMethods Voyages
        {
            get => _Voyages;
            protected set => _Voyages = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Background job operations.
        /// </summary>
        public IJobMethods Jobs
        {
            get => _Jobs;
            protected set => _Jobs = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Objective/backlog operations.
        /// </summary>
        public IObjectiveMethods Objectives
        {
            get => _Objectives;
            protected set => _Objectives = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Dock operations.
        /// </summary>
        public IDockMethods Docks
        {
            get => _Docks;
            protected set => _Docks = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Event operations.
        /// </summary>
        public IEventMethods Events
        {
            get => _Events;
            protected set => _Events = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Request-history operations.
        /// </summary>
        public IRequestHistoryMethods RequestHistory
        {
            get => _RequestHistory;
            protected set => _RequestHistory = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Merge entry operations.
        /// </summary>
        public IMergeEntryMethods MergeEntries
        {
            get => _MergeEntries;
            protected set => _MergeEntries = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Token-usage operations.
        /// </summary>
        public ITokenUsageMethods TokenUsage
        {
            get => _TokenUsage;
            protected set => _TokenUsage = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Tenant operations.
        /// </summary>
        public ITenantMethods Tenants
        {
            get => _Tenants;
            protected set => _Tenants = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// User operations.
        /// </summary>
        public IUserMethods Users
        {
            get => _Users;
            protected set => _Users = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// One-time code operations.
        /// </summary>
        public IOneTimeCodeMethods OneTimeCodes { get; protected set; } = null!;

        /// <summary>
        /// Reveal record operations.
        /// </summary>
        public IRevealMethods Reveals { get; protected set; } = null!;

        /// <summary>
        /// Operations on the notices of accounts changed from outside their tenant.
        /// </summary>
        public IAccountNoticeMethods AccountNotices { get; protected set; } = null!;

        /// <summary>
        /// Operations on the inbox items people put off.
        /// </summary>
        public IInboxSnoozeMethods InboxSnoozes { get; protected set; } = null!;

        /// <summary>
        /// Credential operations.
        /// </summary>
        public ICredentialMethods Credentials
        {
            get => _Credentials;
            protected set => _Credentials = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Prompt template operations.
        /// </summary>
        public IPromptTemplateMethods PromptTemplates
        {
            get => _PromptTemplates;
            protected set => _PromptTemplates = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Employee operations.
        /// </summary>
        public IEmployeeMethods Employees
        {
            get => _Employees;
            protected set => _Employees = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Authority items of employees.
        /// </summary>
        public IAuthorityItemMethods AuthorityItems
        {
            get => _AuthorityItems;
            protected set => _AuthorityItems = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Trials and shadow runs of revisions.
        /// </summary>
        public IRetuneTrialMethods RetuneTrials
        {
            get => _RetuneTrials;
            protected set => _RetuneTrials = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Retune locks and approved evaluation sets.
        /// </summary>
        public IEmployeeLockMethods EmployeeLocks
        {
            get => _EmployeeLocks;
            protected set => _EmployeeLocks = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Kinds of approval lent to credentials.
        /// </summary>
        public ICredentialApprovalMethods CredentialApprovals
        {
            get => _CredentialApprovals;
            protected set => _CredentialApprovals = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Standing approvals of commands on hosts.
        /// </summary>
        public IStandingApprovalMethods StandingApprovals
        {
            get => _StandingApprovals;
            protected set => _StandingApprovals = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Members of the executives' offices.
        /// </summary>
        public IOfficeMemberMethods OfficeMembers
        {
            get => _OfficeMembers;
            protected set => _OfficeMembers = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Employee revision reads.
        /// </summary>
        public IEmployeeRevisionMethods EmployeeRevisions
        {
            get => _EmployeeRevisions;
            protected set => _EmployeeRevisions = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Upgrade reports: what each upgrade of the database moved, dropped and could not keep.
        /// </summary>
        public IUpgradeReportMethods UpgradeReports { get; protected set; } = null!;

        /// <summary>
        /// Run tokens: the credential of one turn or mission.
        /// </summary>
        public IRunTokenMethods RunTokens { get; protected set; } = null!;

        /// <summary>
        /// Turns: reasoning runs of employees that are not missions.
        /// </summary>
        public ITurnMethods Turns { get; protected set; } = null!;

        /// <summary>
        /// The inboxes of employees, and the people who spoke to a turn.
        /// </summary>
        public IEmployeeInboxMethods EmployeeInbox { get; protected set; } = null!;

        /// <summary>
        /// Agent tasks, their history and the threads of management turns.
        /// </summary>
        public IAgentTaskMethods AgentTasks { get; protected set; } = null!;

        /// <summary>
        /// Fan-outs of agent tasks.
        /// </summary>
        public IAgentTaskFanOutMethods AgentTaskFanOuts { get; protected set; } = null!;

        /// <summary>
        /// Vessel scaffolds: new repositories the Admiral creates and registers.
        /// </summary>
        public IVesselScaffoldMethods VesselScaffolds { get; protected set; } = null!;

        /// <summary>
        /// The harness sessions conversations run in (AG-5.13).
        /// </summary>
        public IRunSessionMethods RunSessions { get; protected set; } = null!;

        /// <summary>
        /// Standing orders and their revisions.
        /// </summary>
        public IStandingOrderMethods StandingOrders { get; protected set; } = null!;

        /// <summary>
        /// Wakes: one row per standing order and due instant.
        /// </summary>
        public IWakeMethods Wakes { get; protected set; } = null!;

        /// <summary>
        /// Consults between employees.
        /// </summary>
        public IConsultMethods Consults { get; protected set; } = null!;

        /// <summary>
        /// Message threads, their messages and recipients.
        /// </summary>
        public IAgentMessageMethods AgentMessages { get; protected set; } = null!;

        /// <summary>
        /// Escalations and their history.
        /// </summary>
        public IEscalationMethods Escalations { get; protected set; } = null!;

        /// <summary>
        /// Disputes over findings.
        /// </summary>
        public IDisputeMethods Disputes { get; protected set; } = null!;

        /// <summary>
        /// The waits of missions whose run has ended.
        /// </summary>
        public IMissionWaitMethods MissionWaits { get; protected set; } = null!;

        /// <summary>
        /// Findings and their history.
        /// </summary>
        public IFindingMethods Findings { get; protected set; } = null!;

        /// <summary>
        /// The agent audit.
        /// </summary>
        public IAgentActMethods AgentActs { get; protected set; } = null!;

        /// <summary>
        /// Daily rollups, lineage summaries and the reads behind Insights.
        /// </summary>
        internal IInsightsMethods Insights { get; set; } = null!;

        /// <summary>
        /// The attention ledger: one row per act of a person.
        /// </summary>
        public IAttentionEventMethods AttentionEvents { get; protected set; } = null!;

        /// <summary>
        /// Idempotency keys of creating calls.
        /// </summary>
        public IIdempotencyMethods IdempotencyKeys { get; protected set; } = null!;

        /// <summary>
        /// Pipeline operations.
        /// </summary>
        public IPipelineMethods Pipelines
        {
            get => _Pipelines;
            protected set => _Pipelines = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Playbook operations.
        /// </summary>
        public IPlaybookMethods Playbooks
        {
            get => _Playbooks;
            protected set => _Playbooks = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Workflow-profile operations.
        /// </summary>
        public IWorkflowProfileMethods WorkflowProfiles
        {
            get => _WorkflowProfiles;
            protected set => _WorkflowProfiles = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Project-profile operations.
        /// </summary>
        public IProjectProfileMethods ProjectProfiles
        {
            get => _ProjectProfiles;
            protected set => _ProjectProfiles = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Skill operations.
        /// </summary>
        public ISkillMethods Skills
        {
            get => _Skills;
            protected set => _Skills = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Deployment environment operations.
        /// </summary>
        public IDeploymentEnvironmentMethods Environments
        {
            get => _Environments;
            protected set => _Environments = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Structured check-run operations.
        /// </summary>
        public ICheckRunMethods CheckRuns
        {
            get => _CheckRuns;
            protected set => _CheckRuns = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Release operations.
        /// </summary>
        public IReleaseMethods Releases
        {
            get => _Releases;
            protected set => _Releases = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Deployment operations.
        /// </summary>
        public IDeploymentMethods Deployments
        {
            get => _Deployments;
            protected set => _Deployments = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Recovery state that survives a restart (endpoint breakers, launch backoff, outage starts, escalation cooldowns).
        /// </summary>
        public IRecoveryStateMethods RecoveryState
        {
            get => _RecoveryState;
            protected set => _RecoveryState = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Lineages, the people they run for and their counters.
        /// </summary>
        public ILineageMethods Lineages
        {
            get => _Lineages;
            protected set => _Lineages = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Terms that work was dispatched under.
        /// </summary>
        public IDispatchTermsMethods DispatchTerms
        {
            get => _DispatchTerms;
            protected set => _DispatchTerms = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Freezes.
        /// </summary>
        public IFreezeMethods Freezes
        {
            get => _Freezes;
            protected set => _Freezes = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Skills attached to employees.
        /// </summary>
        public IEmployeeSkillMethods EmployeeSkills
        {
            get => _EmployeeSkills;
            protected set => _EmployeeSkills = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// What is written over the generated Agent Cards.
        /// </summary>
        public IAgentCardOverrideMethods AgentCardOverrides
        {
            get => _AgentCardOverrides;
            protected set => _AgentCardOverrides = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// The A2A binding: tasks reached over A2A, message claims, push configurations and deliveries, card signing keys.
        /// </summary>
        public IA2AMethods A2A { get; protected set; } = null!;

        /// <summary>
        /// Team connections.
        /// </summary>
        public ITeamConnectionMethods TeamConnections
        {
            get => _TeamConnections;
            protected set => _TeamConnections = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Employee envelopes (AG-6.1).
        /// </summary>
        public IEmployeeEnvelopeMethods EmployeeEnvelopes
        {
            get => _EmployeeEnvelopes;
            protected set => _EmployeeEnvelopes = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Plan slices (AG-6.2, AG-6.3).
        /// </summary>
        public IPlanSliceMethods PlanSlices
        {
            get => _PlanSlices;
            protected set => _PlanSlices = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Alerts an organization raises to its owners (AG-9.11).
        /// </summary>
        public IOrgAlertMethods OrgAlerts
        {
            get => _OrgAlerts;
            protected set => _OrgAlerts = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Says which records changed, for the clients that show them.
        /// </summary>
        public RecordChangeFeed Changes { get; } = new RecordChangeFeed();

        /// <summary>
        /// Budgets that people set (AG-7.16).
        /// </summary>
        public IBudgetMethods Budgets
        {
            get => _Budgets;
            protected set => _Budgets = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// What the closed lineages took (AG-7.13).
        /// </summary>
        public ILineageRetrospectiveMethods LineageRetrospectives
        {
            get => _LineageRetrospectives;
            protected set => _LineageRetrospectives = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// What reviews of seeded changes found (AG-7.15).
        /// </summary>
        public IReviewDetectionMethods ReviewDetections
        {
            get => _ReviewDetections;
            protected set => _ReviewDetections = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Registries and the packages vessels publish to them (AG-8.9).
        /// </summary>
        public IRegistryMethods Registries
        {
            get => _Registries;
            protected set => _Registries = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Publish intents (AG-8.13).
        /// </summary>
        public IPublishIntentMethods PublishIntents
        {
            get => _PublishIntents;
            protected set => _PublishIntents = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Release approvals (AG-8.11).
        /// </summary>
        public IReleaseApprovalMethods ReleaseApprovals
        {
            get => _ReleaseApprovals;
            protected set => _ReleaseApprovals = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Release pipelines (AG-8.10).
        /// </summary>
        public IReleaseRunMethods ReleaseRuns
        {
            get => _ReleaseRuns;
            protected set => _ReleaseRuns = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// How vessels are released (AG-8.11).
        /// </summary>
        public IVesselReleaseSettingsMethods VesselReleaseSettings
        {
            get => _VesselReleaseSettings;
            protected set => _VesselReleaseSettings = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Secrets in the vault (AG-4.1).
        /// </summary>
        public ISecretMethods VaultSecrets
        {
            get => _VaultSecrets;
            protected set => _VaultSecrets = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Triggers (AG-5.7).
        /// </summary>
        public ITriggerMethods Triggers
        {
            get => _Triggers;
            protected set => _Triggers = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// The fires of triggers (AG-5.7). A repeated delivery id is refused as a duplicate.
        /// </summary>
        public ITriggerFireMethods TriggerFires
        {
            get => _TriggerFires;
            protected set => _TriggerFires = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// The secrets personal tokens may reveal (AG-4.2).
        /// </summary>
        public ISecretRevealScopeMethods SecretRevealScopes { get; protected set; } = null!;

        /// <summary>
        /// Scratch workspaces (AG-6.8).
        /// </summary>
        public IScratchWorkspaceMethods ScratchWorkspaces { get; protected set; } = null!;

        /// <summary>
        /// Artifacts (AG-6.9).
        /// </summary>
        public IArtifactMethods Artifacts { get; protected set; } = null!;

        /// <summary>
        /// The private networks a tenant's outbound requests may reach (AG-4.3).
        /// </summary>
        public IOutboundAllowedNetworkMethods OutboundAllowedNetworks { get; protected set; } = null!;

        /// <summary>
        /// Secret grants (AG-8.4).
        /// </summary>
        public ISecretGrantMethods SecretGrants { get; protected set; } = null!;

        /// <summary>
        /// The deliveries of secrets to runs (AG-8.5).
        /// </summary>
        public ISecretUseMethods SecretUses { get; protected set; } = null!;

        /// <summary>
        /// Registered tool servers (AG-6.10).
        /// </summary>
        public IToolServerMethods ToolServers { get; protected set; } = null!;

        /// <summary>
        /// The packages vessels publish and use (AG-8.16).
        /// </summary>
        public IFleetDependencyMethods FleetDependencies { get; protected set; } = null!;

        /// <summary>
        /// Propagations and their targets (AG-8.16).
        /// </summary>
        public IPropagationMethods Propagations { get; protected set; } = null!;

        /// <summary>
        /// Outward posts (AG-8.18).
        /// </summary>
        public IOutwardPostMethods OutwardPosts { get; protected set; } = null!;

        /// <summary>
        /// Releases that a workflow publishes (AG-8.20).
        /// </summary>
        public IReleaseWorkflowMethods ReleaseWorkflows { get; protected set; } = null!;

        /// <summary>
        /// The tools of each host (AG-8.17).
        /// </summary>
        public IHostToolchainMethods HostToolchains { get; protected set; } = null!;

        /// <summary>
        /// The tool servers employees hold (AG-6.10).
        /// </summary>
        public IEmployeeToolGrantMethods EmployeeToolGrants { get; protected set; } = null!;

        /// <summary>
        /// Employee templates: the job descriptions an employee is hired from.
        /// </summary>
        public IEmployeeTemplateMethods EmployeeTemplates
        {
            get => _EmployeeTemplates;
            protected set => _EmployeeTemplates = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Peers, the outside callers of A2A (AG-4.12).
        /// </summary>
        public IA2APeerMethods A2APeers
        {
            get => _A2APeers;
            protected set => _A2APeers = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Chat connections: Slack workspaces and Teams apps (AG-16.2).
        /// </summary>
        public IChatConnectionMethods ChatConnections
        {
            get => _ChatConnections;
            protected set => _ChatConnections = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// What each channel of a chat is tied to (AG-16.3).
        /// </summary>
        public IChatLinkMethods ChatLinks
        {
            get => _ChatLinks;
            protected set => _ChatLinks = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Linked chat accounts (AG-16.4).
        /// </summary>
        public IChatPersonMethods ChatPeople
        {
            get => _ChatPeople;
            protected set => _ChatPeople = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Threads of a chat (AG-16.5).
        /// </summary>
        public IChatThreadMethods ChatThreads
        {
            get => _ChatThreads;
            protected set => _ChatThreads = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// What arrived from a chat (AG-16.13).
        /// </summary>
        public IChatEventMethods ChatEvents
        {
            get => _ChatEvents;
            protected set => _ChatEvents = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// What Armada posts to a chat (AG-16.13).
        /// </summary>
        public IChatPostMethods ChatPosts
        {
            get => _ChatPosts;
            protected set => _ChatPosts = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// The agents of remote employees (AG-4.13).
        /// </summary>
        public IRemoteAgentMethods RemoteAgents
        {
            get => _RemoteAgents;
            protected set => _RemoteAgents = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// The names of employees offered as MCP tools (AG-4.15).
        /// </summary>
        public IEmployeeToolMethods EmployeeTools
        {
            get => _EmployeeTools;
            protected set => _EmployeeTools = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Reports and briefs (AG-5.10).
        /// </summary>
        public IReportMethods Reports { get; protected set; } = null!;

        /// <summary>
        /// The stored desks of executives and managers (AG-5.4).
        /// </summary>
        public IDeskMethods Desks { get; protected set; } = null!;

        /// <summary>
        /// Notification endpoints (AG-5.11).
        /// </summary>
        public INotificationEndpointMethods NotificationEndpoints
        {
            get => _NotificationEndpoints;
            protected set => _NotificationEndpoints = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Deliveries to notification endpoints (AG-5.11).
        /// </summary>
        public INotificationDeliveryMethods NotificationDeliveries { get; protected set; } = null!;

        /// <summary>
        /// Delivery preferences and quiet hours of people (AG-5.12).
        /// </summary>
        public IDeliveryPreferenceMethods DeliveryPreferences { get; protected set; } = null!;

        /// <summary>
        /// Trips of the guards.
        /// </summary>
        public IGuardEventMethods GuardEvents
        {
            get => _GuardEvents;
            protected set => _GuardEvents = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Guard limits that people set, and the exchange counters.
        /// </summary>
        public IGuardLimitMethods GuardLimits
        {
            get => _GuardLimits;
            protected set => _GuardLimits = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Records of manifest applies.
        /// </summary>
        public IManifestApplyMethods ManifestApplies
        {
            get => _ManifestApplies;
            protected set => _ManifestApplies = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Reads about employees for the organization advice and stage resolution.
        /// </summary>
        public IOrganizationReadMethods Organization
        {
            get => _Organization;
            protected set => _Organization = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Track records of employees per duty, captain, model and revision.
        /// </summary>
        public IEmployeeTrackRecordMethods EmployeeTrackRecords
        {
            get => _EmployeeTrackRecords;
            protected set => _EmployeeTrackRecords = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Plans, verdicts and results submitted through the submit tools, keyed by mission attempt.
        /// </summary>
        public IStageSubmissionMethods StageSubmissions
        {
            get => _StageSubmissions;
            protected set => _StageSubmissions = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Durable coordination lease operations (restart-safe, multi-instance-safe mutual exclusion).
        /// </summary>
        public ICoordinationLeaseMethods CoordinationLeases
        {
            get => _CoordinationLeases;
            protected set => _CoordinationLeases = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Managed model endpoint (embedding/inference) operations.
        /// </summary>
        public IModelEndpointMethods ModelEndpoints
        {
            get => _ModelEndpoints;
            protected set => _ModelEndpoints = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Harbor (host runner) operations.
        /// </summary>
        public IHarborMethods Harbors
        {
            get => _Harbors;
            protected set => _Harbors = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Runtime login operations (runtime_logins and captains.login_id).
        /// </summary>
        public IRuntimeLoginMethods RuntimeLogins
        {
            get => _RuntimeLogins;
            protected set => _RuntimeLogins = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Durable agent memory operations.
        /// </summary>
        public IMemoryMethods Memories
        {
            get => _Memories;
            protected set => _Memories = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Vessel import batch operations.
        /// </summary>
        public IVesselImportBatchMethods VesselImportBatches
        {
            get => _VesselImportBatches;
            protected set => _VesselImportBatches = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Vessel import item (candidate) operations.
        /// </summary>
        public IVesselImportItemMethods VesselImportItems
        {
            get => _VesselImportItems;
            protected set => _VesselImportItems = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Vessel import fleet recommendation methods.
        /// </summary>
        public IVesselImportFleetRecommendationMethods VesselImportFleetRecommendations
        {
            get => _VesselImportFleetRecommendations;
            protected set => _VesselImportFleetRecommendations = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// conversation methods.
        /// </summary>
        public IConversationMethods Conversations
        {
            get => _Conversations;
            protected set => _Conversations = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Methods for the folders of conversations, and for the folder and place of a conversation.
        /// </summary>
        public IConversationFolderMethods ConversationFolders
        {
            get => _ConversationFolders;
            protected set => _ConversationFolders = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Methods for the questions employees ask in conversations.
        /// </summary>
        public IConversationQuestionMethods ConversationQuestions
        {
            get => _ConversationQuestions;
            protected set => _ConversationQuestions = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Conversation message methods.
        /// </summary>
        public IConversationMessageMethods ConversationMessages
        {
            get => _ConversationMessages;
            protected set => _ConversationMessages = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// conversation tool-call methods.
        /// </summary>
        public IConversationToolCallMethods ConversationToolCalls
        {
            get => _ConversationToolCalls;
            protected set => _ConversationToolCalls = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// proposal methods.
        /// </summary>
        public IProposalMethods Proposals
        {
            get => _Proposals;
            protected set => _Proposals = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// tracked-work methods.
        /// </summary>
        public ITrackedWorkMethods TrackedWork
        {
            get => _TrackedWork;
            protected set => _TrackedWork = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// CLI permission request methods.
        /// </summary>
        public ICliPermissionRequestMethods CliPermissionRequests
        {
            get => _CliPermissionRequests;
            protected set => _CliPermissionRequests = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// CLI permission rule methods.
        /// </summary>
        public ICliPermissionRuleMethods CliPermissionRules
        {
            get => _CliPermissionRules;
            protected set => _CliPermissionRules = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Stage outcome methods (one row per stage attempt).
        /// </summary>
        public IStageOutcomeMethods StageOutcomes
        {
            get => _StageOutcomes;
            protected set => _StageOutcomes = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Black box entries (blackbox_entries).
        /// </summary>
        public IBlackBoxEntryMethods BlackBoxEntries
        {
            get => _BlackBoxEntries;
            protected set => _BlackBoxEntries = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Black box objects (blackbox_objects).
        /// </summary>
        public IBlackBoxObjectMethods BlackBoxObjects
        {
            get => _BlackBoxObjects;
            protected set => _BlackBoxObjects = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Black box file rows (blackbox_files).
        /// </summary>
        public IBlackBoxFileMethods BlackBoxFiles
        {
            get => _BlackBoxFiles;
            protected set => _BlackBoxFiles = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Black box link rows (blackbox_links).
        /// </summary>
        public IBlackBoxLinkMethods BlackBoxLinks
        {
            get => _BlackBoxLinks;
            protected set => _BlackBoxLinks = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Black box notes (blackbox_notes).
        /// </summary>
        public IBlackBoxNoteMethods BlackBoxNotes
        {
            get => _BlackBoxNotes;
            protected set => _BlackBoxNotes = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Black box storage migration jobs (blackbox_migrations).
        /// </summary>
        public IBlackBoxMigrationMethods BlackBoxMigrations
        {
            get => _BlackBoxMigrations;
            protected set => _BlackBoxMigrations = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Black box success flight recorder rows (blackbox_successes).
        /// </summary>
        public IBlackBoxSuccessMethods BlackBoxSuccesses
        {
            get => _BlackBoxSuccesses;
            protected set => _BlackBoxSuccesses = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Black box recovery outcome rows (blackbox_recovery_outcomes).
        /// </summary>
        public IBlackBoxRecoveryOutcomeMethods BlackBoxRecoveryOutcomes
        {
            get => _BlackBoxRecoveryOutcomes;
            protected set => _BlackBoxRecoveryOutcomes = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Handoff artifact methods (one row per stage attempt that handed work on).
        /// </summary>
        public IHandoffArtifactMethods HandoffArtifacts
        {
            get => _HandoffArtifacts;
            protected set => _HandoffArtifacts = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Failure-cause rule methods.
        /// </summary>
        public IFailureCauseRuleMethods FailureCauseRules
        {
            get => _FailureCauseRules;
            protected set => _FailureCauseRules = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Model alert methods (one row per scorecard alert condition, with its applied-action audit record).
        /// </summary>
        public IModelAlertMethods ModelAlerts
        {
            get => _ModelAlerts;
            protected set => _ModelAlerts = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Model profile methods (the model as served, its immutable revisions, and the captain reference).
        /// </summary>
        public IModelProfileMethods ModelProfiles
        {
            get => _ModelProfiles;
            protected set => _ModelProfiles = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Model probe run methods (one row per probe-only Evaluate).
        /// </summary>
        public IModelProbeRunMethods ModelProbeRuns
        {
            get => _ModelProbeRuns;
            protected set => _ModelProbeRuns = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Model probe result methods (one row per probe of a run).
        /// </summary>
        public IModelProbeResultMethods ModelProbeResults
        {
            get => _ModelProbeResults;
            protected set => _ModelProbeResults = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Battery run methods (one row per run of the fixture battery).
        /// </summary>
        public IBatteryRunMethods BatteryRuns
        {
            get => _BatteryRuns;
            protected set => _BatteryRuns = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Battery task result methods (one row per graded task attempt).
        /// </summary>
        public IBatteryTaskResultMethods BatteryTaskResults
        {
            get => _BatteryTaskResults;
            protected set => _BatteryTaskResults = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Push notification device methods.
        /// </summary>
        public IPushDeviceMethods PushDevices
        {
            get => _PushDevices;
            protected set => _PushDevices = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Incident methods (current state of each incident; incident.snapshot events keep the history).
        /// </summary>
        public IIncidentMethods Incidents
        {
            get => _Incidents;
            protected set => _Incidents = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Runbook execution methods (current state of each execution; runbook-execution.snapshot events keep the
        /// history).
        /// </summary>
        public IRunbookExecutionMethods RunbookExecutions
        {
            get => _RunbookExecutions;
            protected set => _RunbookExecutions = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Runbook reads (runbooks are playbook rows, paged in the playbooks table).
        /// </summary>
        public IRunbookMethods Runbooks
        {
            get => _Runbooks;
            protected set => _Runbooks = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Harbor job record methods (captain launches delegated to a Harbor).
        /// </summary>
        public IHarborJobMethods HarborJobs
        {
            get => _HarborJobs;
            protected set => _HarborJobs = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Harbor link-health sample methods.
        /// </summary>
        public IHarborLinkSampleMethods HarborLinkSamples
        {
            get => _HarborLinkSamples;
            protected set => _HarborLinkSamples = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Harbor link event methods.
        /// </summary>
        public IHarborLinkEventMethods HarborLinkEvents
        {
            get => _HarborLinkEvents;
            protected set => _HarborLinkEvents = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Fleet action definition operations.
        /// </summary>
        public IFleetActionMethods FleetActions
        {
            get => _FleetActions;
            protected set => _FleetActions = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Fleet action run operations.
        /// </summary>
        public IFleetActionRunMethods FleetActionRuns
        {
            get => _FleetActionRuns;
            protected set => _FleetActionRuns = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Fleet action run target operations.
        /// </summary>
        public IFleetActionRunTargetMethods FleetActionRunTargets
        {
            get => _FleetActionRunTargets;
            protected set => _FleetActionRunTargets = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Vessel health row operations.
        /// </summary>
        public IVesselHealthMethods VesselHealth
        {
            get => _VesselHealth;
            protected set => _VesselHealth = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Vessel health finding operations.
        /// </summary>
        public IVesselHealthFindingMethods VesselHealthFindings
        {
            get => _VesselHealthFindings;
            protected set => _VesselHealthFindings = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Vessel dependency operations.
        /// </summary>
        public IVesselDependencyMethods VesselDependencies
        {
            get => _VesselDependencies;
            protected set => _VesselDependencies = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Vessel health override operations.
        /// </summary>
        public IVesselHealthOverrideMethods VesselHealthOverrides
        {
            get => _VesselHealthOverrides;
            protected set => _VesselHealthOverrides = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Usage snapshot operations (snapshots, member links, per-account latest state).
        /// </summary>
        public IUsageSnapshotMethods UsageSnapshots
        {
            get => _UsageSnapshots;
            protected set => _UsageSnapshots = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Usage account membership operations (effective-dated attribution periods).
        /// </summary>
        public IUsageAccountMembershipMethods UsageMemberships
        {
            get => _UsageMemberships;
            protected set => _UsageMemberships = DuplicateEntityTranslationProxy.Wrap(value);
        }

        /// <summary>
        /// Usage hourly rollup operations.
        /// </summary>
        public IUsageHourlyRollupMethods UsageRollups
        {
            get => _UsageRollups;
            protected set => _UsageRollups = DuplicateEntityTranslationProxy.Wrap(value);
        }

        #endregion

        #region Private-Members

        private IFleetMethods _Fleets = null!;
        private IVesselMethods _Vessels = null!;
        private ICaptainMethods _Captains = null!;
        private IMissionMethods _Missions = null!;
        private IVoyageMethods _Voyages = null!;
        private IJobMethods _Jobs = null!;
        private IObjectiveMethods _Objectives = null!;
        private IDockMethods _Docks = null!;
        private IEventMethods _Events = null!;
        private IRequestHistoryMethods _RequestHistory = null!;
        private IMergeEntryMethods _MergeEntries = null!;
        private ITokenUsageMethods _TokenUsage = null!;
        private ITenantMethods _Tenants = null!;
        private IUserMethods _Users = null!;
        private ICredentialMethods _Credentials = null!;
        private IPromptTemplateMethods _PromptTemplates = null!;
        private IEmployeeMethods _Employees = null!;
        private IEmployeeRevisionMethods _EmployeeRevisions = null!;
        private IAuthorityItemMethods _AuthorityItems = null!;
        private IRetuneTrialMethods _RetuneTrials = null!;
        private IEmployeeLockMethods _EmployeeLocks = null!;
        private ICredentialApprovalMethods _CredentialApprovals = null!;
        private IStandingApprovalMethods _StandingApprovals = null!;
        private IOfficeMemberMethods _OfficeMembers = null!;
        private IPipelineMethods _Pipelines = null!;
        private IPlaybookMethods _Playbooks = null!;
        private IWorkflowProfileMethods _WorkflowProfiles = null!;
        private IProjectProfileMethods _ProjectProfiles = null!;
        private ISkillMethods _Skills = null!;
        private IDeploymentEnvironmentMethods _Environments = null!;
        private ICheckRunMethods _CheckRuns = null!;
        private IReleaseMethods _Releases = null!;
        private IDeploymentMethods _Deployments = null!;
        private ICoordinationLeaseMethods _CoordinationLeases = null!;
        private IRecoveryStateMethods _RecoveryState = null!;
        private ILineageMethods _Lineages = null!;
        private IFreezeMethods _Freezes = null!;
        private IEmployeeSkillMethods _EmployeeSkills = null!;
        private IAgentCardOverrideMethods _AgentCardOverrides = null!;
        private ITeamConnectionMethods _TeamConnections = null!;
        private IEmployeeEnvelopeMethods _EmployeeEnvelopes = null!;
        private IPlanSliceMethods _PlanSlices = null!;
        private IBudgetMethods _Budgets = null!;
        private IOrgAlertMethods _OrgAlerts = null!;
        private ILineageRetrospectiveMethods _LineageRetrospectives = null!;
        private IReviewDetectionMethods _ReviewDetections = null!;
        private ISecretMethods _VaultSecrets = null!;
        private IRegistryMethods _Registries = null!;
        private IPublishIntentMethods _PublishIntents = null!;
        private IReleaseApprovalMethods _ReleaseApprovals = null!;
        private IReleaseRunMethods _ReleaseRuns = null!;
        private IVesselReleaseSettingsMethods _VesselReleaseSettings = null!;
        private IEmployeeTemplateMethods _EmployeeTemplates = null!;
        private IA2APeerMethods _A2APeers = null!;
        private IRemoteAgentMethods _RemoteAgents = null!;
        private IChatConnectionMethods _ChatConnections = null!;
        private IChatLinkMethods _ChatLinks = null!;
        private IChatPersonMethods _ChatPeople = null!;
        private IChatThreadMethods _ChatThreads = null!;
        private IChatEventMethods _ChatEvents = null!;
        private IChatPostMethods _ChatPosts = null!;
        private IEmployeeToolMethods _EmployeeTools = null!;
        private INotificationEndpointMethods _NotificationEndpoints = null!;
        private ITriggerMethods _Triggers = null!;
        private ITriggerFireMethods _TriggerFires = null!;
        private IDispatchTermsMethods _DispatchTerms = null!;
        private IGuardEventMethods _GuardEvents = null!;
        private IGuardLimitMethods _GuardLimits = null!;
        private IEmployeeTrackRecordMethods _EmployeeTrackRecords = null!;
        private IManifestApplyMethods _ManifestApplies = null!;
        private IOrganizationReadMethods _Organization = null!;
        private IStageSubmissionMethods _StageSubmissions = null!;
        private IModelEndpointMethods _ModelEndpoints = null!;
        private IHarborMethods _Harbors = null!;
        private IRuntimeLoginMethods _RuntimeLogins = null!;
        private IMemoryMethods _Memories = null!;
        private IVesselImportBatchMethods _VesselImportBatches = null!;
        private IVesselImportItemMethods _VesselImportItems = null!;
        private IVesselImportFleetRecommendationMethods _VesselImportFleetRecommendations = null!;
        private IConversationMethods _Conversations = null!;
        private IConversationFolderMethods _ConversationFolders = null!;
        private IConversationQuestionMethods _ConversationQuestions = null!;
        private IConversationMessageMethods _ConversationMessages = null!;
        private IConversationToolCallMethods _ConversationToolCalls = null!;
        private IProposalMethods _Proposals = null!;
        private ITrackedWorkMethods _TrackedWork = null!;
        private ICliPermissionRequestMethods _CliPermissionRequests = null!;
        private ICliPermissionRuleMethods _CliPermissionRules = null!;
        private IStageOutcomeMethods _StageOutcomes = null!;
        private IHandoffArtifactMethods _HandoffArtifacts = null!;
        private IBlackBoxEntryMethods _BlackBoxEntries = null!;
        private IBlackBoxObjectMethods _BlackBoxObjects = null!;
        private IBlackBoxFileMethods _BlackBoxFiles = null!;
        private IBlackBoxLinkMethods _BlackBoxLinks = null!;
        private IBlackBoxNoteMethods _BlackBoxNotes = null!;
        private IBlackBoxMigrationMethods _BlackBoxMigrations = null!;
        private IBlackBoxSuccessMethods _BlackBoxSuccesses = null!;
        private IBlackBoxRecoveryOutcomeMethods _BlackBoxRecoveryOutcomes = null!;
        private IFailureCauseRuleMethods _FailureCauseRules = null!;
        private IModelProbeRunMethods _ModelProbeRuns = null!;
        private IModelProfileMethods _ModelProfiles = null!;
        private IModelAlertMethods _ModelAlerts = null!;
        private IModelProbeResultMethods _ModelProbeResults = null!;
        private IBatteryRunMethods _BatteryRuns = null!;
        private IBatteryTaskResultMethods _BatteryTaskResults = null!;
        private IPushDeviceMethods _PushDevices = null!;
        private IIncidentMethods _Incidents = null!;
        private IRunbookExecutionMethods _RunbookExecutions = null!;
        private IRunbookMethods _Runbooks = null!;
        private IHarborJobMethods _HarborJobs = null!;
        private IHarborLinkSampleMethods _HarborLinkSamples = null!;
        private IHarborLinkEventMethods _HarborLinkEvents = null!;
        private IFleetActionMethods _FleetActions = null!;
        private IFleetActionRunMethods _FleetActionRuns = null!;
        private IFleetActionRunTargetMethods _FleetActionRunTargets = null!;
        private IVesselHealthMethods _VesselHealth = null!;
        private IVesselHealthFindingMethods _VesselHealthFindings = null!;
        private IVesselDependencyMethods _VesselDependencies = null!;
        private IVesselHealthOverrideMethods _VesselHealthOverrides = null!;
        private IUsageSnapshotMethods _UsageSnapshots = null!;
        private IUsageAccountMembershipMethods _UsageMemberships = null!;
        private IUsageHourlyRollupMethods _UsageRollups = null!;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public DatabaseDriver()
        {
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Initialize the database schema and seed data.
        /// </summary>
        public abstract Task InitializeAsync(CancellationToken token = default);

        /// <summary>
        /// Get the current schema version (the highest applied migration), or 0 when the database has not
        /// been migrated yet.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The current schema version.</returns>
        public abstract Task<int> GetSchemaVersionAsync(CancellationToken token = default);

        /// <summary>
        /// Get the highest schema version this build defines for the provider (the version
        /// <see cref="InitializeAsync"/> migrates to).
        /// </summary>
        /// <returns>The latest known schema version.</returns>
        public abstract int GetLatestSchemaVersion();

        /// <summary>
        /// Get the number of migrations <see cref="InitializeAsync"/> would apply: the count of defined
        /// migrations newer than the database's current schema version. Zero when the schema is current.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of pending migrations.</returns>
        public async Task<int> GetPendingMigrationCountAsync(CancellationToken token = default)
        {
            int current = await GetSchemaVersionAsync(token).ConfigureAwait(false);
            int count = 0;
            foreach (SchemaMigration migration in GetMigrationsForVerification())
            {
                if (migration.Version > current) count++;
            }

            return count;
        }

        /// <summary>
        /// Dispose.
        /// </summary>
        public abstract void Dispose();

        #endregion

        #region Protected-Methods

        /// <summary>
        /// Compare the declared migrations with the ledger before migrations run, keep the result in
        /// <see cref="MigrationLedger"/>, and log a warning that lists every declared version missing below the
        /// applied maximum. A gap never stops startup.
        /// </summary>
        /// <param name="providerName">Provider label included in the warning.</param>
        /// <param name="declaredMigrations">Migrations this build applies.</param>
        /// <param name="appliedVersions">Versions present in schema_migrations.</param>
        /// <param name="logging">Logging module that receives the warning.</param>
        /// <param name="header">Log header of the calling driver.</param>
        /// <returns>The ledger report.</returns>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null or the provider name is empty.</exception>
        protected MigrationLedgerReport RecordMigrationLedger(
            string providerName,
            IReadOnlyList<SchemaMigration> declaredMigrations,
            IReadOnlyList<int> appliedVersions,
            SyslogLogging.LoggingModule logging,
            string header)
        {
            ArgumentNullException.ThrowIfNull(logging);
            MigrationLedgerReport report = MigrationLedgerReport.Build(providerName, declaredMigrations, appliedVersions);
            MigrationLedger = report;
            if (report.HasGaps) logging.Warn((header ?? String.Empty) + report.Message);
            return report;
        }

        /// <summary>
        /// Attach the tables of reports, desks, notification endpoints and delivery preferences (AG-5.4 to AG-5.12), which use the
        /// same SQL on both providers.
        /// </summary>
        /// <param name="sql">The provider's dialect.</param>
        /// <exception cref="ArgumentNullException">Thrown when sql is null.</exception>
        protected void AttachDeskTables(Armada.Core.Database.BlackBox.BlackBoxSqlDialect sql)
        {
            ArgumentNullException.ThrowIfNull(sql);
            Reports = new ReportMethods(sql);
            Desks = new DeskMethods(sql);
            NotificationEndpoints = new NotificationEndpointMethods(sql);
            NotificationDeliveries = new NotificationDeliveryMethods(sql);
            DeliveryPreferences = new DeliveryPreferenceMethods(sql);
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Further migrations and the closing phase's removals (AG-1.4). Only tests replace it.
        /// </summary>
        internal SchemaPlan SchemaPlan { get; set; } = SchemaPlan.Shipped;

        /// <summary>
        /// Declared removals (<see cref="SchemaRemovals"/>) that the closing phase of <see cref="InitializeAsync"/> would
        /// drop from this database. Empty for a database that is new, or newer than this build.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The removals still to make, in order.</returns>
        internal virtual Task<List<SchemaRemoval>> GetPendingRemovalsAsync(CancellationToken token = default)
        {
            return Task.FromResult(new List<SchemaRemoval>());
        }

        /// <summary>
        /// The ordered migrations this driver applies, exposed so tests can verify them.
        /// </summary>
        /// <returns>Ordered migration list.</returns>
        internal abstract IReadOnlyList<SchemaMigration> GetMigrationsForVerification();

        /// <summary>
        /// Apply one migration on a caller's connection and transaction through the provider's own per-statement path
        /// (upgrade tests build an old schema step by step, R17-3.4).
        /// </summary>
        /// <param name="connection">Open connection of this provider.</param>
        /// <param name="transaction">Transaction on that connection.</param>
        /// <param name="migration">Migration to apply.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="NotSupportedException">Thrown by a driver that does not apply migrations itself.</exception>
        internal virtual Task ApplyMigrationAsync(System.Data.Common.DbConnection connection, System.Data.Common.DbTransaction transaction, SchemaMigration migration, CancellationToken token)
        {
            throw new NotSupportedException("This driver does not apply migrations.");
        }

        /// <summary>
        /// Re-execute the statements of every defined migration, in order, through the same per-statement path
        /// <see cref="InitializeAsync"/> uses, without recording anything in schema_migrations. Used to verify
        /// that every migration is idempotent (safe to re-run against a schema that already contains it).
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        internal abstract Task ReplayMigrationsAsync(CancellationToken token = default);

        #endregion
    }
}
