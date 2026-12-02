namespace Armada.Server
{
    using System.IO;
    using System.Runtime.CompilerServices;
    using System.Text.Json;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Core.Storage;
    using Armada.Runtimes;
    using Armada.Server.Hosting;
    using Armada.Server.Mcp;
    using Armada.Server.Mcp.Tools;
    using Armada.Server.Routes;
    using Armada.Server.WebSocket;
    using ArmadaConstants = Armada.Core.Constants;
    using SyslogLogging;
    using Voltaic;
    using Voltaic.Core;
    using Voltaic.Mcp;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// Admiral server orchestrating REST API, MCP server, and agent coordination.
    /// Routes, MCP tools, WebSocket commands, agent lifecycle, and mission landing
    /// are each handled by dedicated classes: this class wires them together.
    /// </summary>
    public class ArmadaServer
    {
        #region Public-Members

        /// <summary>
        /// Callback invoked when the server is stopping, allowing the host to unblock.
        /// </summary>
        public Action? OnStopping { get; set; }

        /// <summary>
        /// The mission and voyage black box (capture, sweeper, garbage collection, and the service every surface calls),
        /// or null before <see cref="StartAsync"/>.
        /// </summary>
        public Armada.Core.BlackBox.BlackBoxRuntime? BlackBox => _BlackBox;

        /// <summary>
        /// Caller-scoped runtime login access shared by REST, MCP and WebSocket. Set its <c>Operations</c> and its login
        /// service's <c>ApiKeyWriter</c> to enable host-side operations; null before the server is constructed.
        /// </summary>
        public RuntimeLoginAccessService? RuntimeLoginAccess => _RuntimeLoginAccess;

        /// <summary>
        /// Replaces what an authorized <c>POST /api/v1/server/restart</c> does: when set, it runs instead of launching a
        /// replacement process and stopping this one, and returns true when the restart started. The route still
        /// requires a global admin before calling it. Null (the default) restarts for real. Tests set it so nothing
        /// restarts.
        /// </summary>
        public Func<Task<bool>>? RestartOverride { get; set; } = null;

        /// <summary>
        /// Factory the server creates captain runtimes from. End-to-end tests replace a runtime type through
        /// <see cref="AgentRuntimeFactory.Override"/> to run a scripted stub captain instead of a real agent CLI.
        /// </summary>
        public AgentRuntimeFactory RuntimeFactory
        {
            get { return _RuntimeFactory; }
        }

        /// <summary>
        /// Runtime login service (1.6.0): CRUD, binding, observations and renewals of runtime logins, with
        /// <c>login.changed</c> delivered over the WebSocket, API keys written on the login's host and deleted logins'
        /// host items removed. Null until the server has started. Route and MCP registrars use it.
        /// </summary>
        public RuntimeLoginService? RuntimeLogins
        {
            get { return _RuntimeLogins; }
        }

        /// <summary>
        /// The Admiral service whose health check the heartbeat loop runs every HeartbeatIntervalSeconds. End-to-end
        /// tests run one health check directly instead of waiting for the next heartbeat.
        /// </summary>
        internal IAdmiralService Admiral
        {
            get { return _Admiral; }
        }

        /// <summary>
        /// The database driver (tests read and seed state through the server's own driver).
        /// </summary>
        internal DatabaseDriver Database
        {
            get { return _Database; }
        }

        /// <summary>
        /// The WebSocket hub (tests inspect connected clients and output queues).
        /// </summary>
        internal ArmadaWebSocketHub WebSocketHub
        {
            get { return _WebSocketHub; }
        }

        /// <summary>
        /// The Harbor connection manager.
        /// </summary>
        internal HarborConnectionManager HarborConnections
        {
            get { return _HarborConnectionManager; }
        }

        /// <summary>
        /// The usage capture service.
        /// </summary>
        internal Armada.Core.Services.UsageCaptureService UsageCapture
        {
            get { return _UsageCapture; }
        }

        /// <summary>
        /// The usage capture scheduler.
        /// </summary>
        internal Armada.Core.Services.UsageCaptureScheduler UsageCaptureScheduler
        {
            get { return _UsageCaptureScheduler; }
        }

        /// <summary>
        /// MCP tool names registered on the HTTP MCP server, in registration order (populated by <see cref="StartAsync"/>).
        /// Used by the authorization coverage test to prove every tool has a declared requirement.
        /// </summary>
        public IReadOnlyList<string> RegisteredMcpTools
        {
            get { lock (_RegisteredMcpToolsLock) { return new List<string>(_RegisteredMcpTools); } }
        }

        /// <summary>
        /// MCP tools registered on the HTTP MCP server with their (marked) descriptions and serialized input schemas, in
        /// registration order (populated by <see cref="StartAsync"/>). Used by the API surface generator and contract test.
        /// </summary>
        public IReadOnlyList<CaptainToolSummary> RegisteredMcpToolDescriptors
        {
            get { lock (_RegisteredMcpToolsLock) { return new List<CaptainToolSummary>(_RegisteredMcpToolDescriptors); } }
        }

        /// <summary>
        /// Source for every host touch point of captain runtime tool discovery (runtime config files, runtime CLIs,
        /// installed-package inventories, MCP server connections). Null (the default) uses
        /// <see cref="Armada.Server.RuntimeTools.HostRuntimeToolDiscoverySource"/>. Set before <see cref="StartAsync"/>;
        /// test hosts set a fake so tests never read or launch the host user's tools.
        /// </summary>
        public Armada.Server.RuntimeTools.IRuntimeToolDiscoverySource? RuntimeToolDiscoverySource { get; set; } = null;

        /// <summary>
        /// Detects the runtimes installed on the Admiral host for <c>GET /api/v1/runtimes/installed</c>, with the same
        /// rules a Harbor uses. Tests replace its resolver; set before <see cref="StartAsync"/>. Never null.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when set to null.</exception>
        public Armada.Core.Harbor.HarborRuntimeDetector AdmiralRuntimeDetector
        {
            get => _AdmiralRuntimeDetector;
            set => _AdmiralRuntimeDetector = value ?? throw new ArgumentNullException(nameof(AdmiralRuntimeDetector));
        }

        /// <summary>
        /// Transport for push notifications to the mobile apps. Null (the default) uses
        /// <see cref="Armada.Core.Services.Push.ExpoPushTransport"/> (the Expo Push Service). Set before
        /// <see cref="StartAsync"/>; test hosts set a double so tests never call the real service.
        /// </summary>
        public Armada.Core.Services.Push.IPushTransport? PushTransport { get; set; } = null;

        /// <summary>
        /// HTTP message handler for Weathertop rate card requests. Null (the default) uses the default handler. Set before
        /// <see cref="StartAsync"/>; test hosts set a stub so tests never reach the internet.
        /// </summary>
        public System.Net.Http.HttpMessageHandler? PricingHttpHandler { get; set; } = null;

        /// <summary>
        /// The Weathertop pricing service, available after <see cref="StartAsync"/>.
        /// </summary>
        public Armada.Core.Services.Pricing.UsagePricingService? UsagePricing => _UsagePricing;

        /// <summary>
        /// Answers every Evaluate probe exchange instead of the captain's runtime when set. Null (the default) runs
        /// probes through the captain's own runtime. May be set before or after <see cref="StartAsync"/>; test hosts set
        /// a fake that returns canned model answers so tests never launch a real model.
        /// </summary>
        public IModelProbeExecutor? ModelProbeExecutorOverride { get; set; } = null;

        /// <summary>
        /// Runs every fixture battery task instead of real dispatch when set. Null (the default) dispatches each task as a
        /// mission to the captain. May be set before or after <see cref="StartAsync"/>; test hosts set a canned dispatcher
        /// so tests never launch a real model.
        /// </summary>
        public IBatteryTaskDispatcher? BatteryTaskDispatcherOverride { get; set; } = null;

        /// <summary>
        /// The push notification service (populated by <see cref="StartAsync"/>).
        /// </summary>
        public Armada.Core.Services.Push.PushNotificationService? PushNotifications
        {
            get { return _PushNotifications; }
        }

        /// <summary>
        /// The CLI permission service (populated by <see cref="StartAsync"/>); exposes the prompts in flight for
        /// diagnostics.
        /// </summary>
        public CliPermissionService? CliPermissions
        {
            get { return _CliPermissions; }
        }

        #endregion

        #region Private-Members

        private string _Header = "[ArmadaServer] ";
        private LoggingModule _Logging;
        private ArmadaSettings _Settings;
        private bool _Quiet;
        private ArmadaTelemetryHost? _TelemetryHost;

        private DatabaseDriver _Database = null!;
        private IGitService _Git = null!;
        private IDockService _Docks = null!;
        private IAdmiralService _Admiral = null!;
        private AgentRuntimeFactory _RuntimeFactory = null!;
        private RuntimeLoginService? _RuntimeLogins = null;
        private Armada.Core.Harbor.HarborRuntimeDetector _AdmiralRuntimeDetector = new Armada.Core.Harbor.HarborRuntimeDetector();
        private IRuntimeLoginOperations? _RuntimeLoginOperations = null;
        private RuntimeLoginVerificationService? _RuntimeLoginVerification = null;

        private Webserver _App = null!;
        private McpHttpServer _McpServer = null!;
        private ArmadaWebSocketHub _WebSocketHub = null!;

        private IMergeQueueService _MergeQueue = null!;
        private MissionTransitions _Transitions = null!;
        private Armada.Core.Services.JobService _JobService = null!;
        private Armada.Core.Services.MissionRecoveryCoordinator _MissionRecovery = null!;
        private LandingService _LandingService = null!;
        private IMessageTemplateService _TemplateService = null!;
        private IPromptTemplateService _PromptTemplateService = null!;
        private PersonaSeedService _PersonaSeedService = null!;
        private LogRotationService _LogRotation = null!;
        private DataExpiryService? _DataExpiry = null;
        private RetentionService _Retention = null!;
        private StorageInventoryService _StorageInventory = null!;
        private Armada.Core.BlackBox.BlackBoxRuntime? _BlackBox = null;
        private RemoteTunnelManager _RemoteTunnel = null!;
        private RemoteDashboardRelayService _RemoteDashboardRelay = null!;
        private PlanningSessionCoordinator _PlanningSessions = null!;
        private ObjectiveRefinementCoordinator _ObjectiveRefinementSessions = null!;
        private IWorkspaceService _Workspace = null!;
        private VesselHostResolver? _VesselHosts = null;
        private RequestHistoryCaptureService _RequestHistoryCapture = null!;
        private WorkflowProfileService _WorkflowProfileService = null!;
        private DefaultWorkflowProfileProvisioner _DefaultWorkflowProfiles = null!;
        private ProjectProfileService _ProjectProfileService = null!;
        private VesselReadinessService _VesselReadinessService = null!;
        private Armada.Core.Services.Health.VesselHealthService _VesselHealthService = null!;
        private DeploymentEnvironmentService _EnvironmentService = null!;
        private StageOutcomeService _StageOutcomeService = null!;
        private StageOutcomeAccessService _StageOutcomeAccess = null!;
        private ModelProbeService _ModelProbeService = null!;
        private ModelProbeAccessService _ModelProbeAccess = null!;
        private ModelProfileAccessService _ModelProfileAccess = null!;
        private ModelAlertService _ModelAlertService = null!;
        private ModelAlertAccessService _ModelAlertAccess = null!;
        private BatteryRunService _BatteryRunService = null!;
        private BatteryAccessService _BatteryAccess = null!;
        private UsageAccessService _UsageAccess = null!;
        private Armada.Core.Services.Pricing.UsagePricingService? _UsagePricing = null;
        private RuntimeLoginAccessService _RuntimeLoginAccess = null!;
        private CheckRunService _CheckRunService = null!;
        private ObjectiveService _ObjectiveService = null!;
        private ReleaseService _ReleaseService = null!;
        private DeploymentService _DeploymentService = null!;
        private IncidentService _IncidentService = null!;
        private RunbookService _RunbookService = null!;
        private GitHubIntegrationService _GitHubIntegrationService = null!;
        private ManualLandingReconciler _ManualLandingReconciler = null!;
        private LandingReconciler _LandingReconciler = null!;
        private LandingPreviewService _LandingPreviewService = null!;
        private HistoricalTimelineService _HistoricalTimelineService = null!;
        private ModelEndpointService _ModelEndpointService = null!;
        private HarborService _HarborService = null!;
        private HarborMetricsRecorder _HarborMetricsRecorder = null!;
        private HarborMetricsService _HarborMetricsService = null!;
        private HarborJobControlService _HarborJobControl = null!;
        private HarborConnectionManager _HarborConnectionManager = null!;
        private Armada.Core.Services.UsageCaptureService _UsageCapture = null!;
        private Armada.Core.Services.UsageCaptureScheduler _UsageCaptureScheduler = null!;
        private CaptainLaunchRouter _LaunchRouter = null!;
        private HarborLinkEndpoint _HarborLinkEndpoint = null!;
        private IVesselService _VesselService = null!;
        private IVesselImportService _VesselImportService = null!;
        private IFleetCategorizationService _FleetCategorizationService = null!;
        private FleetActionRunner _FleetActionRunner = null!;
        private FleetActionService _FleetActionService = null!;

        private ISessionTokenService _SessionTokenService = null!;
        private IAuthenticationService _AuthenticationService = null!;
        private LoginRateLimiter _LoginRateLimiter = null!;
        private IAuthorizationService _AuthorizationService = null!;
        private IMissionService _MissionService = null!;
        private UsageSelectionConfigurationService _UsageSelectionConfiguration = null!;
        private CaptainToolService _CaptainTools = null!;

        private Armada.Core.Services.Ask.AskThreadService _AskThreads = null!;
        private Armada.Server.Ask.AskActionService _AskActions = null!;
        private Armada.Server.Ask.AskTurnCoordinator _AskTurns = null!;
        private CliPermissionService _CliPermissions = null!;
        private Armada.Core.Services.Push.PushNotificationService? _PushNotifications = null;
        private Armada.Core.Services.Push.PushDeviceService _PushDevices = null!;
        private Armada.Server.Ask.AskWorkTracker _AskTracker = null!;
        private CaptainChatService _CaptainChat = null!;

        private AgentLifecycleHandler _AgentLifecycle = null!;
        private MissionLandingHandler _MissionLanding = null!;

        private CancellationTokenSource _TokenSource = new CancellationTokenSource();
        private Task _HealthCheckTask = null!;
        private Task _UsageCaptureTask = Task.CompletedTask;
        private Task? _McpListenTask = null;
        private int _HealthCheckCycles = 0;
        private DateTime _StartUtc = DateTime.UtcNow;
        private readonly ConditionalWeakTable<HttpContextBase, AuthContext> _RequestAuthContexts = new ConditionalWeakTable<HttpContextBase, AuthContext>();
        private readonly List<string> _RegisteredMcpTools = new List<string>();
        private readonly List<CaptainToolSummary> _RegisteredMcpToolDescriptors = new List<CaptainToolSummary>();
        private readonly object _RegisteredMcpToolsLock = new object();
        private readonly Armada.Server.Mcp.McpToolCallAdapter _McpArguments = new Armada.Server.Mcp.McpToolCallAdapter();

        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="quiet">Suppress startup console output.</param>
        public ArmadaServer(LoggingModule logging, ArmadaSettings settings, bool quiet = false)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Quiet = quiet;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start the Admiral server.
        /// </summary>
        public async Task StartAsync()
        {
            // Start the telemetry host first so instruments are observed from the very start.
            _TelemetryHost = new ArmadaTelemetryHost(_Logging);
            _TelemetryHost.Start(_Settings.Telemetry);

            // Initialize database
            _Database = DatabaseDriverFactory.Create(_Settings.Database, _Logging);

            // Before migrating an existing database: copy it (SQLite) or warn with the dump command and, when
            // configured, refuse until a backup is confirmed (server providers). Throws MigrationBackupRequiredException.
            await new MigrationBackupService(_Settings, _Logging).PrepareAsync(_Database).ConfigureAwait(false);
            await _Database.InitializeAsync().ConfigureAwait(false);
            _Logging.Debug(_Header + "database initialized");

            // Ensure a local API key exists so trusted local clients (the armada CLI) can authenticate
            // to the REST API, and a session token encryption key exists so sign-ins survive a restart.
            // Both are generated once and persisted to settings.json (which the CLI also reads) in one save.
            EnsureLocalSecrets();

            // Safe defaults: apply an initial admin password from the environment (headless installs), retire the
            // seeded "default" bearer token once the default password is gone, and refuse to listen on a non-loopback
            // hostname while default credentials are still in use unless explicitly allowed.
            // Upgrade password hashes written by earlier releases (unsalted SHA-256) to salted PBKDF2.
            await new PasswordHashUpgradeService(_Database, _Logging).UpgradeLegacyHashesAsync().ConfigureAwait(false);

            await EnforceDefaultCredentialPolicyAsync().ConfigureAwait(false);

            // Initialize services
            _UsageSelectionConfiguration = new UsageSelectionConfigurationService(_Settings, _Database, _Logging, enforcementAvailable: true);
            await _UsageSelectionConfiguration.RecordRecoveryAsync().ConfigureAwait(false);
            _Git = new GitService(_Logging);
            IDockService dockService = new DockService(_Logging, _Database, _Settings, _Git);
            _Docks = dockService;
            ICaptainService captainService = new CaptainService(_Logging, _Database, _Settings, _Git, dockService);
            // Prompt template service must be created before MissionService so it can resolve templates
            _PromptTemplateService = new PromptTemplateService(_Database, _Logging);

            IDefinitionOfDoneGate definitionOfDoneGate = new DefinitionOfDoneGate(_Logging);
            MissionService missionService = new MissionService(_Logging, _Database, _Settings, dockService, captainService, _PromptTemplateService, _Git, definitionOfDoneGate);
            // One transition path for every mission status change (RS-3.5): it broadcasts mission.status_changed and settles voyages.
            _Transitions = missionService.Transitions;
            _Transitions.StatusChanged = (mission, previous, message) => EmitMissionStatusChangedAsync(mission, previous, message);
            if (captainService is CaptainService transitionCaptains) transitionCaptains.Transitions = _Transitions;
            _MissionService = missionService;

            // Mission and voyage black box: one runtime shared by capture sites, background loops and every surface.
            Armada.Core.BlackBox.DatabaseBlackBoxEventSink blackBoxEvents = new Armada.Core.BlackBox.DatabaseBlackBoxEventSink(_Database, _Logging);
            blackBoxEvents.OnEmitted = (evt, payload) =>
            {
                _WebSocketHub?.BroadcastToTenant(evt.TenantId, evt.EventType, evt.Message, payload);
                return Task.CompletedTask;
            };
            _BlackBox = Armada.Core.BlackBox.BlackBoxRuntime.Create(_Database, _Settings, _Logging, new BuildIdentityBlackBoxVersionProvider(), blackBoxEvents);
            missionService.BlackBox = _BlackBox.Capture;
            IVoyageService voyageService = new VoyageService(_Logging, _Database);
            IEscalationService escalationService = new EscalationService(_Logging, _Database, _Settings);
            // R17-3.1: the host services the Admiral asks (process tracking, landing, notifications, login verification,
            // tunnel status). Their targets are built later in startup, so each adapter resolves its target per call.
            AdmiralHosts admiralHosts = new AdmiralHosts
            {
                Processes = new ServerAgentProcessMonitor(() => _AgentLifecycle, () => _HarborConnectionManager),
                Landing = new ServerLandingHost(() => _MissionLanding, () => _LandingReconciler, () => _LandingService),
                Notifications = new ServerAdmiralNotifications(() => _MissionLanding, () => _PushNotifications, () => _WebSocketHub),
                LoginVerifier = new ServerCaptainLoginVerifier(() => _RuntimeLoginVerification),
                RemoteTunnel = new ServerRemoteTunnelStatusSource(() => _RemoteTunnel)
            };
            AdmiralService admiralService = new AdmiralService(_Logging, _Database, _Settings, captainService, missionService, voyageService, dockService, escalationService, admiralHosts);
            admiralService.Transitions = _Transitions;
            // Dispatch returns once a mission is admitted; dock provisioning and launch continue in the background, so neither
            // create requests nor the health check wait on per-repository git work.
            admiralService.LaunchInBackground = true;
            // One dispatcher (RS-4.5): status changes wake it, and background launches stop with the server.
            missionService.ShutdownToken = _TokenSource.Token;
            _Transitions.DispatchWake = admiralService.RequestDispatch;
            // Concurrency limit overruns reach the owning tenant's sockets; one without a tenant reaches only global admins.
            _Admiral = admiralService;
            _MergeQueue = new MergeQueueService(_Logging, _Database, _Settings, _Git);
            if (_MergeQueue is MergeQueueService transitionQueue) transitionQueue.Transitions = _Transitions;
            _JobService = new Armada.Core.Services.JobService(_Database, _Logging);
            _VesselService = new VesselService(_Database);
            _MissionRecovery = new Armada.Core.Services.MissionRecoveryCoordinator(_Logging, _Database, _Settings);
            _MissionRecovery.Transitions = _Transitions;
            _MissionRecovery.Escalation = escalationService;
            _LandingService = new LandingService(_Logging, _Database, _Settings, _Git);
            _LandingService.Transitions = _Transitions;
            _TemplateService = new MessageTemplateService(_Logging, _PromptTemplateService);
            _RuntimeFactory = new AgentRuntimeFactory(_Logging, ResolveInferenceEndpoint);

            // Runtime logins (1.6.0). This process's planner and Antigravity probe follow RuntimeLogins settings; the one
            // shared lease table (RuntimeLoginHost.Leases) is used by every launch, usage check and exclusive operation on
            // this host. Launches resolve each captain's login from the database (tenant, runtime and host checked), and
            // routing reads each login's status, running missions, MaxConcurrentMissions, cooldown and API key spend.
            Armada.Runtimes.Logins.RuntimeLoginHost.Configure(_Settings.RuntimeLogins, _Settings.DataDirectory);
            _RuntimeFactory.LoginResolver = new DatabaseRuntimeLoginResolver(_Database);
            // ML-2.7: a bound captain on a connected Harbor without the runtime-logins capability is held at admission
            // (HarborLacksRuntimeLogins) instead of failing at launch. The connection manager is created later, so read it lazily.
            missionService.RuntimeLoginRoutingFacts = new DatabaseRuntimeLoginRoutingFacts(_Database)
            {
                HarborSupportsRuntimeLogins = harborId =>
                {
                    HarborConnectionManager? connections = _HarborConnectionManager;
                    if (connections == null || !connections.IsConnected(harborId)) return null;
                    return connections.Supports(harborId, Armada.Core.Harbor.HarborCapabilityFlags.RuntimeLogins);
                },
                ApiKeyWindowHoursSource = () => _Settings.EffectiveUsageSelection.ApiKeyWindowHours
            };
            _RuntimeLogins = new RuntimeLoginService(_Database, _Logging);
            // API-key logins for a harness with no key variable (OpenCode, Pi and Mux by default) are refused at create.
            _RuntimeLogins.LaunchSettings = () => _Settings.RuntimeLogins.Launch;
            _RuntimeLogins.OnLoginChanged = async change =>
            {
                _WebSocketHub?.BroadcastRuntimeLoginChange(change);
                if (_RuntimeLoginAccess != null) await _RuntimeLoginAccess.PublishTelemetryAsync().ConfigureAwait(false);
                // A reactivated, re-verified or reconfigured login can release missions held on it (LoginInactive and the
                // other login holds): wake the one dispatcher instead of waiting for its next interval.
                admiralService.RequestDispatch();
            };
            _RuntimeLogins.OnRenewalFailing = evt =>
            {
                _WebSocketHub?.BroadcastRuntimeLoginRenewalFailed(evt);
                _PushNotifications?.OnRuntimeLoginRenewalFailed(evt);
            };
            _FleetCategorizationService = new FleetCategorizationService(_Database, _Settings, _JobService, new CaptainPromptRunner(_RuntimeFactory, _Logging) { Settings = _Settings }, _PromptTemplateService, _Logging);
            _VesselImportService = new VesselImportService(_Database, _Settings, new VesselDiscoveryService(_Database, _Settings), _VesselService, _JobService, _Logging, _FleetCategorizationService);
            _Workspace = new WorkspaceService();
            _RequestHistoryCapture = new RequestHistoryCaptureService(_Settings);
            _WorkflowProfileService = new WorkflowProfileService(_Database, _Logging);
            _ProjectProfileService = new ProjectProfileService(_Database, _Logging);
            _VesselReadinessService = new VesselReadinessService(_Database, _WorkflowProfileService, _Logging);
            // Every vessel gets a workflow profile out of the box: new vessels right after they are created, existing
            // ones in a background sweep after startup (see StartAsync).
            _DefaultWorkflowProfiles = new DefaultWorkflowProfileProvisioner(_Database, _WorkflowProfileService, _Logging);
            if (_VesselService is VesselService vesselCreator)
            {
                DefaultWorkflowProfileProvisioner provisioner = _DefaultWorkflowProfiles;
                vesselCreator.AfterCreate = vessel => _ = Task.Run(() => provisioner.EnsureAsync(vessel));
            }
            _EnvironmentService = new DeploymentEnvironmentService(_Database, _WorkflowProfileService, _Logging);
            _CheckRunService = new CheckRunService(_Database, _WorkflowProfileService, _VesselReadinessService, _Logging);

            // Vessel health: evaluator (pluggable criteria) plus the service that owns evaluation jobs and overrides.
            Armada.Core.Services.Health.DependencyScanner healthDependencyScanner = new Armada.Core.Services.Health.DependencyScanner(
                new Armada.Core.Services.Health.DependencyToolRunner(new LocalHostCommandExecutor()));
            Armada.Core.Services.Health.VesselHealthEvaluator healthEvaluator = new Armada.Core.Services.Health.VesselHealthEvaluator(
                _Database, _Git, _Settings,
                Armada.Core.Services.Health.VesselHealthEvaluator.CreateDefaultCriteria(_Database, _VesselReadinessService, healthDependencyScanner),
                _Logging);
            _VesselHealthService = new Armada.Core.Services.Health.VesselHealthService(_Database, _Settings, healthEvaluator, _JobService, _Logging);
            _ObjectiveService = new ObjectiveService(_Database, _Logging);
            admiralService.Objectives = _ObjectiveService;
            _ReleaseService = new ReleaseService(_Database, _WorkflowProfileService, _Logging);
            _DeploymentService = new DeploymentService(_Database, _WorkflowProfileService, _EnvironmentService, _CheckRunService, _Logging);
            _IncidentService = new IncidentService(_Database);
            _RunbookService = new RunbookService(_Database, _Logging);
            _GitHubIntegrationService = new GitHubIntegrationService(_Database, _ObjectiveService, _CheckRunService, _DeploymentService, _Settings, _Logging);
            _LandingPreviewService = new LandingPreviewService(_Database, _Logging, _Settings);
            _ManualLandingReconciler = new ManualLandingReconciler(_Database, _Settings, _Git, _Logging);
            _ManualLandingReconciler.Transitions = _Transitions;
            _ManualLandingReconciler.OnMissionReconciled = (mission) =>
            {
                _WebSocketHub?.BroadcastMissionChange(mission, mission.Status.ToString());
                return Task.CompletedTask;
            };
            // The one landing reconciler (RS-9.2): its sweep runs every landing case on one scan per health tick.
            _LandingReconciler = new LandingReconciler(_Database, _Git, _Logging);
            _LandingReconciler.Transitions = _Transitions;
            _LandingReconciler.Manual = _ManualLandingReconciler;
            _LandingReconciler.MergeQueue = _MergeQueue as MergeQueueService;
            _LandingReconciler.OnMissionReconciled = (mission, evt) =>
            {
                _WebSocketHub?.BroadcastMissionChange(mission, mission.Status.ToString());
                _WebSocketHub?.BroadcastToTenant(mission.TenantId, evt.EventType, evt.Message, new
                {
                    entityType = "mission",
                    entityId = mission.Id,
                    missionId = mission.Id,
                    vesselId = mission.VesselId,
                    voyageId = mission.VoyageId
                });
                return Task.CompletedTask;
            };
            _HistoricalTimelineService = new HistoricalTimelineService(_Database);
            _ModelEndpointService = new ModelEndpointService(_Database, _Logging);
            _HarborService = new HarborService(_Database, _Logging, _Settings.Harbor);
            string harborMcpUrl = String.IsNullOrWhiteSpace(_Settings.Harbor.AdvertisedMcpBaseUrl)
                ? ArmadaMcpConfigBuilder.GetMcpUrl(_Settings.McpPort, ArmadaMcpConfigBuilder.ClientHostFor(_Settings.Rest.Hostname))
                : _Settings.Harbor.AdvertisedMcpBaseUrl!;
            _HarborConnectionManager = new HarborConnectionManager(_HarborService, _Logging, harborMcpUrl);
            // API keys go to the login's host (the local writer, or runtimeLoginSetSecret to its Harbor); a deleted login's
            // scoped Claude Keychain item is removed on its host (locally, or runtimeLoginCleanup).
            RuntimeLoginHostChannel loginHosts = new RuntimeLoginHostChannel(_HarborConnectionManager, _Logging);
            _RuntimeLogins.ApiKeyWriter = loginHosts.WriteApiKeyAsync;
            _RuntimeLogins.HostCredentialRemover = loginHosts.RemoveHostCredentialsAsync;
            // Host-side login operations (verify, sign-in, discover, adopt, import) run locally on this host or on the login's
            // Harbor; scheduled verification quarantines and releases captains of logins that sign out or back in.
            Armada.Runtimes.Logins.RuntimeLoginHostOperations loginHostOps = new Armada.Runtimes.Logins.RuntimeLoginHostOperations();
            loginHostOps.Prober.DefaultTimeoutSeconds = _Settings.RuntimeLogins.ProbeTimeoutSeconds;
            Armada.Runtimes.Logins.RuntimeLoginOperations loginOperations = new Armada.Runtimes.Logins.RuntimeLoginOperations(_RuntimeLogins, _Database, _Settings.RuntimeLogins, loginHostOps, _HarborConnectionManager, _Logging);
            // UT-02, UT-08: a login's directory is checked on its host when it is set, and an API-key login without one gets
            // the managed directory its host assigns before the key is written there.
            _RuntimeLogins.DirectoryResolver = loginOperations.ResolveDirectoryAsync;
            // A sign-in terminal for an Admiral-host login opens only when the operator allowed it and this process runs in a
            // desktop session; by default an Admiral (a service, a container, a remote server) opens none.
            loginHostOps.TerminalLauncher = new Armada.Runtimes.Logins.RuntimeLoginTerminalLauncher(loginHostOps, Path.Combine(_Settings.DataDirectory, "login-terminals"))
            {
                DesktopCheck = () => Armada.Core.Hosting.DesktopShellLauncher.DesktopUnavailableReason("The Admiral")
            };
            loginOperations.LocalOpensTerminals = () => _Settings.RuntimeLogins.AdmiralOpensSignInTerminal
                && Armada.Core.Hosting.DesktopShellLauncher.DesktopUnavailableReason("The Admiral") == null;
            loginOperations.OnCaptainsChanged = (changedLogin, gate) =>
            {
                admiralService.RequestDispatch();
                return Task.CompletedTask;
            };
            _RuntimeLoginOperations = loginOperations;
            _RuntimeLoginVerification = new RuntimeLoginVerificationService(loginOperations, _Database, _Settings.RuntimeLogins, _Logging);
            // UT-01: a bound captain's failed launch re-checks its login at once (ServerCaptainLoginVerifier).
            _RuntimeLoginVerification.OnNotification = (notifiedLogin, message) => NotifyRuntimeLoginAsync(notifiedLogin, message);
            _HarborMetricsRecorder = new HarborMetricsRecorder(_Database, _Logging, _Settings.Harbor);
            _HarborConnectionManager.RestoredJobReconnectGrace = TimeSpan.FromSeconds(_Settings.Harbor.HeartbeatTimeoutSeconds);
            _HarborConnectionManager.Metrics = _HarborMetricsRecorder;
            // RS-7.8: the Admiral discovers the context window of in-process API captains, and stores what Harbors report.
            ModelContextDiscoveryService contextDiscovery = new ModelContextDiscoveryService(_Database, _Logging);
            _RuntimeFactory.ContextDiscovery = contextDiscovery.EnsureAsync;
            _HarborMetricsRecorder.ContextDiscovery = contextDiscovery;
            _StorageInventory = new StorageInventoryService(_Database, _Settings, _HarborConnectionManager.IsConnected);
            _HarborConnectionManager.StorageReportReceived = _StorageInventory.Receive;

            // Operations that need a vessel's checkout outside a mission (check runs, Workspace, readiness, health, branch
            // views) run where the checkout lives: the working directory on this host, or a connected Harbor's checkout.
            _VesselHosts = new VesselHostResolver(_Database, _Settings, _Logging, _HarborConnectionManager);
            _CheckRunService.Hosts = _VesselHosts;
            _VesselReadinessService.Hosts = _VesselHosts;
            healthEvaluator.Hosts = _VesselHosts;
            _ManualLandingReconciler.Hosts = _VesselHosts;
            _LandingReconciler.Hosts = _VesselHosts;
            if (_FleetCategorizationService is FleetCategorizationService categorization) categorization.Hosts = _VesselHosts;
            _HarborMetricsService = new HarborMetricsService(_Database, _HarborService, _Settings.Harbor);
            _HarborJobControl = new HarborJobControlService(_HarborService, _Database, _HarborConnectionManager);
            _HarborLinkEndpoint = new HarborLinkEndpoint(
                _HarborConnectionManager,
                _Settings.Harbor,
                _Logging,
                (authHeader, tokenHeader, apiKeyHeader) => _AuthenticationService.AuthenticateAsync(authHeader, tokenHeader, apiKeyHeader),
                DefaultCredentialService.IsLoopbackHostname(_Settings.Rest.Hostname));
            _RemoteTunnel = new RemoteTunnelManager(_Logging, _Settings);
            _RemoteDashboardRelay = new RemoteDashboardRelayService(_Logging, _Settings, _RemoteTunnel.PublishEventAsync);
            // Seed built-in prompt templates, personas, and pipelines
            await _PromptTemplateService.SeedDefaultsAsync().ConfigureAwait(false);
            _Logging.Debug(_Header + "prompt template seeding completed");

            _PersonaSeedService = new PersonaSeedService(_Database, _Logging);
            await _PersonaSeedService.SeedAsync().ConfigureAwait(false);
            _Logging.Debug(_Header + "persona and pipeline seeding completed");

            await _EnvironmentService.SeedDefaultsAsync().ConfigureAwait(false);

            // Incidents and runbook executions recorded only as snapshot events (before their tables existed) are
            // imported once, so their lists page in the database.
            int importedIncidents = await _IncidentService.ImportLegacySnapshotsAsync().ConfigureAwait(false);
            int importedExecutions = await _RunbookService.ImportLegacyExecutionSnapshotsAsync().ConfigureAwait(false);
            if (importedIncidents > 0 || importedExecutions > 0)
                _Logging.Info(_Header + "imported " + importedIncidents + " incident(s) and " + importedExecutions + " runbook execution(s) from snapshot events");
            _Logging.Debug(_Header + "deployment environment seeding completed");

            _StageOutcomeService = new StageOutcomeService(_Database, _Logging);
            await _StageOutcomeService.EnsureBuiltInRulesAsync().ConfigureAwait(false);
            _StageOutcomeAccess = new StageOutcomeAccessService(_Database, _StageOutcomeService, _Logging);
            _Logging.Debug(_Header + "failure-cause rule seeding completed");

            // Fleet actions: runner (owned here, started below) and service; seed built-ins into every tenant.
            FleetActionSeedService fleetActionSeeder = new FleetActionSeedService(_Database, _Logging);
            _FleetActionRunner = new FleetActionRunner(_Database, _Settings, _Logging, new AdmiralFleetActionMissionDispatcher(_Database, _Admiral) { Transitions = _Transitions }, new LocalHostCommandExecutor(), _HarborConnectionManager);

            // Account usage capture (disabled by default): the Admiral host runs the probe helper in-process
            // for local captures, Harbor captures go over the link, and every attempt owns its own dedicated
            // UsageProbe job. Auto mode runs only the verified read-only runtime probes of the registry (phase 3:
            // Codex app-server; every other runtime answers Unsupported with its reason); a Custom command runs
            // through the host helper as specified.
            Armada.Core.Services.UsageAccountResolver usageAccounts = new Armada.Core.Services.UsageAccountResolver(_Settings.DataDirectory, _Logging);
            usageAccounts.RuntimeLogins = new DatabaseRuntimeLoginReader(_Database);
            missionService.UsageSelectionLocalHostId = usageAccounts.HostId;
            while (await _Database.CaptainSelections.AdoptUntrackedExecutionsAsync(1000, usageAccounts.HostId, _TokenSource.Token).ConfigureAwait(false) == 1000)
                _TokenSource.Token.ThrowIfCancellationRequested();
            Armada.Runtimes.Usage.UsageProbeRegistry usageProbes = new Armada.Runtimes.Usage.UsageProbeRegistry(_Logging, usageAccounts);
            usageProbes.EnableRuntimeLogins(Armada.Runtimes.Logins.RuntimeLoginHost.Leases);
            Armada.Runtimes.UsageProbeHostRunner usageProbeHostRunner = new Armada.Runtimes.UsageProbeHostRunner(_Logging, usageAccounts, usageProbes.Resolve);
            Armada.Core.Services.LocalHostCommandExecutor usageLocalCommands = new Armada.Core.Services.LocalHostCommandExecutor { UsageProbe = usageProbeHostRunner };
            _UsageCapture = new Armada.Core.Services.UsageCaptureService(
                _Database,
                _Settings,
                usageAccounts,
                usageLocalCommands,
                _HarborConnectionManager,
                _Logging,
                lifetime: _TokenSource.Token);
            // Idle-renewal reports from usage checks update their login, raise login.changed, and notify after repeated failures.
            _UsageCapture.LoginObservations = new RuntimeLoginRenewalRecorder(_RuntimeLogins);
            // Committed observations set, extend or release each member captain's quota-owned hold. Captures are per
            // runtime login, so an exhausted login holds only its own captains.
            if (captainService is CaptainService quotaCaptains)
                _UsageCapture.QuotaApplier = new Armada.Core.Services.UsageQuotaApplier(_Database, quotaCaptains, _Logging);
            _UsageCaptureScheduler = new Armada.Core.Services.UsageCaptureScheduler(
                _UsageCapture,
                _Database,
                usageAccounts,
                _Settings,
                _HarborConnectionManager,
                _Logging);
            // Optional Weathertop rate cards (Settings.Weathertop): disabled by default, which makes no outbound request.
            _UsagePricing = new Armada.Core.Services.Pricing.UsagePricingService(_Settings.Weathertop, _Logging, PricingHttpHandler);
            _UsagePricing.Start();
            _UsageAccess = new UsageAccessService(_Database, _UsageCapture, _UsageCaptureScheduler, _Settings.UsageCapture, _HarborConnectionManager, _UsagePricing);
            _UsageAccess.LoginSettings = _Settings.RuntimeLogins;
            _RuntimeLoginAccess = new RuntimeLoginAccessService(_Database, _RuntimeLogins!, _Settings, _RuntimeLoginOperations, _UsageAccess);
            _UsageCapture.SnapshotCommitted += (snapshot, captainIds) => _WebSocketHub?.BroadcastToTenant(snapshot.TenantId, "usage.snapshot", new { tenantId = snapshot.TenantId, snapshotId = snapshot.Id, hostId = snapshot.HostId, runtime = snapshot.Runtime, provider = snapshot.Provider, captainIds, capturedUtc = snapshot.CapturedUtc, status = snapshot.Status });
            _FleetActionService = new FleetActionService(_Database, _Settings, _FleetActionRunner, fleetActionSeeder, _Logging);
            try
            {
                await fleetActionSeeder.SeedAllTenantsAsync().ConfigureAwait(false);
                _Logging.Debug(_Header + "fleet action seeding completed");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "fleet action seeding error: " + ex.ToString());
            }

            // Start the runner before any route can create a run: restart recovery (Running command targets ->
            // Interrupted) must not race a run started through the API.
            try
            {
                await _FleetActionRunner.StartAsync(_TokenSource.Token).ConfigureAwait(false);
                _Logging.Debug(_Header + "fleet action runner started");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "fleet action runner start error: " + ex.ToString());
            }

            // Initialize authentication services
            // The key was generated and persisted by EnsureLocalSecrets, so session tokens stay valid across restarts.
            _SessionTokenService = new SessionTokenService(_Settings.SessionTokenEncryptionKey);
            _AuthenticationService = new AuthenticationService(_Database, _SessionTokenService, _Settings, _Logging);
            _LoginRateLimiter = new LoginRateLimiter(_Settings.LoginRateLimit);
            _AuthorizationService = new AuthorizationService();

            // Seed synthetic admin identity if API key is configured
            if (!string.IsNullOrEmpty(_Settings.ApiKey))
            {
                await SeedSyntheticAdminAsync().ConfigureAwait(false);
            }

            // Initialize log rotation and data expiry
            _LogRotation = new LogRotationService(_Logging, _Settings.MaxLogFileSizeBytes, _Settings.MaxLogFileCount);
            // Data expiry runs on every provider through the active database connection; SQLite writes enter the write gate.
            _DataExpiry = new DataExpiryService(_Logging, _Settings.Database, _Settings.DataRetentionDays);
            _Retention = new RetentionService(_Database, _Settings, _Logging);

            // Initialize handler classes (WebSocketHub is created later, so pass null initially)
            _MissionLanding = new MissionLandingHandler(
                _Logging, _Database, _Settings, _Git, _MergeQueue, _TemplateService, _PromptTemplateService, _Docks, null);
            _MissionLanding.Transitions = _Transitions;

            _AgentLifecycle = new AgentLifecycleHandler(
                _Logging, _Database, _Settings, _RuntimeFactory, _Admiral, _TemplateService, _PromptTemplateService, null, EmitEventAsync);
            _AgentLifecycle.Transitions = _Transitions;
            _AgentLifecycle.EmitPayloadEventAsync = (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId, payload)
                => EmitEventCoreAsync(eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId, null, payload);

            // Delegate captain launches to a connected Harbor by default; falls back to local when none is eligible.
            _AgentLifecycle.SetHarborConnections(_HarborConnectionManager);
            _AgentLifecycle.SetSessionTokenService(_SessionTokenService);
            // Enable API-endpoint captains delegated to a Harbor to carry their resolved inference endpoint.
            _AgentLifecycle.SetEndpointResolver(ResolveInferenceEndpoint);

            // Interactive captain launches (chat, Ask turns, planning, refinement, vessel context) route to a connected
            // Harbor with the same policy as missions, including requireHarborForLaunch.
            _LaunchRouter = new CaptainLaunchRouter(_Settings, _RuntimeFactory, _HarborConnectionManager, ResolveInferenceEndpoint, _Logging);

            // Wire up agent lifecycle events
            _Admiral.Captains.OnLaunchAgent = _AgentLifecycle.HandleLaunchAgentAsync;
            _Admiral.Captains.OnStopAgent = _AgentLifecycle.HandleStopAgentAsync;
            _Admiral.Missions.OnCaptureDiff = _MissionLanding.HandleCaptureDiffAsync;
            // A captain on a Harbor that lost its link is held as unreachable, not judged stalled, and reconciled on reconnect.
            admiralService.HarborLinks = _HarborConnectionManager;
            // Starvation and gate changes reach the owning tenant's sockets.
            missionService.OnConcurrencyEvent = evt => _WebSocketHub?.BroadcastToTenant(evt.TenantId, evt.EventType, evt.Message, evt);
            missionService.OnWaitingGateChanged = change => _WebSocketHub?.BroadcastToTenant(change.TenantId, "mission.waiting_gate_changed", change);
            missionService.OnGetMissionOutput = _AgentLifecycle.GetAndClearMissionOutput;
            missionService.OnPeekMissionOutput = _AgentLifecycle.PeekMissionOutput;
            missionService.OnTakeMissionTelemetry = _AgentLifecycle.TakeMissionTelemetry;

            // When RequireHarborForLaunch is set, defer a mission until an eligible Harbor owned by the
            // requesting user is connected -- never run it in-process or on another user's Harbor.
            missionService.CanAssignMissionAsync = async (mission, captain) =>
            {
                if (!_Settings.RequireHarborForLaunch) return true;
                if (_HarborConnectionManager == null) return false;
                Armada.Core.Services.HarborRoutingRequest request = new Armada.Core.Services.HarborRoutingRequest { RequestedRuntime = captain.Runtime.ToString() };
                return await _HarborConnectionManager.HasEligibleHarborForUserAsync(mission.UserId, request).ConfigureAwait(false);
            };

            // Split mode: a mission's dock goes on the Harbor routing picks for it (when that Harbor can serve the vessel),
            // and every later operation on a Harbor-hosted dock (instruction files, git, landing, reclaim) runs there.
            DockHostResolver dockHosts = new DockHostResolver(_Git, _Logging, _HarborConnectionManager);
            if (_BlackBox != null) _BlackBox.Inspector.Hosts = dockHosts;
            if (dockService is DockService dockServiceImpl) dockServiceImpl.Hosts = dockHosts;
            if (captainService is CaptainService captainServiceImpl) captainServiceImpl.DockHosts = dockHosts;
            missionService.DockHosts = dockHosts;
            missionService.ResolveDockPlacementAsync = _AgentLifecycle.ResolveDockPlacementAsync;
            missionService.ResolveUsageDockPlacementAsync = (mission, captain, vessel, host) =>
                _AgentLifecycle.ResolveUsageDockPlacementAsync(mission, captain, vessel, host, usageAccounts.HostId, _TokenSource.Token);
            _MissionLanding.DockHosts = dockHosts;
            _LandingService.DockHosts = dockHosts;
            _LandingService.Docks = dockService;

            // Keep unlanded work landable: recreate missing docks of unlanded missions, and retry LocalMerge landings
            // that waited on a dirty checkout once it is clean (bounded per health tick).
            LandingIntegrityService landingIntegrity = new LandingIntegrityService(_Logging, _Database, _Settings, dockService, _LandingService, _Git)
            {
                Hosts = dockHosts,
                IsCompletionInFlight = missionService.IsCompletionInFlight
            };
            _LandingReconciler.Integrity = landingIntegrity;

            // Every service that writes a mission or voyage failure records it in the black box.
            Armada.Core.BlackBox.IBlackBoxCapture blackBoxCapture = _BlackBox!.Capture;
            if (blackBoxCapture is Armada.Core.BlackBox.BlackBoxCapture concreteCapture)
            {
                concreteCapture.Harbors = _HarborConnectionManager;
            }
            admiralService.BlackBox = blackBoxCapture;
            admiralService.DispatchAdvisor = _BlackBox.Insights.DispatchAdvisor;
            if (captainService is CaptainService concreteCaptains) concreteCaptains.BlackBox = blackBoxCapture;
            if (voyageService is VoyageService concreteVoyages) concreteVoyages.BlackBox = blackBoxCapture;
            if (_MergeQueue is MergeQueueService concreteQueue) concreteQueue.BlackBox = blackBoxCapture;
            _LandingService.BlackBox = blackBoxCapture;
            _MissionRecovery.BlackBox = blackBoxCapture;
            _MissionLanding.BlackBox = blackBoxCapture;
            landingIntegrity.BlackBox = blackBoxCapture;

            // Evaluate (probe-only model probes): each probe runs through the captain's own runtime as a Harbor job,
            // under the evaluation budget and concurrency limits. Nothing it records changes routing or captain settings.
            ModelProbeExecutor modelProbeExecutor = new ModelProbeExecutor(_RuntimeFactory, _Logging)
            {
                LaunchRouter = _LaunchRouter,
                OverrideSource = () => ModelProbeExecutorOverride
            };
            // RS-6.4: the format-only repair turn runs through the same executor, in a scratch directory.
            if (_MissionService is MissionService formatRepairMissions) formatRepairMissions.FormatRepairExecutor = modelProbeExecutor;
            StageProvenanceProbe modelProbeProvenance = new StageProvenanceProbe(_Logging, harborId =>
            {
                if (String.IsNullOrEmpty(harborId)) return dockHosts.Local.Commands;
                if (dockHosts.Harbors == null) return null;
                return dockHosts.ForHarbor(harborId!).Commands;
            });
            _ModelProbeService = new ModelProbeService(_Database, _Logging, modelProbeExecutor, () => _Settings.Evaluation, modelProbeProvenance);
            _ModelProbeAccess = new ModelProbeAccessService(_Database, _ModelProbeService, _ModelEndpointService, _Logging);
            _ModelProfileAccess = new ModelProfileAccessService(_Database, _Logging, _Settings);
            _ModelAlertService = new ModelAlertService(_Database, _Logging, () => _Settings.ModelAlerts); _ModelAlertService.RoutingData = () => _Settings.RoutingData;
            _ModelAlertAccess = new ModelAlertAccessService(_Database, _ModelAlertService, () => _Settings.ModelAlerts, () => _Settings.SaveAsync(), _ModelProbeAccess, _Logging);
            try
            {
                int interrupted = await _ModelProbeService.RecoverInterruptedAsync().ConfigureAwait(false);
                if (interrupted > 0) _Logging.Info(_Header + "marked " + interrupted + " interrupted Evaluate run(s) failed");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not recover interrupted Evaluate runs: " + ex.Message);
            }

            // Fixture battery: packs are data under battery/; each task is reset, dispatched as a real mission on the pack's
            // fixture vessel under the ModelEvaluation pipeline, and graded. It shares Evaluate's concurrency gate.
            BatteryPackCatalog batteryCatalog = new BatteryPackCatalog(() => _Settings.Evaluation.BatteryDirectory);
            SeedBundledBatteryPacks(batteryCatalog);
            BatteryFixtureService batteryFixtures = new BatteryFixtureService(_Database, _Logging, Path.Combine(_Settings.DataDirectory, "battery"));
            AdmiralBatteryTaskDispatcher batteryDispatcher = new AdmiralBatteryTaskDispatcher(_Admiral, _Database, _Logging)
            {
                DockHosts = dockHosts,
                OverrideSource = () => BatteryTaskDispatcherOverride
            };
            _BatteryRunService = new BatteryRunService(_Database, _Logging, batteryCatalog, batteryFixtures, batteryDispatcher, () => _Settings.Evaluation, _ModelProbeService.Gate);
            _BatteryAccess = new BatteryAccessService(_Database, _BatteryRunService, _Logging);
            // Full Evaluate runs its battery through this service, under the Evaluate run's evaluation slot.
            _ModelProbeService.Battery = _BatteryRunService;
            try
            {
                int interruptedBattery = await _BatteryRunService.RecoverInterruptedAsync().ConfigureAwait(false);
                if (interruptedBattery > 0) _Logging.Info(_Header + "marked " + interruptedBattery + " interrupted battery run(s) failed");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not recover interrupted battery runs: " + ex.Message);
            }
            if (_MergeQueue is MergeQueueService mergeQueueImpl)
            {
                mergeQueueImpl.DockHosts = dockHosts;
                mergeQueueImpl.OnMissionReconciled = (mission) =>
                {
                    bool done = mission.Status == MissionStatusEnum.Complete;
                    _WebSocketHub?.BroadcastToTenant(mission.TenantId, done ? "mission.completed" : "mission.landing_failed",
                        (done ? "Mission completed: " : "Landing failed: ") + mission.Title,
                        new { entityType = "mission", entityId = mission.Id, captainId = mission.CaptainId, missionId = mission.Id, vesselId = mission.VesselId, voyageId = mission.VoyageId });
                    _WebSocketHub?.BroadcastMissionChange(mission, mission.Status.ToString());
                    return Task.CompletedTask;
                };
            }

            _Admiral.Missions.OnMissionComplete = _MissionLanding.HandleMissionCompleteAsync;
            _LandingService.OnPerformLanding = _MissionLanding.HandleMissionCompleteAsync;

            // Initialize REST API (Watson7)
            WebserverSettings wsSettings = new WebserverSettings();
            wsSettings.Hostname = _Settings.Rest.Hostname;
            wsSettings.Port = _Settings.AdmiralPort;
            wsSettings.Ssl.Enable = _Settings.Rest.Ssl;
            wsSettings.WebSockets.Enable = _Settings.WebSocketEnabled;

            _App = new Webserver(wsSettings, DashboardDefaultRouteAsync);
            _App.Events.Logger = (string message) => _Logging.Debug(_Header + message);
            // Request bodies that do not bind name the field and the accepted values instead of .NET types.
            _App.Serializer = new FriendlyJsonSerializationHelper(_App.Serializer);
            // A duplicate name/email/key (or a provider unique-constraint violation) escaping any API route is a typed
            // 409 Conflict, never a 500 carrying provider text.
            _App.Middleware.Add(RouteErrorMapper.DuplicateEntityMiddlewareAsync);

            _App.UseOpenApi(openApi =>
            {
                openApi.Info.Title = ArmadaConstants.ProductName + " API";
                openApi.Info.Version = ArmadaConstants.ProductVersion;
                openApi.Info.Description = "Multi-agent orchestration API for scaling human developers with AI captains across git worktrees.";

                // Tags for route grouping
                openApi.Tags.Add(new OpenApiTag { Name = "Status", Description = "Health check and system status" });
                openApi.Tags.Add(new OpenApiTag { Name = "Fleets", Description = "Fleet (repository collection) management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Vessels", Description = "Vessel (git repository) management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Workspace", Description = "Workspace browsing, editing, search, and dispatch handoff" });
                openApi.Tags.Add(new OpenApiTag { Name = "Objectives", Description = "Cross-repository objectives and intake-style scope records" });
                openApi.Tags.Add(new OpenApiTag { Name = "WorkflowProfiles", Description = "Project-specific build, test, release, deploy, and verification command profiles" });
                openApi.Tags.Add(new OpenApiTag { Name = "Environments", Description = "First-class deployment environment metadata for vessels" });
                openApi.Tags.Add(new OpenApiTag { Name = "CheckRuns", Description = "Structured build, test, deploy, and verification executions with durable results" });
                openApi.Tags.Add(new OpenApiTag { Name = "Releases", Description = "First-class release records linking work, checks, notes, versions, and artifacts" });
                openApi.Tags.Add(new OpenApiTag { Name = "Deployments", Description = "First-class deployment records with approval, verification, and rollback state" });
                openApi.Tags.Add(new OpenApiTag { Name = "Incidents", Description = "Incident, rollback, and hotfix records tied to current delivery state" });
                openApi.Tags.Add(new OpenApiTag { Name = "Runbooks", Description = "Executable operational runbooks backed by playbooks and execution records" });
                openApi.Tags.Add(new OpenApiTag { Name = "RequestHistory", Description = "Captured REST request history, summaries, and replay metadata" });
                openApi.Tags.Add(new OpenApiTag { Name = "History", Description = "Cross-entity operational timeline and historical memory" });
                openApi.Tags.Add(new OpenApiTag { Name = "Voyages", Description = "Voyage (mission batch) management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Missions", Description = "Mission (atomic work unit) management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Planning", Description = "Captain planning sessions and transcript-to-dispatch flow" });
                openApi.Tags.Add(new OpenApiTag { Name = "Playbooks", Description = "Markdown playbook management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Captains", Description = "Captain (AI agent) management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Signals", Description = "Signal (inter-agent messaging) management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Events", Description = "System event log" });
                openApi.Tags.Add(new OpenApiTag { Name = "Runtimes", Description = "Runtime-specific integration helpers and discovery" });
                openApi.Tags.Add(new OpenApiTag { Name = "MergeQueue", Description = "Bors-style merge queue with batch testing" });
                openApi.Tags.Add(new OpenApiTag { Name = "FleetActions", Description = "Fleet actions: shell commands or AI prompts applied across many vessels, with persisted runs" });
                openApi.Tags.Add(new OpenApiTag { Name = "Authentication", Description = "Authentication and identity" });
                openApi.Tags.Add(new OpenApiTag { Name = "Tenants", Description = "Multi-tenant management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Users", Description = "User management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Credentials", Description = "Credential (API token) management" });
                openApi.Tags.Add(new OpenApiTag { Name = Armada.Core.ApiSurface.ExperimentalSurface.Tag, Description = "Experimental routes: excluded from the 1.0 compatibility promise (see docs/COMPATIBILITY.md) and may change or be removed in a minor release" });

                // API key security scheme
                openApi.SecuritySchemes["ApiKey"] = new OpenApiSecurityScheme
                {
                    Type = "apiKey",
                    Name = "X-Api-Key",
                    In = "header",
                    Description = "API key for authenticating requests. Configure via ArmadaSettings.ApiKey."
                };
            });

            // Set timestamp on request start, and authenticate /ws upgrades before the handshake: Watson completes the
            // WebSocket handshake before invoking the route handler, so an unauthenticated upgrade must be refused here
            // with 401 (the Harbor link path is separate and keeps its own authentication).
            _App.Routes.PreRouting = async (HttpContextBase ctx) =>
            {
                ctx.Timestamp.Start = DateTime.UtcNow;

                // Watson may reuse context objects across requests: never let a previous request's identity carry over.
                _RequestAuthContexts.Remove(ctx);
                ctx.Response.ContentType = "application/json";
                if (IsDashboardWebSocketUpgrade(ctx) && _WebSocketHub != null)
                {
                    AuthContext wsAuth = await _WebSocketHub.AuthorizeUpgradeAsync(ctx).ConfigureAwait(false);
                    if (!wsAuth.IsAuthenticated)
                    {
                        ctx.Response.StatusCode = 401;
                        ctx.Response.ContentType = "application/json";
                        await ctx.Response.Send(_App.Serializer.SerializeJson(new ApiErrorResponse { Error = ApiResultEnum.NotAuthorized, Message = "Authentication required: pass a token as ?token= or in Sec-WebSocket-Protocol, or the REST credential headers" }, false)).ConfigureAwait(false);
                    }
                    return;
                }

                // Central authorization: every registered REST route has an explicit requirement in
                // RouteAuthorizationRegistry, checked here before the route handler runs.
                await AuthorizeRegisteredRouteAsync(ctx).ConfigureAwait(false);
            };

            // Log every API call and apply CORS on every response
            _App.Routes.PostRouting = async (HttpContextBase ctx) =>
            {
                ctx.Timestamp.End = DateTime.UtcNow;
                _Logging.Debug(
                    _Header +
                    ctx.Request.Method + " " +
                    ctx.Request.Url.RawWithoutQuery + " " +
                    ctx.Response.StatusCode + " " +
                    "(" + (ctx.Timestamp.TotalMs.HasValue ? ctx.Timestamp.TotalMs.Value.ToString("F2") : "?") + "ms)");

                ApplyCorsHeaders(ctx);
                await CaptureRequestHistoryAsync(ctx).ConfigureAwait(false);
                _RequestAuthContexts.Remove(ctx);
                await Task.CompletedTask.ConfigureAwait(false);
            };

            // CORS preflight handler. Browsers send an OPTIONS before cross-origin requests;
            // we must answer 204 with the allow headers before the real call can proceed.
            _App.Routes.Preflight = async (HttpContextBase ctx) =>
            {
                ApplyCorsHeaders(ctx);
                ctx.Response.StatusCode = 200;
                await ctx.Response.Send().ConfigureAwait(false);
            };

            // Initialize WebSocket hub (before routes so it's available for injection)
            _WebSocketHub = new ArmadaWebSocketHub(
                _Logging, _Admiral, _Database, _MergeQueue, _Settings, _Git,
                () => { OnStopping?.Invoke(); _TokenSource.Cancel(); },
                (authHeader, tokenHeader, apiKeyHeader) => _AuthenticationService.AuthenticateAsync(authHeader, tokenHeader, apiKeyHeader));
            _AgentLifecycle.SetWebSocketHub(_WebSocketHub);
            _WebSocketHub.MissionActivityLookup = _AgentLifecycle.MissionActivity.Get;
            _MissionLanding.SetWebSocketHub(_WebSocketHub);
            missionService.OnReviewRequested = _WebSocketHub.BroadcastApprovalNeeded;
            missionService.OnCaptainSelectionChanged = _WebSocketHub.BroadcastCaptainSelectionChange;
            _CheckRunService.OnCheckRunChanged = _WebSocketHub.BroadcastCheckRunChange;
            _ObjectiveService.OnObjectiveChanged = _WebSocketHub.BroadcastObjectiveChange;
            _DeploymentService.OnDeploymentChanged = _WebSocketHub.BroadcastDeploymentChange;
            _IncidentService.OnIncidentChanged = _WebSocketHub.BroadcastIncidentChange;
            _RunbookService.OnRunbookExecutionChanged = _WebSocketHub.BroadcastRunbookExecutionChange;
            _PlanningSessions = new PlanningSessionCoordinator(
                _Logging,
                _Database,
                _Settings,
                _Docks,
                _Admiral,
                _RuntimeFactory,
                EmitEventAsync,
                _WebSocketHub);
            _ObjectiveRefinementSessions = new ObjectiveRefinementCoordinator(
                _Logging,
                _Database,
                _Settings,
                _RuntimeFactory,
                EmitEventAsync,
                _WebSocketHub);
            _PlanningSessions.LaunchRouter = _LaunchRouter;
            _PlanningSessions.PlaceDockAsync = _AgentLifecycle.ResolveDockPlacementAsync;
            _ObjectiveRefinementSessions.LaunchRouter = _LaunchRouter;

            _CaptainTools = new CaptainToolService(
                _Logging,
                _Database,
                _HarborConnectionManager,
                RuntimeToolDiscoverySource,
                _Settings.McpPort,
                ArmadaMcpConfigBuilder.ClientHostFor(_Settings.Rest.Hostname));

            _RemoteTunnel.OnHandleRequest = HandleRemoteTunnelRequestAsync;

            // Ask Armada threads: thread store, approval gate / action executor, turn coordinator, and work tracker.
            // Thread events go only to the owner's sockets.
            _CaptainChat = new CaptainChatService(_Database, _RuntimeFactory, _WebSocketHub, _PromptTemplateService, _SessionTokenService, _Settings.McpPort, _Logging, ArmadaMcpConfigBuilder.ClientHostFor(_Settings.Rest.Hostname));
            _CaptainChat.LaunchRouter = _LaunchRouter;
            _AskThreads = new Armada.Core.Services.Ask.AskThreadService(_Database, _Settings, _Logging);
            _AskActions = new Armada.Server.Ask.AskActionService(_Database, _AskThreads, _Settings, _Logging);
            _AskTurns = new Armada.Server.Ask.AskTurnCoordinator(_Database, _AskThreads, _CaptainChat, _SessionTokenService, _PromptTemplateService, _Settings, _Logging);
            _AskTracker = new Armada.Server.Ask.AskWorkTracker(_Database, _AskThreads, _Settings, _Logging);
            _AskThreads.OnUserEvent = (tenantId, userId, eventType, payload) => _WebSocketHub.SendToUser(tenantId, userId, eventType, payload);
            _AskThreads.ActiveTurnResolver = _AskTurns.ActiveTurnId;
            _AskThreads.ActiveTurnProgressResolver = _AskTurns.ActiveTurnProgress;
            _AskActions.OnWorkLinked = _AskTracker.OnWorkLinkedAsync;
            _AskActions.OnProposalApproved = _AskTurns.StartFollowUpAsync;
            _AskTracker.Narrate = _AskTurns.NarrateAsync;
            _AskTracker.ReportResult = request => _AskTurns.ScheduleReportAsync(request);
            _WebSocketHub.EntityChanged += _AskTracker.OnEntityChanged;

            // CLI tool permissions: captains' permission prompts become requests that approvers decide; events reach the
            // request's approvers (global admins and the tenant's tenant admins) and its owner.
            _CliPermissions = new CliPermissionService(_Database, _Settings, _Logging);
            _CliPermissions.AskThreads = _AskThreads;
            _CliPermissions.OnRequestEvent = (eventType, request) => _WebSocketHub.BroadcastCliPermission(eventType, request);
            _AskTurns.CliPermissions = _CliPermissions;
            if (_VesselHosts != null)
            {
                HarborCheckoutDirectory harborCheckouts = new HarborCheckoutDirectory(_Database, _VesselHosts, _Logging);
                _AskTurns.HarborCheckouts = harborCheckouts;
                _HarborConnectionManager.OnLinked = harborCheckouts.Warm;
            }
            Action<string>? onLinked = _HarborConnectionManager.OnLinked;
            RuntimeLoginVerificationService linkVerifier = _RuntimeLoginVerification;
            _HarborConnectionManager.OnLinked = harborId =>
            {
                onLinked?.Invoke(harborId);
                admiralService.RequestDispatch();
                // A Harbor that just linked gets its Unreachable logins re-checked now, not at the next scheduled pass.
                _ = Task.Run(async () =>
                {
                    try
                    {
                        if (await linkVerifier.VerifyHarborLoginsAsync(harborId).ConfigureAwait(false) > 0) admiralService.RequestDispatch();
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "runtime login re-check after Harbor " + harborId + " linked failed: " + ex.Message);
                    }
                });
            };
            _AgentLifecycle.SetCliPermissionService(_CliPermissions);
            _WebSocketHub.SetCliPermissionService(_CliPermissions);
            _WebSocketHub.SetMissionService(_MissionService);
            _WebSocketHub.SetRuntimeLoginAccess(_RuntimeLoginAccess);
            _WebSocketHub.SetBlackBoxService(_BlackBox?.Service, _BlackBox?.Capture);

            // Ask Armada black box cards: read as the thread's owner; mentioned missions with an entry link their card.
            _AskThreads.Snapshots.BlackBox = _BlackBox?.Service;
            _AskActions.BlackBox = _BlackBox?.Service;
            _AskTurns.OnConversationText = (thread, text) => _AskActions.LinkMentionedBlackBoxesAsync(thread, text);
            _AskThreads.SessionTokensAvailable = _SessionTokenService != null;
            _AskThreads.HarborPromptSupport = (tenantId, runtime) => _HarborConnectionManager != null && _HarborConnectionManager.AnyHarborCanPrompt(tenantId, runtime);

            // Push notifications to the mobile apps: fed from the hub's broadcast points and new Ask proposals; delivery
            // runs on a background worker and never blocks or fails the operation that raised it.
            if (PushTransport == null) PushTransport = new Armada.Core.Services.Push.ExpoPushTransport();
            _PushNotifications = new Armada.Core.Services.Push.PushNotificationService(_Database, _Settings, _Logging, PushTransport);
            _PushDevices = new Armada.Core.Services.Push.PushDeviceService(_Database, _Settings, _Logging);
            _WebSocketHub.SetPushNotificationService(_PushNotifications);
            Armada.Core.Services.Push.PushNotificationService pushNotifications = _PushNotifications;
            _ModelAlertService.AlertRaised = alert =>
            {
                if (_Settings.ModelAlerts.PushEnabled) pushNotifications.OnModelAlertRaised(alert);
            };
            _AskThreads.OnProposalCreated = proposal => pushNotifications.OnAskProposalCreated(proposal);
            _MissionRecovery.OnRecoveryExhausted = (original, incident) => pushNotifications.OnRecoveryExhausted(original, incident.Id, incident.RecoveryAttempts);
            _PushNotifications.Start();
            _AskTracker.ExpireProposals = async (CancellationToken expireToken) =>
            {
                int expired = await _AskActions.ExpireDueAsync(expireToken).ConfigureAwait(false);
                try { await _CliPermissions.SweepAsync(expireToken).ConfigureAwait(false); }
                catch (Exception sweepEx) when (!(sweepEx is OperationCanceledException)) { _Logging.Warn(_Header + "CLI permission sweep failed: " + sweepEx.Message); }
                return expired;
            };

            RegisterRoutes();
            MarkExperimentalRoutes();
            InitializeDashboard();

            // Register WebSocket route on the main REST server
            _App.WebSocket("/ws", _WebSocketHub.HandleWebSocketAsync);
            _Logging.Debug(_Header + "WebSocket route registered at /ws");

            _App.WebSocket(_Settings.Harbor.LinkPath, _HarborLinkEndpoint.HandleWebSocketAsync);
            _Logging.Debug(_Header + "Harbor link route registered at " + _Settings.Harbor.LinkPath);

            // A Harbor link cannot outlive the Admiral: before the listener accepts links, close any link state a previous
            // run left open.
            int settled = await _HarborMetricsRecorder.ReconcileOnStartupAsync(_TokenSource.Token).ConfigureAwait(false);
            if (settled > 0) _Logging.Debug(_Header + "recorded " + settled + " Harbor link(s) as disconnected while the Admiral was stopped");

            // Watson 7 StartAsync is long-running; Start() binds and returns after
            // scheduling the accept loop.
            // Endpoint breakers, launch backoff, outage starts and escalation cooldowns from the previous run (RS-3.7).
            await missionService.LoadRecoveryStateAsync(_TokenSource.Token).ConfigureAwait(false);
            await admiralService.LoadRecoveryStateAsync(_TokenSource.Token).ConfigureAwait(false);
            if (escalationService is EscalationService recoveringEscalation) await recoveringEscalation.LoadRecoveryStateAsync(_TokenSource.Token).ConfigureAwait(false);

            int restoredJobs = await _AgentLifecycle.RestoreHarborMissionsAsync(_TokenSource.Token).ConfigureAwait(false);
            _Logging.Info(_Header + "restored ownership of " + restoredJobs + " Harbor mission job(s) before accepting links");
            _App.Start(_TokenSource.Token);
            _Logging.Info(_Header + "REST API started on port " + _Settings.AdmiralPort);

            // Give existing vessels without a workflow profile one from the matching built-in template (reading each
            // repository's file list can clone, so this runs in the background and never delays startup).
            CancellationToken sweepToken = _TokenSource.Token;
            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(15), sweepToken).ConfigureAwait(false);
                    await _DefaultWorkflowProfiles.SweepAsync(sweepToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "default workflow profile sweep failed: " + ex.Message);
                }
            });

            // Initialize MCP server
            // HttpListener cannot bind the literal 0.0.0.0 (the MCP listener silently never started in containers
            // configured that way); "*" is the HttpListener spelling of "all interfaces".
            string mcpHostname = String.Equals(_Settings.Rest.Hostname, "0.0.0.0", StringComparison.Ordinal) ? "*" : _Settings.Rest.Hostname;
            string? loopbackLiteralWarning = ArmadaMcpConfigBuilder.LoopbackLiteralHostWarning(_Settings.Rest.Hostname, _Settings.McpPort);
            if (loopbackLiteralWarning != null) _Logging.Warn(_Header + loopbackLiteralWarning);
            _McpServer = new McpHttpServer(mcpHostname, _Settings.McpPort);
            _McpServer.ServerName = ArmadaConstants.ProductName;
            _McpServer.ServerVersion = ArmadaConstants.ProductVersion;
            // Voltaic 2.1.4+ reports a throwing handler as a generic isError result; surface Armada's
            // exception messages (e.g. "captain not found") so agents can react to them, as before.
            _McpServer.IncludeToolExceptionMessages = true;
            _McpServer.RateLimits.ToolCallsPerSecond = _Settings.Mcp.ToolCallsPerSecond;
            _McpServer.AuthenticationHandler = AuthenticateMcpRequestAsync;
            RegisterMcpTools();
            // AC4: a usage tool call that omits a declared required argument is a JSON-RPC invalid-params protocol
            // error (-32602), not an isError tool result. Other tools keep Voltaic's default dispatch unchanged.
            if (!Armada.Server.Mcp.McpRequiredArgumentGuard.Install(_McpServer, Armada.Server.Mcp.Tools.McpUsageTools.ProtocolRequiredArguments))
                _Logging.Warn(_Header + "MCP required-argument guard not installed; the MCP library's tools/call dispatcher could not be captured");
            // Black box resources and prompts (Voltaic resource templates and prompts; plan 8.2).
            if (_BlackBox != null) Armada.Server.Mcp.Tools.McpBlackBoxResources.Register(_McpServer, _BlackBox.Service);
            // Black box recovery runs and recommendation applies execute their recorded action through the registered
            // MCP tool handlers, as the caller.
            if (_BlackBox != null) _BlackBox.Service.ActionExecutor = new BlackBoxMcpActionExecutor(_AskActions);

            StartMcpListener();
            _Logging.Info(_Header + "MCP server started on port " + _Settings.McpPort);

            _AskTracker.Start(_TokenSource.Token);
            _Logging.Debug(_Header + "Ask Armada work tracker started");

            _RemoteTunnel.Start(_TokenSource.Token);
            _Logging.Info(_Header + "remote tunnel manager started");

            try
            {
                await _PlanningSessions.RecoverSessionsAsync(_TokenSource.Token).ConfigureAwait(false);
                _Logging.Debug(_Header + "planning session recovery completed");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "planning session recovery error: " + ex.ToString());
            }

            try
            {
                await _PlanningSessions.MaintainSessionsAsync(_TokenSource.Token).ConfigureAwait(false);
                _Logging.Debug(_Header + "planning session maintenance completed");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "planning session maintenance error: " + ex.ToString());
            }

            try
            {
                await _VesselImportService.RecoverAsync(_TokenSource.Token).ConfigureAwait(false);
                _Logging.Debug(_Header + "vessel import recovery completed");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "vessel import recovery error: " + ex.ToString());
            }

            try
            {
                await _ObjectiveRefinementSessions.RecoverSessionsAsync(_TokenSource.Token).ConfigureAwait(false);
                _Logging.Debug(_Header + "objective refinement session recovery completed");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "objective refinement session recovery error: " + ex.ToString());
            }

            try
            {
                await _ObjectiveRefinementSessions.MaintainSessionsAsync(_TokenSource.Token).ConfigureAwait(false);
                _Logging.Debug(_Header + "objective refinement session maintenance completed");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "objective refinement session maintenance error: " + ex.ToString());
            }

            _StorageInventory.Start();
            _BlackBox?.Background.Start();
            _BlackBox?.Insights.Background.Start();
            _ModelAlertService.Start();
            _RuntimeLoginVerification?.Start();

            // Rebuild the default-on capture groups now so the
            // scheduler starts from a complete picture (with randomized initial due times).
            try
            {
                await _UsageCaptureScheduler.RebuildAsync(_TokenSource.Token).ConfigureAwait(false);
                if (_Settings.UsageCapture.EffectiveEnabled)
                    _Logging.Debug(_Header + "usage capture scheduler started with " + _UsageCaptureScheduler.Groups().Count + " group(s)");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "usage capture scheduler startup error: " + ex.ToString());
            }

            // Start health check loop
            _HealthCheckTask = HealthCheckLoopAsync(_TokenSource.Token);
            admiralService.StartDispatcher(_TokenSource.Token);
            // Usage capture runs on its own loop: captures must stay fresh even while a health check is busy, because
            // captain selection treats stale usage as unknown.
            _UsageCaptureTask = UsageCaptureLoopAsync(_TokenSource.Token);
        }

        /// <summary>
        /// Stop the Admiral server.
        /// </summary>
        public void Stop()
        {
            _Logging.Info(_Header + "stopping");
            try
            {
                if (_App?.IsListening == true)
                    _App.Stop();
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "REST API stop error: " + ex.ToString());
            }
            // Stop Admiral-local subprocesses; Harbor-owned missions survive and are reattached on startup.
            // Runs before the token is cancelled and the database is disposed (it needs both).
            try
            {
                _Admiral?.StopAllAgentProcessesAsync().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error stopping agent processes on shutdown: " + ex.ToString());
            }

            // In-process hosts and tests may start another Admiral before this process exits. Release local
            // append handles now (especially on Windows), without stopping their Harbor-owned agents.
            _AgentLifecycle?.DetachHarborMissions();

            // Keep the Harbors' last minute of heartbeat samples.
            try
            {
                _HarborMetricsRecorder?.FlushAsync(CancellationToken.None).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error writing Harbor link samples on shutdown: " + ex.Message);
            }

            try
            {
                _RuntimeLoginVerification?.StopAsync().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error stopping runtime login verification: " + ex.Message);
            }

            _VesselHealthService?.Dispose();
            try
            {
                _BlackBox?.Background.StopAsync().GetAwaiter().GetResult();
                _BlackBox?.Insights.Background.StopAsync().GetAwaiter().GetResult();
                _ModelAlertService?.StopAsync().GetAwaiter().GetResult();
                _BlackBox?.Dispose();
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error stopping the black box on shutdown: " + ex.Message);
            }
            _TokenSource.Cancel();
            _AskTracker?.Stop();
            _PushNotifications?.Dispose();
            _FleetActionRunner?.Stop();
            _RemoteTunnel?.StopAsync().GetAwaiter().GetResult();
            _RemoteDashboardRelay?.DisposeAsync().GetAwaiter().GetResult();
            _McpServer?.Stop();
            _StorageInventory?.Dispose();
            _UsageSelectionConfiguration?.Dispose();
            _Database?.Dispose();
            _TelemetryHost?.Dispose();
            _UsagePricing?.Dispose();
            OnStopping?.Invoke();
        }

        /// <summary>
        /// Every REST route registered on the Admiral's web server as "METHOD template" (static and parameter routes in
        /// both routing groups). Used by the authorization coverage test to prove every route has a declared requirement.
        /// </summary>
        /// <returns>Registered route keys.</returns>
        public List<string> GetRegisteredRestRoutes()
        {
            List<string> routes = new List<string>();
            if (_App == null) return routes;
            foreach (WatsonWebserver.Core.Routing.RoutingGroup group in new WatsonWebserver.Core.Routing.RoutingGroup[] { _App.Routes.PreAuthentication, _App.Routes.PostAuthentication })
            {
                foreach (WatsonWebserver.Core.Routing.StaticRoute route in group.Static.GetAll())
                    routes.Add(route.Method.ToString().ToUpperInvariant() + " " + (route.Path.Length > 1 ? route.Path.TrimEnd('/') : route.Path));
                foreach (WatsonWebserver.Core.Routing.ParameterRoute route in group.Parameter.GetAll())
                    routes.Add(route.Method.ToString().ToUpperInvariant() + " " + route.Path);
            }

            return routes;
        }

        /// <summary>
        /// Every REST route registered on the Admiral's web server with its OpenAPI metadata (summary, tags, request and
        /// response type names). Used by the API surface generator (docs/API_SURFACE_1.0.md) and the API contract test.
        /// </summary>
        /// <returns>Route descriptors in registration order.</returns>
        public List<RestRouteDescriptor> GetRestRouteDescriptors()
        {
            List<RestRouteDescriptor> routes = new List<RestRouteDescriptor>();
            if (_App == null) return routes;
            foreach (WatsonWebserver.Core.Routing.RoutingGroup group in new WatsonWebserver.Core.Routing.RoutingGroup[] { _App.Routes.PreAuthentication, _App.Routes.PostAuthentication })
            {
                foreach (WatsonWebserver.Core.Routing.StaticRoute route in group.Static.GetAll())
                    routes.Add(RestRouteDescriptor.From(route.Method.ToString().ToUpperInvariant(), route.Path.Length > 1 ? route.Path.TrimEnd('/') : route.Path, route.OpenApiMetadata));
                foreach (WatsonWebserver.Core.Routing.ParameterRoute route in group.Parameter.GetAll())
                    routes.Add(RestRouteDescriptor.From(route.Method.ToString().ToUpperInvariant(), route.Path, route.OpenApiMetadata));
            }

            return routes;
        }

        #endregion

        #region Private-Methods

        private void SeedBundledBatteryPacks(BatteryPackCatalog catalog)
        {
            // A managed battery directory (Evaluation.BatteryDirectory or ARMADA_BATTERY_DIR, which the server image sets
            // under the data directory) is writable and survives upgrades; fill it with the bundled packs it lacks.
            string? target = catalog.ResolveExplicitDirectory();
            if (target == null) return;
            BatteryPackSeedResult seed = BatteryPackSeeder.Seed(BatteryPackCatalog.BundledDirectory(), target);
            if (seed.SkippedReason != null)
            {
                string message = _Header + "battery packs not seeded into " + target + ": " + seed.SkippedReason;
                if (seed.SkippedReason.StartsWith("Cannot", StringComparison.Ordinal)) _Logging.Warn(message);
                else _Logging.Info(message);
                return;
            }

            _Logging.Info(_Header + "battery directory " + target + ": seeded " + seed.Added.Count + " bundled pack(s)"
                + (seed.Added.Count > 0 ? " (" + String.Join(", ", seed.Added) + ")" : "")
                + ", kept " + seed.Preserved.Count + " existing, " + seed.Retired.Count + " deleted by an operator");
            foreach (string failure in seed.Failed)
                _Logging.Warn(_Header + "could not seed battery pack " + failure + " (the directory must be writable by the Admiral's user)");
        }

        private void StartMcpListener()
        {
            // McpHttpServer.StartAsync binds its HttpListener synchronously and then loops accepting requests, so the
            // returned task is already faulted (or completed) when the bind failed, for example because the port is in
            // use. Running it unobserved on a background task used to swallow that failure: the Admiral logged "MCP
            // server started" and ran without MCP. Fail startup instead, the same way a REST bind failure does.
            Task listen;
            try
            {
                listen = _McpServer.StartAsync(_TokenSource.Token);
            }
            catch (Exception ex) when (ex is System.Net.HttpListenerException || ex is System.Net.Sockets.SocketException || ex is InvalidOperationException)
            {
                throw new ListenerBindException("MCP", _Settings.Rest.Hostname, _Settings.McpPort, "MCP server could not listen on " + _Settings.Rest.Hostname + ":" + _Settings.McpPort + ": " + ex.Message, ex);
            }

            if (listen.IsCompleted)
            {
                Exception? cause = listen.Exception?.GetBaseException();
                throw new ListenerBindException("MCP", _Settings.Rest.Hostname, _Settings.McpPort, "MCP server could not listen on " + _Settings.Rest.Hostname + ":" + _Settings.McpPort + ": "
                    + (cause != null ? cause.Message : "the listener stopped immediately"), cause);
            }

            _McpListenTask = listen.ContinueWith(t =>
            {
                if (t.IsFaulted && !_TokenSource.IsCancellationRequested)
                {
                    _Logging.Warn(_Header + "MCP listener on port " + _Settings.McpPort + " stopped: " + t.Exception?.GetBaseException().ToString());
                }
            }, TaskScheduler.Default);
        }

        /// <summary>
        /// Mark every route listed in <see cref="Armada.Core.ApiSurface.ExperimentalSurface"/> in the OpenAPI document: the
        /// summary gets the experimental prefix and the route gets the Experimental tag.
        /// </summary>
        private void MarkExperimentalRoutes()
        {
            foreach (WatsonWebserver.Core.Routing.RoutingGroup group in new WatsonWebserver.Core.Routing.RoutingGroup[] { _App.Routes.PreAuthentication, _App.Routes.PostAuthentication })
            {
                foreach (WatsonWebserver.Core.Routing.StaticRoute route in group.Static.GetAll())
                    MarkExperimentalRoute(route.Method.ToString(), route.Path.Length > 1 ? route.Path.TrimEnd('/') : route.Path, route.OpenApiMetadata);
                foreach (WatsonWebserver.Core.Routing.ParameterRoute route in group.Parameter.GetAll())
                    MarkExperimentalRoute(route.Method.ToString(), route.Path, route.OpenApiMetadata);
            }
        }

        private static void MarkExperimentalRoute(string method, string template, OpenApiRouteMetadata? metadata)
        {
            if (metadata == null) return;
            string? replacement = Armada.Core.ApiSurface.DeprecatedSurface.RouteReplacement(method, template);
            if (replacement != null)
            {
                metadata.Deprecated = true;
                metadata.Summary = Armada.Core.ApiSurface.DeprecatedSurface.Mark(metadata.Summary, replacement);
            }

            if (!Armada.Core.ApiSurface.ExperimentalSurface.IsExperimentalRoute(method, template)) return;
            metadata.Summary = Armada.Core.ApiSurface.ExperimentalSurface.Mark(metadata.Summary);
            if (metadata.Tags == null) metadata.Tags = new List<string>();
            if (!metadata.Tags.Contains(Armada.Core.ApiSurface.ExperimentalSurface.Tag)) metadata.Tags.Add(Armada.Core.ApiSurface.ExperimentalSurface.Tag);
        }

        /// <summary>
        /// Resolve the route template Watson will dispatch this request to (static routes first, then parameter routes,
        /// mirroring Watson's own order), or null when the request falls through to the default route (dashboard files).
        /// </summary>
        private string? ResolveRegisteredRouteTemplate(HttpContextBase ctx)
        {
            string requestPath = ctx.Request.Url.RawWithoutQuery ?? "/";
            string normalizedPath = ctx.Request.Url.NormalizedRawWithoutQuery ?? requestPath;
            foreach (WatsonWebserver.Core.Routing.RoutingGroup group in new WatsonWebserver.Core.Routing.RoutingGroup[] { _App.Routes.PreAuthentication, _App.Routes.PostAuthentication })
            {
                if (group.Static.MatchNormalized(ctx.Request.Method, normalizedPath, out WatsonWebserver.Core.Routing.StaticRoute staticRoute) != null && staticRoute != null)
                    return staticRoute.Path;
                if (group.Parameter.Match(ctx.Request.Method, requestPath, out System.Collections.Specialized.NameValueCollection _, out WatsonWebserver.Core.Routing.ParameterRoute parameterRoute) != null && parameterRoute != null)
                    return parameterRoute.Path;
            }

            return null;
        }

        /// <summary>
        /// Enforce the declared requirement of the route this request will reach. Undeclared routes fail closed to
        /// AdminOnly. Sends 401/403 and ends the request when the caller is not authorized.
        /// </summary>
        private async Task AuthorizeRegisteredRouteAsync(HttpContextBase ctx)
        {
            if (ctx.Request.Method == WatsonWebserver.Core.HttpMethod.OPTIONS) return;

            // Retired whole-collection routes answer 410 Gone with the paged replacement, before a parameter route such as
            // GET /api/v1/signals/{id} could take the request (DEPRECATION.md, Removed).
            Armada.Core.ApiSurface.RetiredRouteMatch? retired = Armada.Core.ApiSurface.RetiredSurface.Match(ctx.Request.Method.ToString(), ctx.Request.Url.RawWithoutQuery);
            if (retired != null)
            {
                ApplyCorsHeaders(ctx);
                ctx.Response.StatusCode = 410;
                ctx.Response.ContentType = "application/json";
                ApiErrorResponse gone = new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = Armada.Core.ApiSurface.RetiredSurface.GoneMessage(retired) };
                await ctx.Response.Send(_App.Serializer.SerializeJson(gone, false)).ConfigureAwait(false);
                return;
            }

            string? template = ResolveRegisteredRouteTemplate(ctx);
            if (template == null) return;

            string method = ctx.Request.Method.ToString().ToUpperInvariant();
            AuthorizationRequirement requirement;
            if (!RouteAuthorizationRegistry.TryGetByTemplate(method, template, out AuthorizationRequirement? declared) || declared == null)
            {
                _Logging.Warn(_Header + "route " + method + " " + template + " has no declared authorization requirement; treating it as AdminOnly");
                requirement = new AuthorizationRequirement("Undeclared", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);
            }
            else
            {
                requirement = declared;
            }

            if (requirement.Level == PermissionLevel.NoAuthRequired) return;

            // A client address locked out after repeated failed authentications cannot present a guessable credential
            // (bearer token, API key) until the lockout ends.
            if (AuthRoutes.PresentsGuessableCredential(ctx))
            {
                TimeSpan? retryAfter = _LoginRateLimiter.CheckAddress(AuthRoutes.ClientAddress(ctx));
                if (retryAfter != null)
                {
                    ApiErrorResponse limited = AuthRoutes.TooManyAttempts(ctx, retryAfter.Value);
                    ApplyCorsHeaders(ctx);
                    ctx.Response.ContentType = "application/json";
                    await ctx.Response.Send(_App.Serializer.SerializeJson(limited, false)).ConfigureAwait(false);
                    return;
                }
            }

            AuthContext auth = await AuthenticateRequestAsync(ctx).ConfigureAwait(false);
            if (!_AuthorizationService.IsAuthorized(auth, requirement))
            {
                ctx.Response.StatusCode = auth.IsAuthenticated ? 403 : 401;
                ctx.Response.ContentType = "application/json";
                ApiErrorResponse denied = new ApiErrorResponse
                {
                    Error = auth.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                    Message = auth.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                };
                await ctx.Response.Send(_App.Serializer.SerializeJson(denied, false)).ConfigureAwait(false);
                return;
            }
        }

        private async Task<AuthContext> AuthenticateRequestAsync(WatsonWebserver.Core.HttpContextBase ctx)
        {
            // The central authorization check in PreRouting authenticates once per request; route handlers reuse it.
            if (_RequestAuthContexts.TryGetValue(ctx, out AuthContext? cached) && cached != null) return cached;

            string? authHeader = ctx.Request.Headers.Get("Authorization");
            string? tokenHeader = ctx.Request.Headers.Get("X-Token");
            string? apiKeyHeader = ctx.Request.Headers.Get("X-Api-Key");
            AuthContext result = await _AuthenticationService.AuthenticateAsync(authHeader, tokenHeader, apiKeyHeader).ConfigureAwait(false);
            if (!result.IsAuthenticated && (!String.IsNullOrEmpty(authHeader) || !String.IsNullOrEmpty(apiKeyHeader)))
                _LoginRateLimiter?.RecordAddressFailure(AuthRoutes.ClientAddress(ctx));

            // Thread-scoped Ask Armada tokens and mission-scoped captain tokens are minted for a captain's MCP connection
            // only; never accept them on REST.
            if (!String.IsNullOrEmpty(result.AskThreadId) || !String.IsNullOrEmpty(result.MissionId)) result = new AuthContext();
            _RequestAuthContexts.Remove(ctx);
            _RequestAuthContexts.Add(ctx, result);
            return result;
        }

        private static bool IsDashboardWebSocketUpgrade(HttpContextBase ctx)
        {
            string path = ctx.Request.Url.RawWithoutQuery ?? String.Empty;
            if (!String.Equals(path.TrimEnd('/'), "/ws", StringComparison.OrdinalIgnoreCase)) return false;
            string? upgrade = ctx.Request.Headers.Get("Upgrade");
            return !String.IsNullOrEmpty(upgrade) && upgrade.IndexOf("websocket", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private async Task<AuthenticationResult> AuthenticateMcpRequestAsync(System.Net.HttpListenerRequest request)
        {
            // MCP is authenticated by default (Decision D2). A presented credential must be valid; its tenant, user, and
            // role claims flow into the tool handlers through Voltaic's ambient RpcCallContext so MCP tools are scoped
            // per caller, matching the REST API. A request with no credential is accepted only when
            // Mcp.AllowUnauthenticatedLoopback is on, the MCP listener is bound to a loopback hostname, and the caller
            // connects from loopback; it then runs as the default tenant's tenant admin (the local Claude Code setup).
            string? authHeader = request.Headers["Authorization"];
            string? tokenHeader = request.Headers["X-Token"];
            string? apiKeyHeader = request.Headers["X-Api-Key"];
            bool presented = !String.IsNullOrEmpty(authHeader) || !String.IsNullOrEmpty(tokenHeader) || !String.IsNullOrEmpty(apiKeyHeader);

            if (presented)
            {
                string? address = request.RemoteEndPoint?.Address?.ToString();
                bool guessable = !String.IsNullOrEmpty(authHeader) || !String.IsNullOrEmpty(apiKeyHeader);
                if (guessable)
                {
                    TimeSpan? retryAfter = _LoginRateLimiter?.CheckAddress(address);
                    if (retryAfter != null)
                    {
                        string seconds = LoginRateLimiter.ToRetryAfterSeconds(retryAfter.Value);
                        AuthenticationResult limited = new AuthenticationResult
                        {
                            IsAuthenticated = false,
                            StatusCode = 429,
                            ErrorMessage = "Too many failed attempts; try again in " + seconds + " seconds"
                        };
                        limited.Headers["Retry-After"] = seconds;
                        return limited;
                    }
                }

                AuthContext? ctx = null;
                try
                {
                    ctx = await _AuthenticationService.AuthenticateAsync(authHeader, tokenHeader, apiKeyHeader).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "MCP caller authentication error: " + ex.Message);
                }

                if (ctx == null || !ctx.IsAuthenticated || String.IsNullOrEmpty(ctx.UserId))
                {
                    if (guessable) _LoginRateLimiter?.RecordAddressFailure(address);
                    return AuthenticationResult.BearerChallenge(null, "invalid_token", "Invalid or expired credential", "Invalid or expired credential.");
                }

                AuthenticationResult result = new AuthenticationResult { IsAuthenticated = true, Principal = ctx.UserId };
                result.Claims = new Dictionary<string, string>
                {
                    ["tenantId"] = ctx.TenantId ?? String.Empty,
                    ["userId"] = ctx.UserId ?? String.Empty,
                    ["isAdmin"] = ctx.IsAdmin ? "true" : "false",
                    ["isTenantAdmin"] = ctx.IsTenantAdmin ? "true" : "false",
                    ["authMethod"] = ctx.AuthMethod ?? "Mcp"
                };

                // A thread-scoped token marks every tool call of this request as an Ask Armada thread call, which
                // the tool gate turns into a proposal unless the tool is read-only or the thread auto-approves.
                if (!String.IsNullOrEmpty(ctx.AskThreadId)) result.Claims["askThreadId"] = ctx.AskThreadId!;

                // A mission-scoped token marks the caller as that mission's captain (O-20 / O-04).
                if (!String.IsNullOrEmpty(ctx.MissionId)) result.Claims["missionId"] = ctx.MissionId!;
                return result;
            }

            if (IsUnauthenticatedMcpAllowed(request.RemoteEndPoint?.Address))
                return new AuthenticationResult { IsAuthenticated = true };

            return AuthenticationResult.BearerChallenge(null, null, null, "Authentication required: present Authorization: Bearer <token>, X-Token, or X-Api-Key. Unauthenticated MCP is allowed only on a loopback-bound listener with Mcp.AllowUnauthenticatedLoopback enabled.");
        }

        /// <summary>
        /// Whether an MCP request without credentials is accepted: Mcp.AllowUnauthenticatedLoopback is on, the listener
        /// hostname is loopback, and the remote address is loopback.
        /// </summary>
        /// <param name="remoteAddress">Caller address.</param>
        /// <returns>True when allowed.</returns>
        internal bool IsUnauthenticatedMcpAllowed(System.Net.IPAddress? remoteAddress)
        {
            if (!_Settings.Mcp.AllowUnauthenticatedLoopback) return false;
            if (!DefaultCredentialService.IsLoopbackHostname(_Settings.Rest.Hostname)) return false;
            return remoteAddress != null && System.Net.IPAddress.IsLoopback(remoteAddress);
        }

        private async Task EnforceDefaultCredentialPolicyAsync()
        {
            DefaultCredentialService defaults = new DefaultCredentialService(_Database, _Logging);
            await defaults.ApplyInitialAdminPasswordAsync(Environment.GetEnvironmentVariable(DefaultCredentialService.InitialAdminPasswordEnvironmentVariable)).ConfigureAwait(false);
            await defaults.RetireDefaultBearerTokenAsync().ConfigureAwait(false);

            List<string> inUse = await defaults.GetDefaultsInUseAsync().ConfigureAwait(false);
            if (inUse.Count == 0) return;

            string summary = String.Join("; ", inUse);
            if (DefaultCredentialService.IsLoopbackHostname(_Settings.Rest.Hostname))
            {
                _Logging.Warn(_Header + "default credentials are in use (" + summary + "); change the admin password before exposing this Admiral beyond localhost");
                return;
            }

            if (_Settings.AllowDefaultCredentialsOnNetwork)
            {
                _Logging.Warn(_Header + "listening on non-loopback hostname " + _Settings.Rest.Hostname + " with default credentials in use (" + summary + ") because AllowDefaultCredentialsOnNetwork is set");
                return;
            }

            string message =
                "Refusing to listen on non-loopback hostname '" + _Settings.Rest.Hostname + "' while default credentials are in use (" + summary + "). " +
                "Set the " + DefaultCredentialService.InitialAdminPasswordEnvironmentVariable + " environment variable (first start), or start on localhost and change the admin password " +
                "(dashboard or PUT /api/v1/account/password), or set AllowDefaultCredentialsOnNetwork to true to accept the risk.";
            _Logging.Warn(_Header + message);
            throw new UnsafeListenerConfigurationException(message, _Settings.Rest.Hostname);
        }

        private void EnsureLocalSecrets()
        {
            bool generatedApiKey = false;
            bool generatedSessionKey = false;

            if (String.IsNullOrEmpty(_Settings.ApiKey))
            {
                _Settings.ApiKey = "ak_" + Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");
                generatedApiKey = true;
            }

            if (String.IsNullOrEmpty(_Settings.SessionTokenEncryptionKey))
            {
                // A new SessionTokenService with no key generates a random one; persist it so tokens survive restarts.
                _Settings.SessionTokenEncryptionKey = new SessionTokenService().GetKeyBase64();
                generatedSessionKey = true;
            }

            // Settings built in code (no file) are only written when secrets were generated, as before. Settings loaded
            // from a file are always written back, so properties added by an upgrade appear in it with their defaults.
            bool loadedFromFile = !String.IsNullOrEmpty(_Settings.SettingsFilePath);
            if (!generatedApiKey && !generatedSessionKey && !loadedFromFile) return;

            try
            {
                bool written = _Settings.WriteBack();
                if (generatedApiKey) _Logging.Info(_Header + "generated local API key for CLI authentication and saved to settings");
                if (generatedSessionKey) _Logging.Info(_Header + "generated session token encryption key and saved to settings");
                if (written) _Logging.Info(_Header + "settings file " + _Settings.EffectiveSettingsFilePath + " rewritten with every current setting; the previous file is kept as a backup");
            }
            catch (Exception ex)
            {
                if (generatedApiKey || generatedSessionKey)
                    _Logging.Warn(_Header + "generated local secrets but could not persist settings (sign-ins will not survive a restart): " + ex.ToString());
                else
                    _Logging.Warn(_Header + "could not rewrite settings file " + _Settings.EffectiveSettingsFilePath + " with current settings: " + ex.Message);
            }
        }

        private async Task SeedSyntheticAdminAsync()
        {
            _Logging.Debug(_Header + "seeding synthetic admin identity for API key");

            // Create system tenant if not exists
            TenantMetadata? existingTenant = await _Database.Tenants.ReadAsync(ArmadaConstants.SystemTenantId).ConfigureAwait(false);
            if (existingTenant == null)
            {
                TenantMetadata systemTenant = new TenantMetadata();
                systemTenant.Id = ArmadaConstants.SystemTenantId;
                systemTenant.Name = ArmadaConstants.SystemTenantName;
                systemTenant.IsProtected = true;
                await _Database.Tenants.CreateAsync(systemTenant).ConfigureAwait(false);
            }

            // Create system user if not exists
            UserMaster? existingUser = await _Database.Users.ReadByIdAsync(ArmadaConstants.SystemUserId).ConfigureAwait(false);
            if (existingUser == null)
            {
                UserMaster systemUser = new UserMaster();
                systemUser.Id = ArmadaConstants.SystemUserId;
                systemUser.TenantId = ArmadaConstants.SystemTenantId;
                systemUser.Email = ArmadaConstants.SystemUserEmail;
                // The system identity backs the local API key only; password login is refused for it, and its stored
                // password is a random value nobody knows.
                systemUser.PasswordSha256 = UserMaster.ComputePasswordHash(Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
                systemUser.IsAdmin = true;
                systemUser.IsTenantAdmin = true;
                systemUser.IsProtected = true;
                await _Database.Users.CreateAsync(systemUser).ConfigureAwait(false);
            }

            _Logging.Debug(_Header + "synthetic admin identity ready");
        }

        private void RegisterRoutes()
        {
            Func<WatsonWebserver.Core.HttpContextBase, Task<AuthContext>> authenticate = AuthenticateRequestAsync;

            // Authentication & identity
            new AuthRoutes(_SessionTokenService, _AuthenticationService, _Database, _Settings, _JsonOptions, new DefaultCredentialService(_Database, _Logging), _LoginRateLimiter)
                .Register(_App, authenticate, _AuthorizationService);

            // Tenants, users, credentials
            new TenantRoutes(_Database, _JsonOptions) { BlackBoxHooks = _BlackBox?.Hooks }
                .Register(_App, authenticate, _AuthorizationService);

            // Status, health, doctor, settings, server control
            RebuildSlotManager slotManager = new RebuildSlotManager(Path.Combine(_Settings.DataDirectory, "bin"), retentionCount: _Settings.RebuildSlotRetentionCount);
            ServerRebuildService rebuildService = new ServerRebuildService(_Database, _Settings, slotManager, new LocalHostCommandExecutor(), _Logging, () => Stop(), _HarborConnectionManager);
            new StatusRoutes(_Database, _Settings, _Admiral, () => Stop(), _StartUtc, _JsonOptions, _Logging, slotManager, rebuildService, _RemoteTunnel.GetStatus, _RemoteTunnel.ReloadAsync, () => RestartOverride?.Invoke())
            {
                RuntimeLogins = _RuntimeLoginAccess,
                BlackBox = _BlackBox,
                UsageSelectionConfiguration = _UsageSelectionConfiguration,
                RuntimeLoginsChanged = settings => Armada.Runtimes.Logins.RuntimeLoginHost.Configure(settings, _Settings.DataDirectory),
                OnWeathertopSettingsChanged = () => _UsagePricing?.Reconfigure(),
                OnUsageCaptureSettingsChanged = async () =>
                {
                    _UsageCapture.Invalidate();
                    await _UsageCaptureScheduler.RebuildAsync().ConfigureAwait(false);
                }
            }
                .Register(_App, authenticate, _AuthorizationService);

            new StorageRoutes(_StorageInventory, _JsonOptions).Register(_App, authenticate, _AuthorizationService);

            // Fleets
            new FleetRoutes(_Database, EmitEventAsync, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Vessels
            VesselContextService vesselContextService = new VesselContextService(_Database, _RuntimeFactory, _Docks, _PromptTemplateService, _Logging);
            vesselContextService.LaunchRouter = _LaunchRouter;
            vesselContextService.PlaceDockAsync = _AgentLifecycle.ResolveDockPlacementAsync;
            new VesselRoutes(_Database, _VesselReadinessService, _LandingPreviewService, EmitEventAsync, _JsonOptions, _Docks, vesselContextService, _Git, _Settings, _VesselService, _ManualLandingReconciler, _VesselHosts, _Admiral)
                { BlackBox = _BlackBox?.Capture, BlackBoxHooks = _BlackBox?.Hooks }
                .Register(_App, authenticate, _AuthorizationService);

            // Vessel import (bulk onboarding)
            new VesselImportRoutes(_VesselImportService, _FleetCategorizationService, _Logging)
                .Register(_App, authenticate, _AuthorizationService);

            // Workspace
            new WorkspaceRoutes(_Database, _Workspace, _JsonOptions, _VesselHosts)
                .Register(_App, authenticate, _AuthorizationService);

            // Workflow profiles
            new WorkflowProfileRoutes(_Database, _WorkflowProfileService, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Project profiles
            new ProjectProfileRoutes(_Database, _ProjectProfileService, _PromptTemplateService, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Skills directory
            new SkillRoutes(_Database, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Ask Armada assistant
            new AskRoutes(_CaptainChat, _JsonOptions, _AskThreads, _AskTurns, _AskActions)
                .Register(_App, authenticate, _AuthorizationService);

            // Needs-you inbox
            new InboxRoutes(new InboxService(_Database, _Logging, _Settings), _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // CLI tool permissions (requests, decisions, rules, captain and thread policies)
            new CliPermissionRoutes(_CliPermissions, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Stage outcomes and failure-cause rules
            new StageOutcomeRoutes(_StageOutcomeAccess, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Handoff artifacts (one per stage attempt, delivered to the next stage within a budget)
            new HandoffArtifactRoutes(new HandoffArtifactAccessService(_Database))
                .Register(_App, authenticate, _AuthorizationService);

            // Stage submissions (plans, verdicts and results submitted through the submit tools)
            new StageSubmissionRoutes(new StageSubmissionAccessService(_Database, _Logging, _Settings.Concurrency.MaxHierarchyDepth))
                .Register(_App, authenticate, _AuthorizationService);

            // Evaluate (probe-only Quick model probes) and its runs
            new ModelProbeRoutes(_ModelProbeAccess, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Model profiles (the model as served, with immutable revisions; advisory)
            new ModelProfileRoutes(_ModelProfileAccess, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Model alerts (scorecard thresholds crossed, with suggested actions; advisory)
            new ModelAlertRoutes(_ModelAlertAccess, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Fixture battery packs and runs
            new BatteryRoutes(_BatteryAccess, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Pipeline reliability: mission attempt history, reliability summary, acceptance gate reports
            new ReliabilityRoutes(new ReliabilityAccessService(_Database, new GateReportStore(_Settings.DataDirectory)), _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Push notification devices (mobile apps)
            new PushRoutes(_PushDevices, _PushNotifications!, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Objectives
            new ObjectiveRoutes(_ObjectiveService, _GitHubIntegrationService)
                .Register(_App, authenticate, _AuthorizationService);

            new ObjectiveRefinementRoutes(_Database, _ObjectiveRefinementSessions, _ObjectiveService, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Environments
            new EnvironmentRoutes(_EnvironmentService)
                .Register(_App, authenticate, _AuthorizationService);

            // Model endpoints (embedding/inference)
            new ModelEndpointRoutes(_ModelEndpointService)
                .Register(_App, authenticate, _AuthorizationService);

            new MemoryRoutes(new MemoryService(_Database, _Logging))
                .Register(_App, authenticate, _AuthorizationService);

            // Harbors (host runners)
            new HarborRoutes(_HarborService, _HarborConnectionManager, _Database, _HarborMetricsService, _HarborJobControl)
                .Register(_App, authenticate, _AuthorizationService);

            // Structured check runs
            new CheckRunRoutes(_Database, _CheckRunService, _GitHubIntegrationService, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Releases
            new ReleaseRoutes(_ReleaseService, _ObjectiveService, _GitHubIntegrationService)
                .Register(_App, authenticate, _AuthorizationService);

            // Deployments
            new DeploymentRoutes(_DeploymentService, _ObjectiveService, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Incidents
            new IncidentRoutes(_IncidentService, _ObjectiveService)
                .Register(_App, authenticate, _AuthorizationService);

            // Runbooks
            new RunbookRoutes(_RunbookService)
                .Register(_App, authenticate, _AuthorizationService);

            // Request history
            new RequestHistoryRoutes(_Database, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Token usage
            new UsageRoutes(_UsageAccess, _JsonOptions).Register(_App, authenticate, _AuthorizationService);
            new CaptainSelectionRoutes(new CaptainSelectionAccessService(_Database, _MissionService, _Settings), _JsonOptions).Register(_App, authenticate, _AuthorizationService);
            new RuntimeLoginRoutes(_RuntimeLoginAccess, new CaptainSelectionAccessService(_Database, _MissionService, _Settings), _JsonOptions).Register(_App, authenticate, _AuthorizationService);
            new TokenUsageRoutes(_Database, _JsonOptions, _UsagePricing)
                .Register(_App, authenticate, _AuthorizationService);

            // Cross-entity history
            new HistoryRoutes(_HistoricalTimelineService)
                .Register(_App, authenticate, _AuthorizationService);

            // Voyages
            new VoyageRoutes(_Database, _Admiral, EmitEventAsync, _WebSocketHub, _Logging, _ObjectiveService, _JsonOptions, _MissionService)
                .Register(_App, authenticate, _AuthorizationService);

            // Mission tree, waits and concurrency reports
            new ConcurrencyRoutes(_Database).Register(_App, authenticate, _AuthorizationService);

            // Missions
            new MissionRoutes(_Database, _Admiral, _MissionService, _Settings, _Git, _LandingService, _LandingPreviewService, _GitHubIntegrationService, EmitEventAsync, _MissionLanding.HandleMissionCompleteAsync, _WebSocketHub, _Logging, _JsonOptions)
                { MissionActivityLookup = _AgentLifecycle.MissionActivity.Get, DockHosts = new DockHostResolver(_Git, _Logging, _HarborConnectionManager), BlackBox = _BlackBox?.Capture, BlackBoxHooks = _BlackBox?.Hooks }
                .Register(_App, authenticate, _AuthorizationService);

            // Black box prevention, forensics and operations reads. Registered before BlackBoxRoutes so the literal
            // /api/v1/blackbox/recovery-stats is matched before GET /api/v1/blackbox/{id}.
            if (_BlackBox != null) new BlackBoxInsightRoutes(_BlackBox.Insights.Service).Register(_App, authenticate, _AuthorizationService);

            // Mission and voyage black box
            new BlackBoxRoutes(_BlackBox?.Service, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Captains
            new CaptainRoutes(_Database, _Admiral, _Settings, _AgentLifecycle, _CaptainTools, EmitEventAsync, _JsonOptions, _PlanningSessions, _ObjectiveRefinementSessions)
            {
                HarborUpdates = new CaptainHarborUpdateResolver(_Database, _HarborConnectionManager),
                RuntimeLogins = _RuntimeLoginAccess,
                OnUsageCaptureConfigurationChanged = async () =>
                {
                    _UsageCapture.Invalidate();
                    await _UsageCaptureScheduler.RebuildAsync().ConfigureAwait(false);
                }
            }
                .Register(_App, authenticate, _AuthorizationService);

            // Runtime helpers
            new RuntimeRoutes(_Logging, new MuxHostResolver(_Settings, _Database, () => _HarborConnectionManager, _Logging), AdmiralRuntimeDetector)
                .Register(_App, authenticate, _AuthorizationService);

            // Planning sessions
            new PlanningSessionRoutes(_Database, _PlanningSessions, _ObjectiveService, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Docks
            new DockRoutes(_Database, _Docks, EmitEventAsync, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Signals
            new SignalRoutes(_Database, EmitEventAsync, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Events
            new EventRoutes(_Database, EmitEventAsync, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Merge queue
            new MergeQueueRoutes(_Database, _MergeQueue, EmitEventAsync, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Background jobs
            new Routes.JobRoutes(_Database, _JobService)
                .Register(_App, authenticate, _AuthorizationService);

            // Fleet actions and runs
            new FleetActionRoutes(_FleetActionService, _JsonOptions, _Logging)
                .Register(_App, authenticate, _AuthorizationService);

            // Vessel health
            new VesselHealthRoutes(_VesselHealthService)
                .Register(_App, authenticate, _AuthorizationService);

            // Vessel cleanup inventory and garbage collection
            new VesselCleanupRoutes(_Database, new VesselCleanupService(_Database, _Settings, _Docks, new DockHostResolver(_Git, _Logging, _HarborConnectionManager), _Logging))
                .Register(_App, authenticate, _AuthorizationService);

            // Prompt templates
            new PromptTemplateRoutes(_Database, _PromptTemplateService, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Playbooks
            new PlaybookRoutes(_Database, _Logging, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Personas
            new PersonaRoutes(_Database, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Pipelines
            new PipelineRoutes(_Database, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);

            // Backup & restore
            new BackupRoutes(_Database, _Settings, _JsonOptions)
                .Register(_App, authenticate, _AuthorizationService);
        }

        private void InitializeDashboard()
        {
            // Check for explicit DashboardPath setting
            if (!String.IsNullOrEmpty(_Settings.DashboardPath))
            {
                string path = _Settings.DashboardPath;
                if (!Path.IsPathRooted(path))
                    path = Path.Combine(_Settings.DataDirectory, path);

                if (Directory.Exists(path))
                {
                    Dashboard.StaticFileHandler.SetExternalPath(path);
                    _Logging.Debug(_Header + "dashboard serving from external path: " + path);
                    return;
                }
                else
                {
                    _Logging.Warn(_Header + "configured DashboardPath not found: " + path + ", trying auto-detection");
                }
            }

            // Auto-detect: check for a 'dashboard' directory in the data directory
            string dashboardInData = Path.Combine(_Settings.DataDirectory, "dashboard");
            if (Directory.Exists(dashboardInData) && File.Exists(Path.Combine(dashboardInData, "index.html")))
            {
                Dashboard.StaticFileHandler.SetExternalPath(dashboardInData);
                _Logging.Debug(_Header + "dashboard auto-detected at: " + dashboardInData);
                return;
            }

            // Auto-detect: check next to the server executable. Assembly.Location is empty in a single-file publish
            // (the packaged servers), where the application base directory is the executable's folder.
            string assemblyLocation = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string? exeDir = !String.IsNullOrEmpty(assemblyLocation)
                ? Path.GetDirectoryName(assemblyLocation)
                : AppContext.BaseDirectory;
            if (!String.IsNullOrEmpty(exeDir))
            {
                string dashboardNextToExe = Path.Combine(exeDir, "dashboard");
                if (Directory.Exists(dashboardNextToExe) && File.Exists(Path.Combine(dashboardNextToExe, "index.html")))
                {
                    Dashboard.StaticFileHandler.SetExternalPath(dashboardNextToExe);
                    _Logging.Debug(_Header + "dashboard auto-detected at: " + dashboardNextToExe);
                    return;
                }
            }

            // Fallback: use embedded wwwroot resources (legacy dashboard, not the React dashboard)
            _Logging.Debug(_Header + "using embedded legacy dashboard because no external React dashboard was found");
        }

        private static void ApplyCorsHeaders(HttpContextBase ctx)
        {
            if (!ctx.Response.Headers.AllKeys.Contains("Access-Control-Allow-Origin"))
                ctx.Response.Headers.Add("Access-Control-Allow-Origin", "*");
            if (!ctx.Response.Headers.AllKeys.Contains("Access-Control-Allow-Methods"))
                ctx.Response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, PUT, DELETE, PATCH, OPTIONS");
            if (!ctx.Response.Headers.AllKeys.Contains("Access-Control-Allow-Headers"))
                ctx.Response.Headers.Add("Access-Control-Allow-Headers", "Content-Type, X-Api-Key, X-Token, Authorization");
            if (!ctx.Response.Headers.AllKeys.Contains("Access-Control-Expose-Headers"))
                ctx.Response.Headers.Add("Access-Control-Expose-Headers", "Retry-After");
        }

        private async Task CaptureRequestHistoryAsync(HttpContextBase ctx)
        {
            try
            {
                string route = ctx.Request.Url.RawWithoutQuery ?? String.Empty;
                if (!_RequestHistoryCapture.ShouldCapture(route)) return;

                AuthContext? auth = null;
                _RequestAuthContexts.TryGetValue(ctx, out auth);

                RequestHistoryCaptureInput input = new RequestHistoryCaptureInput
                {
                    Method = ctx.Request.Method.ToString().ToUpperInvariant(),
                    Route = route,
                    RouteTemplate = route,
                    QueryString = ExtractQueryString(ctx),
                    StatusCode = ctx.Response.StatusCode,
                    DurationMs = Math.Round(ctx.Timestamp.TotalMs ?? 0, 2),
                    RequestSizeBytes = ctx.Request.ContentLength,
                    ResponseSizeBytes = ctx.Response.ContentLength,
                    RequestContentType = ctx.Request.ContentType,
                    ResponseContentType = ctx.Response.ContentType,
                    ClientIp = ctx.Request.Source?.IpAddress?.ToString(),
                    CorrelationId = ctx.Request.Headers.Get("X-Correlation-Id") ?? ctx.Request.Headers.Get("X-Request-Id"),
                    RequestHeaders = ExtractHeaders(ctx.Request.Headers),
                    ResponseHeaders = ExtractHeaders(ctx.Response.Headers),
                    RequestBodyText = ReadBodySnapshot(ctx.Request.ContentType, ctx.Request.ContentLength, () => ctx.Request.DataAsString),
                    ResponseBodyText = ReadBodySnapshot(ctx.Response.ContentType, ctx.Response.ContentLength, () => ctx.Response.DataAsString)
                };

                RequestHistoryRecord record = _RequestHistoryCapture.BuildRecord(auth, input);
                await _Database.RequestHistory.CreateAsync(record.Entry, record.Detail, _TokenSource.Token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "request history capture error: " + ex.ToString());
            }
        }

        private static Dictionary<string, string?> ExtractHeaders(System.Collections.Specialized.NameValueCollection headers)
        {
            // The captured header map is bounded (RequestHistoryCaptureInput, MaxConfigItems): past the limit the rest are
            // counted in an explicit marker entry instead of being kept.
            Dictionary<string, string?> results = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            int omitted = 0;
            foreach (string? key in headers.AllKeys)
            {
                if (String.IsNullOrWhiteSpace(key)) continue;
                if (results.Count >= CollectionLimits.MaxConfigItems - 1 && !results.ContainsKey(key))
                {
                    omitted++;
                    continue;
                }
                results[key] = headers.Get(key);
            }
            if (omitted > 0) results[_OmittedHeadersKey] = omitted.ToString(System.Globalization.CultureInfo.InvariantCulture);
            return results;
        }

        private const string _OmittedHeadersKey = "X-Armada-Omitted-Headers";

        private string? ReadBodySnapshot(string? contentType, long contentLength, Func<string?> reader)
        {
            int maxPreviewBytes = Math.Max(_Settings.RequestHistoryMaxBodyBytes * 4, _Settings.RequestHistoryMaxBodyBytes);
            if (contentLength > maxPreviewBytes && !IsTextualContent(contentType)) return null;
            if (contentLength > maxPreviewBytes && String.IsNullOrWhiteSpace(contentType)) return null;

            try
            {
                return reader();
            }
            catch
            {
                return null;
            }
        }

        private static bool IsTextualContent(string? contentType)
        {
            if (String.IsNullOrWhiteSpace(contentType)) return true;
            return contentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
                || contentType.Contains("json", StringComparison.OrdinalIgnoreCase)
                || contentType.Contains("xml", StringComparison.OrdinalIgnoreCase)
                || contentType.Contains("javascript", StringComparison.OrdinalIgnoreCase)
                || contentType.Contains("x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase);
        }

        private static string? ExtractQueryString(HttpContextBase ctx)
        {
            string? rawWithQuery = ctx.Request.Url.RawWithQuery;
            int idx = !String.IsNullOrWhiteSpace(rawWithQuery) ? rawWithQuery.IndexOf('?') : -1;
            if (!String.IsNullOrWhiteSpace(rawWithQuery) && idx >= 0)
            {
                if (idx == rawWithQuery.Length - 1) return null;
                return rawWithQuery.Substring(idx + 1);
            }

            object? url = ctx.Request.Url;
            string? reflectedUrlQuery = ExtractQueryStringFromObject(url);
            if (!String.IsNullOrWhiteSpace(reflectedUrlQuery))
                return reflectedUrlQuery;

            return ExtractQueryStringFromObject(ctx.Request);
        }

        private static string? ExtractQueryStringFromObject(object? source)
        {
            if (source == null) return null;

            Type type = source.GetType();

            foreach (string propertyName in new[] { "Querystring", "QueryString", "Query" })
            {
                System.Reflection.PropertyInfo? property = type.GetProperty(propertyName);
                if (property == null) continue;

                object? value = property.GetValue(source);
                string? serialized = SerializeQueryValue(value);
                if (!String.IsNullOrWhiteSpace(serialized))
                    return serialized;
            }

            return null;
        }

        private static string? SerializeQueryValue(object? value)
        {
            if (value == null) return null;

            if (value is string stringValue)
            {
                if (String.IsNullOrWhiteSpace(stringValue)) return null;
                return stringValue.StartsWith('?') ? stringValue.Substring(1) : stringValue;
            }

            if (value is System.Collections.Specialized.NameValueCollection nameValueCollection)
            {
                List<string> parts = new List<string>();
                foreach (string? key in nameValueCollection.AllKeys)
                {
                    if (String.IsNullOrWhiteSpace(key)) continue;
                    string? itemValue = nameValueCollection.Get(key);
                    parts.Add(String.IsNullOrEmpty(itemValue)
                        ? Uri.EscapeDataString(key)
                        : Uri.EscapeDataString(key) + "=" + Uri.EscapeDataString(itemValue));
                }

                return parts.Count > 0 ? String.Join("&", parts) : null;
            }

            if (value is System.Collections.IDictionary dictionary)
            {
                List<string> parts = new List<string>();
                foreach (System.Collections.DictionaryEntry entry in dictionary)
                {
                    if (entry.Key == null) continue;
                    string key = entry.Key.ToString() ?? String.Empty;
                    if (String.IsNullOrWhiteSpace(key)) continue;

                    string? itemValue = entry.Value?.ToString();
                    parts.Add(String.IsNullOrEmpty(itemValue)
                        ? Uri.EscapeDataString(key)
                        : Uri.EscapeDataString(key) + "=" + Uri.EscapeDataString(itemValue));
                }

                return parts.Count > 0 ? String.Join("&", parts) : null;
            }

            if (value is System.Collections.IEnumerable enumerable)
            {
                List<string> parts = new List<string>();
                foreach (object? item in enumerable)
                {
                    if (item == null) continue;

                    Type itemType = item.GetType();
                    System.Reflection.PropertyInfo? keyProperty = itemType.GetProperty("Key");
                    System.Reflection.PropertyInfo? valueProperty = itemType.GetProperty("Value");
                    if (keyProperty == null || valueProperty == null) continue;

                    string? key = keyProperty.GetValue(item)?.ToString();
                    if (String.IsNullOrWhiteSpace(key)) continue;

                    string? itemValue = valueProperty.GetValue(item)?.ToString();
                    parts.Add(String.IsNullOrEmpty(itemValue)
                        ? Uri.EscapeDataString(key)
                        : Uri.EscapeDataString(key) + "=" + Uri.EscapeDataString(itemValue));
                }

                return parts.Count > 0 ? String.Join("&", parts) : null;
            }

            return null;
        }

        /// <summary>
        /// Default route used when no other route matches. Serves the static dashboard
        /// assets, the SPA index fallback, and a JSON 404 for anything else.
        /// </summary>
        private async Task DashboardDefaultRouteAsync(HttpContextBase ctx)
        {
            UrlPathCanonicalizationResult canonical = UrlPathCanonicalizer.Canonicalize(ctx.Request.Url.RawWithoutQuery);

            // Redirect root to dashboard
            if (String.IsNullOrEmpty(ctx.Request.Url.RawWithoutQuery) || (canonical.Success && canonical.Segments.Count == 0))
            {
                ctx.Response.StatusCode = 302;
                ctx.Response.Headers.Add("Location", "/dashboard");
                await ctx.Response.Send().ConfigureAwait(false);
                return;
            }

            // Serve dashboard static files
            if (canonical.StartsWithSegments("dashboard"))
            {
                if (Dashboard.StaticFileHandler.TryGetFile(canonical.Path, out byte[] content, out string contentType))
                {
                    ctx.Response.ContentType = contentType;
                    await ctx.Response.Send(content).ConfigureAwait(false);
                    return;
                }

                // SPA fallback: serve index.html for unmatched dashboard routes
                // (React router handles client-side routing)
                if (Dashboard.StaticFileHandler.TryGetIndex(out byte[] indexContent, out string indexType))
                {
                    ctx.Response.ContentType = indexType;
                    await ctx.Response.Send(indexContent).ConfigureAwait(false);
                    return;
                }
            }

            // Also serve /img/* and /assets/* at root level for the React dashboard
            // (Vite builds reference assets from root, not /dashboard/)
            if (canonical.Segments.Count > 1 && (canonical.StartsWithSegments("assets") || canonical.StartsWithSegments("img")))
            {
                string dashPath = "/dashboard" + canonical.Path;
                if (Dashboard.StaticFileHandler.TryGetFile(dashPath, out byte[] assetContent, out string assetType))
                {
                    ctx.Response.ContentType = assetType;
                    await ctx.Response.Send(assetContent).ConfigureAwait(false);
                    return;
                }
            }

            // 404 for everything else
            ctx.Response.StatusCode = 404;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.Send(_App.Serializer.SerializeJson(new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }, false)).ConfigureAwait(false);
        }

        /// <summary>
        /// Adapts Armada's JsonElement-based tool handler to Voltaic's RpcParameters-based
        /// RegisterTool signature, so the tool handlers themselves do not need to change.
        /// </summary>
        private void RegisterAdaptedTool(string name, string description, object inputSchema, Func<System.Text.Json.JsonElement?, Task<object>> handler)
        {
            // Every tool goes through the Ask Armada gate: calls made with a thread-scoped token become proposals unless
            // read-only or auto-approved; all other calls run unchanged. The original handler is kept for in-process
            // execution of approved proposals and quick actions.
            handler = AuthorizeMcpTool(name, handler);
            handler = _AskActions.WrapTool(name, handler);
            lock (_RegisteredMcpToolsLock)
            {
                _RegisteredMcpTools.Add(name);
                _RegisteredMcpToolDescriptors.Add(new CaptainToolSummary
                {
                    Name = name,
                    Description = description,
                    InputSchemaJson = System.Text.Json.JsonSerializer.Serialize(inputSchema),
                    RegistrationSource = "Armada MCP"
                });
            }
            _McpArguments.Declare(name, inputSchema);
            _McpServer.RegisterTool(name, description, inputSchema, async (RpcParameters? parameters, CancellationToken callToken) =>
            {
                System.Text.Json.JsonElement? args = null;
                if (parameters != null && parameters.HasValue && !string.IsNullOrEmpty(parameters.RawJson))
                {
                    using System.Text.Json.JsonDocument doc = System.Text.Json.JsonDocument.Parse(parameters.RawJson);
                    args = doc.RootElement.Clone();
                }

                // The call's token (cancelled when the client cancels or drops the call) flows to handlers that wait,
                // such as cli_permission_prompt. Set inside this async lambda, so it never leaks to the caller's flow.
                McpToolHelpers.SetCallToken(callToken);
                // An argument no tool declares is refused (UnknownArgument), and a typed tool error is sent with isError
                // true; see McpToolCallAdapter.
                McpToolError? unknown = _McpArguments.RejectUnknownArguments(name, args, out string? ignored);
                if (unknown != null) return Armada.Server.Mcp.McpToolCallAdapter.ToTransportResult(unknown);
                if (ignored != null) _Logging.Warn(_Header + "MCP tool " + name + " was called with argument " + ignored + ", which it does not declare");
                try
                {
                    return Armada.Server.Mcp.McpToolCallAdapter.ToTransportResult(await handler(args).ConfigureAwait(false));
                }
                catch (CollectionLimitExceededException limit)
                {
                    // A collection over its limit is a typed InvalidArgument (Code CollectionLimitExceeded), never a
                    // generic tool failure.
                    return Armada.Server.Mcp.McpToolCallAdapter.ToTransportResult(McpToolError.FromException(limit));
                }
            });
        }

        /// <summary>
        /// Wrap a tool handler with its declared requirement from <see cref="McpToolAuthorizationRegistry"/>, checked
        /// against the caller of each call (the MCP request's credential, the loopback default context, or the Ask
        /// Armada caller an approved proposal runs as). Undeclared tools fail closed to AdminOnly. A refused call returns
        /// <see cref="McpToolError"/> with <see cref="McpToolErrorCodeEnum.Forbidden"/>.
        /// </summary>
        private Func<System.Text.Json.JsonElement?, Task<object>> AuthorizeMcpTool(string name, Func<System.Text.Json.JsonElement?, Task<object>> handler)
        {
            if (!McpToolAuthorizationRegistry.TryGet(name, out AuthorizationRequirement? _))
                _Logging.Warn(_Header + "MCP tool " + name + " has no declared authorization requirement; treating it as AdminOnly");
            AuthorizationRequirement requirement = McpToolAuthorizationRegistry.GetOrDefault(name);

            return async (System.Text.Json.JsonElement? args) =>
            {
                AuthContext caller = McpToolHelpers.ResolveCallerContext();
                if (!_AuthorizationService.IsAuthorized(caller, requirement)
                    && !await McpMissionScope.AllowsAsync(_Database, caller, name, args).ConfigureAwait(false))
                {
                    string needed = requirement.Level == PermissionLevel.AdminOnly
                        ? "an admin credential"
                        : requirement.Level == PermissionLevel.TenantAdmin ? "a tenant admin or admin credential" : "an authenticated caller";
                    // A typed refusal (ErrorCode Forbidden), like every other tool error, so clients and the Ask
                    // Armada executor branch on the code rather than the message text.
                    return McpToolError.Forbidden("Tool " + name + " requires " + needed + ".");
                }

                return await handler(args).ConfigureAwait(false);
            };
        }

        private void RegisterMcpTools()
        {
            McpToolRegistrar.RegisterAll(
                RegisterAdaptedTool,
                _Database,
                _Admiral,
                _Settings,
                _Git,
                _MergeQueue,
                _Docks,
                _LandingService,
                _CheckRunService,
                _ObjectiveService,
                _PlanningSessions,
                _ObjectiveRefinementSessions,
                _ReleaseService,
                _DeploymentService,
                _RunbookService,
                () => Stop(),
                async (captainId) =>
                {
                    Captain? captain = await _Database.Captains.ReadAsync(captainId).ConfigureAwait(false);
                    if (captain != null)
                        await _AgentLifecycle.HandleStopAgentAsync(captain).ConfigureAwait(false);
                },
                _AgentLifecycle,
                _PromptTemplateService,
                _Logging,
                _CaptainTools,
                _ModelEndpointService,
                _HarborService,
                _VesselService,
                _VesselImportService,
                _FleetActionService,
                _VesselHealthService,
                _FleetCategorizationService,
                null,
                _CliPermissions,
                _AskThreads,
                _AskTurns,
                _AskActions,
                _MissionService,
                _HarborJobControl,
                _StageOutcomeAccess,
                _ModelProbeAccess,
                _BatteryAccess,
                _BlackBox?.Service,
                _BlackBox?.Capture,
                _BlackBox?.Hooks,
                _BlackBox?.Insights.Service,
                _ModelProfileAccess,
                _ModelAlertAccess,
                _UsageAccess,
                _UsageSelectionConfiguration,
                EmitEventAsync,
                _WebSocketHub,
                _RuntimeLoginAccess);
        }

        /// <summary>
        /// Resolve a model-endpoint id to a usable inference endpoint (enabled, Inference-kind), or null.
        /// Shared by the runtime factory (in-process captains) and the lifecycle handler (Harbor-delegated
        /// captains, whose endpoint is shipped in the launch).
        /// </summary>
        /// <param name="endpointId">Model-endpoint identifier.</param>
        /// <returns>The endpoint, or null when missing, disabled, or not an Inference endpoint.</returns>
        private Armada.Core.Models.ModelEndpoint? ResolveInferenceEndpoint(string endpointId)
        {
            if (String.IsNullOrEmpty(endpointId)) return null;
            try
            {
                Armada.Core.Models.ModelEndpoint? endpoint = _Database.ModelEndpoints.ReadAsync(endpointId).GetAwaiter().GetResult();
                if (endpoint == null || !endpoint.Enabled || endpoint.Kind != Armada.Core.Enums.ModelEndpointKindEnum.Inference) return null;
                return endpoint;
            }
            catch
            {
                return null;
            }
        }

        private async Task NotifyRuntimeLoginAsync(RuntimeLogin login, string message)
        {
            // The verification service has already recorded the typed event (runtime_login.signed_out or .expiring) with
            // the login's tenant and user; this only pushes a sign-out to devices and broadcasts the event to live clients.
            // The service calls this with a sign-out only when the login is SignedOut or Expired, and with an expiry
            // warning only while it is SignedIn (N-1).
            string eventType = RuntimeLoginVerificationService.NotificationEventType(login);
            if (eventType == RuntimeLoginVerificationService.SignedOutEventType) _PushNotifications?.OnRuntimeLoginSignedOut(login);
            try
            {
                _WebSocketHub?.BroadcastToTenant(login.TenantId, eventType, message, new { entityType = "runtime_login", entityId = login.Id });
                await _RemoteTunnel.PublishEventAsync(eventType, new { message = message, entityType = "runtime_login", entityId = login.Id }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error broadcasting " + eventType + " for " + login.Id + ": " + ex.Message);
            }
        }

        private Task EmitEventAsync(string eventType, string message,
            string? entityType = null, string? entityId = null,
            string? captainId = null, string? missionId = null,
            string? vesselId = null, string? voyageId = null)
        {
            return EmitEventCoreAsync(eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId, null, null);
        }

        /// <summary>
        /// Record and broadcast <c>mission.status_changed</c> with the new and previous status as typed fields (event
        /// Payload JSON and WebSocket <c>status</c> / <c>previousStatus</c>), not only in the message text.
        /// </summary>
        private Task EmitMissionStatusChangedAsync(Mission mission, MissionStatusEnum? previousStatus, string message)
        {
            MissionStatusChangedPayload payload = new MissionStatusChangedPayload();
            payload.Status = mission.Status;
            payload.PreviousStatus = previousStatus;
            return EmitEventCoreAsync("mission.status_changed", message, "mission", mission.Id, mission.CaptainId, mission.Id, mission.VesselId, mission.VoyageId, payload, null);
        }

        private async Task EmitEventCoreAsync(string eventType, string message,
            string? entityType, string? entityId,
            string? captainId, string? missionId,
            string? vesselId, string? voyageId,
            MissionStatusChangedPayload? statusPayload,
            object? payload)
        {
            try
            {
                ArmadaEvent evt = new ArmadaEvent(eventType, message);
                evt.EntityType = entityType;
                evt.EntityId = entityId;
                evt.CaptainId = captainId;
                evt.MissionId = missionId;
                evt.VesselId = vesselId;
                evt.VoyageId = voyageId;
                if (statusPayload != null) evt.Payload = System.Text.Json.JsonSerializer.Serialize(statusPayload, _JsonOptions);
                else if (payload != null) evt.Payload = System.Text.Json.JsonSerializer.Serialize(payload, payload.GetType(), _JsonOptions);
                await _Database.Events.CreateAsync(evt).ConfigureAwait(false);

                // Broadcast to the WebSocket clients of the entity's tenant
                if (_WebSocketHub != null)
                {
                    string? tenantId = await ResolveEventTenantAsync(entityType, entityId, captainId, missionId, vesselId, voyageId).ConfigureAwait(false);
                    object data = statusPayload == null
                        ? (object)new
                        {
                            entityType = entityType,
                            entityId = entityId,
                            captainId = captainId,
                            missionId = missionId,
                            vesselId = vesselId,
                            voyageId = voyageId
                        }
                        : new
                        {
                            entityType = entityType,
                            entityId = entityId,
                            captainId = captainId,
                            missionId = missionId,
                            vesselId = vesselId,
                            voyageId = voyageId,
                            status = statusPayload.Status.ToString(),
                            previousStatus = statusPayload.PreviousStatus?.ToString()
                        };
                    _WebSocketHub.BroadcastToTenant(tenantId, eventType, message, data);
                }

                await _RemoteTunnel.PublishEventAsync(eventType, new
                {
                    message = message,
                    entityType = entityType,
                    entityId = entityId,
                    captainId = captainId,
                    missionId = missionId,
                    vesselId = vesselId,
                    voyageId = voyageId
                }).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error emitting event: " + ex.ToString());
            }
        }

        private async Task<string?> ResolveEventTenantAsync(string? entityType, string? entityId, string? captainId, string? missionId, string? vesselId, string? voyageId)
        {
            try
            {
                if (!String.IsNullOrEmpty(missionId))
                {
                    Mission? mission = await _Database.Missions.ReadAsync(missionId).ConfigureAwait(false);
                    if (!String.IsNullOrEmpty(mission?.TenantId)) return mission!.TenantId;
                }

                if (!String.IsNullOrEmpty(voyageId))
                {
                    Voyage? voyage = await _Database.Voyages.ReadAsync(voyageId).ConfigureAwait(false);
                    if (!String.IsNullOrEmpty(voyage?.TenantId)) return voyage!.TenantId;
                }

                if (!String.IsNullOrEmpty(vesselId))
                {
                    Vessel? vessel = await _Database.Vessels.ReadAsync(vesselId).ConfigureAwait(false);
                    if (!String.IsNullOrEmpty(vessel?.TenantId)) return vessel!.TenantId;
                }

                if (!String.IsNullOrEmpty(captainId))
                {
                    Captain? captain = await _Database.Captains.ReadAsync(captainId).ConfigureAwait(false);
                    if (!String.IsNullOrEmpty(captain?.TenantId)) return captain!.TenantId;
                }

                if (!String.IsNullOrEmpty(entityId))
                {
                    string type = (entityType ?? String.Empty).ToLowerInvariant();
                    if (type == "fleet")
                    {
                        Fleet? fleet = await _Database.Fleets.ReadAsync(entityId).ConfigureAwait(false);
                        return fleet?.TenantId;
                    }

                    if (type == "dock")
                    {
                        Dock? dock = await _Database.Docks.ReadAsync(entityId).ConfigureAwait(false);
                        return dock?.TenantId;
                    }

                    if (type == "signal")
                    {
                        Signal? signal = await _Database.Signals.ReadAsync(entityId).ConfigureAwait(false);
                        return signal?.TenantId;
                    }

                    if (type == "merge-entry" || type == "merge_entry" || type == "mergeentry")
                    {
                        MergeEntry? entry = await _Database.MergeEntries.ReadAsync(entityId).ConfigureAwait(false);
                        return entry?.TenantId;
                    }

                    if (type == "planning-session")
                    {
                        PlanningSession? session = await _Database.PlanningSessions.ReadAsync(entityId).ConfigureAwait(false);
                        return session?.TenantId;
                    }
                }
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "event tenant resolution failed: " + ex.Message);
            }

            return null;
        }

        // Usage capture scheduler: rebuild the groups and start the due captures. Every attempt is its own dedicated
        // UsageProbe job, never a captain launch slot or state change. The tick is unconditional: a tick that observes the
        // switch turned off invalidates the generation and cancels the probes it still has in flight, which a call skipped
        // while capture is disabled could never do.
        private async Task UsageCaptureLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(_Settings.HeartbeatIntervalSeconds * 1000, token).ConfigureAwait(false);
                    await _UsageCaptureScheduler.TickAsync(token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { break; }
                catch (Exception usageEx) { _Logging.Warn(_Header + "usage capture scheduling error: " + usageEx.Message); }
            }
        }

        private async Task HealthCheckLoopAsync(CancellationToken token)
        {
            // Waits a previous server run left open end at this restart; the next evaluation opens fresh ones.
            try
            {
                int closed = await _Admiral.CloseInterruptedWaitsAsync(token).ConfigureAwait(false);
                if (closed > 0) _Logging.Info(_Header + "closed " + closed + " mission wait interval(s) left open by the previous run");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "closing interrupted mission waits failed: " + ex.Message);
            }

            // Reset captains left in Working state with dead processes from previous server run
            try
            {
                await _Admiral.CleanupStaleCaptainsAsync(token).ConfigureAwait(false);
                _Logging.Debug(_Header + "startup stale captain cleanup completed");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "startup stale captain cleanup error: " + ex.ToString());
            }

            // Cancel Armada checks left Running by the previous process. Their command died with that process.
            try
            {
                await _CheckRunService.CancelInterruptedRunsAsync(_StartUtc, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "startup interrupted-check cancellation error: " + ex.Message);
            }

            // Run an immediate health check on startup to dispatch any pending missions
            try
            {
                await _Admiral.HealthCheckAsync(token).ConfigureAwait(false);
                await _DeploymentService.MonitorRolloutWindowsAsync(token).ConfigureAwait(false);
                _Logging.Debug(_Header + "startup health check completed");
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "startup health check error: " + ex.ToString());
            }

            while (!token.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(_Settings.HeartbeatIntervalSeconds * 1000, token).ConfigureAwait(false);
                    await _Admiral.HealthCheckAsync(token).ConfigureAwait(false);
                    await _DeploymentService.MonitorRolloutWindowsAsync(token).ConfigureAwait(false);

                    // Drive the merge queue so auto-enqueued entries land without a manual trigger.
                    try { await _MergeQueue.ProcessQueueAsync(token).ConfigureAwait(false); }
                    catch (Exception mqEx) { _Logging.Warn(_Header + "merge queue processing error: " + mqEx.Message); }

                    // Harbor metrics: links closed past the reconnect grace become disconnects; idle minute samples are written.
                    try { await _HarborMetricsRecorder.SweepAsync(token).ConfigureAwait(false); }
                    catch (Exception harborEx) when (!(harborEx is OperationCanceledException)) { _Logging.Warn(_Header + "harbor metrics sweep error: " + harborEx.Message); }

                    // Reap background jobs whose worker died so they do not hang in Running.
                    try { await _JobService.MaintainAsync(token).ConfigureAwait(false); }
                    catch (Exception jobEx) { _Logging.Warn(_Header + "job maintenance error: " + jobEx.Message); }

                    // Vessel health schedule: start an evaluation per tenant every RepositoryHealth.IntervalMinutes
                    // (0 disables). Elapsed time is tracked from the last evaluation job, so restarts do not re-trigger.
                    try { await _VesselHealthService.RunScheduleAsync(token).ConfigureAwait(false); }
                    catch (Exception healthEx) when (!(healthEx is OperationCanceledException)) { _Logging.Warn(_Header + "vessel health schedule error: " + healthEx.Message); }

                    // Autonomous mission recovery: classify failures, open/link incidents, dispatch bounded
                    // rescue missions, and advance incidents Open -> Mitigated -> Closed from mission evidence.
                    try { await _MissionRecovery.MaintainAsync(token).ConfigureAwait(false); }
                    catch (Exception recoveryEx) { _Logging.Warn(_Header + "mission recovery error: " + recoveryEx.Message); }

                    // Fleet actions: follow Mission-run voyages and dispatch paced pending targets.
                    try { await _FleetActionRunner.SyncMissionRunsAsync(token).ConfigureAwait(false); }
                    catch (Exception fleetActionEx) when (!(fleetActionEx is OperationCanceledException)) { _Logging.Warn(_Header + "fleet action sync error: " + fleetActionEx.Message); }

                    // Run log rotation every 10 health check cycles
                    _HealthCheckCycles++;
                    if (_HealthCheckCycles % 10 == 0)
                    {
                        string captainLogDir = Path.Combine(_Settings.LogDirectory, "captains");
                        _LogRotation.RotateAllInDirectory(captainLogDir);
                        _LogRotation.RotateIfNeeded(Path.Combine(_Settings.LogDirectory, "admiral.log"));
                        await _PlanningSessions.MaintainSessionsAsync(token).ConfigureAwait(false);
                        await _ObjectiveRefinementSessions.MaintainSessionsAsync(token).ConfigureAwait(false);

                        // Sweep managed model endpoints, deduplicated by base URL, so their health status stays current.
                        try { await _ModelEndpointService.CheckHealthAllAsync(token).ConfigureAwait(false); }
                        catch (Exception epEx) { _Logging.Warn(_Header + "model endpoint health sweep error: " + epEx.Message); }
                    }

                    // Run data expiry every 100 health check cycles (100 x HeartbeatIntervalSeconds plus loop time; about 17 minutes at the default 10 s)
                    if (_HealthCheckCycles % 100 == 0)
                    {
                        // A data-expiry failure is logged and does not stop the later retention steps.
                        if (_DataExpiry != null)
                        {
                            try { _DataExpiry.RetentionDays = _Settings.DataRetentionDays; await _DataExpiry.PurgeExpiredDataAsync(token).ConfigureAwait(false); }
                            catch (Exception expiryEx) when (!(expiryEx is OperationCanceledException)) { _Logging.Warn(_Header + "data expiry error: " + expiryEx.Message); }
                        }

                        // Wait storage uses its independent concurrency retention policy on every provider.
                        try { await _Database.MissionWaitIntervals.DeleteExpiredAsync(DateTime.UtcNow.AddDays(-_Settings.Concurrency.WaitIntervalRetentionDays), token).ConfigureAwait(false); }
                        catch (Exception waitExpiryEx) when (!(waitExpiryEx is OperationCanceledException)) { _Logging.Warn(_Header + "mission wait expiry error: " + waitExpiryEx.Message); }

                        // Selection history keeps UsageSelection.DecisionRetentionDays on every provider; live and debt-bearing decisions stay.
                        try { await new CaptainSelectionRetentionService(_Database).PruneAsync(DateTime.UtcNow, _Settings.EffectiveUsageSelection.DecisionRetentionDays, token: token).ConfigureAwait(false); }
                        catch (Exception selectionExpiryEx) when (!(selectionExpiryEx is OperationCanceledException)) { _Logging.Warn(_Header + "selection history expiry error: " + selectionExpiryEx.Message); }

                        await PurgeExpiredRequestHistoryAsync(token).ConfigureAwait(false);

                        // Retention: Ask threads (archive/delete), finished jobs, finished import batches.
                        try { await _Retention.PruneAsync(token).ConfigureAwait(false); }
                        catch (Exception retentionEx) when (!(retentionEx is OperationCanceledException)) { _Logging.Warn(_Header + "retention pruning error: " + retentionEx.Message); }

                        // Fleet actions: prune finished runs older than FleetActions.RunRetentionDays.
                        try { await _FleetActionRunner.PruneExpiredRunsAsync(token).ConfigureAwait(false); }
                        catch (Exception pruneEx) when (!(pruneEx is OperationCanceledException)) { _Logging.Warn(_Header + "fleet action run pruning error: " + pruneEx.Message); }
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "health check error: " + ex.ToString());
                }
            }
        }

        private async Task<RemoteTunnelRequestResult> HandleRemoteTunnelRequestAsync(RemoteTunnelEnvelope envelope, CancellationToken token)
        {
            string method = envelope.Method?.Trim().ToLowerInvariant() ?? String.Empty;
            switch (method)
            {
                case "armada.http.request":
                case "armada.ws.open":
                case "armada.ws.message":
                case "armada.ws.close":
                    return await _RemoteDashboardRelay.HandleAsync(envelope, token).ConfigureAwait(false);
            }

            return new RemoteTunnelRequestResult
            {
                StatusCode = 404,
                ErrorCode = "unsupported_method",
                Message = "Tunnel method " + envelope.Method + " is not supported. Use generic dashboard relay methods instead."
            };
        }

        private async Task PurgeExpiredRequestHistoryAsync(CancellationToken token)
        {
            if (!_Settings.RequestHistoryEnabled || _Settings.RequestHistoryRetentionDays <= 0)
                return;

            try
            {
                int deleted = await _Database.RequestHistory.DeleteByFilterAsync(new RequestHistoryQuery
                {
                    ToUtc = DateTime.UtcNow.AddDays(-_Settings.RequestHistoryRetentionDays)
                }, token).ConfigureAwait(false);

                if (deleted > 0)
                {
                    _Logging.Debug(_Header + "purged " + deleted + " expired request history records");
                }
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "request history purge error: " + ex.ToString());
            }
        }

        #endregion
    }
}
