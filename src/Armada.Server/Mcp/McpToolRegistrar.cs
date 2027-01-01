namespace Armada.Server.Mcp
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Services.Secrets;
    using Armada.Server;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Health;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Server.Ask;
    using Armada.Server.Mcp.Tools;
    using Armada.Server.Routes;
    using SyslogLogging;

    /// <summary>
    /// Delegate matching the RegisterTool signature shared by McpHttpServer and McpServer.
    /// </summary>
    public delegate void RegisterToolDelegate(
        string name,
        string description,
        object inputSchema,
        Func<JsonElement?, Task<object>> handler);

    /// <summary>
    /// Registers all Armada MCP tools on any MCP server transport.
    /// </summary>
    public static class McpToolRegistrar
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        /// <summary>
        /// Register all Armada tools using the provided registration delegate.
        /// </summary>
        /// <param name="register">Tool registration delegate (works with both McpHttpServer and McpServer).</param>
        /// <param name="database">Database driver for direct queries.</param>
        /// <param name="admiral">Admiral service for orchestration operations.</param>
        /// <param name="settings">Application settings for log/diff paths.</param>
        /// <param name="git">Git service for diff operations.</param>
        /// <param name="mergeQueue">Merge queue service.</param>
        /// <param name="dockService">Dock service for dock management.</param>
        /// <param name="landingService">Landing service for retry landing operations.</param>
        /// <param name="checkRunService">Optional structured check-run service for Delivery checks.</param>
        /// <param name="objectiveService">Optional objective service for scope capture workflows.</param>
        /// <param name="releaseService">Optional release service for Delivery release workflows.</param>
        /// <param name="deploymentService">Optional deployment service for Delivery deployment workflows.</param>
        /// <param name="runbookService">Optional runbook service for guided operational workflows.</param>
        /// <param name="onStop">Callback to stop the server.</param>
        /// <param name="onStopCaptain">Callback to kill a captain's agent process by captain ID. Called before RecallCaptainAsync.</param>
        /// <param name="agentLifecycle">Agent lifecycle handler used for captain model validation.</param>
        /// <param name="templateService">Prompt template service for template operations.</param>
        /// <param name="logging">Logging module for tools that need validation services.</param>
        /// <param name="captainToolService">Captain tool availability service for captain tool discovery.</param>
        /// <param name="modelEndpointService">Optional model endpoint service for embedding/inference endpoint tools.</param>
        /// <param name="harborService">Optional Harbor service for host-runner management tools.</param>
        /// <param name="vesselService">Optional shared vessel creation service used by add_vessel.</param>
        /// <param name="vesselImportService">Optional vessel import service for discover_vessels and import_vessels.</param>
        /// <param name="fleetActionService">Optional fleet action service for fleet action tools.</param>
        /// <param name="vesselHealthService">Optional vessel health service for health inspection, evaluation, and override tools.</param>
        /// <param name="fleetCategorizationService">Optional fleet categorization service for import categorization tools.</param>
        /// <param name="askThreads">Optional conversation service; with the turn coordinator and action service it enables the Ask tools.</param>
        /// <param name="askTurns">Optional conversation turn coordinator.</param>
        /// <param name="askActions">Optional Ask Armada action service.</param>
        /// <param name="missionService">Optional mission service; with it the review gate tools (approve_mission_review, deny_mission_review) decide gates, without it they answer Unavailable.</param>
        /// <param name="harborJobs">Optional Harbor job control; without it list_harbor_jobs and stop_harbor_job answer Unavailable.</param>
        /// <param name="stageOutcomes">Optional stage outcome access service; without it the stage outcome and failure-cause rule tools answer Unavailable.</param>
        /// <param name="modelProfiles">Optional model profile access service; without it get_model_profile and list_model_profiles answer Unavailable.</param>
        /// <param name="modelAlerts">Optional model alert access service; without it the model alert tools answer Unavailable.</param>
        /// <param name="modelProbes">Optional model probe (Evaluate) access service; without it evaluate_captain, get_model_probe_run and list_model_probe_runs answer Unavailable.</param>
        /// <param name="battery">Optional fixture battery access service; without it list_battery_packs, run_battery and get_battery_run answer Unavailable.</param>
        /// <param name="cliPermissionService">Optional CLI permission service; without it the CLI permission tools are
        /// registered and answer a typed Unavailable error.</param>
        /// <param name="blackBox">Optional black box service; without it the black box tools are registered and answer a
        /// typed Unavailable error, and enumerate entityType blackbox answers Unavailable.</param>
        /// <param name="blackBoxCapture">Optional black box capture for the operator actions of delete_vessel and
        /// transition_mission_status (steps VesselDeleted and OperatorTransition).</param>
        /// <param name="blackBoxHooks">Optional black box lifecycle hooks; mission and vessel deletes and vessel updates call
        /// them so retention cascades and expiry recomputes happen at once.</param>
        /// <param name="blackBoxInsights">Optional black box insight service; without it the black box prevention and forensics tools answer Unavailable.</param>
        /// <param name="usage">Caller-scoped account usage service.</param>
        /// <param name="usageSelectionConfiguration">Shared live policy coordinator; null returns configuration Unavailable.</param>
        /// <param name="emitEvent">Event sink shared with the REST delete routes. Dock and event MCP deletes emit
        /// through it after a successful delete. Null records nothing.</param>
        /// <param name="webSocketHub">Optional WebSocket hub used for live MCP voyage updates.</param>
        /// <param name="runtimeLogins">Optional runtime login access; without it the runtime login tools answer Unavailable
        /// and enumerate entityType runtime_logins answers Unavailable.</param>
        /// <param name="employees">Optional employee service; without it the employee tools use one of their own on the
        /// <param name="authorityGrants">Authority grants, for the authority tools. Null leaves them out.</param>
        /// <param name="manifests">Optional organization manifest service; without it the manifest tools use one of their own.</param>
        /// <param name="advice">Optional organization advice service; without it get_organization_advice gives only its own advice.</param>
        /// same database, which tells no WebSocket client about a change.</param>
        /// <param name="freezes">Optional freeze service; without it a freeze is placed and released, and the Admiral that
        /// runs the work stops it.</param>
        /// <param name="lineages">Optional lineage service; without it the lineage tool uses one of its own.</param>
        /// <param name="agentAudit">Optional agent audit, for the enumerate type agent_audit.</param>
        /// <param name="agentTasks">Optional task service; without it the task tools use one of their own, which files nothing for
        /// the turns of employees.</param>
        /// <param name="treeOperations">Moves, retirements and restorations; null builds one over the database.</param>
        /// <param name="retunes">Retunes and locks; null builds one over the database.</param>
        /// <param name="trials">Trials, shadow runs and evaluation sets; null builds one over the database.</param>
        /// <param name="consults">Optional consult service; without it consult_employee refuses.</param>
        /// <param name="agentMessages">Optional message service; without it a message is stored and filed later.</param>
        /// <param name="escalations">Optional escalation service; without it the tools use one of their own, which parks no mission and files nothing for
        /// a manager's turn.</param>
        /// <param name="disputes">Optional dispute service, as for escalations.</param>
        /// <param name="budgets">Budgets that people set; null builds one over the database.</param>
        /// <param name="peers">Optional peer service, for remove_peer.</param>
        /// <param name="remoteEmployees">Optional remote employee service, for add_remote_employee and refresh_remote_agent_card.</param>
        /// <param name="assignments">Assignment explainer; null builds one over the database.</param>
        /// <param name="artifacts">Artifact service; without it the artifact tools answer Unavailable.</param>
        /// <param name="scratchWorkspaces">Scratch workspaces; without it clean_scratch_workspace answers Unavailable.</param>
        /// <param name="toolServers">Tool server acts, or null: those tools then answer unavailable.</param>
        /// <param name="releasePipeline">Registries and the release pipeline, or null: those tools then answer unavailable.</param>
        /// <param name="scaffolds">New repositories (AG-6.16). Null creates one from the settings.</param>
        /// <param name="secretGrants">Secret grants, or null: those tools then answer unavailable.</param>
        /// <param name="secretFetch">Gives a run a granted secret when it asks, or null: get_secret then answers unavailable.</param>
        /// <param name="publishing">Dependent updates, outward posts and release workflows, or null: those tools then answer unavailable.</param>
        /// <param name="employeeInbox">Optional inbox service; without it the inbox tools use one of their own, which files nothing.</param>
        /// <param name="reports">Optional report service; without it the report tools use one of their own, which announces nothing.</param>
        /// <param name="notificationEndpoints">Optional notification endpoint service; without it those tools answer Unavailable.</param>
        /// <param name="notifications">Optional notification dispatcher, which sends a test.</param>
        /// <param name="standingOrders">Optional standing order service; without it the tools use one of their own, whose wakes
        /// start nothing until a scheduler runs.</param>
        /// <param name="wakeOutcomes">Optional wake outcome service, for armada_submit_wake_outcome.</param>
        /// <param name="triggers">Optional trigger service; without it the trigger tools answer Unavailable.</param>
        /// <param name="chatVoice">Reads the service that posts to Slack and Teams, or null: post_to_chat then answers Unavailable.</param>
        /// <param name="insights">Insights. Null builds one on the database.</param>
        public static void RegisterAll(
            RegisterToolDelegate register,
            DatabaseDriver database,
            IAdmiralService admiral,
            ArmadaSettings? settings = null,
            IGitService? git = null,
            IMergeQueueService? mergeQueue = null,
            IDockService? dockService = null,
            ILandingService? landingService = null,
            CheckRunService? checkRunService = null,
            ObjectiveService? objectiveService = null,
            ReleaseService? releaseService = null,
            DeploymentService? deploymentService = null,
            RunbookService? runbookService = null,
            Action? onStop = null,
            Func<string, Task>? onStopCaptain = null,
            AgentLifecycleHandler? agentLifecycle = null,
            IPromptTemplateService? templateService = null,
            LoggingModule? logging = null,
            CaptainToolService? captainToolService = null,
            ModelEndpointService? modelEndpointService = null,
            HarborService? harborService = null,
            IVesselService? vesselService = null,
            IVesselImportService? vesselImportService = null,
            FleetActionService? fleetActionService = null,
            VesselHealthService? vesselHealthService = null,
            IFleetCategorizationService? fleetCategorizationService = null,
            CliPermissionService? cliPermissionService = null,
            Armada.Core.Services.Ask.ConversationService? askThreads = null,
            Armada.Server.Ask.AskTurnCoordinator? askTurns = null,
            Armada.Server.Ask.AskActionService? askActions = null,
            IMissionService? missionService = null,
            HarborJobControlService? harborJobs = null,
            StageOutcomeAccessService? stageOutcomes = null,
            ModelProbeAccessService? modelProbes = null,
            BatteryAccessService? battery = null,
            Armada.Core.BlackBox.IBlackBoxService? blackBox = null,
            Armada.Core.BlackBox.IBlackBoxCapture? blackBoxCapture = null,
            Armada.Core.BlackBox.IBlackBoxLifecycleHooks? blackBoxHooks = null,
            Armada.Core.BlackBox.BlackBoxInsightService? blackBoxInsights = null,
            ModelProfileAccessService? modelProfiles = null,
            ModelAlertAccessService? modelAlerts = null,
            UsageAccessService? usage = null,
            UsageSelectionConfigurationService? usageSelectionConfiguration = null,
            Func<string, string, string?, string?, string?, string?, string?, string?, Task>? emitEvent = null,
            Armada.Server.WebSocket.ArmadaWebSocketHub? webSocketHub = null,
            RuntimeLoginAccessService? runtimeLogins = null,
            EmployeeService? employees = null,
            FreezeService? freezes = null,
            LineageService? lineages = null,
            AgentAuditService? agentAudit = null,
            Armada.Core.Services.Authority.AuthorityGrantService? authorityGrants = null,
            AgentTaskService? agentTasks = null,
            Armada.Core.Services.Organization.OrganizationManifestService? manifests = null,
            Armada.Core.Services.Organization.OrganizationAdviceService? advice = null,
            TreeOperationService? treeOperations = null,
            RetuneService? retunes = null,
            TrialService? trials = null,
            ConsultService? consults = null,
            AgentMessageService? agentMessages = null,
            ManagerEscalationService? escalations = null,
            DisputeService? disputes = null,
            BudgetService? budgets = null,
            Armada.Core.Services.Peers.PeerService? peers = null,
            Armada.Core.Services.Remote.RemoteEmployeeService? remoteEmployees = null,
            Armada.Core.Services.Routing.AssignmentExplainer? assignments = null,
            ArtifactService? artifacts = null,
            ScratchWorkspaceService? scratchWorkspaces = null,
            Armada.Server.ToolServers.ToolServerAccess? toolServers = null,
            Armada.Core.Services.Scaffolding.VesselScaffoldService? scaffolds = null,
            Armada.Core.Services.Secrets.SecretGrantService? secretGrants = null,
            Armada.Core.Services.Secrets.SecretFetchService? secretFetch = null,
            Armada.Server.Publishing.PublishingAccess? publishing = null,
            Armada.Core.Services.Releases.ReleasePipelineService? releasePipeline = null,
            EmployeeInboxService? employeeInbox = null,
            ReportService? reports = null,
            NotificationEndpointService? notificationEndpoints = null,
            NotificationDispatcher? notifications = null,
            StandingOrderService? standingOrders = null,
            WakeOutcomeService? wakeOutcomes = null,
            Armada.Core.Services.Triggers.TriggerService? triggers = null,
            Func<Armada.Core.Services.Chat.ChatVoice?>? chatVoice = null,
            Armada.Core.Services.Insights.InsightsService? insights = null)
        {
            if (register == null) throw new ArgumentNullException(nameof(register));
            register = McpUntrustedOutput.Decorate(McpDeliveredSecrets.Decorate(MapToolExceptions(MarkExperimental(register))), (tool, sources) => RecordUntrustedAsync(database, logging, tool, sources));
            employees ??= new EmployeeService(database, new OrganizationTreeService(database));
            McpStatusTools.Register(register, admiral, onStop);
            LineageContext guardContext = (missionService as MissionService)?.Lineages ?? new LineageContext(database, settings ?? new ArmadaSettings(), logging ?? new SyslogLogging.LoggingModule());
            FindingService findings = (missionService as MissionService)?.Findings ?? new FindingService(database, logging ?? new SyslogLogging.LoggingModule());
            if (agentTasks == null)
            {
                agentTasks = new AgentTaskService(database, new Armada.Core.Services.Authority.AuthorityService(database), guardContext, admiral, logging ?? new SyslogLogging.LoggingModule());
            }

            consults ??= new ConsultService(database, guardContext, agentTasks, logging ?? new SyslogLogging.LoggingModule());
            agentMessages ??= new AgentMessageService(database, guardContext, logging ?? new SyslogLogging.LoggingModule());
            escalations ??= new ManagerEscalationService(database, null, guardContext.Guard, logging ?? new SyslogLogging.LoggingModule());
            disputes ??= new DisputeService(database, guardContext.Guard, logging ?? new SyslogLogging.LoggingModule());
            authorityGrants ??= new Armada.Core.Services.Authority.AuthorityGrantService(database, new Armada.Core.Services.Authority.AuthorityService(database));
            Armada.Core.Services.Hiring.EmployeeTemplateService employeeTemplates = new Armada.Core.Services.Hiring.EmployeeTemplateService(database);
            Armada.Core.Services.Hiring.HiringService hiring = HiringFor(database, employees, authorityGrants, guardContext.Guard, webSocketHub, askActions, notifications);
            treeOperations ??= new TreeOperationService(database, employees, settings);
            trials ??= new TrialService(database, employees, settings ?? new ArmadaSettings()) { Guard = guardContext.Guard };
            retunes ??= new RetuneService(database, employees, settings ?? new ArmadaSettings()) { Trials = trials, Guard = guardContext.Guard };
            GuardService guards = new GuardService(database, settings ?? new ArmadaSettings(), guardContext);
            if (standingOrders == null || wakeOutcomes == null)
            {
                ArmadaSettings orderSettings = settings ?? new ArmadaSettings();
                SyslogLogging.LoggingModule orderLogging = logging ?? new SyslogLogging.LoggingModule();
                LineageContext orderLineages = (missionService as MissionService)?.Lineages ?? new LineageContext(database, orderSettings, orderLogging);
                wakeOutcomes ??= new WakeOutcomeService(database, orderSettings, orderLogging);
                standingOrders ??= new StandingOrderService(database, orderSettings, orderLogging, new WakeScheduler(database, orderSettings, orderLogging, wakeOutcomes, orderLineages));
            }
            McpEnumerateTools.Register(register, database, mergeQueue, logging != null ? new InboxService(database, logging, settings) : null, cliPermissionService, blackBox, missionService == null || settings == null ? null : new CaptainSelectionAccessService(database, missionService, settings), runtimeLogins, employees, freezes, lineages, agentAudit, askThreads, agentTasks, trials, employeeTemplates, hiring, consults, agentMessages, escalations, disputes, guards, budgets ?? new BudgetService(database, logging ?? new SyslogLogging.LoggingModule(), guardContext.Guard.Meter, freezes ?? new FreezeService(database, logging ?? new SyslogLogging.LoggingModule(), guardContext)), findings, artifacts, scratchWorkspaces, secretGrants, publishing, releasePipeline, reports ??= new ReportService(database, logging ?? new SyslogLogging.LoggingModule()), standingOrders);
            McpEmployeeTools.Register(register, employees, treeOperations);
            McpHiringTools.Register(register, hiring);
            McpOrganizationChangeTools.Register(register, treeOperations, retunes, trials);
            McpPlanFitTools.Register(register, (missionService as MissionService)?.PlanFit ?? new PlanFitService(database, (settings ?? new ArmadaSettings()).Concurrency.MaxHierarchyDepth) { Router = new Armada.Core.Services.Routing.DispatchRouter(database, settings ?? new ArmadaSettings()) });
            if (freezes == null || lineages == null)
            {
                freezes ??= new FreezeService(database, logging ?? new SyslogLogging.LoggingModule(), guardContext);
                lineages ??= new LineageService(database, guardContext);
            }
            McpAgentTaskTools.Register(register, agentTasks);
            McpContactTools.Register(register, consults, agentMessages);
            McpEscalationTools.Register(register, escalations, disputes);
            McpFindingTools.Register(register, findings, (missionService as MissionService)?.PlanAmendments);
            McpAgentTaskTools.RegisterExposure(register, new EmployeeExposureService(database));
            McpVesselScaffoldTools.Register(register, scaffolds ?? new Armada.Core.Services.Scaffolding.VesselScaffoldService(database, settings ?? new ArmadaSettings(), new Armada.Core.Services.Authority.AuthorityService(database), vesselService ?? new VesselService(database), logging ?? new SyslogLogging.LoggingModule()));
            McpDeskTools.Register(register, database, employeeInbox ?? new EmployeeInboxService(database, logging ?? new SyslogLogging.LoggingModule()), reports);
            McpNotificationEndpointTools.Register(register, database, notificationEndpoints, notifications);
            McpStandingOrderTools.Register(register, standingOrders, wakeOutcomes);
            McpTriggerTools.Register(register, triggers);
            McpFreezeTools.Register(register, freezes);
            McpDirectoryTools.Register(register, new EmployeeDirectoryService(database), new AgentCardService(database, settings), new SkillService(database), new TeamConnectionService(database));
            McpRemoteTools.Register(register, peers, remoteEmployees);
            McpLineageTools.Register(register, lineages);
            McpInsightTools.Register(register, insights ?? InsightsFor(database, settings, logging), lineages);
            McpGuardTools.Register(register, guards);
            McpAuthorityTools.Register(register, authorityGrants, new ExecutiveCreationService(database, employees, authorityGrants, settings ?? new ArmadaSettings()) { Orders = standingOrders }, askActions?.Decisions, new Armada.Core.Services.Authority.StandingApprovalService(database));
            McpOrganizationTools.Register(register,
                manifests ?? new Armada.Core.Services.Organization.OrganizationManifestService(database, employees, authorityGrants, new Armada.Core.Services.Authority.AuthorityService(database), treeOperations),
                advice ?? Armada.Core.Services.Organization.SpanLimitAdvice.Registered(Armada.Core.Services.Organization.AgentCardLintAdvice.Registered(new Armada.Core.Services.Organization.OrganizationAdviceService(database), new AgentCardService(database, settings)), settings ?? new ArmadaSettings()),
                new Armada.Core.Services.Organization.StageResolutionPreviewService(database, settings));
            McpCompanyStructureTools.Register(register, new Armada.Core.Services.Organization.CompanyReorganizationService(database, employees, null, logging));
            McpRoutingTools.Register(register, assignments ?? new Armada.Core.Services.Routing.AssignmentExplainer(database), new Armada.Core.Services.Routing.PipelineComposer(database), new Armada.Core.Services.Routing.PipelineSuggester(database));
            McpFleetTools.Register(register, database);
            McpVesselTools.Register(register, database, dockService, vesselService, settings, admiral, blackBoxCapture, blackBoxHooks);
            if (vesselImportService != null) McpVesselImportTools.Register(register, vesselImportService, fleetCategorizationService);
            McpVoyageTools.Register(register, database, admiral, settings, logging, webSocketHub, missionService);
            McpConcurrencyTools.Register(register, database);
            McpMissionTools.Register(register, database, admiral, settings, git, landingService, missionService, blackBoxCapture, blackBoxHooks);
            McpCaptainTools.Register(register, database, admiral, settings, onStopCaptain, agentLifecycle, captainToolService);
            McpRuntimeLoginTools.Register(register, runtimeLogins);
            McpToolServerTools.Register(register, toolServers);
            McpSecretGrantTools.Register(register, secretGrants, secretFetch);
            McpPublishingTools.Register(register, publishing);
            McpChatTools.Register(register, chatVoice ?? (() => null));
            McpReleasePipelineTools.Register(register, releasePipeline);
            McpEventTools.Register(register, database, emitEvent);
            McpPapercutTools.Register(register, database);
            McpTokenUsageTools.Register(register, database, usage?.Pricing);
            McpUsageTools.Register(register, usage);
            McpCaptainSelectionTools.Register(register, missionService == null || settings == null ? null : new CaptainSelectionAccessService(database, missionService, settings), usageSelectionConfiguration);
            McpDockTools.Register(register, database, dockService, emitEvent);
            if (logging != null) McpPlaybookTools.Register(register, database, logging);
            if (mergeQueue != null) McpMergeQueueTools.Register(register, mergeQueue, database);
            if (checkRunService != null) McpCheckRunTools.Register(register, database, checkRunService);
            if (objectiveService != null) McpObjectiveTools.Register(register, database, objectiveService);
            if (releaseService != null) McpReleaseTools.Register(register, releaseService);
            if (deploymentService != null) McpDeploymentTools.Register(register, deploymentService);
            if (runbookService != null) McpRunbookTools.Register(register, runbookService);
            if (templateService != null) McpPromptTemplateTools.Register(register, database, templateService);
            McpPipelineTools.Register(register, database);
            McpWorkflowProfileTools.Register(register, logging != null ? new WorkflowProfileAccessService(database, new WorkflowProfileService(database, logging), settings?.HostedMode == true) : null);
            if (logging != null) McpMemoryTools.Register(register, database, logging, settings?.Memory);
            if (settings != null) McpBackupTools.Register(register, database, settings);
            if (modelEndpointService != null) McpModelEndpointTools.Register(register, modelEndpointService, settings != null ? new FirstResponseObservationService(database, settings) : null);
            if (harborService != null) McpHarborTools.Register(register, harborService, new HarborMetricsService(database, harborService, settings?.Harbor ?? new Armada.Core.Settings.HarborServerSettings(), authority: new Armada.Core.Services.Authority.AuthorityService(database)), harborJobs);
            // Registered even without the service: each fleet action tool then answers a typed Unavailable error.
            McpFleetActionTools.Register(register, fleetActionService);
            if (vesselHealthService != null) McpVesselHealthTools.Register(register, vesselHealthService);
            McpCliPermissionTools.Register(register, database, cliPermissionService);
            McpConversationTools.Register(register, askThreads, askTurns, askActions);
            McpQuestionTools.Register(register, askThreads?.Questions);
            bool converses = askThreads != null && askTurns != null;
            McpConversationFolderTools.Register(register,
                converses ? new Armada.Core.Services.Ask.ConversationFolderService(database, askThreads!, logging ?? new SyslogLogging.LoggingModule()) : null,
                converses ? new ConversationDeletion(askThreads!, askTurns!) : null);
            McpInboxTools.Register(register, askActions == null ? null : new InboxAnswers(database, askActions, logging ?? new SyslogLogging.LoggingModule()), askActions?.Decisions);
            McpMissionReviewTools.Register(register, database, missionService);
            McpStageOutcomeTools.Register(register, stageOutcomes);
            McpHandoffArtifactTools.Register(register, new HandoffArtifactAccessService(database));
            McpArtifactTools.Register(register, artifacts, scratchWorkspaces);
            McpStageSubmissionTools.Register(register, logging != null ? new StageSubmissionAccessService(database, logging, settings?.Concurrency.MaxHierarchyDepth ?? Armada.Core.Constants.DefaultMaxHierarchyDepth) : null);
            McpModelProbeTools.Register(register, modelProbes);
            McpModelProfileTools.Register(register, modelProfiles);
            McpModelAlertTools.Register(register, modelAlerts);
            McpBatteryTools.Register(register, battery);
            McpReliabilityTools.Register(register, settings != null ? new ReliabilityAccessService(database, new GateReportStore(settings.DataDirectory)) : null);
            McpBlackBoxTools.Register(register, blackBox);
            McpBlackBoxInsightTools.Register(register, blackBoxInsights);
        }

        /// <summary>
        /// Describe the Armada MCP tool catalog that would be registered for the supplied services.
        /// </summary>
        /// <returns>Tool summaries ordered by name.</returns>
        public static List<CaptainToolSummary> DescribeAll(
            DatabaseDriver database,
            IAdmiralService admiral,
            ArmadaSettings? settings = null,
            IGitService? git = null,
            IMergeQueueService? mergeQueue = null,
            IDockService? dockService = null,
            ILandingService? landingService = null,
            CheckRunService? checkRunService = null,
            ObjectiveService? objectiveService = null,
            ReleaseService? releaseService = null,
            DeploymentService? deploymentService = null,
            RunbookService? runbookService = null,
            Action? onStop = null,
            Func<string, Task>? onStopCaptain = null,
            AgentLifecycleHandler? agentLifecycle = null,
            IPromptTemplateService? templateService = null,
            LoggingModule? logging = null,
            ModelEndpointService? modelEndpointService = null,
            HarborService? harborService = null,
            IVesselService? vesselService = null,
            IVesselImportService? vesselImportService = null,
            FleetActionService? fleetActionService = null,
            VesselHealthService? vesselHealthService = null,
            IFleetCategorizationService? fleetCategorizationService = null,
            CliPermissionService? cliPermissionService = null,
            Armada.Server.WebSocket.ArmadaWebSocketHub? webSocketHub = null)
        {
            List<CaptainToolSummary> tools = new List<CaptainToolSummary>();

            void RegisterCatalogGroup(string registrationSource, Action<RegisterToolDelegate> registerGroup)
            {
                registerGroup(MarkExperimental(
                    (name, description, inputSchema, handler) =>
                    {
                        tools.Add(new CaptainToolSummary
                        {
                            Name = name,
                            Description = description,
                            InputSchemaJson = inputSchema == null ? null : JsonSerializer.Serialize(inputSchema, _JsonOptions),
                            RegistrationSource = registrationSource
                        });
                    }));
            }

            RegisterCatalogGroup("Armada MCP / Status", register => McpStatusTools.Register(register, admiral, onStop));
            RegisterCatalogGroup("Armada MCP / Enumeration", register => McpEnumerateTools.Register(register, database, mergeQueue, logging != null ? new InboxService(database, logging, settings) : null, cliPermissionService));
            RegisterCatalogGroup("Armada MCP / Fleets", register => McpFleetTools.Register(register, database));
            RegisterCatalogGroup("Armada MCP / Vessels", register => McpVesselTools.Register(register, database, dockService, vesselService, settings, admiral));
            if (vesselImportService != null) RegisterCatalogGroup("Armada MCP / Vessel Import", register => McpVesselImportTools.Register(register, vesselImportService, fleetCategorizationService));
            RegisterCatalogGroup("Armada MCP / Voyages", register => McpVoyageTools.Register(register, database, admiral, settings, logging, webSocketHub));
            RegisterCatalogGroup("Armada MCP / Concurrency", register => McpConcurrencyTools.Register(register, database));
            RegisterCatalogGroup("Armada MCP / Missions", register => McpMissionTools.Register(register, database, admiral, settings, git, landingService));
            RegisterCatalogGroup("Armada MCP / Captains", register => McpCaptainTools.Register(register, database, admiral, settings, onStopCaptain, agentLifecycle));
            RegisterCatalogGroup("Armada MCP / Runtime Logins", register => McpRuntimeLoginTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Tool Servers", register => McpToolServerTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Vault", register => McpSecretGrantTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Events", register => McpEventTools.Register(register, database));
            RegisterCatalogGroup("Armada MCP / Papercuts", register => McpPapercutTools.Register(register, database));
            RegisterCatalogGroup("Armada MCP / Usage", register => McpUsageTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Captain selection", register => McpCaptainSelectionTools.Register(register, null, null));
            RegisterCatalogGroup("Armada MCP / TokenUsage", register => McpTokenUsageTools.Register(register, database));
            RegisterCatalogGroup("Armada MCP / Docks", register => McpDockTools.Register(register, database, dockService));

            if (logging != null) RegisterCatalogGroup("Armada MCP / Playbooks", register => McpPlaybookTools.Register(register, database, logging));
            if (mergeQueue != null) RegisterCatalogGroup("Armada MCP / Merge Queue", register => McpMergeQueueTools.Register(register, mergeQueue, database));
            if (checkRunService != null) RegisterCatalogGroup("Armada MCP / Check Runs", register => McpCheckRunTools.Register(register, database, checkRunService));
            if (objectiveService != null) RegisterCatalogGroup("Armada MCP / Objectives", register => McpObjectiveTools.Register(register, database, objectiveService));
            if (releaseService != null) RegisterCatalogGroup("Armada MCP / Releases", register => McpReleaseTools.Register(register, releaseService));
            if (deploymentService != null) RegisterCatalogGroup("Armada MCP / Deployments", register => McpDeploymentTools.Register(register, deploymentService));
            if (runbookService != null) RegisterCatalogGroup("Armada MCP / Runbooks", register => McpRunbookTools.Register(register, runbookService));
            if (templateService != null) RegisterCatalogGroup("Armada MCP / Prompt Templates", register => McpPromptTemplateTools.Register(register, database, templateService));
            RegisterCatalogGroup("Armada MCP / Insights", register => McpInsightTools.Register(register, InsightsFor(database, settings, logging), new LineageService(database, new LineageContext(database, settings ?? new ArmadaSettings(), logging ?? new SyslogLogging.LoggingModule()))));
            RegisterCatalogGroup("Armada MCP / Employees", register => McpEmployeeTools.Register(register, new EmployeeService(database, new OrganizationTreeService(database))));
            RegisterCatalogGroup("Armada MCP / Employees", register =>
            {
                EmployeeService catalogEmployees = new EmployeeService(database, new OrganizationTreeService(database));
                TrialService catalogTrials = new TrialService(database, catalogEmployees, settings ?? new ArmadaSettings());
                McpOrganizationChangeTools.Register(register, new TreeOperationService(database, catalogEmployees, settings), new RetuneService(database, catalogEmployees, settings ?? new ArmadaSettings()) { Trials = catalogTrials }, catalogTrials);
                McpPlanFitTools.Register(register, new PlanFitService(database, (settings ?? new ArmadaSettings()).Concurrency.MaxHierarchyDepth) { Router = new Armada.Core.Services.Routing.DispatchRouter(database, settings ?? new ArmadaSettings()) });
            });
            RegisterCatalogGroup("Armada MCP / Employees", register =>
            {
                Armada.Core.Services.Authority.AuthorityGrantService grants = new Armada.Core.Services.Authority.AuthorityGrantService(database, new Armada.Core.Services.Authority.AuthorityService(database));
                McpAuthorityTools.Register(register, grants, new ExecutiveCreationService(database, new EmployeeService(database, new OrganizationTreeService(database)), grants, settings ?? new ArmadaSettings()), null, new Armada.Core.Services.Authority.StandingApprovalService(database));
            });
            RegisterCatalogGroup("Armada MCP / Directory and cards", register => McpDirectoryTools.Register(register, new EmployeeDirectoryService(database), new AgentCardService(database, settings), new SkillService(database), new TeamConnectionService(database)));
            RegisterCatalogGroup("Armada MCP / Employees", register =>
            {
                Armada.Core.Services.Authority.AuthorityGrantService grants = new Armada.Core.Services.Authority.AuthorityGrantService(database, new Armada.Core.Services.Authority.AuthorityService(database));
                LineageContext context = new LineageContext(database, settings ?? new ArmadaSettings(), logging ?? new SyslogLogging.LoggingModule());
                McpHiringTools.Register(register, new Armada.Core.Services.Hiring.HiringService(database, new EmployeeService(database, new OrganizationTreeService(database)), grants, context.Guard));
            });
            RegisterCatalogGroup("Armada MCP / Peers and remote employees", register => McpRemoteTools.Register(register, null, null));
            RegisterCatalogGroup("Armada MCP / Triggers", register => McpTriggerTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Pipelines", register => McpPipelineTools.Register(register, database));
            RegisterCatalogGroup("Armada MCP / Workflow Profiles", register => McpWorkflowProfileTools.Register(register, null));
            if (logging != null) RegisterCatalogGroup("Armada MCP / Memory", register => McpMemoryTools.Register(register, database, logging, settings?.Memory));
            if (settings != null) RegisterCatalogGroup("Armada MCP / Backup", register => McpBackupTools.Register(register, database, settings));
            if (modelEndpointService != null) RegisterCatalogGroup("Armada MCP / Model Endpoints", register => McpModelEndpointTools.Register(register, modelEndpointService, settings != null ? new FirstResponseObservationService(database, settings) : null));
            if (harborService != null) RegisterCatalogGroup("Armada MCP / Harbors", register => McpHarborTools.Register(register, harborService, new HarborMetricsService(database, harborService, settings?.Harbor ?? new Armada.Core.Settings.HarborServerSettings(), authority: new Armada.Core.Services.Authority.AuthorityService(database))));
            RegisterCatalogGroup("Armada MCP / Fleet Actions", register => McpFleetActionTools.Register(register, fleetActionService));
            if (vesselHealthService != null) RegisterCatalogGroup("Armada MCP / Vessel Health", register => McpVesselHealthTools.Register(register, vesselHealthService));
            RegisterCatalogGroup("Armada MCP / CLI Permissions", register => McpCliPermissionTools.Register(register, database, cliPermissionService));
            RegisterCatalogGroup("Armada MCP / Conversations", register => McpConversationTools.Register(register, null, null, null));
            RegisterCatalogGroup("Armada MCP / Conversation Folders", register => McpConversationFolderTools.Register(register, null, null));
            RegisterCatalogGroup("Armada MCP / Inbox", register => McpInboxTools.Register(register, null, null));
            RegisterCatalogGroup("Armada MCP / Review Gates", register => McpMissionReviewTools.Register(register, database, null));
            RegisterCatalogGroup("Armada MCP / Stage Outcomes", register => McpStageOutcomeTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Handoff Artifacts", register => McpHandoffArtifactTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Artifacts", register => McpArtifactTools.Register(register, null, null));
            RegisterCatalogGroup("Armada MCP / Stage Submissions", register => McpStageSubmissionTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Evaluate", register => McpModelProbeTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Model Profiles", register => McpModelProfileTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Model Alerts", register => McpModelAlertTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Battery", register => McpBatteryTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Reliability", register => McpReliabilityTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Black Box", register => McpBlackBoxTools.Register(register, null));
            RegisterCatalogGroup("Armada MCP / Black Box Insights", register => McpBlackBoxInsightTools.Register(register, null));

            return tools
                .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // One hiring service for the MCP tools: hires are broadcast as employee.hired, and a hire request is filed in the
        // conversation the hirer works in when the Ask actions are there.
        private static Armada.Core.Services.Insights.InsightsService InsightsFor(DatabaseDriver database, ArmadaSettings? settings, SyslogLogging.LoggingModule? logging)
        {
            ArmadaSettings used = settings ?? new ArmadaSettings();
            SyslogLogging.LoggingModule log = logging ?? new SyslogLogging.LoggingModule();
            Armada.Core.Services.Insights.InsightsRollupService rollup = new Armada.Core.Services.Insights.InsightsRollupService(database, used, log, new LineageRetrospectiveService(database, log));
            return new Armada.Core.Services.Insights.InsightsService(database, used, rollup, new Armada.Core.Services.Authority.AuthorityService(database));
        }

        private static Armada.Core.Services.Hiring.HiringService HiringFor(DatabaseDriver database, EmployeeService employees, Armada.Core.Services.Authority.AuthorityGrantService grants, LoopGuard guard,
            Armada.Server.WebSocket.ArmadaWebSocketHub? webSocketHub, Armada.Server.Ask.AskActionService? askActions, NotificationDispatcher? notifications)
        {
            return new Armada.Core.Services.Hiring.HiringService(database, employees, grants, guard)
            {
                Conversations = askActions?.Conversations,
                OnHired = hired =>
                {
                    webSocketHub?.BroadcastToTenant(hired.TenantId, hired.EventType, hired.Message, hired);
                    NotificationOccurrence? occurrence = NotificationOccurrences.Hired(hired);
                    if (occurrence != null && notifications != null) _ = Task.Run(() => notifications.RaiseAsync(occurrence));
                }
            };
        }

        /// <summary>
        /// Wrap a registration delegate so a tool handler that throws one of the typed service exceptions returns an
        /// <see cref="McpToolError"/> (via <see cref="McpToolError.FromException(Exception, string?)"/>, which maps by
        /// type) instead of an untyped isError result: <see cref="KeyNotFoundException"/> is NotFound,
        /// <see cref="ArgumentException"/> InvalidArgument, <see cref="UnauthorizedAccessException"/> Forbidden,
        /// <see cref="NotSupportedException"/> Unavailable, and <see cref="InvalidOperationException"/> Conflict. A
        /// <see cref="Armada.Core.Services.DuplicateEntityException"/>, or a provider unique-constraint violation that
        /// escaped the database layer, is Conflict with Code DuplicateEntity and never carries provider text.
        /// A <see cref="JsonException"/> (an argument that did not bind) is InvalidArgument with a message that names the
        /// argument and what it accepts (see <see cref="InvalidJsonArgument"/>). Any other exception propagates unchanged,
        /// so the transport still reports it as a tool execution error. A "not found" error gets the id that the arguments name
        /// (<see cref="NotFoundSubject"/>).
        /// </summary>
        /// <param name="register">Inner registration delegate.</param>
        /// <returns>Wrapping delegate.</returns>
        public static RegisterToolDelegate MapToolExceptions(RegisterToolDelegate register)
        {
            if (register == null) throw new ArgumentNullException(nameof(register));
            return (name, description, inputSchema, handler) =>
            {
                if (handler == null)
                {
                    register(name, description, inputSchema, handler!);
                    return;
                }

                Func<JsonElement?, Task<object>> mapped = async (JsonElement? args) =>
                {
                    try
                    {
                        return Named(await handler(args).ConfigureAwait(false), args);
                    }
                    catch (JsonException json)
                    {
                        return InvalidJsonArgument(json);
                    }
                    catch (Exception ex) when (IsMappedToolException(ex))
                    {
                        return Named(McpToolError.FromException(ex), args);
                    }
                };
                register(name, description, inputSchema, mapped);
            };
        }

        private static object Named(object answer, JsonElement? args)
        {
            if (answer is McpToolError error && error.ErrorCode == McpToolErrorCodeEnum.NotFound) error.Error = NotFoundSubject.Complete(error.Error, args == null || args.Value.ValueKind != JsonValueKind.Object ? null : args.Value.GetRawText());
            return answer;
        }

        /// <summary>
        /// The typed InvalidArgument error for a tool argument that did not bind (for example an enum value that does not
        /// exist): the message names the argument and the values it accepts, never a .NET type name. Code is
        /// <see cref="JsonValueError.InvalidValueCode"/> or <see cref="JsonValueError.MalformedCode"/>.
        /// </summary>
        /// <param name="json">The binding failure.</param>
        /// <returns>Error.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="json"/> is null.</exception>
        public static McpToolError InvalidJsonArgument(JsonException json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            JsonValueError described = JsonValueErrorTranslator.Describe(json);
            if (described.Field == null)
            {
                string message = described.Code == JsonValueError.MalformedCode
                    ? "The tool arguments are not valid JSON."
                    : "The tool arguments do not have the expected shape.";
                return McpToolError.InvalidArgument(message, described.Code);
            }

            return McpToolError.InvalidArgument(described.Message, described.Code);
        }

        /// <summary>
        /// True when <see cref="MapToolExceptions"/> turns <paramref name="ex"/> into a typed tool error.
        /// </summary>
        /// <param name="ex">Exception.</param>
        /// <returns>True when mapped.</returns>
        public static bool IsMappedToolException(Exception? ex)
        {
            if (ex == null) return false;
            if (ex is OperationCanceledException) return false;
            if (UniqueConstraintViolation.Translate(ex) != null) return true;
            return ex is KeyNotFoundException
                || ex is ArgumentException
                || ex is UnauthorizedAccessException
                || ex is NotSupportedException
                || ex is InvalidOperationException;
        }

        /// <summary>
        /// Wrap a registration delegate so every tool listed in <see cref="Armada.Core.ApiSurface.ExperimentalSurface"/>
        /// is registered with its description prefixed by the experimental marker.
        /// </summary>
        /// <param name="register">Inner registration delegate.</param>
        /// <returns>Wrapping delegate.</returns>
        public static RegisterToolDelegate MarkExperimental(RegisterToolDelegate register)
        {
            if (register == null) throw new ArgumentNullException(nameof(register));
            return (name, description, inputSchema, handler) =>
            {
                string effective = Armada.Core.ApiSurface.ExperimentalSurface.IsExperimentalTool(name)
                    ? Armada.Core.ApiSurface.ExperimentalSurface.Mark(description)
                    : description;
                string? replacement = Armada.Core.ApiSurface.DeprecatedSurface.ToolReplacement(name);
                if (replacement != null) effective = Armada.Core.ApiSurface.DeprecatedSurface.Mark(effective, replacement);
                register(name, effective, inputSchema, handler);
            };
        }

        // What the run behind a call has read decides whether it may post outside without asking (AG-8.18). Once is enough.
        private static async Task RecordUntrustedAsync(DatabaseDriver database, LoggingModule? logging, string tool, List<string> sources)
        {
            AuthContext caller = McpToolHelpers.ResolveCallerContext();
            LoggingModule log = logging ?? LocalLogging.Create(true);
            if (String.IsNullOrEmpty(caller.MissionId))
            {
                await Armada.Core.Services.Untrusted.UntrustedInputRecorder.RecordConversationAsync(database, log, caller.TenantId, caller.ConversationId!, tool, sources).ConfigureAwait(false);
                return;
            }

            EnumerationQuery before = new EnumerationQuery(1) { MissionId = caller.MissionId, EventType = Armada.Core.Services.Untrusted.UntrustedInputRecorder.EventType };
            if ((await database.Events.EnumerateAsync(caller.TenantId ?? Constants.DefaultTenantId, before).ConfigureAwait(false)).TotalRecords > 0) return;
            Mission run = new Mission { Id = caller.MissionId, TenantId = caller.TenantId, UserId = caller.UserId, EmployeeId = caller.EmployeeId };
            await Armada.Core.Services.Untrusted.UntrustedInputRecorder.RecordAsync(database, log, run, tool, sources).ConfigureAwait(false);
        }
    }
}
