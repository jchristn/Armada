namespace Armada.Server
{
    using System.IO;
    using System.Runtime.CompilerServices;
    using System.Text.Json;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Database.Postgresql;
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
        public Armada.Core.BlackBox.BlackBoxRuntime? BlackBox => _Components.BlackBox;

        /// <summary>
        /// Caller-scoped runtime login access shared by REST, MCP and WebSocket. Set its <c>Operations</c> and its login
        /// service's <c>ApiKeyWriter</c> to enable host-side operations; null before the server is constructed.
        /// </summary>
        public RuntimeLoginAccessService? RuntimeLoginAccess => _Components.RuntimeLoginAccess;

        /// <summary>
        /// The relay mark and the routes refused on relayed traffic.
        /// </summary>
        internal RelayedTrafficGuard RelayedTraffic => _Components.RelayedTraffic;

        /// <summary>
        /// The service that replays the Proxy's requests and sockets to this server's own listener.
        /// </summary>
        internal RemoteDashboardRelayService RemoteDashboardRelay => _Components.RemoteDashboardRelay;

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
            get { return _Components.RuntimeFactory; }
        }

        /// <summary>
        /// Runtime login service (1.6.0): CRUD, binding, observations and renewals of runtime logins, with
        /// <c>login.changed</c> delivered over the WebSocket, API keys written on the login's host and deleted logins'
        /// host items removed. Null until the server has started. Route and MCP registrars use it.
        /// </summary>
        public RuntimeLoginService? RuntimeLogins
        {
            get { return _Components.RuntimeLogins; }
        }

        /// <summary>
        /// The Admiral service whose health check the heartbeat loop runs every HeartbeatIntervalSeconds. End-to-end
        /// tests run one health check directly instead of waiting for the next heartbeat.
        /// </summary>
        internal IAdmiralService Admiral
        {
            get { return _Components.Admiral; }
        }

        /// <summary>
        /// The database driver (tests read and seed state through the server's own driver).
        /// </summary>
        internal DatabaseDriver Database
        {
            get { return _Components.Database; }
        }

        /// <summary>
        /// The WebSocket hub (tests inspect connected clients and output queues).
        /// </summary>
        internal ArmadaWebSocketHub WebSocketHub
        {
            get { return _Components.WebSocketHub; }
        }

        /// <summary>
        /// The Harbor connection manager.
        /// </summary>
        internal HarborConnectionManager HarborConnections
        {
            get { return _Components.HarborConnectionManager; }
        }

        /// <summary>
        /// The usage capture service.
        /// </summary>
        internal Armada.Core.Services.UsageCaptureService UsageCapture
        {
            get { return _Components.UsageCapture; }
        }

        /// <summary>
        /// The usage capture scheduler.
        /// </summary>
        internal Armada.Core.Services.UsageCaptureScheduler UsageCaptureScheduler
        {
            get { return _Components.UsageCaptureScheduler; }
        }

        /// <summary>
        /// MCP tool names registered on the HTTP MCP server, in registration order (populated by <see cref="StartAsync"/>).
        /// Used by the authorization coverage test to prove every tool has a declared requirement.
        /// </summary>
        public IReadOnlyList<string> RegisteredMcpTools
        {
            get { lock (_Components.RegisteredMcpToolsLock) { return new List<string>(_Components.RegisteredMcpTools); } }
        }

        /// <summary>
        /// MCP tools registered on the HTTP MCP server with their (marked) descriptions and serialized input schemas, in
        /// registration order (populated by <see cref="StartAsync"/>). Used by the API surface generator and contract test.
        /// </summary>
        public IReadOnlyList<CaptainToolSummary> RegisteredMcpToolDescriptors
        {
            get { lock (_Components.RegisteredMcpToolsLock) { return new List<CaptainToolSummary>(_Components.RegisteredMcpToolDescriptors); } }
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
            get => _Components.AdmiralRuntimeDetector;
            set => _Components.AdmiralRuntimeDetector = value ?? throw new ArgumentNullException(nameof(AdmiralRuntimeDetector));
        }

        /// <summary>
        /// Transport for push notifications to the mobile apps. Null (the default) uses
        /// <see cref="Armada.Core.Services.Push.ExpoPushTransport"/> (the Expo Push Service). Set before
        /// <see cref="StartAsync"/>; test hosts set a double so tests never call the real service.
        /// </summary>
        public Armada.Core.Services.Push.IPushTransport? PushTransport { get; set; } = null;

        /// <summary>
        /// Makes the connectors to Slack and Microsoft Teams. Null (the default) uses the real services. Set before
        /// <see cref="StartAsync"/>; test hosts set a double so tests never call them.
        /// </summary>
        internal Armada.Core.Services.Chat.IChatConnectorFactory? ChatServices { get; set; } = null;

        /// <summary>
        /// HTTP message handler for Weathertop rate card requests. Null (the default) uses the default handler. Set before
        /// <see cref="StartAsync"/>; test hosts set a stub so tests never reach the internet.
        /// </summary>
        public System.Net.Http.HttpMessageHandler? PricingHttpHandler { get; set; } = null;

        /// <summary>
        /// Answers the release calls to GitHub instead of the network (AG-8.18 to AG-8.20), for tests. Set it before <see cref="StartAsync"/>.
        /// </summary>
        public System.Net.Http.HttpMessageHandler? GitHubHttpHandler { get; set; } = null;

        /// <summary>
        /// The Weathertop pricing service, available after <see cref="StartAsync"/>.
        /// </summary>
        public Armada.Core.Services.Pricing.UsagePricingService? UsagePricing => _Components.UsagePricing;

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
            get { return _Components.PushNotifications; }
        }

        /// <summary>
        /// The CLI permission service (populated by <see cref="StartAsync"/>); exposes the prompts in flight for
        /// diagnostics.
        /// </summary>
        public CliPermissionService? CliPermissions
        {
            get { return _Components.CliPermissions; }
        }

        #endregion

        #region Internal-Members

        /// <summary>The services and state this server composes, shared with its collaborators (R17-3.2).</summary>
        internal ArmadaServerComponents Components => _Components;

        /// <summary>JSON options for request bodies.</summary>
        internal static JsonSerializerOptions JsonOptions => _JsonOptions;

        /// <summary>The OpenAPI document and the component schemas behind it.</summary>
        internal OpenApi.OpenApiEndpoint OpenApiEndpoint => _Components.OpenApi;

        /// <summary>REST routes, authentication and the dashboard (R17-3.2).</summary>
        internal ArmadaServerRoutes Routes { get; }

        /// <summary>The web server and its request hooks (AG-1.18).</summary>
        internal ArmadaServerWeb Web { get; }

        /// <summary>MCP tools and listener (R17-3.2).</summary>
        internal ArmadaServerMcp Mcp { get; }

        /// <summary>Request history capture (R17-3.2).</summary>
        internal ArmadaServerRequestHistory RequestHistory { get; }

        /// <summary>Event recording and broadcast (R17-3.2).</summary>
        internal ArmadaServerEvents Events { get; }

        /// <summary>Startup provisioning and background loops (R17-3.2).</summary>
        internal ArmadaServerMaintenance Maintenance { get; }

        #endregion

        #region Private-Members

        private readonly ArmadaServerComponents _Components = new ArmadaServerComponents();
        private string _Header = "[ArmadaServer] ";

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
            _Components.Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Components.Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Components.Quiet = quiet;
            Routes = new ArmadaServerRoutes(this);
            Web = new ArmadaServerWeb(this);
            Mcp = new ArmadaServerMcp(this);
            RequestHistory = new ArmadaServerRequestHistory(this);
            Events = new ArmadaServerEvents(this);
            Maintenance = new ArmadaServerMaintenance(this);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start the Admiral server.
        /// </summary>
        public async Task StartAsync()
        {
            // Start the telemetry host first so instruments are observed from the very start.
            _Components.TelemetryHost = new ArmadaTelemetryHost(_Components.Logging);
            _Components.TelemetryHost.Start(_Components.Settings.Telemetry);

            // Initialize database
            _Components.Database = DatabaseDriverFactory.Create(_Components.Settings.Database, _Components.Logging);

            // On a cluster and in Compose the database starts together with the Admiral.
            if (_Components.Settings.Database.Type == DatabaseTypeEnum.Postgresql)
                await PostgresqlReadiness.WaitAsync(_Components.Settings.Database.GetConnectionString(), PostgresqlReadiness.DefaultLimit,
                    reason => _Components.Logging.Warn(_Header + "waiting for the database: " + reason)).ConfigureAwait(false);

            // An installation older than 1.7.0 is refused before anything is written. Throws UpgradeSourceTooOldException.
            await MinimumUpgradeSource.RequireAsync(_Components.Database, _Components.Settings.Database).ConfigureAwait(false);

            // Before migrating an existing database: copy it (SQLite) or warn with the dump command and, when
            // configured or on the upgrade to 2.0, refuse until a backup is confirmed (server providers). Program prints
            // what stops it and exits.
            await new MigrationBackupService(_Components.Settings, _Components.Logging).MigrateAsync(_Components.Database).ConfigureAwait(false);
            _Components.Logging.Debug(_Header + "database initialized");

            if (_Components.Settings.UniqueEmailAcrossTenants)
            {
                // 2.0.0: emails already shared across tenants keep working; the operator is told which ones.
                List<string> duplicates = await DuplicateEmailReport.FindAsync(_Components.Database).ConfigureAwait(false);
                if (duplicates.Count > 0)
                    _Components.Logging.Warn(_Header + "UniqueEmailAcrossTenants is on but " + duplicates.Count + (duplicates.Count >= DuplicateEmailReport.MaxReported ? " or more" : "")
                        + " email(s) belong to users in more than one tenant: " + String.Join(", ", duplicates));
            }

            // Credentials: the driver got the installation's master key before it migrated.
            _Components.Secrets = _Components.Database.Secrets ?? throw new InvalidOperationException("The database driver has no secret protector.");
            _Components.Credentials = new CredentialService(_Components.Database, _Components.Secrets);
            _Components.Elevation = new ElevationService(_Components.Settings.Access);
            _Components.AccountChanges = new AccountChangeService(_Components.Database, _Components.Settings, _Components.Logging)
            {
                OnChanged = evt => _Components.WebSocketHub?.BroadcastAccountChangedFromOutside(evt)
            };
            ServerVaultWiring.Wire(_Components);
            await ServerVaultWiring.StartAsync(_Components).ConfigureAwait(false);
            Maintenance.WriteSettingsBack();
            _Components.FirstCredential = new FirstCredentialService(_Components.Database, _Components.Logging, _Components.Settings.DataDirectory);
            await Maintenance.EnsureFirstCredentialAsync().ConfigureAwait(false);

            // Initialize services
            _Components.UsageSelectionConfiguration = new UsageSelectionConfigurationService(_Components.Settings, _Components.Database, _Components.Logging, enforcementAvailable: true);
            await _Components.UsageSelectionConfiguration.RecordRecoveryAsync().ConfigureAwait(false);
            _Components.Git = new GitService(_Components.Logging);
            IDockService dockService = new DockService(_Components.Logging, _Components.Database, _Components.Settings, _Components.Git);
            _Components.Docks = dockService;
            ICaptainService captainService = new CaptainService(_Components.Logging, _Components.Database, _Components.Settings, _Components.Git, dockService);
            // Prompt template service must be created before MissionService so it can resolve templates
            _Components.PromptTemplateService = new PromptTemplateService(_Components.Database, _Components.Logging);

            IDefinitionOfDoneGate definitionOfDoneGate = new DefinitionOfDoneGate(_Components.Logging);
            MissionService missionService = new MissionService(_Components.Logging, _Components.Database, _Components.Settings, dockService, captainService, _Components.PromptTemplateService, _Components.Git, definitionOfDoneGate);
            // One transition path for every mission status change (RS-3.5): it broadcasts mission.status_changed and settles voyages.
            _Components.Transitions = missionService.Transitions;
            _Components.Transitions.StatusChanged = (mission, previous, message) => Events.EmitMissionStatusChangedAsync(mission, previous, message);
            if (captainService is CaptainService transitionCaptains) transitionCaptains.Transitions = _Components.Transitions;
            _Components.MissionService = missionService;

            // Mission and voyage black box: one runtime shared by capture sites, background loops and every surface.
            Armada.Core.BlackBox.DatabaseBlackBoxEventSink blackBoxEvents = new Armada.Core.BlackBox.DatabaseBlackBoxEventSink(_Components.Database, _Components.Logging);
            blackBoxEvents.OnEmitted = (evt, payload) =>
            {
                _Components.WebSocketHub?.BroadcastToTenant(evt.TenantId, evt.EventType, evt.Message, payload);
                return Task.CompletedTask;
            };
            _Components.BlackBox = Armada.Core.BlackBox.BlackBoxRuntime.Create(_Components.Database, _Components.Settings, _Components.Logging, new BuildIdentityBlackBoxVersionProvider(), blackBoxEvents);
            _Components.OrganizationTree = new OrganizationTreeService(_Components.Database);
            _Components.Employees = new EmployeeService(_Components.Database, _Components.OrganizationTree);
            _Components.Offices = new OfficeService(_Components.Database);
            _Components.Employees.OnEmployeeChanged = change =>
            {
                _Components.Offices.OnOfficeChanged?.Invoke(change.EmployeeId);
                _Components.WebSocketHub?.BroadcastEmployeeChange(change);
            };
            _Components.RunHeartbeat = new RunHeartbeat(_Components.Database, _Components.Logging);
            _Components.Authority = new Armada.Core.Services.Authority.AuthorityService(_Components.Database) { LineagePeople = new Armada.Core.Services.Authority.RecordedLineagePeople(_Components.Database), Usage = new Armada.Core.Services.Authority.RecordedAuthorityUsage(_Components.Database), Settings = _Components.Settings, AuthorityLimit = new Armada.Core.Services.Triggers.TriggerAuthorityLimit(_Components.Database) };
            _Components.Containment = new Armada.Core.Services.Containment.ContainmentService(_Components.Database, _Components.Settings, () => _Components.HarborConnectionManager?.ReadHosts() ?? new List<Armada.Core.Services.Containment.ContainmentHarbor>());
            _Components.AuthorityGrants = new Armada.Core.Services.Authority.AuthorityGrantService(_Components.Database, _Components.Authority) { Containment = _Components.Containment };
            _Components.EmployeeSeeds = new EmployeeSeedService(_Components.Database, _Components.Employees, _Components.Logging);
            _Components.TenantProvisioning = new TenantProvisioningService(_Components.Database, _Components.Settings, _Components.Logging) { EmployeeSeeds = _Components.EmployeeSeeds };
            _Components.TenantExports = new TenantExportService(_Components.Database, _Components.Settings, _Components.Logging);
            _Components.TenantPurge = new TenantPurgeService(_Components.Database, _Components.Settings, _Components.Logging) { BlackBoxHooks = _Components.BlackBox.Hooks, Exports = _Components.TenantExports };
            _Components.TenantSweeper = new TenantLifecycleSweeper(_Components.Database, _Components.TenantPurge, _Components.TenantExports, _Components.Logging);
            missionService.BlackBox = _Components.BlackBox.Capture;

            // Artifacts share the black box's redactor and storage targets (AG-6.9); a scratch workspace is seeded from them.
            _Components.Artifacts = new ArtifactService(_Components.Database, _Components.Settings, _Components.Logging, _Components.BlackBox.Redactor, _Components.BlackBox.Stores)
            {
                OnEvent = evt => _Components.WebSocketHub?.BroadcastToTenant(evt.TenantId, evt.EventType, evt.Message, evt)
            };
            missionService.ScratchWorkspaces.Artifacts = _Components.Artifacts;
            missionService.ArtifactLookup = _Components.Artifacts;
            _Components.ScratchWorkspaces = missionService.ScratchWorkspaces;
            IVoyageService voyageService = new VoyageService(_Components.Logging, _Components.Database);
            // R17-3.1: the host services the Admiral asks (process tracking, landing, notifications, login verification,
            // tunnel status). Their targets are built later in startup, so each adapter resolves its target per call.
            AdmiralHosts admiralHosts = new AdmiralHosts
            {
                Processes = new ServerAgentProcessMonitor(() => _Components.AgentLifecycle, () => _Components.HarborConnectionManager),
                Landing = new ServerLandingHost(() => _Components.MissionLanding, () => _Components.LandingReconciler, () => _Components.LandingService),
                Notifications = new ServerAdmiralNotifications(() => _Components.MissionLanding, () => _Components.PushNotifications, () => _Components.WebSocketHub),
                LoginVerifier = new ServerCaptainLoginVerifier(() => _Components.RuntimeLoginVerification),
                RemoteTunnel = new ServerRemoteTunnelStatusSource(() => _Components.RemoteTunnel)
            };
            AdmiralService admiralService = new AdmiralService(_Components.Logging, _Components.Database, _Components.Settings, captainService, missionService, voyageService, dockService, admiralHosts);
            admiralService.Transitions = _Components.Transitions;
            // Dispatch returns once a mission is admitted; dock provisioning and launch continue in the background, so neither
            // create requests nor the health check wait on per-repository git work.
            admiralService.LaunchInBackground = true;
            // One dispatcher (RS-4.5): status changes wake it, and background launches stop with the server.
            missionService.ShutdownToken = _Components.TokenSource.Token;
            _Components.Transitions.DispatchWake = admiralService.RequestDispatch;
            // Lineages and freezes: one context for the Admiral, the mission services and the surfaces.
            _Components.FreezeGate = missionService.Lineages.Gate;
            _Components.LineageContext = missionService.Lineages;
            _Components.EmployeeTemplates = new Armada.Core.Services.Hiring.EmployeeTemplateService(_Components.Database);
            _Components.Hiring = new Armada.Core.Services.Hiring.HiringService(_Components.Database, _Components.Employees, _Components.AuthorityGrants, missionService.Lineages.Guard)
            {
                OnHired = hired => _Components.WebSocketHub?.BroadcastToTenant(hired.TenantId, hired.EventType, hired.Message, hired)
            };
            missionService.Lineages.Events = new WebSocketLineageEvents(() => _Components.WebSocketHub);
            LessonRecorder lessons = new LessonRecorder(_Components.Database, _Components.Settings.Memory, _Components.Logging);
            // Everything that a closing lineage sets off, in order.
            _Components.Retrospectives = new LineageRetrospectiveService(_Components.Database, _Components.Logging) { Lessons = lessons };
            missionService.Lineages.CloseHandler = new LineageCloseHandlers(_Components.Logging, lessons, _Components.Retrospectives);
            _Components.Lineages = new LineageService(_Components.Database, missionService.Lineages) { Retrospectives = _Components.Retrospectives };
            _Components.Guards = new GuardService(_Components.Database, _Components.Settings, missionService.Lineages);
            _Components.Freezes = new FreezeService(_Components.Database, _Components.Logging, missionService.Lineages) { DispatchRequested = admiralService.RequestDispatch, Transitions = missionService.Transitions };
            _Components.Freezes.Register(new FreezableMissions(_Components.Database, captainService, missionService, admiralService.LandingHolds));
            admiralService.Freezes = _Components.Freezes;
            _Components.Budgets = new BudgetService(_Components.Database, _Components.Logging, missionService.Lineages.Guard.Meter, _Components.Freezes);
            _Components.Directory = new EmployeeDirectoryService(_Components.Database);
            _Components.AgentCards = new AgentCardService(_Components.Database, _Components.Settings);
            _Components.TeamConnections = new TeamConnectionService(_Components.Database);
            _Components.Skills = new SkillService(_Components.Database);
            _Components.EmployeeSkills = new EmployeeSkillService(_Components.Database);
            _Components.TreeOperations = new TreeOperationService(_Components.Database, _Components.Employees, _Components.Settings);
            _Components.OrganizationManifests = new Armada.Core.Services.Organization.OrganizationManifestService(_Components.Database, _Components.Employees, _Components.AuthorityGrants, _Components.Authority, _Components.TreeOperations, _Components.AgentCards);
            _Components.OrganizationManifests.Hiring = _Components.Hiring;
            _Components.CompanyStructure = new Armada.Core.Services.Organization.CompanyReorganizationService(_Components.Database, _Components.Employees, null, _Components.Logging);
            _Components.OrganizationAdvice = new Armada.Core.Services.Organization.OrganizationAdviceService(_Components.Database);
            _Components.OrganizationAdvice.Register(new Armada.Core.Services.Organization.AgentCardLintAdvice(_Components.AgentCards));
            _Components.OrganizationAdvice.Register(new Armada.Core.Services.Organization.SpanLimitAdvice(_Components.Settings, missionService.Lineages.Guard.Policy));
            _Components.Trials = new TrialService(_Components.Database, _Components.Employees, _Components.Settings)
            {
                Admiral = admiralService,
                Guard = missionService.Lineages.Guard,
                OnTrialChanged = change => _Components.WebSocketHub?.BroadcastOrganizationChange(change)
            };
            _Components.Retunes = new RetuneService(_Components.Database, _Components.Employees, _Components.Settings)
            {
                Trials = _Components.Trials,
                Guard = missionService.Lineages.Guard,
                OnRetuned = change => _Components.WebSocketHub?.BroadcastOrganizationChange(change)
            };
            missionService.TrialRouter = _Components.Trials;
            _Components.PlanFit = missionService.PlanFit;
            missionService.PlanFit.OnPlanFit = evt => _Components.WebSocketHub?.BroadcastToTenant(evt.TenantId, evt.EventType, evt.Message, evt);
            admiralService.Trials = _Components.Trials;
            // Concurrency limit overruns reach the owning tenant's sockets; one without a tenant reaches only global admins.
            _Components.Admiral = admiralService;
            _Components.MergeQueue = new MergeQueueService(_Components.Logging, _Components.Database, _Components.Settings, _Components.Git);
            if (_Components.MergeQueue is MergeQueueService transitionQueue) transitionQueue.Transitions = _Components.Transitions;
            _Components.JobService = new Armada.Core.Services.JobService(_Components.Database, _Components.Logging);
            _Components.VesselService = new VesselService(_Components.Database);
            _Components.MissionRecovery = new Armada.Core.Services.MissionRecoveryCoordinator(_Components.Logging, _Components.Database, _Components.Settings);
            _Components.MissionRecovery.Transitions = _Components.Transitions;
            _Components.MissionRecovery.Lineages = missionService.Lineages;
            _Components.LandingService = new LandingService(_Components.Logging, _Components.Database, _Components.Settings, _Components.Git);
            _Components.LandingService.Transitions = _Components.Transitions;
            _Components.TemplateService = new MessageTemplateService(_Components.Logging, _Components.PromptTemplateService);
            _Components.RuntimeFactory = new AgentRuntimeFactory(_Components.Logging, Mcp.ResolveInferenceEndpoint);
            _Components.RuntimesCreated?.Invoke(_Components.RuntimeFactory);

            // Runtime logins (1.6.0). This process's planner and Antigravity probe follow RuntimeLogins settings; the one
            // shared lease table (RuntimeLoginHost.Leases) is used by every launch, usage check and exclusive operation on
            // this host. Launches resolve each captain's login from the database (tenant, runtime and host checked), and
            // routing reads each login's status, running missions, MaxConcurrentMissions, cooldown and API key spend.
            Armada.Runtimes.Logins.RuntimeLoginHost.Configure(_Components.Settings.RuntimeLogins, _Components.Settings.DataDirectory);
            _Components.RuntimeFactory.LoginResolver = new DatabaseRuntimeLoginResolver(_Components.Database);
            // ML-2.7: a bound captain on a connected Harbor without the runtime-logins capability is held at admission
            // (HarborLacksRuntimeLogins) instead of failing at launch. The connection manager is created later, so read it lazily.
            _Components.LoginRoutingFacts = new DatabaseRuntimeLoginRoutingFacts(_Components.Database)
            {
                HarborSupportsRuntimeLogins = harborId =>
                {
                    HarborConnectionManager? connections = _Components.HarborConnectionManager;
                    if (connections == null || !connections.IsConnected(harborId)) return null;
                    return connections.Supports(harborId, Armada.Core.Harbor.HarborCapabilityFlags.RuntimeLogins);
                },
                ApiKeyWindowHoursSource = () => _Components.Settings.EffectiveUsageSelection.ApiKeyWindowHours
            };
            missionService.RuntimeLoginRoutingFacts = _Components.LoginRoutingFacts;
            _Components.RuntimeLogins = new RuntimeLoginService(_Components.Database, _Components.Logging);
            // API-key logins for a harness with no key variable (OpenCode, Pi and Mux by default) are refused at create.
            _Components.RuntimeLogins.LaunchSettings = () => _Components.Settings.RuntimeLogins.Launch;
            _Components.RuntimeLogins.OnLoginChanged = async change =>
            {
                _Components.WebSocketHub?.BroadcastRuntimeLoginChange(change);
                if (_Components.RuntimeLoginAccess != null) await _Components.RuntimeLoginAccess.PublishTelemetryAsync().ConfigureAwait(false);
                // A reactivated, re-verified or reconfigured login can release missions held on it (LoginInactive and the
                // other login holds): wake the one dispatcher instead of waiting for its next interval.
                admiralService.RequestDispatch();
            };
            _Components.RuntimeLogins.OnRenewalFailing = evt =>
            {
                _Components.WebSocketHub?.BroadcastRuntimeLoginRenewalFailed(evt);
                _Components.PushNotifications?.OnRuntimeLoginRenewalFailed(evt);
            };
            _Components.FleetCategorizationService = new FleetCategorizationService(_Components.Database, _Components.Settings, _Components.JobService, new CaptainPromptRunner(_Components.RuntimeFactory, _Components.Logging) { Settings = _Components.Settings }, _Components.PromptTemplateService, _Components.Logging);
            _Components.VesselImportService = new VesselImportService(_Components.Database, _Components.Settings, new VesselDiscoveryService(_Components.Database, _Components.Settings), _Components.VesselService, _Components.JobService, _Components.Logging, _Components.FleetCategorizationService);
            _Components.Workspace = new WorkspaceService();
            _Components.RequestHistoryCapture = new RequestHistoryCaptureService(_Components.Settings);
            _Components.WorkflowProfileService = new WorkflowProfileService(_Components.Database, _Components.Logging);
            _Components.ProjectProfileService = new ProjectProfileService(_Components.Database, _Components.Logging);
            _Components.VesselReadinessService = new VesselReadinessService(_Components.Database, _Components.WorkflowProfileService, _Components.Logging);
            // Every vessel gets a workflow profile out of the box: new vessels right after they are created, existing
            // ones in a background sweep after startup (see StartAsync).
            _Components.DefaultWorkflowProfiles = new DefaultWorkflowProfileProvisioner(_Components.Database, _Components.WorkflowProfileService, _Components.Logging);
            if (_Components.VesselService is VesselService vesselCreator)
            {
                DefaultWorkflowProfileProvisioner provisioner = _Components.DefaultWorkflowProfiles;
                vesselCreator.AfterCreate = vessel => _ = Task.Run(() => provisioner.EnsureAsync(vessel));
            }
            _Components.EnvironmentService = new DeploymentEnvironmentService(_Components.Database, _Components.WorkflowProfileService, _Components.Logging);
            _Components.CheckRunService = new CheckRunService(_Components.Database, _Components.WorkflowProfileService, _Components.VesselReadinessService, _Components.Logging);
            _Components.Freezes.Register(new FreezableCheckRuns(_Components.Database, _Components.CheckRunService));

            // Vessel health: evaluator (pluggable criteria) plus the service that owns evaluation jobs and overrides.
            Armada.Core.Services.Health.DependencyScanner healthDependencyScanner = new Armada.Core.Services.Health.DependencyScanner(
                new Armada.Core.Services.Health.DependencyToolRunner(new LocalHostCommandExecutor()));
            Armada.Core.Services.Health.VesselHealthEvaluator healthEvaluator = new Armada.Core.Services.Health.VesselHealthEvaluator(
                _Components.Database, _Components.Git, _Components.Settings,
                Armada.Core.Services.Health.VesselHealthEvaluator.CreateDefaultCriteria(_Components.Database, _Components.VesselReadinessService, healthDependencyScanner),
                _Components.Logging);
            _Components.VesselHealthService = new Armada.Core.Services.Health.VesselHealthService(_Components.Database, _Components.Settings, healthEvaluator, _Components.JobService, _Components.Logging);
            _Components.ObjectiveService = new ObjectiveService(_Components.Database, _Components.Logging);
            admiralService.Objectives = _Components.ObjectiveService;
            _Components.ReleaseService = new ReleaseService(_Components.Database, _Components.WorkflowProfileService, _Components.Logging);
            _Components.DeploymentService = new DeploymentService(_Components.Database, _Components.WorkflowProfileService, _Components.EnvironmentService, _Components.CheckRunService, _Components.Logging);
            _Components.IncidentService = new IncidentService(_Components.Database);
            _Components.RunbookService = new RunbookService(_Components.Database, _Components.Logging);
            _Components.GitHubIntegrationService = new GitHubIntegrationService(_Components.Database, _Components.ObjectiveService, _Components.CheckRunService, _Components.DeploymentService, _Components.Settings, _Components.Logging);
            _Components.LandingPreviewService = new LandingPreviewService(_Components.Database, _Components.Logging, _Components.Settings);
            _Components.ManualLandingReconciler = new ManualLandingReconciler(_Components.Database, _Components.Settings, _Components.Git, _Components.Logging);
            _Components.ManualLandingReconciler.Transitions = _Components.Transitions;
            _Components.ManualLandingReconciler.OnMissionReconciled = (mission) =>
            {
                _Components.WebSocketHub?.BroadcastMissionChange(mission, mission.Status.ToString());
                return Task.CompletedTask;
            };
            // The one landing reconciler (RS-9.2): its sweep runs every landing case on one scan per health tick.
            _Components.LandingReconciler = new LandingReconciler(_Components.Database, _Components.Git, _Components.Logging);
            _Components.LandingReconciler.Transitions = _Components.Transitions;
            _Components.LandingReconciler.Manual = _Components.ManualLandingReconciler;
            _Components.LandingReconciler.MergeQueue = _Components.MergeQueue as MergeQueueService;
            _Components.LandingReconciler.OnMissionReconciled = (mission, evt) =>
            {
                _Components.WebSocketHub?.BroadcastMissionChange(mission, mission.Status.ToString());
                _Components.WebSocketHub?.BroadcastToTenant(mission.TenantId, evt.EventType, evt.Message, new
                {
                    entityType = "mission",
                    entityId = mission.Id,
                    missionId = mission.Id,
                    vesselId = mission.VesselId,
                    voyageId = mission.VoyageId
                });
                return Task.CompletedTask;
            };
            _Components.HistoricalTimelineService = new HistoricalTimelineService(_Components.Database);
            _Components.ModelEndpointService = new ModelEndpointService(_Components.Database, _Components.Logging);
            _Components.HarborService = new HarborService(_Components.Database, _Components.Logging, _Components.Settings.Harbor);
            string harborMcpUrl = String.IsNullOrWhiteSpace(_Components.Settings.Harbor.AdvertisedMcpBaseUrl)
                ? ArmadaMcpConfigBuilder.GetMcpUrl(_Components.Settings.McpPort, ArmadaMcpConfigBuilder.ClientHostFor(_Components.Settings.Rest.Hostname))
                : _Components.Settings.Harbor.AdvertisedMcpBaseUrl!;
            _Components.HarborConnectionManager = new HarborConnectionManager(_Components.HarborService, _Components.Logging, harborMcpUrl);
            _Components.HarborConnectionManager.HeldJobs = new HarborHeldJobs(_Components.Database, _Components.Logging);
            _Components.TenantProvisioning.HarborLinks = _Components.HarborConnectionManager;
            // API keys go to the login's host (the local writer, or runtimeLoginSetSecret to its Harbor); a deleted login's
            // scoped Claude Keychain item is removed on its host (locally, or runtimeLoginCleanup).
            RuntimeLoginHostChannel loginHosts = new RuntimeLoginHostChannel(_Components.HarborConnectionManager, _Components.Logging);
            _Components.RuntimeLogins.ApiKeyWriter = loginHosts.WriteApiKeyAsync;
            _Components.RuntimeLogins.HostCredentialRemover = loginHosts.RemoveHostCredentialsAsync;
            // Host-side login operations (verify, sign-in, discover, adopt, import) run locally on this host or on the login's
            // Harbor; scheduled verification quarantines and releases captains of logins that sign out or back in.
            Armada.Runtimes.Logins.RuntimeLoginHostOperations loginHostOps = new Armada.Runtimes.Logins.RuntimeLoginHostOperations();
            loginHostOps.Prober.DefaultTimeoutSeconds = _Components.Settings.RuntimeLogins.ProbeTimeoutSeconds;
            Armada.Runtimes.Logins.RuntimeLoginOperations loginOperations = new Armada.Runtimes.Logins.RuntimeLoginOperations(_Components.RuntimeLogins, _Components.Database, _Components.Settings.RuntimeLogins, loginHostOps, _Components.HarborConnectionManager, _Components.Logging);
            // UT-02, UT-08: a login's directory is checked on its host when it is set, and an API-key login without one gets
            // the managed directory its host assigns before the key is written there.
            _Components.RuntimeLogins.DirectoryResolver = loginOperations.ResolveDirectoryAsync;
            // A sign-in terminal for an Admiral-host login opens only when the operator allowed it and this process runs in a
            // desktop session; by default an Admiral (a service, a container, a remote server) opens none.
            loginHostOps.TerminalLauncher = new Armada.Runtimes.Logins.RuntimeLoginTerminalLauncher(loginHostOps, Path.Combine(_Components.Settings.DataDirectory, "login-terminals"))
            {
                DesktopCheck = () => Armada.Core.Hosting.DesktopShellLauncher.DesktopUnavailableReason("The Admiral")
            };
            loginOperations.LocalOpensTerminals = () => _Components.Settings.RuntimeLogins.AdmiralOpensSignInTerminal
                && Armada.Core.Hosting.DesktopShellLauncher.DesktopUnavailableReason("The Admiral") == null;
            loginOperations.OnCaptainsChanged = (changedLogin, gate) =>
            {
                admiralService.RequestDispatch();
                return Task.CompletedTask;
            };
            _Components.RuntimeLoginOperations = loginOperations;
            _Components.RuntimeLoginVerification = new RuntimeLoginVerificationService(loginOperations, _Components.Database, _Components.Settings.RuntimeLogins, _Components.Logging);
            // UT-01: a bound captain's failed launch re-checks its login at once (ServerCaptainLoginVerifier).
            _Components.RuntimeLoginVerification.OnNotification = (notifiedLogin, message) => Events.NotifyRuntimeLoginAsync(notifiedLogin, message);
            _Components.HarborMetricsRecorder = new HarborMetricsRecorder(_Components.Database, _Components.Logging, _Components.Settings.Harbor);
            _Components.HarborConnectionManager.RestoredJobReconnectGrace = TimeSpan.FromSeconds(_Components.Settings.Harbor.HeartbeatTimeoutSeconds);
            _Components.HarborConnectionManager.Metrics = _Components.HarborMetricsRecorder;
            // RS-7.8: the Admiral discovers the context window of in-process API captains, and stores what Harbors report.
            OutboundUrlGuard contextGuard = new OutboundUrlGuard(_Components.Settings);
            ModelContextDiscoveryService contextDiscovery = new ModelContextDiscoveryService(_Components.Database, _Components.Logging, (endpoint, model, token) => ModelContextDiscovery.DiscoverAsync(endpoint, model, contextGuard, token));
            _Components.RuntimeFactory.ContextDiscovery = contextDiscovery.EnsureAsync;
            _Components.HarborMetricsRecorder.ContextDiscovery = contextDiscovery;
            _Components.StorageInventory = new StorageInventoryService(_Components.Database, _Components.Settings, _Components.HarborConnectionManager.IsConnected);
            _Components.HarborConnectionManager.HeldSecretsReported = _Components.HeldSecrets.ReportedAsync;
            _Components.HarborConnectionManager.StorageReportReceived = _Components.StorageInventory.Receive;

            // Operations that need a vessel's checkout outside a mission (check runs, Workspace, readiness, health, branch
            // views) run where the checkout lives: the working directory on this host, or a connected Harbor's checkout.
            _Components.VesselHosts = new VesselHostResolver(_Components.Database, _Components.Settings, _Components.Logging, _Components.HarborConnectionManager);
            _Components.CheckRunService.Hosts = _Components.VesselHosts;
            _Components.VesselReadinessService.Hosts = _Components.VesselHosts;
            healthEvaluator.Hosts = _Components.VesselHosts;
            _Components.ManualLandingReconciler.Hosts = _Components.VesselHosts;
            _Components.LandingReconciler.Hosts = _Components.VesselHosts;
            if (_Components.FleetCategorizationService is FleetCategorizationService categorization) categorization.Hosts = _Components.VesselHosts;
            _Components.HarborMetricsService = new HarborMetricsService(_Components.Database, _Components.HarborService, _Components.Settings.Harbor, authority: _Components.Authority);
            _Components.HarborJobControl = new HarborJobControlService(_Components.HarborService, _Components.Database, _Components.HarborConnectionManager);
            _Components.HarborLinkEndpoint = new HarborLinkEndpoint(
                _Components.HarborConnectionManager,
                _Components.Settings.Harbor,
                _Components.Logging,
                (authHeader, tokenHeader) => _Components.AuthenticationService.AuthenticateAsync(authHeader, tokenHeader),
                FirstCredentialService.IsLoopbackHostname(_Components.Settings.Rest.Hostname));
            _Components.RemoteTunnel = new RemoteTunnelManager(_Components.Logging, _Components.Settings);
            _Components.RemoteDashboardRelay = new RemoteDashboardRelayService(_Components.Logging, _Components.Settings, _Components.RemoteTunnel.PublishEventAsync, _Components.RelayedTraffic);
            _Components.RemoteA2ARelay = new RemoteA2ARelayService(_Components.Logging, _Components.Settings, _Components.RemoteTunnel.PublishEventAsync, _Components.RelayedTraffic);
            // Seed built-in prompt templates, employees, and pipelines
            await _Components.PromptTemplateService.SeedDefaultsAsync().ConfigureAwait(false);
            _Components.Logging.Debug(_Header + "prompt template seeding completed");

            _Components.PipelineSeedService = new PipelineSeedService(_Components.Database, _Components.Logging);
            await _Components.PipelineSeedService.SeedAsync().ConfigureAwait(false);
            _Components.Logging.Debug(_Header + "employee and pipeline seeding completed");

            // After the templates and before the first mission: each tenant's built-in organization, then a revision for each
            // employee whose template changed since its last one (a new built-in text, or an edit that was interrupted).
            await _Components.EmployeeSeeds.SeedAsync().ConfigureAwait(false);
            await _Components.Employees.RecordAllTemplateTextsAsync().ConfigureAwait(false);
            // A tenant still on the built-in organization of before is asked once to move into the company structure.
            await _Components.CompanyStructure.ProposeAsync(_Components.TokenSource.Token).ConfigureAwait(false);
            _Components.Logging.Debug(_Header + "employee seeding completed");

            await _Components.EnvironmentService.SeedDefaultsAsync().ConfigureAwait(false);

            _Components.Logging.Debug(_Header + "deployment environment seeding completed");

            _Components.StageOutcomeService = new StageOutcomeService(_Components.Database, _Components.Logging);
            await _Components.StageOutcomeService.EnsureBuiltInRulesAsync().ConfigureAwait(false);
            _Components.StageOutcomeAccess = new StageOutcomeAccessService(_Components.Database, _Components.StageOutcomeService, _Components.Logging);
            _Components.Logging.Debug(_Header + "failure-cause rule seeding completed");

            // Fleet actions: runner (owned here, started below) and service; seed built-ins into every tenant.
            FleetActionSeedService fleetActionSeeder = new FleetActionSeedService(_Components.Database, _Components.Logging);
            _Components.FleetActionRunner = new FleetActionRunner(_Components.Database, _Components.Settings, _Components.Logging, new AdmiralFleetActionMissionDispatcher(_Components.Database, _Components.Admiral) { Transitions = _Components.Transitions }, new LocalHostCommandExecutor(), _Components.HarborConnectionManager);
            _Components.Freezes.Register(new FreezableFleetActionRuns(_Components.Database, _Components.FleetActionRunner));

            // Account usage capture (disabled by default): the Admiral host runs the probe helper in-process
            // for local captures, Harbor captures go over the link, and every attempt owns its own dedicated
            // UsageProbe job. Auto mode runs only the verified read-only runtime probes of the registry (phase 3:
            // Codex app-server; every other runtime answers Unsupported with its reason); a Custom command runs
            // through the host helper as specified.
            Armada.Core.Services.UsageAccountResolver usageAccounts = new Armada.Core.Services.UsageAccountResolver(_Components.Settings.DataDirectory, _Components.Logging);
            usageAccounts.RuntimeLogins = new DatabaseRuntimeLoginReader(_Components.Database);
            missionService.UsageSelectionLocalHostId = usageAccounts.HostId;
            while (await _Components.Database.CaptainSelections.AdoptUntrackedExecutionsAsync(1000, usageAccounts.HostId, _Components.TokenSource.Token).ConfigureAwait(false) == 1000)
                _Components.TokenSource.Token.ThrowIfCancellationRequested();
            Armada.Runtimes.Usage.UsageProbeRegistry usageProbes = new Armada.Runtimes.Usage.UsageProbeRegistry(_Components.Logging, usageAccounts);
            usageProbes.EnableRuntimeLogins(Armada.Runtimes.Logins.RuntimeLoginHost.Leases);
            Armada.Runtimes.UsageProbeHostRunner usageProbeHostRunner = new Armada.Runtimes.UsageProbeHostRunner(_Components.Logging, usageAccounts, usageProbes.Resolve);
            Armada.Core.Services.LocalHostCommandExecutor usageLocalCommands = new Armada.Core.Services.LocalHostCommandExecutor { UsageProbe = usageProbeHostRunner };
            _Components.UsageCapture = new Armada.Core.Services.UsageCaptureService(
                _Components.Database,
                _Components.Settings,
                usageAccounts,
                usageLocalCommands,
                _Components.HarborConnectionManager,
                _Components.Logging,
                lifetime: _Components.TokenSource.Token);
            // Idle-renewal reports from usage checks update their login, raise login.changed, and notify after repeated failures.
            _Components.UsageCapture.LoginObservations = new RuntimeLoginRenewalRecorder(_Components.RuntimeLogins);
            // Committed observations set, extend or release each member captain's quota-owned hold. Captures are per
            // runtime login, so an exhausted login holds only its own captains.
            if (captainService is CaptainService quotaCaptains)
                _Components.UsageCapture.QuotaApplier = new Armada.Core.Services.UsageQuotaApplier(_Components.Database, quotaCaptains, _Components.Logging);
            _Components.UsageCaptureScheduler = new Armada.Core.Services.UsageCaptureScheduler(
                _Components.UsageCapture,
                _Components.Database,
                usageAccounts,
                _Components.Settings,
                _Components.HarborConnectionManager,
                _Components.Logging);
            // Optional Weathertop rate cards (Settings.Weathertop): disabled by default, which makes no outbound request.
            _Components.UsagePricing = new Armada.Core.Services.Pricing.UsagePricingService(_Components.Settings.Weathertop, _Components.Logging, PricingHttpHandler);
            _Components.UsagePricing.Start();
            _Components.LineageContext.Guard.Meter.Pricing = _Components.UsagePricing;
            _Components.UsageAccess = new UsageAccessService(_Components.Database, _Components.UsageCapture, _Components.UsageCaptureScheduler, _Components.Settings.UsageCapture, _Components.HarborConnectionManager, _Components.UsagePricing);
            _Components.UsageAccess.LoginSettings = _Components.Settings.RuntimeLogins;
            _Components.RuntimeLoginAccess = new RuntimeLoginAccessService(_Components.Database, _Components.RuntimeLogins!, _Components.Settings, _Components.RuntimeLoginOperations, _Components.UsageAccess);
            _Components.UsageCapture.SnapshotCommitted += (snapshot, captainIds) => _Components.WebSocketHub?.BroadcastToTenant(snapshot.TenantId, "usage.snapshot", new { tenantId = snapshot.TenantId, snapshotId = snapshot.Id, hostId = snapshot.HostId, runtime = snapshot.Runtime, provider = snapshot.Provider, captainIds, capturedUtc = snapshot.CapturedUtc, status = snapshot.Status });
            _Components.FleetActionService = new FleetActionService(_Components.Database, _Components.Settings, _Components.FleetActionRunner, fleetActionSeeder, _Components.Logging);
            _Components.Publishing = new Publishing.ServerPublishing(_Components, GitHubHttpHandler);
            try
            {
                await fleetActionSeeder.SeedAllTenantsAsync().ConfigureAwait(false);
                _Components.Logging.Debug(_Header + "fleet action seeding completed");
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "fleet action seeding error: " + ex.ToString());
            }

            // Start the runner before any route can create a run: restart recovery (Running command targets ->
            // Interrupted) must not race a run started through the API.
            try
            {
                await _Components.FleetActionRunner.StartAsync(_Components.TokenSource.Token).ConfigureAwait(false);
                _Components.Logging.Debug(_Header + "fleet action runner started");
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "fleet action runner start error: " + ex.ToString());
            }

            // Initialize authentication services
            _Components.RunTokens = new RunTokenService(_Components.Database, _Components.Logging, _Components.FreezeGate);
            _Components.AuthenticationService = new AuthenticationService(_Components.Database, _Components.Logging, _Components.RunTokens);
            _Components.LoginRateLimiter = new LoginRateLimiter(_Components.Settings.LoginRateLimit);
            _Components.TenantRateLimiter = new TenantRequestRateLimiter(_Components.Settings.TenantRateLimit);
            _Components.AuthorizationService = new AuthorizationService();

            // The identity of the Admiral's own work. A hosted Admiral has none.
            if (!_Components.Settings.HostedMode)
            {
                await Maintenance.SeedSyntheticAdminAsync().ConfigureAwait(false);
            }

            // Initialize log rotation and data expiry
            _Components.LogRotation = new LogRotationService(_Components.Logging, _Components.Settings.MaxLogFileSizeBytes, _Components.Settings.MaxLogFileCount);
            // Data expiry runs on every provider through the active database connection; SQLite writes enter the write gate.
            _Components.DataExpiry = new DataExpiryService(_Components.Logging, _Components.Settings.Database, _Components.Settings.DataRetentionDays);
            _Components.Retention = new RetentionService(_Components.Database, _Components.Settings, _Components.Logging);

            // Initialize handler classes (WebSocketHub is created later, so pass null initially)
            _Components.MissionLanding = new MissionLandingHandler(
                _Components.Logging, _Components.Database, _Components.Settings, _Components.Git, _Components.MergeQueue, _Components.TemplateService, _Components.PromptTemplateService, _Components.Docks, null);
            _Components.MissionLanding.Transitions = _Components.Transitions;
            _Components.MissionLanding.HeldLandings = admiralService.HeldLandings;

            _Components.AgentLifecycle = new AgentLifecycleHandler(
                _Components.Logging, _Components.Database, _Components.Settings, _Components.RuntimeFactory, _Components.Admiral, _Components.TemplateService, _Components.PromptTemplateService, null, Events.EmitEventAsync);
            _Components.AgentLifecycle.Transitions = _Components.Transitions;
            _Components.AgentLifecycle.Toolchains = _Components.Publishing.Toolchains;
            _Components.AgentLifecycle.EmitPayloadEventAsync = (eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId, payload)
                => Events.EmitEventCoreAsync(eventType, message, entityType, entityId, captainId, missionId, vesselId, voyageId, null, payload);

            // Delegate captain launches to a connected Harbor by default; falls back to local when none is eligible.
            _Components.AgentLifecycle.SetHarborConnections(_Components.HarborConnectionManager);
            _Components.AgentLifecycle.SetRunTokenService(_Components.RunTokens);
            // Enable API-endpoint captains delegated to a Harbor to carry their resolved inference endpoint.
            _Components.AgentLifecycle.SetEndpointResolver(Mcp.ResolveInferenceEndpoint);

            // Interactive captain launches (chat, conversation turns, planning, refinement, vessel context) route to a connected
            // Harbor with the same policy as missions, including requireHarborForLaunch.
            _Components.LaunchRouter = new CaptainLaunchRouter(_Components.Settings, _Components.RuntimeFactory, _Components.HarborConnectionManager, Mcp.ResolveInferenceEndpoint, _Components.Logging) { Lineages = _Components.LineageContext };

            // Wire up agent lifecycle events
            _Components.Admiral.Captains.OnLaunchAgent = _Components.AgentLifecycle.HandleLaunchAgentAsync;
            _Components.Admiral.Captains.OnStopAgent = _Components.AgentLifecycle.HandleStopAgentAsync;
            _Components.Admiral.Captains.OnWithdrawStop = _Components.AgentLifecycle.WithdrawStopAsync;
            _Components.Admiral.Missions.OnCaptureDiff = _Components.MissionLanding.HandleCaptureDiffAsync;
            // A captain on a Harbor that lost its link is held as unreachable, not judged stalled, and reconciled on reconnect.
            admiralService.HarborLinks = _Components.HarborConnectionManager;
            // Starvation and gate changes reach the owning tenant's sockets.
            missionService.OnConcurrencyEvent = evt => _Components.WebSocketHub?.BroadcastToTenant(evt.TenantId, evt.EventType, evt.Message, evt);
            missionService.OnWaitingGateChanged = change => _Components.WebSocketHub?.BroadcastToTenant(change.TenantId, "mission.waiting_gate_changed", change);
            missionService.OnGetMissionOutput = _Components.AgentLifecycle.GetAndClearMissionOutput;
            missionService.OnPeekMissionOutput = _Components.AgentLifecycle.PeekMissionOutput;
            missionService.OutboundPolicy = _Components.OutboundPolicy;
            missionService.OnTakeMissionTelemetry = _Components.AgentLifecycle.TakeMissionTelemetry;

            // When RequireHarborForLaunch is set, defer a mission until an eligible Harbor owned by the
            // requesting user is connected -- never run it in-process or on another user's Harbor.
            missionService.CanAssignMissionAsync = async (mission, captain) =>
            {
                if (!_Components.Settings.RequireHarborForLaunch) return true;
                if (_Components.HarborConnectionManager == null) return false;
                Armada.Core.Services.HarborRoutingRequest request = new Armada.Core.Services.HarborRoutingRequest { RequestedRuntime = captain.Runtime.ToString() };
                return await _Components.HarborConnectionManager.HasEligibleHarborForUserAsync(mission.UserId, request).ConfigureAwait(false);
            };

            // Split mode: a mission's dock goes on the Harbor routing picks for it (when that Harbor can serve the vessel),
            // and every later operation on a Harbor-hosted dock (instruction files, git, landing, reclaim) runs there.
            DockHostResolver dockHosts = new DockHostResolver(_Components.Git, _Components.Logging, _Components.HarborConnectionManager);
            if (_Components.BlackBox != null) _Components.BlackBox.Inspector.Hosts = dockHosts;
            if (dockService is DockService dockServiceImpl) dockServiceImpl.Hosts = dockHosts;
            if (captainService is CaptainService captainServiceImpl) captainServiceImpl.DockHosts = dockHosts;
            missionService.DockHosts = dockHosts;
            ServerReleaseWiring.Wire(_Components);
            ServerSecretGrantWiring.Wire(_Components, missionService);
            await ServerSecretGrantWiring.StartAsync(_Components).ConfigureAwait(false);
            missionService.ResolveDockPlacementAsync = _Components.AgentLifecycle.Placement.ResolveDockPlacementAsync;
            missionService.ResolveScratchPlacementAsync = _Components.AgentLifecycle.Placement.ResolveScratchPlacementAsync;
            missionService.ResolveUsageDockPlacementAsync = (mission, captain, vessel, host) =>
                _Components.AgentLifecycle.Placement.ResolveUsageDockPlacementAsync(mission, captain, vessel, host, usageAccounts.HostId, _Components.TokenSource.Token);
            _Components.MissionLanding.DockHosts = dockHosts;
            _Components.LandingService.DockHosts = dockHosts;
            _Components.LandingService.Docks = dockService;

            // Keep unlanded work landable: recreate missing docks of unlanded missions, and retry LocalMerge landings
            // that waited on a dirty checkout once it is clean (bounded per health tick).
            LandingIntegrityService landingIntegrity = new LandingIntegrityService(_Components.Logging, _Components.Database, _Components.Settings, dockService, _Components.LandingService, _Components.Git)
            {
                Hosts = dockHosts,
                IsCompletionInFlight = missionService.IsCompletionInFlight
            };
            _Components.LandingReconciler.Integrity = landingIntegrity;

            // Every service that writes a mission or voyage failure records it in the black box.
            Armada.Core.BlackBox.IBlackBoxCapture blackBoxCapture = _Components.BlackBox!.Capture;
            if (blackBoxCapture is Armada.Core.BlackBox.BlackBoxCapture concreteCapture)
            {
                concreteCapture.Harbors = _Components.HarborConnectionManager;
            }
            admiralService.BlackBox = blackBoxCapture;
            admiralService.DispatchAdvisor = _Components.BlackBox.Insights.DispatchAdvisor;
            if (captainService is CaptainService concreteCaptains) concreteCaptains.BlackBox = blackBoxCapture;
            if (voyageService is VoyageService concreteVoyages) concreteVoyages.BlackBox = blackBoxCapture;
            if (_Components.MergeQueue is MergeQueueService concreteQueue) concreteQueue.BlackBox = blackBoxCapture;
            _Components.LandingService.BlackBox = blackBoxCapture;
            _Components.MissionRecovery.BlackBox = blackBoxCapture;
            _Components.MissionLanding.BlackBox = blackBoxCapture;
            landingIntegrity.BlackBox = blackBoxCapture;

            // Evaluate (probe-only model probes): each probe runs through the captain's own runtime as a Harbor job,
            // under the evaluation budget and concurrency limits. Nothing it records changes routing or captain settings.
            ModelProbeExecutor modelProbeExecutor = new ModelProbeExecutor(_Components.RuntimeFactory, _Components.Logging)
            {
                LaunchRouter = _Components.LaunchRouter,
                OverrideSource = () => ModelProbeExecutorOverride
            };
            // RS-6.4: the format-only repair turn runs through the same executor, in a scratch directory.
            if (_Components.MissionService is MissionService formatRepairMissions) formatRepairMissions.FormatRepairExecutor = modelProbeExecutor;
            StageProvenanceProbe modelProbeProvenance = new StageProvenanceProbe(_Components.Logging, harborId =>
            {
                if (String.IsNullOrEmpty(harborId)) return dockHosts.Local.Commands;
                if (dockHosts.Harbors == null) return null;
                return dockHosts.ForHarbor(harborId!).Commands;
            });
            _Components.ModelProbeService = new ModelProbeService(_Components.Database, _Components.Logging, modelProbeExecutor, () => _Components.Settings.Evaluation, modelProbeProvenance);
            _Components.ModelProbeAccess = new ModelProbeAccessService(_Components.Database, _Components.ModelProbeService, _Components.ModelEndpointService, _Components.Logging);
            _Components.ModelProfileAccess = new ModelProfileAccessService(_Components.Database, _Components.Logging, _Components.Settings);
            _Components.ModelAlertService = new ModelAlertService(_Components.Database, _Components.Logging, () => _Components.Settings.ModelAlerts); _Components.ModelAlertService.RoutingData = () => _Components.Settings.RoutingData;
            _Components.ModelAlertAccess = new ModelAlertAccessService(_Components.Database, _Components.ModelAlertService, () => _Components.Settings.ModelAlerts, () => _Components.Settings.SaveAsync(), _Components.ModelProbeAccess, _Components.Logging);
            try
            {
                int interrupted = await _Components.ModelProbeService.RecoverInterruptedAsync().ConfigureAwait(false);
                if (interrupted > 0) _Components.Logging.Info(_Header + "marked " + interrupted + " interrupted Evaluate run(s) failed");
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "could not recover interrupted Evaluate runs: " + ex.Message);
            }

            // Fixture battery: packs are data under battery/; each task is reset, dispatched as a real mission on the pack's
            // fixture vessel under the ModelEvaluation pipeline, and graded. It shares Evaluate's concurrency gate.
            BatteryPackCatalog batteryCatalog = new BatteryPackCatalog(() => _Components.Settings.Evaluation.BatteryDirectory);
            Maintenance.SeedBundledBatteryPacks(batteryCatalog);
            BatteryFixtureService batteryFixtures = new BatteryFixtureService(_Components.Database, _Components.Logging, BatteryFixtureService.RootFor(_Components.Settings.DataDirectory));
            AdmiralBatteryTaskDispatcher batteryDispatcher = new AdmiralBatteryTaskDispatcher(_Components.Admiral, _Components.Database, _Components.Logging)
            {
                DockHosts = dockHosts,
                OverrideSource = () => BatteryTaskDispatcherOverride
            };
            _Components.BatteryRunService = new BatteryRunService(_Components.Database, _Components.Logging, batteryCatalog, batteryFixtures, batteryDispatcher, () => _Components.Settings.Evaluation, _Components.ModelProbeService.Gate);
            _Components.Freezes.Register(new FreezableBatteryRuns(_Components.Database, _Components.BatteryRunService));
            _Components.BatteryAccess = new BatteryAccessService(_Components.Database, _Components.BatteryRunService, _Components.Logging);
            // Full Evaluate runs its battery through this service, under the Evaluate run's evaluation slot.
            _Components.ModelProbeService.Battery = _Components.BatteryRunService;
            try
            {
                int interruptedBattery = await _Components.BatteryRunService.RecoverInterruptedAsync().ConfigureAwait(false);
                if (interruptedBattery > 0) _Components.Logging.Info(_Header + "marked " + interruptedBattery + " interrupted battery run(s) failed");
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "could not recover interrupted battery runs: " + ex.Message);
            }
            if (_Components.MergeQueue is MergeQueueService mergeQueueImpl)
            {
                mergeQueueImpl.DockHosts = dockHosts;
                if (_Components.MissionService is MissionService conflictMissions)
                    mergeQueueImpl.OnLandingConflict = (mission, conflict, ct) => conflictMissions.TryScheduleLandingConflictReworkAsync(mission, conflict, ct);
                mergeQueueImpl.OnMissionReconciled = (mission) =>
                {
                    bool done = mission.Status == MissionStatusEnum.Complete;
                    _Components.WebSocketHub?.BroadcastToTenant(mission.TenantId, done ? "mission.completed" : "mission.landing_failed",
                        (done ? "Mission completed: " : "Landing failed: ") + mission.Title,
                        new { entityType = "mission", entityId = mission.Id, captainId = mission.CaptainId, missionId = mission.Id, vesselId = mission.VesselId, voyageId = mission.VoyageId });
                    _Components.WebSocketHub?.BroadcastMissionChange(mission, mission.Status.ToString());
                    return Task.CompletedTask;
                };
            }

            _Components.Admiral.Missions.OnMissionComplete = _Components.MissionLanding.HandleMissionCompleteAsync;
            _Components.LandingService.OnPerformLanding = _Components.MissionLanding.HandleMissionCompleteAsync;
            _Components.LandingService.IsHandlerLanding = _Components.MissionLanding.IsLanding;

            // Initialize REST API (Watson7)
            Web.CreateRecords();
            _Components.App = Web.BuildWebserver();

            // Initialize WebSocket hub (before routes so it's available for injection)
            _Components.WebSocketHub = new ArmadaWebSocketHub(
                _Components.Logging, _Components.Admiral, _Components.Settings,
                new WebSocketCommandDispatcher(_Components.Logging, _Components.Settings, _Components.Database, _Components.SocketCommandOrigin, _Components.RelayedTraffic),
                (authHeader, tokenHeader) => _Components.AuthenticationService.AuthenticateAsync(authHeader, tokenHeader));
            _Components.WebSocketHub.RelayedTraffic = _Components.RelayedTraffic;
            _Components.AgentLifecycle.SetWebSocketHub(_Components.WebSocketHub);
            _Components.WebSocketHub.MissionActivityLookup = _Components.AgentLifecycle.MissionActivity.Get;
            _Components.WebSocketHub.EnableVoyageBlockerEvents(_Components.Database, new VoyageBlockerExplainer(_Components.Database, missionService));
            _Components.MissionLanding.SetWebSocketHub(_Components.WebSocketHub);
            missionService.OnReviewRequested = _Components.WebSocketHub.BroadcastApprovalNeeded;
            missionService.OnFinishedWithoutLanding = mission => _Components.WebSocketHub.BroadcastMissionChange(mission, mission.Status.ToString());
            missionService.OnCaptainSelectionChanged = _Components.WebSocketHub.BroadcastCaptainSelectionChange;
            _Components.CheckRunService.OnCheckRunChanged = _Components.WebSocketHub.BroadcastCheckRunChange;
            _Components.ObjectiveService.OnObjectiveChanged = _Components.WebSocketHub.BroadcastObjectiveChange;
            _Components.DeploymentService.OnDeploymentChanged = _Components.WebSocketHub.BroadcastDeploymentChange;
            _Components.IncidentService.OnIncidentChanged = _Components.WebSocketHub.BroadcastIncidentChange;
            _Components.RunbookService.OnRunbookExecutionChanged = _Components.WebSocketHub.BroadcastRunbookExecutionChange;

            _Components.CaptainTools = new CaptainToolService(
                _Components.Logging,
                _Components.Database,
                _Components.HarborConnectionManager,
                RuntimeToolDiscoverySource,
                _Components.Settings.McpPort,
                ArmadaMcpConfigBuilder.ClientHostFor(_Components.Settings.Rest.Hostname));
            // 2.0.0 hosted mode: no tenant work on the Admiral's host, no requests to internal addresses.
            ServerHostedModeWiring.Apply(_Components, loginHosts, modelProbeProvenance);

            _Components.RemoteTunnel.OnHandleRequest = Maintenance.HandleRemoteTunnelRequestAsync;

            // conversations: thread store, approval gate / action executor, turn coordinator, and work tracker.
            // Thread events go only to the owner's sockets.
            _Components.CaptainChat = new CaptainChatService(_Components.Database, _Components.RuntimeFactory, _Components.WebSocketHub, _Components.Settings.McpPort, _Components.Logging, ArmadaMcpConfigBuilder.ClientHostFor(_Components.Settings.Rest.Hostname));
            _Components.CaptainChat.LaunchRouter = _Components.LaunchRouter;
            _Components.CaptainChat.Secrets = _Components.TurnSecrets;
            _Components.Conversations = new Armada.Core.Services.Ask.ConversationService(_Components.Database, _Components.Settings, _Components.Logging, _Components.Offices);
            _Components.Hiring.Conversations = _Components.Conversations;
            _Components.AskActions = new Armada.Server.Ask.AskActionService(_Components.Database, _Components.Conversations, _Components.Settings, _Components.Logging);
            _Components.AskTurns = new Armada.Server.Ask.AskTurnCoordinator(_Components.Database, _Components.Conversations, _Components.CaptainChat, admiralService.Turns, _Components.RunTokens, _Components.PromptTemplateService, _Components.Settings, _Components.Logging);
            _Components.ReadingDocks = new Armada.Server.Ask.ReadingDockService(_Components.Database, _Components.Docks, _Components.Settings, _Components.Logging);
            _Components.ReadingDocks.PlaceDockAsync = _Components.AgentLifecycle.Placement.ResolveDockPlacementAsync;
            _Components.ReadingDocks.ActiveTurn = _Components.AskTurns.ActiveTurnId;
            _Components.AskTurns.ReadingDocks = _Components.ReadingDocks;
            _Components.Conversations.ReadingDocks = _Components.ReadingDocks;
            admiralService.Turns.Freezes = _Components.FreezeGate;
            _Components.AskTurns.Lineages = missionService.Lineages;
            _Components.AskTurns.TurnActs = new AuditTurnActReader(_Components.AgentAudit, new ProposalTurnActReader(_Components.Database));
            _Components.Freezes.Register(new Armada.Server.Ask.FreezableTurns(_Components.Database, _Components.AskTurns));
            admiralService.Turns.Placement = new TurnPlacement(_Components.Database, _Components.LaunchRouter);
            await _Components.AskTurns.RecoverAsync(_Components.TokenSource.Token).ConfigureAwait(false);
            _Components.AskTracker = new Armada.Server.Ask.LineageTracker(_Components.Database, _Components.Conversations, _Components.Settings, _Components.Logging);
            _Components.Conversations.OnUserEvent = (tenantId, userId, eventType, payload) => _Components.WebSocketHub.SendToUser(tenantId, userId, eventType, payload);
            _Components.Conversations.ActiveTurnResolver = _Components.AskTurns.ActiveTurnId;
            _Components.Conversations.ActiveTurnProgressResolver = _Components.AskTurns.ActiveTurnProgress;
            _Components.AskActions.OnWorkLinked = _Components.AskTracker.OnWorkLinkedAsync;
            _Components.AskActions.Authority = _Components.Authority;
            _Components.AskActions.Decisions.Grants = _Components.AuthorityGrants;
            _Components.OrganizationManifests.Requests = new Armada.Core.Services.Organization.ProposalManifestRequests(_Components.Database, _Components.Conversations, _Components.Authority);
            _Components.ExecutiveWaker = new Armada.Server.Ask.ExecutiveWaker(_Components.AskTurns);
            _Components.AskActions.Decisions.Wake = _Components.ExecutiveWaker;
            _Components.AskActions.Decisions.Parking = admiralService.ProposalParking;
            _Components.AskActions.Decisions.Landing = _Components.LandingService;
            _Components.AskActions.Decisions.Admiral = admiralService;
            admiralService.HeldLandings.Proposals = new Armada.Server.Ask.LandingProposalService(_Components.Database, _Components.Conversations, _Components.Authority);
            _Components.AskTracker.Narrate = _Components.AskTurns.NarrateAsync;
            _Components.AskTracker.NoticeFiled = conversationId => _Components.AskTurns.StartNextAsync(conversationId);
            _Components.WebSocketHub.EntityChanged += _Components.AskTracker.OnEntityChanged;

            // CLI tool permissions: captains' permission prompts become requests that approvers decide; events reach the
            // request's approvers (global admins and the tenant's tenant admins) and its owner.
            _Components.CliPermissions = new CliPermissionService(_Components.Database, _Components.Settings, _Components.Logging);
            _Components.CliPermissions.Conversations = _Components.Conversations;
            _Components.CliPermissions.Missions = admiralService.ApprovalParking;
            _Components.CliPermissions.OnRequestEvent = (eventType, request) => _Components.WebSocketHub.BroadcastCliPermission(eventType, request);
            _Components.AskTurns.CliPermissions = _Components.CliPermissions;
            _Components.CliPermissions.Turns = new Armada.Server.Ask.TurnCliPermissionParking(_Components.Database, _Components.AskTurns, _Components.ExecutiveWaker);
            if (_Components.VesselHosts != null)
            {
                HarborCheckoutDirectory harborCheckouts = new HarborCheckoutDirectory(_Components.Database, _Components.VesselHosts, _Components.Logging);
                _Components.AskTurns.HarborCheckouts = harborCheckouts;
                _Components.HarborConnectionManager.OnLinked = harborCheckouts.Warm;
            }
            Action<string>? onLinked = _Components.HarborConnectionManager.OnLinked;
            RuntimeLoginVerificationService linkVerifier = _Components.RuntimeLoginVerification;
            _Components.HarborConnectionManager.OnLinked = harborId =>
            {
                onLinked?.Invoke(harborId);
                admiralService.RequestDispatch();
                // Docks this Harbor could not release while it was away are released now; their branches are free for the next stage.
                _ = Task.Run(async () =>
                {
                    try
                    {
                        if (await dockService.RetryPendingReclaimsAsync(harborId).ConfigureAwait(false) > 0) admiralService.RequestDispatch();
                    }
                    catch (Exception ex)
                    {
                        _Components.Logging.Warn(_Header + "releasing the pending docks of Harbor " + harborId + " failed: " + ex.Message);
                    }
                });
                // A Harbor that just linked gets its Unreachable logins re-checked now, not at the next scheduled pass.
                _ = Task.Run(async () =>
                {
                    try
                    {
                        if (await linkVerifier.VerifyHarborLoginsAsync(harborId).ConfigureAwait(false) > 0) admiralService.RequestDispatch();
                    }
                    catch (Exception ex)
                    {
                        _Components.Logging.Warn(_Header + "runtime login re-check after Harbor " + harborId + " linked failed: " + ex.Message);
                    }
                });
            };
            _Components.AgentLifecycle.SetCliPermissionService(_Components.CliPermissions);

            // Ask Armada black box cards: read as the conversation's owner; mentioned missions with an entry link their card.
            _Components.Conversations.Snapshots.BlackBox = _Components.BlackBox?.Service;
            _Components.AskActions.BlackBox = _Components.BlackBox?.Service;
            _Components.AskTurns.OnConversationText = (thread, text) => _Components.AskActions.LinkMentionedBlackBoxesAsync(thread, text);
            _Components.Conversations.HarborPromptSupport = (tenantId, runtime) => _Components.HarborConnectionManager != null && _Components.HarborConnectionManager.AnyHarborCanPrompt(tenantId, runtime);

            // Push notifications to the mobile apps: fed from the hub's broadcast points and new Ask proposals; delivery
            // runs on a background worker and never blocks or fails the operation that raised it.
            if (PushTransport == null) PushTransport = new Armada.Core.Services.Push.ExpoPushTransport();
            _Components.PushNotifications = new Armada.Core.Services.Push.PushNotificationService(_Components.Database, _Components.Settings, _Components.Logging, PushTransport);
            _Components.PushNotifications.Catalog = ServerCatalogResource.Load(_Components.Logging);
            _Components.PushDevices = new Armada.Core.Services.Push.PushDeviceService(_Components.Database, _Components.Settings, _Components.Logging);
            _Components.WebSocketHub.SetPushNotificationService(_Components.PushNotifications);
            Armada.Core.Services.Push.PushNotificationService pushNotifications = _Components.PushNotifications;
            _Components.ModelAlertService.AlertRaised = alert =>
            {
                if (_Components.Settings.ModelAlerts.PushEnabled) pushNotifications.OnModelAlertRaised(alert);
            };
            _Components.Conversations.OnProposalCreated = proposal => pushNotifications.OnAskProposalCreated(proposal);
            _Components.MissionRecovery.OnRecoveryExhausted = (original, incident) => pushNotifications.OnRecoveryExhausted(original, incident.Id, incident.RecoveryAttempts);
            _Components.PushNotifications.Start();
            _Components.AskTracker.ExpireProposals = async (CancellationToken expireToken) =>
            {
                int expired = await _Components.AskActions.Decisions.LapseDueAsync(expireToken).ConfigureAwait(false);
                try { await _Components.CliPermissions.SweepAsync(expireToken).ConfigureAwait(false); }
                catch (Exception sweepEx) when (!(sweepEx is OperationCanceledException)) { _Components.Logging.Warn(_Header + "CLI permission sweep failed: " + sweepEx.Message); }
                return expired;
            };

            AgentTaskWiring.Apply(_Components, missionService.Lineages);
            ContactWiring.Apply(_Components, missionService.Lineages, admiralService.Turns);
            EscalationWiring.Apply(_Components, admiralService, pushNotifications, missionService.Lineages.Guard, missionService.Lineages.Events as WebSocketLineageEvents);
            FindingWiring.Apply(_Components, missionService, admiralService.Waiting);
            RemoteWiring.Apply(_Components, missionService);
            _Components.A2A = await Armada.Server.A2A.A2AWiring.ApplyAsync(_Components, ctx => Routes.AuthenticateRequestAsync(ctx, false), ctx => _Components.LoginRateLimiter?.RecordAddressFailure(AuthRoutes.ClientAddress(ctx))).ConfigureAwait(false);
            VesselScaffoldWiring.Apply(_Components);
            ServerReleaseWiring.Apply(_Components);
            ServerDeskWiring.Apply(_Components);
            WakeWiring.Apply(_Components, missionService.Lineages);
            TriggerWiring.Apply(_Components, missionService.Lineages);
            ChatWiring.Apply(_Components, missionService.Lineages.Guard, ChatServices);
            InsightsWiring.Apply(_Components);

            Routes.RegisterRoutes();
            Routes.MarkExperimentalRoutes();
            Routes.InitializeDashboard();

            // Register WebSocket route on the main REST server
            _Components.App.WebSocket("/ws", _Components.WebSocketHub.HandleWebSocketAsync);
            _Components.Logging.Debug(_Header + "WebSocket route registered at /ws");

            _Components.App.WebSocket(_Components.Settings.Harbor.LinkPath, _Components.HarborLinkEndpoint.HandleWebSocketAsync);
            _Components.Logging.Debug(_Header + "Harbor link route registered at " + _Components.Settings.Harbor.LinkPath);

            // A Harbor link cannot outlive the Admiral: before the listener accepts links, close any link state a previous
            // run left open.
            int settled = await _Components.HarborMetricsRecorder.ReconcileOnStartupAsync(_Components.TokenSource.Token).ConfigureAwait(false);
            if (settled > 0) _Components.Logging.Debug(_Header + "recorded " + settled + " Harbor link(s) as disconnected while the Admiral was stopped");

            // Watson 7 StartAsync is long-running; Start() binds and returns after
            // scheduling the accept loop.
            // Endpoint breakers, launch backoff and outage starts from the previous run (RS-3.7).
            await missionService.LoadRecoveryStateAsync(_Components.TokenSource.Token).ConfigureAwait(false);
            await admiralService.LoadRecoveryStateAsync(_Components.TokenSource.Token).ConfigureAwait(false);

            int restoredJobs = await _Components.AgentLifecycle.RestoreHarborMissionsAsync(_Components.TokenSource.Token).ConfigureAwait(false);
            _Components.Logging.Info(_Header + "restored ownership of " + restoredJobs + " Harbor mission job(s) before accepting links");
            _Components.App.Start(_Components.TokenSource.Token);
            _Components.Logging.Info(_Header + "REST API started on port " + _Components.Settings.AdmiralPort);

            // Give existing vessels without a workflow profile one from the matching built-in template (reading each
            // repository's file list can clone, so this runs in the background and never delays startup).
            CancellationToken sweepToken = _Components.TokenSource.Token;
            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(15), sweepToken).ConfigureAwait(false);
                    await _Components.DefaultWorkflowProfiles.SweepAsync(sweepToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex)
                {
                    _Components.Logging.Warn(_Header + "default workflow profile sweep failed: " + ex.Message);
                }
            });

            // Initialize MCP server
            // HttpListener cannot bind the literal 0.0.0.0 (the MCP listener silently never started in containers
            // configured that way); "*" is the HttpListener spelling of "all interfaces".
            string mcpHostname = String.Equals(_Components.Settings.Rest.Hostname, "0.0.0.0", StringComparison.Ordinal) ? "*" : _Components.Settings.Rest.Hostname;
            _Components.McpServer = new McpHttpServer(mcpHostname, _Components.Settings.McpPort);
            _Components.McpServer.ServerName = ArmadaConstants.ProductName;
            _Components.McpServer.ServerVersion = ArmadaConstants.ProductVersion;
            // Voltaic 2.1.4+ reports a throwing handler as a generic isError result; surface Armada's
            // exception messages (e.g. "captain not found") so agents can react to them, as before.
            _Components.McpServer.IncludeToolExceptionMessages = true;
            _Components.McpServer.RateLimits.ToolCallsPerSecond = _Components.Settings.Mcp.ToolCallsPerSecond;
            _Components.McpServer.AuthenticationHandler = Mcp.AuthenticateMcpRequestAsync;
            _Components.McpServer.UnknownToolHandler = Armada.Server.Mcp.McpToolCallAdapter.AnswerUnknownToolAsync;
            Mcp.RegisterMcpTools();
            // AC4: a usage tool call that omits a declared required argument is a JSON-RPC invalid-params protocol
            // error (-32602), not an isError tool result. Other tools keep Voltaic's default dispatch unchanged.
            if (!Armada.Server.Mcp.McpRequiredArgumentGuard.Install(_Components.McpServer, Armada.Server.Mcp.Tools.McpUsageTools.ProtocolRequiredArguments))
                _Components.Logging.Warn(_Header + "MCP required-argument guard not installed; the MCP library's tools/call dispatcher could not be captured");
            // Employees offered as tools (AG-4.15): in each caller's own list, and called through the unknown tool handler.
            _Components.EmployeeTools.IsServerTool = name => ToolOffers.IsReach(name) || Armada.Core.Authorization.McpToolAuthorizationRegistry.TryGet(name, out _);
            Armada.Server.Mcp.McpEmployeeToolHost.Install(_Components.McpServer, _Components.EmployeeTools);
            // Outermost, so a call through the search tool passes every check as the tool it names.
            if (!Armada.Server.Mcp.McpToolListFilter.Install(_Components.McpServer, _Components.Authority, _Components.EmployeeTools, _Components.Database))
                _Components.Logging.Warn(_Header + "MCP tool list filter not installed; every caller sees every tool, and the check at each call still applies");
            // Black box resources and prompts (Voltaic resource templates and prompts; plan 8.2).
            if (_Components.BlackBox != null) Armada.Server.Mcp.Tools.McpBlackBoxResources.Register(_Components.McpServer, _Components.BlackBox.Service);
            // Black box recovery runs and recommendation applies execute their recorded action through the registered
            // MCP tool handlers, as the caller.
            if (_Components.BlackBox != null) _Components.BlackBox.Service.ActionExecutor = new BlackBoxMcpActionExecutor(_Components.AskActions);

            Mcp.StartMcpListener();
            _Components.Logging.Info(_Header + "MCP server started on port " + _Components.Settings.McpPort);

            _Components.AskTracker.Start(_Components.TokenSource.Token);
            _Components.Logging.Debug(_Header + "lineage tracker started");
            // What people said before the last stop, and what Armada still has to tell an executive, is answered now.
            await _Components.AskTurns.ResumeAsync(_Components.TokenSource.Token).ConfigureAwait(false);
            await ContactWiring.RecoverAsync(_Components).ConfigureAwait(false);

            _Components.RemoteTunnel.Start(_Components.TokenSource.Token);
            _Components.Logging.Info(_Header + "remote tunnel manager started");
            A2APublishedReader.ReportAddress(_Components);

            try
            {
                await _Components.VesselImportService.RecoverAsync(_Components.TokenSource.Token).ConfigureAwait(false);
                _Components.Logging.Debug(_Header + "vessel import recovery completed");
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "vessel import recovery error: " + ex.ToString());
            }

            _Components.StorageInventory.Start();
            _Components.BlackBox?.Background.Start();
            _Components.BlackBox?.Insights.Background.Start();
            _Components.ModelAlertService.Start();
            _Components.RuntimeLoginVerification?.Start();

            // Rebuild the default-on capture groups now so the
            // scheduler starts from a complete picture (with randomized initial due times).
            try
            {
                await _Components.UsageCaptureScheduler.RebuildAsync(_Components.TokenSource.Token).ConfigureAwait(false);
                if (_Components.Settings.UsageCapture.EffectiveEnabled)
                    _Components.Logging.Debug(_Header + "usage capture scheduler started with " + _Components.UsageCaptureScheduler.Groups().Count + " group(s)");
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "usage capture scheduler startup error: " + ex.ToString());
            }

            // Start health check loop
            _Components.HealthCheckTask = Maintenance.HealthCheckLoopAsync(_Components.TokenSource.Token);
            admiralService.StartDispatcher(_Components.TokenSource.Token);
            // Usage capture runs on its own loop: captures must stay fresh even while a health check is busy, because
            // captain selection treats stale usage as unknown.
            _Components.UsageCaptureTask = Maintenance.UsageCaptureLoopAsync(_Components.TokenSource.Token);
            _Components.TenantSweepTask = Maintenance.TenantSweepLoopAsync(_Components.TokenSource.Token);
            _Components.SocketCredentialTask = Maintenance.SocketCredentialLoopAsync(_Components.TokenSource.Token);
        }

        /// <summary>
        /// Stop the Admiral server.
        /// </summary>
        public void Stop()
        {
            _Components.Logging.Info(_Header + "stopping");
            try
            {
                if (_Components.App?.IsListening == true)
                    _Components.App.Stop();
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "REST API stop error: " + ex.ToString());
            }
            // Stop Admiral-local subprocesses; Harbor-owned missions survive and are reattached on startup.
            // Runs before the token is cancelled and the database is disposed (it needs both).
            try
            {
                _Components.Admiral?.StopAllAgentProcessesAsync().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "error stopping agent processes on shutdown: " + ex.ToString());
            }

            // In-process hosts and tests may start another Admiral before this process exits. Release local
            // append handles now (especially on Windows), without stopping their Harbor-owned agents.
            _Components.AgentLifecycle?.DetachHarborMissions();

            // Keep the Harbors' last minute of heartbeat samples.
            try
            {
                _Components.HarborMetricsRecorder?.FlushAsync(CancellationToken.None).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "error writing Harbor link samples on shutdown: " + ex.Message);
            }

            try
            {
                _Components.RuntimeLoginVerification?.StopAsync().GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "error stopping runtime login verification: " + ex.Message);
            }

            _Components.VesselHealthService?.Dispose();
            try
            {
                _Components.BlackBox?.Background.StopAsync().GetAwaiter().GetResult();
                _Components.BlackBox?.Insights.Background.StopAsync().GetAwaiter().GetResult();
                _Components.ModelAlertService?.StopAsync().GetAwaiter().GetResult();
                _Components.BlackBox?.Dispose();
            }
            catch (Exception ex)
            {
                _Components.Logging.Warn(_Header + "error stopping the black box on shutdown: " + ex.Message);
            }
            _Components.TokenSource.Cancel();
            _Components.Chat?.Host.DisposeAsync().AsTask().GetAwaiter().GetResult();
            _Components.Chat?.Voice.Dispose();
            _Components.A2A?.Dispose();
            _Components.AskTracker?.Stop();
            _Components.PushNotifications?.Dispose();
            _Components.FleetActionRunner?.Stop();
            _Components.RemoteTunnel?.StopAsync().GetAwaiter().GetResult();
            _Components.RemoteA2ARelay?.Dispose();
            _Components.RemoteDashboardRelay?.DisposeAsync().GetAwaiter().GetResult();
            _Components.McpServer?.Stop();
            _Components.AgentAudit?.DisposeAsync().AsTask().GetAwaiter().GetResult();
            _Components.StorageInventory?.Dispose();
            _Components.UsageSelectionConfiguration?.Dispose();
            _Components.Database?.Dispose();
            HeldSpans.CloseAll();
            _Components.TelemetryHost?.Dispose();
            _Components.UsagePricing?.Dispose();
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
            if (_Components.App == null) return routes;
            foreach (WatsonWebserver.Core.Routing.RoutingGroup group in new WatsonWebserver.Core.Routing.RoutingGroup[] { _Components.App.Routes.PreAuthentication, _Components.App.Routes.PostAuthentication })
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
        /// response type names). Used by the API surface generator (docs/API_SURFACE_2.0.md) and the API contract test.
        /// </summary>
        /// <returns>Route descriptors in registration order.</returns>
        public List<RestRouteDescriptor> GetRestRouteDescriptors()
        {
            List<RestRouteDescriptor> routes = new List<RestRouteDescriptor>();
            if (_Components.App == null) return routes;
            foreach (WatsonWebserver.Core.Routing.RoutingGroup group in new WatsonWebserver.Core.Routing.RoutingGroup[] { _Components.App.Routes.PreAuthentication, _Components.App.Routes.PostAuthentication })
            {
                foreach (WatsonWebserver.Core.Routing.StaticRoute route in group.Static.GetAll())
                    routes.Add(RestRouteDescriptor.From(route.Method.ToString().ToUpperInvariant(), route.Path.Length > 1 ? route.Path.TrimEnd('/') : route.Path, route.OpenApiMetadata));
                foreach (WatsonWebserver.Core.Routing.ParameterRoute route in group.Parameter.GetAll())
                    routes.Add(RestRouteDescriptor.From(route.Method.ToString().ToUpperInvariant(), route.Path, route.OpenApiMetadata));
            }

            return routes;
        }

        #endregion
    }
}
