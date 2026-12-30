namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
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
    /// The services and state the Admiral server composes at startup, shared by <see cref="ArmadaServer"/> (the composition
    /// root) and the collaborators that serve its routes, MCP tools, events and background loops (R17-3.2).
    /// Thread safety: set during startup and shutdown; read from any thread afterwards.
    /// </summary>
    internal sealed class ArmadaServerComponents
    {
        #region Internal-Members

        /// <summary>The server's logging.</summary>
        internal LoggingModule Logging { get; set; } = null!;

        /// <summary>The clock that wakes, triggers, desks, reports and notifications run by. Set before the server starts; tests give one they move.</summary>
        internal TimeProvider Time { get; set; } = TimeProvider.System;

        /// <summary>The server's settings.</summary>
        internal ArmadaSettings Settings { get; set; } = null!;

        /// <summary>The server's quiet.</summary>
        internal bool Quiet { get; set; }

        /// <summary>The server's telemetry host.</summary>
        internal ArmadaTelemetryHost? TelemetryHost { get; set; }

        /// <summary>The server's database.</summary>
        internal DatabaseDriver Database { get; set; } = null!;

        /// <summary>The server's git.</summary>
        internal IGitService Git { get; set; } = null!;

        /// <summary>The server's docks.</summary>
        internal IDockService Docks { get; set; } = null!;

        /// <summary>
        /// Reading docks of conversations on a vessel (AG-3.13).
        /// </summary>
        internal Armada.Server.Ask.ReadingDockService? ReadingDocks { get; set; } = null;

        /// <summary>Artifacts (AG-6.9).</summary>
        internal ArtifactService Artifacts { get; set; } = null!;

        /// <summary>Scratch workspaces (AG-6.8), the mission service's own instance.</summary>
        internal ScratchWorkspaceService ScratchWorkspaces { get; set; } = null!;

        /// <summary>The server's admiral.</summary>
        internal IAdmiralService Admiral { get; set; } = null!;

        /// <summary>The server's runtime factory.</summary>
        internal AgentRuntimeFactory RuntimeFactory { get; set; } = null!;

        /// <summary>
        /// Called with the runtime factory as soon as it exists, before anything is dispatched. A started server takes up waiting
        /// work at once, so a test that replaced the runtimes after the start could launch a real agent CLI.
        /// </summary>
        internal Action<AgentRuntimeFactory>? RuntimesCreated { get; set; } = null;

        /// <summary>The server's runtime logins.</summary>
        internal RuntimeLoginService? RuntimeLogins { get; set; } = null;

        /// <summary>The server's admiral runtime detector.</summary>
        internal Armada.Core.Harbor.HarborRuntimeDetector AdmiralRuntimeDetector { get; set; } = new Armada.Core.Harbor.HarborRuntimeDetector();

        /// <summary>The server's runtime login operations.</summary>
        internal IRuntimeLoginOperations? RuntimeLoginOperations { get; set; } = null;

        /// <summary>The server's runtime login verification.</summary>
        internal RuntimeLoginVerificationService? RuntimeLoginVerification { get; set; } = null;

        /// <summary>The server's app.</summary>
        internal Webserver App { get; set; } = null!;

        /// <summary>The server's OpenAPI document.</summary>
        internal OpenApi.OpenApiEndpoint OpenApi { get; set; } = null!;

        /// <summary>The server's mcp server.</summary>
        internal McpHttpServer McpServer { get; set; } = null!;

        /// <summary>The server's web socket hub.</summary>
        internal ArmadaWebSocketHub WebSocketHub { get; set; } = null!;

        /// <summary>The server's merge queue.</summary>
        internal IMergeQueueService MergeQueue { get; set; } = null!;

        /// <summary>The server's transitions.</summary>
        internal MissionTransitions Transitions { get; set; } = null!;

        /// <summary>The server's job service.</summary>
        internal Armada.Core.Services.JobService JobService { get; set; } = null!;

        /// <summary>The server's mission recovery.</summary>
        internal Armada.Core.Services.MissionRecoveryCoordinator MissionRecovery { get; set; } = null!;

        /// <summary>The server's landing service.</summary>
        internal LandingService LandingService { get; set; } = null!;

        /// <summary>The server's template service.</summary>
        internal IMessageTemplateService TemplateService { get; set; } = null!;

        /// <summary>The server's prompt template service.</summary>
        internal IPromptTemplateService PromptTemplateService { get; set; } = null!;

        /// <summary>The server's employee seed service.</summary>
        internal PipelineSeedService PipelineSeedService { get; set; } = null!;

        /// <summary>The server's organization tree, which holds the depth limit.</summary>
        internal OrganizationTreeService OrganizationTree { get; set; } = null!;

        /// <summary>The server's office service, which knows who may talk to each executive.</summary>
        internal OfficeService Offices { get; set; } = null!;

        /// <summary>The server's employee service, the one owner of employee writes.</summary>
        internal EmployeeService Employees { get; set; } = null!;

        /// <summary>The server's company structure service: the reorganization of the built-in employees and its Needs You item.</summary>
        internal Armada.Core.Services.Organization.CompanyReorganizationService CompanyStructure { get; set; } = null!;

        /// <summary>The server's organization manifest service (export, preview, apply, revert).</summary>
        internal Armada.Core.Services.Organization.OrganizationManifestService OrganizationManifests { get; set; } = null!;

        /// <summary>The server's organization advice service.</summary>
        internal Armada.Core.Services.Organization.OrganizationAdviceService OrganizationAdvice { get; set; } = null!;

        /// <summary>The server's freeze service.</summary>
        internal FreezeService Freezes { get; set; } = null!;

        /// <summary>The server's budget service (AG-7.16).</summary>
        internal BudgetService Budgets { get; set; } = null!;

        /// <summary>Counts what a lineage took (AG-7.13).</summary>
        internal LineageRetrospectiveService Retrospectives { get; set; } = null!;

        /// <summary>Records with a retention of their own in a tenant's entitlements (AG-7.17).</summary>
        internal System.Collections.Generic.List<Armada.Core.Services.Interfaces.ITenantRetainedRecords> TenantRetained { get; } = new System.Collections.Generic.List<Armada.Core.Services.Interfaces.ITenantRetainedRecords>();

        /// <summary>The directory: employees finding each other (AG-3.9).</summary>
        internal EmployeeDirectoryService Directory { get; set; } = null!;

        /// <summary>Agent Cards (AG-3.10).</summary>
        internal AgentCardService AgentCards { get; set; } = null!;

        /// <summary>Team connections (AG-3.11).</summary>
        internal TeamConnectionService TeamConnections { get; set; } = null!;

        /// <summary>Skill writes with reach (AG-3.8).</summary>
        internal SkillService Skills { get; set; } = null!;

        /// <summary>Skills of employees (AG-3.8).</summary>
        internal EmployeeSkillService EmployeeSkills { get; set; } = null!;

        /// <summary>The guard limits, which apply, and their trips (AG-7.10).</summary>
        internal GuardService Guards { get; set; } = null!;

        /// <summary>The server's lineage service.</summary>
        internal LineageService Lineages { get; set; } = null!;

        /// <summary>
        /// Agent tasks: assigning work and the task record.
        /// </summary>
        internal AgentTaskService AgentTasks { get; set; } = null!;

        /// <summary>
        /// Consults between employees.
        /// </summary>
        internal ConsultService Consults { get; set; } = null!;

        /// <summary>
        /// Messages between employees and people.
        /// </summary>
        internal AgentMessageService AgentMessages { get; set; } = null!;

        /// <summary>
        /// Escalations: questions employees cannot settle.
        /// </summary>
        internal ManagerEscalationService Escalations { get; set; } = null!;

        /// <summary>
        /// Disputes over findings. The findings service opens them and sets <see cref="DisputeService.Outcomes"/>.
        /// </summary>
        internal DisputeService Disputes { get; set; } = null!;

        /// <summary>
        /// Takes over what the two sides of a finding cannot settle.
        /// </summary>
        internal FindingMediation? Mediation { get; set; } = null;

        /// <summary>
        /// Findings.
        /// </summary>
        internal FindingService Findings { get; set; } = null!;

        /// <summary>
        /// The A2A binding (AG-4.4): agents at /a2a/{tenant}/{handle}, answered in PreRouting.
        /// </summary>
        internal Armada.Server.A2A.A2AHost? A2A { get; set; } = null;

        /// <summary>Peers (AG-4.12).</summary>
        internal Armada.Core.Services.Peers.PeerService Peers { get; set; } = null!;

        /// <summary>Remote employees (AG-4.13, AG-4.14).</summary>
        internal Armada.Core.Services.Remote.RemoteEmployeeService RemoteEmployees { get; set; } = null!;

        /// <summary>Handlers of the calls to remote employees, and the keys their cards are checked with.</summary>
        internal Armada.Server.Remote.VaultRemoteOutboundHandlers RemoteOutbound { get; set; } = null!;

        /// <summary>Employees offered as MCP tools (AG-4.15).</summary>
        internal EmployeeToolService EmployeeTools { get; set; } = null!;

        /// <summary>Stages of remote employees (AG-4.13).</summary>
        internal Armada.Core.Services.Remote.RemoteStageRunner RemoteStages { get; set; } = null!;
        /// <summary>Desks of executives and managers (AG-5.4).</summary>
        internal DeskService Desks { get; set; } = null!;

        /// <summary>Employee inboxes: kinds, redelivery and forwarding (AG-5.3).</summary>
        internal EmployeeInboxService EmployeeInbox { get; set; } = null!;

        /// <summary>The Insights rollup job (AG-9.2).</summary>
        internal Armada.Core.Services.Insights.InsightsRollupService InsightsRollup { get; set; } = null!;

        /// <summary>Insights (AG-9.4).</summary>
        internal Armada.Core.Services.Insights.InsightsService Insights { get; set; } = null!;

        /// <summary>Reports and briefs (AG-5.10).</summary>
        internal ReportService Reports { get; set; } = null!;

        /// <summary>Notification endpoints (AG-5.11).</summary>
        internal NotificationEndpointService NotificationEndpoints { get; set; } = null!;

        /// <summary>Raises notification events and sends their deliveries (AG-5.11). Other services raise their events here.</summary>
        internal NotificationDispatcher Notifications { get; set; } = null!;

        /// <summary>Raises the notification events of conditions (AG-5.11).</summary>
        internal NotificationMonitor NotificationMonitor { get; set; } = null!;

        /// <summary>Delivery preferences of people (AG-5.12).</summary>
        internal DeliveryPreferenceService DeliveryPreferences { get; set; } = null!;

        /// <summary>Called after a person's answer to a Needs You item is recorded (withdraws its pushes, AG-5.12).</summary>
        internal Action<AttentionEvent>? AttentionCommitted { get; set; } = null;

        /// <summary>
        /// Standing orders, and the wakes a person reads.
        /// </summary>
        internal StandingOrderService StandingOrders { get; set; } = null!;

        /// <summary>
        /// How wakes end: the outcome tool, the end of a wake turn.
        /// </summary>
        internal WakeOutcomeService WakeOutcomes { get; set; } = null!;

        /// <summary>
        /// The wake scheduler, the single owner of "is it time".
        /// </summary>
        internal WakeScheduler Wakes { get; set; } = null!;

        /// <summary>Triggers (AG-5.7): their management, what receives deliveries, and what starts their work.</summary>
        internal Armada.Core.Services.Triggers.TriggerService Triggers { get; set; } = null!;

        /// <summary>Receives webhook, GitHub and event deliveries to triggers.</summary>
        internal Armada.Core.Services.Triggers.TriggerReceiver TriggerReceiver { get; set; } = null!;

        /// <summary>Slack and Microsoft Teams (AG-16): connections, links, linked people, posts and the open connections.</summary>
        internal ChatComponents Chat { get; set; } = null!;

        /// <summary>Starts the work of accepted fires, in batches.</summary>
        internal Armada.Core.Services.Triggers.TriggerDispatcher TriggerDispatcher { get; set; } = null!;

        /// <summary>
        /// New repositories: scaffold, create, push and register (AG-6.16).
        /// </summary>
        internal Armada.Core.Services.Scaffolding.VesselScaffoldService VesselScaffolds { get; set; } = null!;

        /// <summary>
        /// Takes the calls of mission runs as signs of life.
        /// </summary>
        internal RunHeartbeat? RunHeartbeat { get; set; } = null;

        internal Armada.Core.Services.Authority.AuthorityService Authority { get; set; } = null!;

        internal Armada.Core.Services.Authority.AuthorityGrantService AuthorityGrants { get; set; } = null!;

        /// <summary>
        /// Moves, retirements and restorations of employees.
        /// </summary>
        internal TreeOperationService TreeOperations { get; set; } = null!;

        /// <summary>
        /// Retunes and retune locks.
        /// </summary>
        internal RetuneService Retunes { get; set; } = null!;

        /// <summary>
        /// Trials and shadow runs.
        /// </summary>
        internal TrialService Trials { get; set; } = null!;

        /// <summary>
        /// Hiring (AG-3.1).
        /// </summary>
        internal Armada.Core.Services.Hiring.HiringService Hiring { get; set; } = null!;

        /// <summary>
        /// Employee templates (AG-3.2).
        /// </summary>
        internal Armada.Core.Services.Hiring.EmployeeTemplateService EmployeeTemplates { get; set; } = null!;

        internal Armada.Core.Services.Containment.ContainmentService Containment { get; set; } = null!;

        /// <summary>The server's seeding of the built-in organization of each tenant.</summary>
        internal EmployeeSeedService EmployeeSeeds { get; set; } = null!;

        /// <summary>The server's log rotation.</summary>
        internal LogRotationService LogRotation { get; set; } = null!;

        /// <summary>The server's data expiry.</summary>
        internal DataExpiryService? DataExpiry { get; set; } = null;

        /// <summary>The server's retention.</summary>
        internal RetentionService Retention { get; set; } = null!;

        /// <summary>The agent audit.</summary>
        internal AgentAuditService AgentAudit { get; set; } = null!;

        /// <summary>What is recorded around every REST request.</summary>
        internal Armada.Server.Records.RequestRecords RequestRecords { get; set; } = null!;

        /// <summary>What is recorded around every MCP call.</summary>
        internal Armada.Server.Records.McpCallRecords McpRecords { get; set; } = null!;

        /// <summary>The server's storage inventory.</summary>
        internal StorageInventoryService StorageInventory { get; set; } = null!;

        /// <summary>The server's black box.</summary>
        internal Armada.Core.BlackBox.BlackBoxRuntime? BlackBox { get; set; } = null;

        /// <summary>The server's remote tunnel.</summary>
        internal RemoteTunnelManager RemoteTunnel { get; set; } = null!;

        /// <summary>The server's remote dashboard relay.</summary>
        internal RemoteDashboardRelayService RemoteDashboardRelay { get; set; } = null!;

        /// <summary>Answers the A2A requests the proxy relays (AG-4.17).</summary>
        internal RemoteA2ARelayService RemoteA2ARelay { get; set; } = null!;
        internal RelayedTrafficGuard RelayedTraffic { get; } = new RelayedTrafficGuard();

        /// <summary>The server's workspace.</summary>
        internal IWorkspaceService Workspace { get; set; } = null!;

        /// <summary>The server's vessel hosts.</summary>
        internal VesselHostResolver? VesselHosts { get; set; } = null;

        /// <summary>The server's request history capture.</summary>
        internal RequestHistoryCaptureService RequestHistoryCapture { get; set; } = null!;

        /// <summary>The server's workflow profile service.</summary>
        internal WorkflowProfileService WorkflowProfileService { get; set; } = null!;

        /// <summary>The server's default workflow profiles.</summary>
        internal DefaultWorkflowProfileProvisioner DefaultWorkflowProfiles { get; set; } = null!;

        /// <summary>The server's project profile service.</summary>
        internal ProjectProfileService ProjectProfileService { get; set; } = null!;

        /// <summary>The server's vessel readiness service.</summary>
        internal VesselReadinessService VesselReadinessService { get; set; } = null!;

        /// <summary>The server's vessel health service.</summary>
        internal Armada.Core.Services.Health.VesselHealthService VesselHealthService { get; set; } = null!;

        /// <summary>The server's environment service.</summary>
        internal DeploymentEnvironmentService EnvironmentService { get; set; } = null!;

        /// <summary>The server's stage outcome service.</summary>
        internal StageOutcomeService StageOutcomeService { get; set; } = null!;

        /// <summary>The server's stage outcome access.</summary>
        internal StageOutcomeAccessService StageOutcomeAccess { get; set; } = null!;

        /// <summary>The server's model probe service.</summary>
        internal ModelProbeService ModelProbeService { get; set; } = null!;

        /// <summary>The server's model probe access.</summary>
        internal ModelProbeAccessService ModelProbeAccess { get; set; } = null!;

        /// <summary>The server's model profile access.</summary>
        internal ModelProfileAccessService ModelProfileAccess { get; set; } = null!;

        /// <summary>The server's model alert service.</summary>
        internal ModelAlertService ModelAlertService { get; set; } = null!;

        /// <summary>The server's model alert access.</summary>
        internal ModelAlertAccessService ModelAlertAccess { get; set; } = null!;

        /// <summary>The server's battery run service.</summary>
        internal BatteryRunService BatteryRunService { get; set; } = null!;

        /// <summary>The server's battery access.</summary>
        internal BatteryAccessService BatteryAccess { get; set; } = null!;

        /// <summary>The server's usage access.</summary>
        internal UsageAccessService UsageAccess { get; set; } = null!;

        /// <summary>The server's usage pricing.</summary>
        internal Armada.Core.Services.Pricing.UsagePricingService? UsagePricing { get; set; } = null;

        /// <summary>The server's runtime login access.</summary>
        internal RuntimeLoginAccessService RuntimeLoginAccess { get; set; } = null!;

        /// <summary>The server's check run service.</summary>
        internal CheckRunService CheckRunService { get; set; } = null!;

        /// <summary>The server's objective service.</summary>
        internal ObjectiveService ObjectiveService { get; set; } = null!;

        /// <summary>The server's release service.</summary>
        internal ReleaseService ReleaseService { get; set; } = null!;

        /// <summary>The server's deployment service.</summary>
        internal DeploymentService DeploymentService { get; set; } = null!;

        /// <summary>The server's incident service.</summary>
        internal IncidentService IncidentService { get; set; } = null!;

        /// <summary>The server's runbook service.</summary>
        internal RunbookService RunbookService { get; set; } = null!;

        /// <summary>The server's git hub integration service.</summary>
        internal GitHubIntegrationService GitHubIntegrationService { get; set; } = null!;

        /// <summary>The server's manual landing reconciler.</summary>
        internal ManualLandingReconciler ManualLandingReconciler { get; set; } = null!;

        /// <summary>The server's landing reconciler.</summary>
        internal LandingReconciler LandingReconciler { get; set; } = null!;

        /// <summary>The server's landing preview service.</summary>
        internal LandingPreviewService LandingPreviewService { get; set; } = null!;

        /// <summary>The server's historical timeline service.</summary>
        internal HistoricalTimelineService HistoricalTimelineService { get; set; } = null!;

        /// <summary>The server's model endpoint service.</summary>
        internal ModelEndpointService ModelEndpointService { get; set; } = null!;

        /// <summary>The server's harbor service.</summary>
        internal HarborService HarborService { get; set; } = null!;

        /// <summary>The server's harbor metrics recorder.</summary>
        internal HarborMetricsRecorder HarborMetricsRecorder { get; set; } = null!;

        /// <summary>The server's harbor metrics service.</summary>
        internal HarborMetricsService HarborMetricsService { get; set; } = null!;

        /// <summary>The server's harbor job control.</summary>
        internal HarborJobControlService HarborJobControl { get; set; } = null!;

        /// <summary>The server's harbor connection manager.</summary>
        internal HarborConnectionManager HarborConnectionManager { get; set; } = null!;

        /// <summary>The server's usage capture.</summary>
        internal Armada.Core.Services.UsageCaptureService UsageCapture { get; set; } = null!;

        /// <summary>The server's usage capture scheduler.</summary>
        internal Armada.Core.Services.UsageCaptureScheduler UsageCaptureScheduler { get; set; } = null!;

        /// <summary>The server's launch router.</summary>
        internal CaptainLaunchRouter LaunchRouter { get; set; } = null!;

        /// <summary>The server's harbor link endpoint.</summary>
        internal HarborLinkEndpoint HarborLinkEndpoint { get; set; } = null!;

        /// <summary>The server's vessel service.</summary>
        internal IVesselService VesselService { get; set; } = null!;

        /// <summary>The server's vessel import service.</summary>
        internal IVesselImportService VesselImportService { get; set; } = null!;

        /// <summary>The server's fleet categorization service.</summary>
        internal IFleetCategorizationService FleetCategorizationService { get; set; } = null!;

        /// <summary>The server's fleet action runner.</summary>
        internal FleetActionRunner FleetActionRunner { get; set; } = null!;

        /// <summary>The server's fleet action service.</summary>
        internal FleetActionService FleetActionService { get; set; } = null!;

        /// <summary>The server's session token service.</summary>
        internal Armada.Core.Security.ISecretProtector Secrets { get; set; } = null!;

        internal CredentialService Credentials { get; set; } = null!;

        internal IElevationService Elevation { get; set; } = null!;

        internal FirstCredentialService FirstCredential { get; set; } = null!;

        /// <summary>The secret store of the vault (AG-4.1).</summary>
        internal ISecretStore SecretStore { get; set; } = null!;

        /// <summary>Reveal scopes of personal tokens (AG-4.2).</summary>
        internal RevealScopeService RevealScopes { get; set; } = null!;

        /// <summary>
        /// Resolves secrets whose value is at the Admiral or on its host (AG-8.2).
        /// </summary>
        internal ISecretProvider SecretProviders { get; set; } = null!;

        /// <summary>
        /// Keeps the secrets of the settings in the vault (AG-8.3).
        /// </summary>
        internal Armada.Core.Services.Secrets.SettingsSecretService SettingsSecrets { get; set; } = null!;

        /// <summary>
        /// Keeps in step with the secrets that live on Harbors (AG-8.33).
        /// </summary>
        internal Armada.Core.Services.Secrets.HeldSecretService HeldSecrets { get; set; } = null!;

        /// <summary>
        /// Asks the release pipeline before a registry key is handed over, or null when there is none (AG-8.4, AG-8.13).
        /// </summary>
        internal Armada.Core.Services.Interfaces.IReleaseSecretGate? ReleaseSecretGate { get; set; } = null;

        /// <summary>
        /// Decides what a process is handed (AG-8.5).
        /// </summary>
        internal Armada.Core.Services.Secrets.SecretDeliveryPlanner SecretPlanner { get; set; } = null!;

        /// <summary>
        /// Reads the values of a plan and records their use (AG-8.5).
        /// </summary>
        internal Armada.Core.Services.Secrets.SecretDeliveryService SecretDelivery { get; set; } = null!;

        /// <summary>
        /// Gives a run the value of a granted secret when it asks (get_secret).
        /// </summary>
        internal Armada.Core.Services.Secrets.SecretFetchService SecretFetch { get; set; } = null!;

        /// <summary>
        /// Prepares the turns of conversations for secrets.
        /// </summary>
        internal TurnSecretDelivery TurnSecrets { get; set; } = null!;

        /// <summary>
        /// Looks in commits for the values of secrets before they are pushed or merged (AG-11.4).
        /// </summary>
        internal Armada.Core.Services.Secrets.CommitSecretCheck CommitSecrets { get; set; } = null!;

        /// <summary>
        /// Takes the values of granted secrets out of a text that leaves Armada, such as a post to an issue tracker (AG-8.7).
        /// </summary>
        internal Armada.Core.Services.Secrets.SecretTextRedactor SecretText { get; set; } = null!;

        /// <summary>
        /// Grants of secrets (AG-8.4).
        /// </summary>
        internal Armada.Core.Services.Secrets.SecretGrantService SecretGrants { get; set; } = null!;

        /// <summary>
        /// Changes the master key (AG-8.1).
        /// </summary>
        internal Armada.Core.Services.Secrets.MasterKeyChangeService MasterKeyChange { get; set; } = null!;

        /// <summary>Reveals secrets (AG-4.2).</summary>
        internal SecretRevealService SecretReveals { get; set; } = null!;

        /// <summary>The outbound address policy (AG-4.3).</summary>
        internal IOutboundAddressPolicy OutboundPolicy { get; set; } = null!;

        /// <summary>Tool servers and their grants (AG-6.10).</summary>
        internal Publishing.ServerPublishing? Publishing { get; set; } = null;

        /// <summary>Releases with approval and publishing (AG-8.10).</summary>
        internal Armada.Core.Services.Releases.ReleasePipelineService? Releases { get; set; } = null;

        internal ToolServerService ToolServers { get; set; } = null!;

        /// <summary>Freeze gate shared by run tokens, MCP calls and the dispatcher.</summary>
        internal IFreezeGate FreezeGate { get; set; } = new OpenFreezeGate();

        /// <summary>Run tokens of turns and missions.</summary>
        internal RunTokenService RunTokens { get; set; } = null!;

        /// <summary>The server's authentication service.</summary>
        internal IAuthenticationService AuthenticationService { get; set; } = null!;

        /// <summary>The server's login rate limiter.</summary>
        internal LoginRateLimiter LoginRateLimiter { get; set; } = null!;

        /// <summary>Tenant provisioning for the hosted platform (2.0.0).</summary>
        internal TenantProvisioningService TenantProvisioning { get; set; } = null!;

        /// <summary>Tenant data exports (2.0.0).</summary>
        internal TenantExportService TenantExports { get; set; } = null!;

        /// <summary>Tenant delete and purge (2.0.0).</summary>
        internal TenantPurgeService TenantPurge { get; set; } = null!;

        /// <summary>Per-tenant request budget in hosted mode (2.0.0).</summary>
        internal AccountChangeService AccountChanges { get; set; } = null!;

        internal TenantRequestRateLimiter TenantRateLimiter { get; set; } = null!;

        /// <summary>Hosted-platform housekeeping (2.0.0).</summary>
        internal TenantLifecycleSweeper TenantSweeper { get; set; } = null!;

        /// <summary>The hosted-platform housekeeping loop.</summary>
        internal Task TenantSweepTask { get; set; } = Task.CompletedTask;

        /// <summary>The mark of requests the socket dispatcher sends.</summary>
        internal WebSocketCommandOrigin SocketCommandOrigin { get; } = new WebSocketCommandOrigin();

        /// <summary>The loop that checks the credentials of open sockets.</summary>
        internal Task SocketCredentialTask { get; set; } = Task.CompletedTask;

        /// <summary>The server's authorization service.</summary>
        internal IAuthorizationService AuthorizationService { get; set; } = null!;

        /// <summary>The server's mission service.</summary>
        internal IMissionService MissionService { get; set; } = null!;

        /// <summary>
        /// What routing reads about runtime logins.
        /// </summary>
        internal IRuntimeLoginRoutingFacts LoginRoutingFacts { get; set; } = NoRuntimeLoginRoutingFacts.Instance;

        /// <summary>The fit check of plans and the envelope service (AG-6.1, AG-6.3), the mission service's own.</summary>
        internal PlanFitService PlanFit { get; set; } = null!;

        /// <summary>
        /// Lineages of the mission services, or null before they start.
        /// </summary>
        internal Armada.Core.Services.LineageContext? LineageContext { get; set; } = null;

        /// <summary>The server's usage selection configuration.</summary>
        internal UsageSelectionConfigurationService UsageSelectionConfiguration { get; set; } = null!;

        /// <summary>The server's captain tools.</summary>
        internal CaptainToolService CaptainTools { get; set; } = null!;

        /// <summary>The server's ask threads.</summary>
        internal Armada.Core.Services.Ask.ConversationService Conversations { get; set; } = null!;

        /// <summary>The server's ask actions.</summary>
        internal Armada.Server.Ask.AskActionService AskActions { get; set; } = null!;

        /// <summary>The server's ask turns.</summary>
        internal Armada.Server.Ask.AskTurnCoordinator AskTurns { get; set; } = null!;

        /// <summary>Wakes the executive of a conversation with a note.</summary>
        internal Armada.Server.Ask.ExecutiveWaker ExecutiveWaker { get; set; } = null!;

        /// <summary>The server's cli permissions.</summary>
        internal CliPermissionService CliPermissions { get; set; } = null!;

        /// <summary>The server's push notifications.</summary>
        internal Armada.Core.Services.Push.PushNotificationService? PushNotifications { get; set; } = null;

        /// <summary>The server's push devices.</summary>
        internal Armada.Core.Services.Push.PushDeviceService PushDevices { get; set; } = null!;

        /// <summary>The server's ask tracker.</summary>
        internal Armada.Server.Ask.LineageTracker AskTracker { get; set; } = null!;

        /// <summary>The server's captain chat.</summary>
        internal CaptainChatService CaptainChat { get; set; } = null!;

        /// <summary>The server's agent lifecycle.</summary>
        internal AgentLifecycleHandler AgentLifecycle { get; set; } = null!;

        /// <summary>The server's mission landing.</summary>
        internal MissionLandingHandler MissionLanding { get; set; } = null!;

        /// <summary>The server's token source.</summary>
        internal CancellationTokenSource TokenSource { get; set; } = new CancellationTokenSource();

        /// <summary>The server's health check task.</summary>
        internal Task HealthCheckTask { get; set; } = null!;

        /// <summary>The server's usage capture task.</summary>
        internal Task UsageCaptureTask { get; set; } = Task.CompletedTask;

        /// <summary>The server's mcp listen task.</summary>
        internal Task? McpListenTask { get; set; } = null;

        /// <summary>The server's health check cycles.</summary>
        internal int HealthCheckCycles { get; set; } = 0;

        /// <summary>The server's start utc.</summary>
        internal DateTime StartUtc { get; set; } = DateTime.UtcNow;

        /// <summary>The server's request auth contexts.</summary>
        internal ConditionalWeakTable<HttpContextBase, AuthContext> RequestAuthContexts { get; set; } = new ConditionalWeakTable<HttpContextBase, AuthContext>();

        /// <summary>The server's registered mcp tools.</summary>
        internal List<string> RegisteredMcpTools { get; set; } = new List<string>();

        /// <summary>The server's registered mcp tool descriptors.</summary>
        internal List<CaptainToolSummary> RegisteredMcpToolDescriptors { get; set; } = new List<CaptainToolSummary>();

        /// <summary>The server's registered mcp tools lock.</summary>
        internal object RegisteredMcpToolsLock { get; set; } = new object();

        /// <summary>The server's mcp arguments.</summary>
        internal Armada.Server.Mcp.McpToolCallAdapter McpArguments { get; set; } = new Armada.Server.Mcp.McpToolCallAdapter();

        #endregion
    }
}
