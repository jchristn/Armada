namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Localization;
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
    /// The Admiral's REST surface: route registration, per-route authentication and authorization, experimental
    /// route marking, CORS and the dashboard. Split from ArmadaServer so the composition root stays separate (R17-3.2).
    /// Thread safety: route handlers run concurrently; shared state lives on the server.
    /// </summary>
    internal sealed class ArmadaServerRoutes
    {
        #region Private-Members

        /// <summary>
        /// What a signed-in caller without the rights of a route is told: who may do it. The start of the sentence stays as clients know it.
        /// </summary>
        /// <param name="level">The level the route requires.</param>
        /// <returns>The message.</returns>
        internal static string MissingRightsMessage(PermissionLevel level)
        {
            string who = level == PermissionLevel.AdminOnly ? "an administrator of this server"
                : level == PermissionLevel.TenantAdmin ? "an administrator of your tenant" : "";
            return "You do not have permission to perform this action" + (who.Length == 0 ? "" : ". It takes " + who + ".");
        }

        private readonly string _Header = "[ArmadaServerRoutes] ";
        private readonly ArmadaServer _Server;
        private readonly ArmadaServerComponents _Components;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal ArmadaServerRoutes(ArmadaServer admiral)
        {
            _Server = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Components = admiral.Components;
        }

        #endregion

        #region Internal-Methods

        internal void RegisterRoutes()
        {
            Func<WatsonWebserver.Core.HttpContextBase, Task<AuthContext>> authenticate = AuthenticateRequestAsync;

            // Authentication & identity
            new AuthRoutes(_Components.AuthenticationService, _Components.Database, _Components.Settings, ArmadaServer.JsonOptions, _Components.Credentials, _Components.Elevation, _Components.FirstCredential, _Components.LoginRateLimiter)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);
            new CredentialRoutes(_Components.Database, _Components.Credentials, _Components.Elevation, _Components.LoginRateLimiter, _Components.Settings, _Components.Logging, ArmadaServer.JsonOptions)
            {
                AccountChanges = _Components.AccountChanges,
                OnRevealed = reveal => _Components.WebSocketHub?.BroadcastCredentialRevealed(reveal)
            }.Register(_Components.App, authenticate, _Components.AuthorizationService);
            new SecretRoutes(_Components.Database, _Components.SecretStore, _Components.SecretReveals, _Components.RevealScopes, _Components.MasterKeyChange, _Components.Settings, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);
            new SecretGrantRoutes(_Components.SecretGrants, _Components.Settings, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);
            new OutboundRoutes(_Components.Database, _Components.OutboundPolicy, _Components.Settings, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);
            new ToolServerRoutes(new ToolServers.ToolServerAccess(_Components.ToolServers, _Components.Employees, _Components.Settings), ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);
            if (_Components.Releases != null) new ReleasePipelineRoutes(_Components.Releases, _Components.ObjectiveService, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            if (_Components.Publishing != null) new PublishingRoutes(_Components.Publishing.Access, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Tenants, users
            new TenantRoutes(_Components.Database, ArmadaServer.JsonOptions)
            {
                BlackBoxHooks = _Components.BlackBox?.Hooks,
                Settings = _Components.Settings,
                Provisioning = _Components.TenantProvisioning,
                Elevation = _Components.Elevation,
                Purge = _Components.TenantPurge,
                Authority = _Components.Authority,
                AccountChanges = _Components.AccountChanges
            }.Register(_Components.App, authenticate, _Components.AuthorizationService);
            new AccountNoticeRoutes(_Components.Database, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new HostedTenantRoutes(_Components.Database, _Components.TenantProvisioning, _Components.TenantExports, _Components.LoginRateLimiter, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Status, health, doctor, settings, server control
            RebuildSlotManager slotManager = new RebuildSlotManager(Path.Combine(_Components.Settings.DataDirectory, "bin"), retentionCount: _Components.Settings.RebuildSlotRetentionCount);
            ServerRebuildService rebuildService = new ServerRebuildService(_Components.Database, _Components.Settings, slotManager, new LocalHostCommandExecutor(), _Components.Logging, () => _Server.Stop(), _Components.HarborConnectionManager);
            new StatusRoutes(_Components.Database, _Components.Settings, _Components.Admiral, () => _Server.Stop(), _Components.StartUtc, ArmadaServer.JsonOptions, _Components.Logging, slotManager, rebuildService, _Components.RemoteTunnel.GetStatus, _Components.RemoteTunnel.ReloadAsync, () => _Server.RestartOverride?.Invoke())
            {
                RuntimeLogins = _Components.RuntimeLoginAccess,
                Triggers = _Components.Triggers,
                Chat = new ChatDoctorCheck(_Components.Database, _Components.Chat.Links),
                BlackBox = _Components.BlackBox,
                HarborConnected = id => _Components.HarborConnectionManager?.IsConnected(id) ?? false,
                Containment = _Components.Containment,
                ToolServers = _Components.ToolServers,
                Budgets = _Components.Budgets,
                Toolchains = _Components.Publishing?.Toolchains,
                A2AAddress = new A2AAddressDoctor(new A2APublishedReader(_Components.Database, _Components.Settings, _Components.RemoteTunnel)),
                UsageSelectionConfiguration = _Components.UsageSelectionConfiguration,
                SettingsSecrets = _Components.SettingsSecrets,
                RuntimeLoginsChanged = settings => Armada.Runtimes.Logins.RuntimeLoginHost.Configure(settings, _Components.Settings.DataDirectory),
                OnWeathertopSettingsChanged = () => _Components.UsagePricing?.Reconfigure(),
                OnUsageCaptureSettingsChanged = async () =>
                {
                    _Components.UsageCapture.Invalidate();
                    await _Components.UsageCaptureScheduler.RebuildAsync().ConfigureAwait(false);
                }
            }
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            new UpgradeReportRoutes(new Armada.Core.Services.UpgradeReportPageService(_Components.Database), ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new StorageRoutes(_Components.StorageInventory, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Fleets
            new FleetRoutes(_Components.Database, _Server.Events.EmitEventAsync, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Vessels
            VesselContextService vesselContextService = new VesselContextService(_Components.Database, _Components.RuntimeFactory, _Components.Docks, _Components.PromptTemplateService, _Components.Logging);
            vesselContextService.LaunchRouter = _Components.LaunchRouter;
            vesselContextService.PlaceDockAsync = _Components.AgentLifecycle.Placement.ResolveDockPlacementAsync;
            new VesselRoutes(_Components.Database, _Components.VesselReadinessService, _Components.LandingPreviewService, _Server.Events.EmitEventAsync, ArmadaServer.JsonOptions, _Components.Docks, vesselContextService, _Components.Git, _Components.Settings, _Components.VesselService, _Components.ManualLandingReconciler, _Components.VesselHosts, _Components.Admiral)
                { CommitSecrets = _Components.CommitSecrets, BlackBox = _Components.BlackBox?.Capture, BlackBoxHooks = _Components.BlackBox?.Hooks }
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Vessel import (bulk onboarding)
            new VesselImportRoutes(_Components.VesselImportService, _Components.FleetCategorizationService, _Components.Logging)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Workspace
            new WorkspaceRoutes(_Components.Database, _Components.Workspace, ArmadaServer.JsonOptions, _Components.VesselHosts)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Workflow profiles
            new ScratchWorkspaceRoutes(_Components.ScratchWorkspaces, _Components.Workspace, _Components.VesselHosts!, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);
            new ArtifactRoutes(_Components.Artifacts, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            new WorkflowProfileRoutes(_Components.Database, _Components.WorkflowProfileService, ArmadaServer.JsonOptions, _Components.Settings.HostedMode)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Project profiles
            new ProjectProfileRoutes(_Components.Database, _Components.ProjectProfileService, _Components.PromptTemplateService, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Skills directory
            new SkillRoutes(_Components.Database, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Folders of conversations
            new ConversationFolderRoutes(new Armada.Core.Services.Ask.ConversationFolderService(_Components.Database, _Components.Conversations, _Components.Logging), new Armada.Server.Ask.ConversationDeletion(_Components.Conversations, _Components.AskTurns))
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Ask Armada assistant
            new ConversationRoutes(_Components.CaptainChat, ArmadaServer.JsonOptions, _Components.Conversations, _Components.AskTurns, _Components.AskActions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // The questions employees ask in conversations
            new ConversationQuestionRoutes(new Armada.Server.Ask.QuestionAnswerService(_Components.Database, _Components.Conversations, _Components.AskTurns), ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Needs-you inbox
            // A person's delivery preferences (AG-5.12), before /inbox/{id} so the fixed path wins.
            new DeliveryPreferenceRoutes(_Components.DeliveryPreferences, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new InboxRoutes(new InboxService(_Components.Database, _Components.Logging, _Components.Settings), new Armada.Server.Ask.InboxAnswers(_Components.Database, _Components.AskActions, _Components.Logging), ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // CLI tool permissions (requests, decisions, rules, captain and thread policies)
            new CliPermissionRoutes(_Components.CliPermissions, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Stage outcomes and failure-cause rules
            new StageOutcomeRoutes(_Components.StageOutcomeAccess, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Handoff artifacts (one per stage attempt, delivered to the next stage within a budget)
            new HandoffArtifactRoutes(new HandoffArtifactAccessService(_Components.Database))
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Stage submissions (plans, verdicts and results submitted through the submit tools)
            new StageSubmissionRoutes(new StageSubmissionAccessService(_Components.Database, _Components.Logging, _Components.Settings.Concurrency.MaxHierarchyDepth))
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Evaluate (probe-only Quick model probes) and its runs
            new ModelProbeRoutes(_Components.ModelProbeAccess, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Model profiles (the model as served, with immutable revisions; advisory)
            new ModelProfileRoutes(_Components.ModelProfileAccess, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Model alerts (scorecard thresholds crossed, with suggested actions; advisory)
            new ModelAlertRoutes(_Components.ModelAlertAccess, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Fixture battery packs and runs
            new BatteryRoutes(_Components.BatteryAccess, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Pipeline reliability: mission attempt history, reliability summary, acceptance gate reports
            new ReliabilityRoutes(new ReliabilityAccessService(_Components.Database, new GateReportStore(_Components.Settings.DataDirectory)), ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Push notification devices (mobile apps)
            new PushRoutes(_Components.PushDevices, _Components.PushNotifications!, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Objectives
            new ObjectiveRoutes(_Components.ObjectiveService, _Components.GitHubIntegrationService)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Environments
            new EnvironmentRoutes(_Components.EnvironmentService)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Model endpoints (embedding/inference)
            new ModelEndpointRoutes(_Components.ModelEndpointService) { FirstResponses = new FirstResponseObservationService(_Components.Database, _Components.Settings) }
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            new MemoryRoutes(new MemoryService(_Components.Database, _Components.Logging))
                .Register(_Components.App, authenticate, _Components.AuthorizationService);
            new EmployeeMemoryRoutes(new EmployeeMemoryService(_Components.Database, _Components.Settings.Memory, _Components.Logging), ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Harbors (host runners)
            new HarborRoutes(_Components.HarborService, _Components.HarborConnectionManager, _Components.Database, _Components.HarborMetricsService, _Components.HarborJobControl, _Components.Authority)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Structured check runs
            new CheckRunRoutes(_Components.Database, _Components.CheckRunService, _Components.GitHubIntegrationService, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Releases
            new ReleaseRoutes(_Components.ReleaseService, _Components.ObjectiveService, _Components.GitHubIntegrationService)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Deployments
            new DeploymentRoutes(_Components.DeploymentService, _Components.ObjectiveService, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Incidents
            new IncidentRoutes(_Components.IncidentService, _Components.ObjectiveService)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Runbooks
            new RunbookRoutes(_Components.RunbookService)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Request history
            new RequestHistoryRoutes(_Components.Database, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Token usage
            new UsageRoutes(_Components.UsageAccess, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new CaptainSelectionRoutes(new CaptainSelectionAccessService(_Components.Database, _Components.MissionService, _Components.Settings), ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new RuntimeLoginRoutes(_Components.RuntimeLoginAccess, new CaptainSelectionAccessService(_Components.Database, _Components.MissionService, _Components.Settings), ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new TokenUsageRoutes(_Components.Database, ArmadaServer.JsonOptions, _Components.UsagePricing)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Cross-entity history
            new HistoryRoutes(_Components.HistoricalTimelineService)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Voyages
            new VoyageRoutes(_Components.Database, _Components.Admiral, _Server.Events.EmitEventAsync, _Components.WebSocketHub, _Components.Logging, _Components.ObjectiveService, ArmadaServer.JsonOptions, _Components.MissionService)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Mission tree, waits and concurrency reports
            new ConcurrencyRoutes(_Components.Database).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new MissionFlowRoutes(new MissionFlowService(_Components.Database, _Components.UsagePricing)).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new VoyageFlowRoutes(new VoyageFlowService(_Components.Database, _Components.UsagePricing)).Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Missions
            new MissionRoutes(_Components.Database, _Components.Admiral, _Components.MissionService, _Components.Settings, _Components.Git, _Components.LandingService, _Components.LandingPreviewService, _Components.GitHubIntegrationService, _Server.Events.EmitEventAsync, _Components.MissionLanding.HandleMissionCompleteAsync, _Components.WebSocketHub, _Components.Logging, ArmadaServer.JsonOptions)
                { MissionActivityLookup = _Components.AgentLifecycle.MissionActivity.Get, DockHosts = new DockHostResolver(_Components.Git, _Components.Logging, _Components.HarborConnectionManager), BlackBox = _Components.BlackBox?.Capture, BlackBoxHooks = _Components.BlackBox?.Hooks }
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Black box prevention, forensics and operations reads. Registered before BlackBoxRoutes so the literal
            // /api/v1/blackbox/recovery-stats is matched before GET /api/v1/blackbox/{id}.
            if (_Components.BlackBox != null) new BlackBoxInsightRoutes(_Components.BlackBox.Insights.Service).Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Mission and voyage black box
            new BlackBoxRoutes(_Components.BlackBox?.Service, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Captains
            new CaptainRoutes(_Components.Database, _Components.Admiral, _Components.Settings, _Components.AgentLifecycle, _Components.CaptainTools, _Server.Events.EmitEventAsync, ArmadaServer.JsonOptions)
            {
                HarborUpdates = new CaptainHarborUpdateResolver(_Components.Database, _Components.HarborConnectionManager),
                RuntimeLogins = _Components.RuntimeLoginAccess,
                StageSpeeds = (_Components.MissionService as MissionService)?.StageSpeeds,
                OnUsageCaptureConfigurationChanged = async () =>
                {
                    _Components.UsageCapture.Invalidate();
                    await _Components.UsageCaptureScheduler.RebuildAsync().ConfigureAwait(false);
                }
            }
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Runtime helpers
            new RuntimeRoutes(_Components.Logging, new MuxHostResolver(_Components.Settings, _Components.Database, () => _Components.HarborConnectionManager, _Components.Logging), _Server.AdmiralRuntimeDetector)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Docks
            new DockRoutes(_Components.Database, _Components.Docks, _Server.Events.EmitEventAsync, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Events
            new EventRoutes(_Components.Database, _Server.Events.EmitEventAsync, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Merge queue
            new MergeQueueRoutes(_Components.Database, _Components.MergeQueue, _Server.Events.EmitEventAsync, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Background jobs
            new Routes.JobRoutes(_Components.Database, _Components.JobService)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Fleet actions and runs
            new FleetActionRoutes(_Components.FleetActionService, ArmadaServer.JsonOptions, _Components.Logging)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Vessel health
            new VesselHealthRoutes(_Components.VesselHealthService)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Vessel cleanup inventory and garbage collection
            new VesselCleanupRoutes(_Components.Database, new VesselCleanupService(_Components.Database, _Components.Settings, _Components.Docks, new DockHostResolver(_Components.Git, _Components.Logging, _Components.HarborConnectionManager), _Components.Logging))
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Prompt templates
            new PromptTemplateRoutes(_Components.Database, _Components.PromptTemplateService, ArmadaServer.JsonOptions, _Components.Employees)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Playbooks
            new PlaybookRoutes(_Components.Database, _Components.Logging, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Employees and the organization tree
            new EmployeeRoutes(_Components.Employees, new CaptainSelectionAccessService(_Components.Database, _Components.MissionService, _Components.Settings), ArmadaServer.JsonOptions) { Tree = _Components.TreeOperations }
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Moves, retirements, restorations, retunes, trials and evaluation sets
            new OrganizationChangeRoutes(_Components.TreeOperations, _Components.Retunes, _Components.Trials, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Envelopes, the fit preview and slice targets
            new PlanFitRoutes(_Components.PlanFit, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Executives and the people in their offices
            new ExecutiveRoutes(_Components.Employees, _Components.Offices, new ExecutiveCreationService(_Components.Database, _Components.Employees, _Components.AuthorityGrants, _Components.Settings) { Orders = _Components.StandingOrders },
                new TurnReadinessReader(_Components.Database, _Components.Settings, () => _Components.LoginRoutingFacts), ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Lineages and freezes
            new LineageRoutes(_Components.Lineages, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new InsightsRoutes(_Components.Insights, _Components.Lineages, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new ConsultRoutes(_Components.Consults, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new AgentMessageRoutes(_Components.AgentMessages, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new AgentTaskRoutes(_Components.AgentTasks, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new EscalationRoutes(_Components.Escalations, _Components.Disputes, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new GuardRoutes(_Components.Guards, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new FindingRoutes(_Components.Findings, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new A2AManagementRoutes(new EmployeeExposureService(_Components.Database), () => _Components.A2A?.Signing, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new VesselScaffoldRoutes(_Components.VesselScaffolds, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            // Desks, inboxes, reports, notification endpoints and delivery preferences (AG-5.3, AG-5.4, AG-5.10 to AG-5.12)
            new DeskRoutes(_Components.Database, _Components.Desks, _Components.EmployeeInbox, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new ReportRoutes(_Components.Database, _Components.Reports, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new NotificationEndpointRoutes(_Components.Database, _Components.NotificationEndpoints, _Components.Notifications, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new StandingOrderRoutes(_Components.StandingOrders, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new TriggerRoutes(_Components.Triggers, _Components.TriggerReceiver, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new ChatRoutes(_Components.Chat, ArmadaServer.JsonOptions, () => _Components.Settings.A2A.PublicBaseUrl).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new FreezeRoutes(_Components.Freezes, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new BudgetRoutes(_Components.Budgets, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new DirectoryRoutes(_Components.Directory, _Components.AgentCards, _Components.TeamConnections, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new CompanyStructureRoutes(_Components.CompanyStructure, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new OrganizationManifestRoutes(_Components.OrganizationManifests, _Components.OrganizationAdvice, new Armada.Core.Services.Organization.StageResolutionPreviewService(_Components.Database, _Components.Settings), ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new RoutingRoutes(new Armada.Core.Services.Routing.AssignmentExplainer(_Components.Database), new Armada.Core.Services.Routing.PipelineComposer(_Components.Database),
                new Armada.Core.Services.Routing.PipelineSuggester(_Components.Database), ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new HiringRoutes(_Components.Hiring, () => _Components.AskActions, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new EmployeeTemplateRoutes(_Components.EmployeeTemplates, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            new PeerRoutes(_Components.Peers, _Components.RemoteEmployees, _Components.EmployeeTools, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            // The agent audit
            new AgentAuditRoutes(_Components.AgentAudit, ArmadaServer.JsonOptions).Register(_Components.App, authenticate, _Components.AuthorizationService);
            // Authority of employees, and the approvals lent to tokens
            new AuthorityRoutes(_Components.AuthorityGrants, _Components.Authority.Lending, _Components.Authority.Standing, ArmadaServer.JsonOptions) { AccountChanges = _Components.AccountChanges }
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Pipelines
            new PipelineRoutes(_Components.Database, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);

            // Backup & restore
            new BackupRoutes(_Components.Database, _Components.Settings, ArmadaServer.JsonOptions)
                .Register(_Components.App, authenticate, _Components.AuthorizationService);
        }

        /// <summary>
        /// Mark every route listed in <see cref="Armada.Core.ApiSurface.ExperimentalSurface"/> in the OpenAPI document: the
        /// summary gets the experimental prefix and the route gets the Experimental tag.
        /// </summary>
        internal void MarkExperimentalRoutes()
        {
            foreach (WatsonWebserver.Core.Routing.RoutingGroup group in new WatsonWebserver.Core.Routing.RoutingGroup[] { _Components.App.Routes.PreAuthentication, _Components.App.Routes.PostAuthentication })
            {
                foreach (WatsonWebserver.Core.Routing.StaticRoute route in group.Static.GetAll())
                    MarkExperimentalRoute(route.Method.ToString(), route.Path.Length > 1 ? route.Path.TrimEnd('/') : route.Path, route.OpenApiMetadata);
                foreach (WatsonWebserver.Core.Routing.ParameterRoute route in group.Parameter.GetAll())
                    MarkExperimentalRoute(route.Method.ToString(), route.Path, route.OpenApiMetadata);
            }
        }

        internal static void MarkExperimentalRoute(string method, string template, OpenApiRouteMetadata? metadata)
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
        internal string? ResolveRegisteredRouteTemplate(HttpContextBase ctx)
        {
            string requestPath = ctx.Request.Url.RawWithoutQuery ?? "/";
            string normalizedPath = ctx.Request.Url.NormalizedRawWithoutQuery ?? requestPath;
            foreach (WatsonWebserver.Core.Routing.RoutingGroup group in new WatsonWebserver.Core.Routing.RoutingGroup[] { _Components.App.Routes.PreAuthentication, _Components.App.Routes.PostAuthentication })
            {
                if (group.Static.MatchNormalized(ctx.Request.Method, normalizedPath, out WatsonWebserver.Core.Routing.StaticRoute staticRoute) != null && staticRoute != null)
                    return staticRoute.Path;
                if (group.Parameter.Match(ctx.Request.Method, requestPath, out System.Collections.Specialized.NameValueCollection _, out WatsonWebserver.Core.Routing.ParameterRoute parameterRoute) != null && parameterRoute != null)
                    return parameterRoute.Path;
            }

            return null;
        }

        /// <summary>
        /// Refuse a request that came through the remote-access Proxy when its route is blocked there, whatever the caller's
        /// permissions. The Proxy blocks the same routes itself; this holds for the paths its policy does not see, such as
        /// a command on a relayed dashboard socket.
        /// </summary>
        /// <param name="ctx">A request that carried the relay mark.</param>
        /// <returns>True when the request was refused and answered.</returns>
        internal async Task<bool> RefuseRelayedRouteAsync(HttpContextBase ctx)
        {
            string? refusal = RelayedTrafficGuard.RefuseRoute(ctx.Request.Method.ToString(), ctx.Request.Url.RawWithoutQuery);
            if (refusal == null) return false;

            _Components.Logging.Warn(_Header + "refused relayed " + ctx.Request.Method + " " + ctx.Request.Url.RawWithoutQuery);
            ApplyCorsHeaders(ctx);
            ctx.Response.StatusCode = 403;
            ctx.Response.ContentType = "application/json";
            ApiErrorResponse denied = new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = refusal };
            await ctx.Response.Send(_Components.App.Serializer.SerializeJson(denied, false)).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Refuse a request whose client names another contract major, with 422 and the code ContractMismatch naming the side
        /// to update. A request that names no contract is served.
        /// </summary>
        /// <param name="ctx">Request context.</param>
        /// <returns>True when the request was refused and answered.</returns>
        internal async Task<bool> RefuseOtherContractAsync(HttpContextBase ctx)
        {
            if (ctx.Request.Method == WatsonWebserver.Core.HttpMethod.OPTIONS) return false;
            Armada.Core.ApiSurface.ContractMismatchNotice? mismatch = Armada.Core.ApiSurface.ContractMismatchNotice.Compare(
                ctx.Request.Headers.Get(ArmadaConstants.ContractHeader), ArmadaConstants.ContractVersion);
            if (mismatch == null) return false;

            ApplyCorsHeaders(ctx);
            ApiStatusErrorResponse refused = new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.UnprocessableEntity, mismatch.ToMessage()) { Data = mismatch };
            ctx.Response.StatusCode = refused.StatusCode;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.Send(_Components.App.Serializer.SerializeJson(refused, false)).ConfigureAwait(false);
            return true;
        }

        /// <summary>
        /// Enforce the declared requirement of the route this request will reach. Undeclared routes fail closed to
        /// AdminOnly. Sends 401/403 and ends the request when the caller is not authorized.
        /// </summary>
        internal async Task AuthorizeRegisteredRouteAsync(HttpContextBase ctx)
        {
            if (ctx.Request.Method == WatsonWebserver.Core.HttpMethod.OPTIONS) return;

            // Removed routes answer 410 Gone with a removal notice, before a parameter route such as
            // GET /api/v1/events/{id} could take the request.
            Armada.Core.ApiSurface.RetiredSurfaceEntry? retired = Armada.Core.ApiSurface.RetiredSurface.MatchRoute(ctx.Request.Method.ToString(), ctx.Request.Url.RawWithoutQuery);
            Armada.Core.ApiSurface.RetiredSurfaceEntry? retiredQuery = retired == null ? RemovedRequestNames.FindInQuery(ctx.Request.Url.RawWithQuery) : null;
            retired ??= retiredQuery;
            if (retired != null)
            {
                await SendRemovedAsync(ctx, retired, retiredQuery != null ? 400 : 410).ConfigureAwait(false);
                return;
            }

            string? template = ResolveRegisteredRouteTemplate(ctx);
            if (template == null) return;

            string method = ctx.Request.Method.ToString().ToUpperInvariant();
            AuthorizationRequirement requirement;
            if (!RouteAuthorizationRegistry.TryGetByTemplate(method, template, out AuthorizationRequirement? declared) || declared == null)
            {
                _Components.Logging.Warn(_Header + "route " + method + " " + template + " has no declared authorization requirement; treating it as AdminOnly");
                requirement = new AuthorizationRequirement("Undeclared", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);
            }
            else
            {
                requirement = declared;
            }

            if (requirement.Level == PermissionLevel.NoAuthRequired)
            {
                // A chunked body of an unauthenticated route is left to the route, which reads it under its limit (O-28).
                if (!ctx.Request.ChunkedTransfer) await RefuseRemovedPagingAsync(ctx, method, template).ConfigureAwait(false);
                return;
            }

            // A client address locked out after repeated failed authentications cannot present a guessable credential
            // (bearer token, API key) until the lockout ends.
            if (AuthRoutes.PresentsGuessableCredential(ctx))
            {
                TimeSpan? retryAfter = _Components.LoginRateLimiter.CheckAddress(AuthRoutes.ClientAddress(ctx));
                if (retryAfter != null)
                {
                    ApiErrorResponse limited = AuthRoutes.TooManyAttempts(ctx, retryAfter.Value);
                    ApplyCorsHeaders(ctx);
                    ctx.Response.ContentType = "application/json";
                    await ctx.Response.Send(_Components.App.Serializer.SerializeJson(limited, false)).ConfigureAwait(false);
                    return;
                }
            }

            AuthContext auth = await AuthenticateRequestAsync(ctx).ConfigureAwait(false);
            // A run token got this far only on a route RunTokenRoutes opens.
            bool accepted = !auth.IsAuthenticated || !String.IsNullOrEmpty(auth.RunTokenId) || CredentialSurface.AllowsRest(auth, ctx.Request.Method.ToString(), ctx.Request.Url.RawWithoutQuery);
            if (!accepted || !_Components.AuthorizationService.IsAuthorized(auth, requirement))
            {
                ctx.Response.StatusCode = auth.IsAuthenticated ? 403 : 401;
                ctx.Response.ContentType = "application/json";
                ApiErrorResponse denied = new ApiErrorResponse
                {
                    Error = auth.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                    Message = !accepted ? "A " + auth.CredentialKind + " credential is not accepted on this route" : auth.IsAuthenticated ? MissingRightsMessage(requirement.Level) : AuthRoutes.UnauthenticatedMessage(ctx)
                };
                await ctx.Response.Send(_Components.App.Serializer.SerializeJson(denied, false)).ConfigureAwait(false);
                return;
            }

            if (await RefuseByAuthorityAsync(ctx, auth, method, template, requirement).ConfigureAwait(false)) return;

            // Hosted mode (2.0.0): each tenant's requests share one budget per minute; global admins are not limited.
            TimeSpan? tenantRetry = TenantRetryAfter(auth);
            if (tenantRetry != null)
            {
                ApiErrorResponse limited = AuthRoutes.TooManyAttempts(ctx, tenantRetry.Value);
                limited.Message = "This account sent too many requests. Try again in " + Math.Max(1, (int)Math.Ceiling(tenantRetry.Value.TotalSeconds)) + " seconds.";
                ApplyCorsHeaders(ctx);
                ctx.Response.ContentType = "application/json";
                await ctx.Response.Send(_Components.App.Serializer.SerializeJson(limited, false)).ConfigureAwait(false);
                return;
            }

            if (await RefuseRemovedPagingAsync(ctx, method, template).ConfigureAwait(false)) return;
            await RefuseForeignRecordAsync(ctx, auth, method, template).ConfigureAwait(false);
        }

        // A write names only records the caller may see. Another tenant's record gets the answer of one that does not exist.
        private async Task RefuseForeignRecordAsync(HttpContextBase ctx, AuthContext auth, string method, string template)
        {
            References.NamedReference? named = await new References.BodyReferenceGuard(_Components.Database, ArmadaServer.JsonOptions)
                .FindRefusedAsync(auth, method, template, ctx.Request.Url.RawWithoutQuery, () => ctx.Request.DataAsString, ctx.Token).ConfigureAwait(false);
            if (named == null) return;
            ApplyCorsHeaders(ctx);
            ctx.Response.StatusCode = 404;
            ctx.Response.ContentType = "application/json";
            ApiErrorResponse refused = new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = named.Field + ": " + named.Kind + " " + named.Id + " was not found." };
            await ctx.Response.Send(_Components.App.Serializer.SerializeJson(refused, false)).ConfigureAwait(false);
        }

        // The acts that stay with a person, and every call of an employee's run: it has no business on REST beyond the
        // artifact routes, and any other route declares no action class, so the authority rules refuse it there.
        private async Task<bool> RefuseByAuthorityAsync(HttpContextBase ctx, AuthContext auth, string method, string template, AuthorizationRequirement requirement)
        {
            if (requirement.PersonOnly.Count == 0 && !CallerKinds.IsRun(auth)) return false;
            string? body = requirement.PersonOnly.Any(o => !o.IsWholeOperation) ? ctx.Request.DataAsString : null;
            if (template == SettingsActBody.Route) body = SettingsActBody.WithoutUnchanged(body, _Components.Settings, StatusRoutes.RedactedSecret, ArmadaServer.JsonOptions);
            // A run stores and reads artifacts here as it does with the tools, so the tool's action class decides.
            AuthorityAct act = String.IsNullOrEmpty(auth.RunTokenId) ? AuthorityAct.ForRoute(method, template, body) : AuthorityAct.ForTool(RunTokenRoutes.ToolFor(method, template), null);
            AuthorityDecision decision = await _Components.Authority.EvaluateAsync(auth, act, ctx.Token).ConfigureAwait(false);
            if (decision.IsAllowed)
            {
                // Using an elevation keeps it alive, and only an act that needs a person uses one.
                if (requirement.PersonOnly.Count > 0 && auth.ElevatedUntilUtc.HasValue) _Components.Elevation.Check(auth, true);
                return false;
            }

            ApiErrorResponse refused = new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = decision.Message, Data = AuthorityErrorDetail.From(decision) };
            ApplyCorsHeaders(ctx);
            ctx.Response.StatusCode = 403;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.Send(_Components.App.Serializer.SerializeJson(refused, false)).ConfigureAwait(false);
            return true;
        }

        private async Task<bool> RefuseRemovedPagingAsync(HttpContextBase ctx, string method, string template)
        {
            Armada.Core.ApiSurface.RetiredSurfaceEntry? entry = RemovedRequestNames.FindInBody(ctx.Request);
            if (entry != null)
            {
                await SendRemovedAsync(ctx, entry, 400).ConfigureAwait(false);
                return true;
            }

            // A list refuses a filter it does not declare (AG-2.33), on REST and on every WebSocket command.
            Armada.Core.ApiSurface.UnknownFilterNotice? unknown = ListFilterGuard.Check(method, template, ctx.Request.Url.RawWithQuery, () => ctx.Request.DataAsString, ArmadaServer.JsonOptions);
            Armada.Core.ApiSurface.InvalidFilterNotice? invalid = unknown != null ? null : ListFilterGuard.CheckValues(method, template, ctx.Request.Url.RawWithQuery, () => ctx.Request.DataAsString);
            if (unknown == null && invalid == null) return false;
            ApplyCorsHeaders(ctx);
            ctx.Response.StatusCode = 400;
            ctx.Response.ContentType = "application/json";
            ApiErrorResponse refused = new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = unknown?.ToMessage() ?? invalid!.ToMessage(), Data = (object?)unknown ?? invalid };
            await ctx.Response.Send(_Components.App.Serializer.SerializeJson(refused, false)).ConfigureAwait(false);
            return true;
        }

        private async Task SendRemovedAsync(HttpContextBase ctx, Armada.Core.ApiSurface.RetiredSurfaceEntry entry, int statusCode)
        {
            ApplyCorsHeaders(ctx);
            ctx.Response.StatusCode = statusCode;
            ctx.Response.ContentType = "application/json";
            Armada.Core.ApiSurface.RemovedNotice notice = Armada.Core.ApiSurface.RemovedNotice.FromEntry(entry);
            ApiStatusErrorResponse gone = new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.Removed, notice.ToMessage()) { Data = notice, StatusCode = statusCode };
            await ctx.Response.Send(_Components.App.Serializer.SerializeJson(gone, false)).ConfigureAwait(false);
        }

        internal TimeSpan? TenantRetryAfter(AuthContext auth)
        {
            if (!_Components.Settings.HostedMode || auth == null || !auth.IsAuthenticated || String.IsNullOrEmpty(auth.TenantId)) return null;
            return _Components.TenantRateLimiter?.TryAcquire(auth, DateTime.UtcNow);
        }

        internal Task<AuthContext> AuthenticateRequestAsync(WatsonWebserver.Core.HttpContextBase ctx)
        {
            return AuthenticateRequestAsync(ctx, true);
        }

        // recordFailure false: the caller decides whether a credential that is no person's failed, as the A2A host does for a peer's.
        internal async Task<AuthContext> AuthenticateRequestAsync(WatsonWebserver.Core.HttpContextBase ctx, bool recordFailure)
        {
            // The central authorization check in PreRouting authenticates once per request; route handlers reuse it.
            if (_Components.RequestAuthContexts.TryGetValue(ctx, out AuthContext? cached) && cached != null) return cached;

            string? authHeader = ctx.Request.Headers.Get("Authorization");
            string? tokenHeader = ctx.Request.Headers.Get("X-Token");
            AuthContext result = await _Components.AuthenticationService.AuthenticateAsync(authHeader, tokenHeader).ConfigureAwait(false);
            if (recordFailure && !result.IsAuthenticated && !String.IsNullOrEmpty(authHeader))
                _Components.LoginRateLimiter?.RecordAddressFailure(AuthRoutes.ClientAddress(ctx));

            // A run token is for the run's MCP connection and the artifact routes (AG-6.9).
            if (!String.IsNullOrEmpty(result.RunTokenId) && !RunTokenRoutes.Allows(ctx.Request.Method.ToString(), ctx.Request.Url.RawWithoutQuery)) result = new AuthContext();
            result.IsRelayed = _Components.RelayedTraffic.IsRelayed(ctx);

            // The elevation is a value of its own, so a request that carries only the session does not have it.
            if (result.IsAuthenticated) _Components.Elevation.Apply(result, ctx.Request.Headers.Get(ElevationService.HeaderName));
            _Components.RequestAuthContexts.Remove(ctx);
            _Components.RequestAuthContexts.Add(ctx, result);
            return result;
        }

        internal static bool IsDashboardWebSocketUpgrade(HttpContextBase ctx)
        {
            string path = ctx.Request.Url.RawWithoutQuery ?? String.Empty;
            if (!String.Equals(path.TrimEnd('/'), "/ws", StringComparison.OrdinalIgnoreCase)) return false;
            string? upgrade = ctx.Request.Headers.Get("Upgrade");
            return !String.IsNullOrEmpty(upgrade) && upgrade.IndexOf("websocket", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        internal void InitializeDashboard()
        {
            // Check for explicit DashboardPath setting
            if (!String.IsNullOrEmpty(_Components.Settings.DashboardPath))
            {
                string path = _Components.Settings.DashboardPath;
                if (!Path.IsPathRooted(path))
                    path = Path.Combine(_Components.Settings.DataDirectory, path);

                if (Directory.Exists(path))
                {
                    Dashboard.StaticFileHandler.SetExternalPath(path);
                    _Components.Logging.Debug(_Header + "dashboard serving from external path: " + path);
                    return;
                }
                else
                {
                    _Components.Logging.Warn(_Header + "configured DashboardPath not found: " + path + ", trying auto-detection");
                }
            }

            // Auto-detect: check for a 'dashboard' directory in the data directory
            string dashboardInData = Path.Combine(_Components.Settings.DataDirectory, "dashboard");
            if (Directory.Exists(dashboardInData) && File.Exists(Path.Combine(dashboardInData, "index.html")))
            {
                Dashboard.StaticFileHandler.SetExternalPath(dashboardInData);
                _Components.Logging.Debug(_Header + "dashboard auto-detected at: " + dashboardInData);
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
                    _Components.Logging.Debug(_Header + "dashboard auto-detected at: " + dashboardNextToExe);
                    return;
                }
            }

            _Components.Logging.Warn(_Header + "the dashboard is not built: /dashboard answers a page that says how to build it");
        }

        internal static void ApplyCorsHeaders(HttpContextBase ctx)
        {
            if (!ctx.Response.Headers.AllKeys.Contains(ArmadaConstants.ContractHeader))
                ctx.Response.Headers.Add(ArmadaConstants.ContractHeader, ArmadaConstants.ContractVersion);
            if (!ctx.Response.Headers.AllKeys.Contains("Access-Control-Allow-Origin"))
                ctx.Response.Headers.Add("Access-Control-Allow-Origin", "*");
            if (!ctx.Response.Headers.AllKeys.Contains("Access-Control-Allow-Methods"))
                ctx.Response.Headers.Add("Access-Control-Allow-Methods", "GET, POST, PUT, DELETE, PATCH, OPTIONS");
            if (!ctx.Response.Headers.AllKeys.Contains("Access-Control-Allow-Headers"))
                ctx.Response.Headers.Add("Access-Control-Allow-Headers", "Content-Type, X-Token, Authorization, " + ElevationService.HeaderName + ", " + ArmadaConstants.IdempotencyKeyHeader + ", " + ArmadaConstants.ContractHeader);
            if (!ctx.Response.Headers.AllKeys.Contains("Access-Control-Expose-Headers"))
                ctx.Response.Headers.Add("Access-Control-Expose-Headers", "Retry-After, " + ArmadaConstants.IdempotencyReplayedHeader + ", " + ArmadaConstants.ContractHeader);
        }

        /// <summary>
        /// Default route used when no other route matches. Serves the static dashboard
        /// assets, the SPA index fallback (or the not-built page when there is no React build), and a JSON 404 for anything else.
        /// </summary>
        internal async Task DashboardDefaultRouteAsync(HttpContextBase ctx)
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
                    if (CatalogCaching.Applies(canonical.Path))
                    {
                        string tag = CatalogCaching.Tag(content);
                        ctx.Response.Headers.Add("ETag", tag);
                        ctx.Response.Headers.Add("Cache-Control", CatalogCaching.CacheControl);
                        if (CatalogCaching.IsCurrent(ctx.Request.Headers.Get("If-None-Match"), tag))
                        {
                            ctx.Response.StatusCode = 304;
                            await ctx.Response.Send(ctx.Token).ConfigureAwait(false);
                            return;
                        }
                    }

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

                // No React build: say so, with a status that a health check does not take for a working dashboard
                ctx.Response.StatusCode = 503;
                ctx.Response.ContentType = "text/html; charset=utf-8";
                ctx.Response.Headers.Add("Cache-Control", "no-store");
                await ctx.Response.Send(Dashboard.StaticFileHandler.GetNotBuiltPage()).ConfigureAwait(false);
                return;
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
            await ctx.Response.Send(_Components.App.Serializer.SerializeJson(new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = UnknownRouteMessage.For(ctx.Request.Method.ToString().ToUpperInvariant(), ctx.Request.Url.RawWithoutQuery) }, false)).ConfigureAwait(false);
        }

        #endregion
    }
}
