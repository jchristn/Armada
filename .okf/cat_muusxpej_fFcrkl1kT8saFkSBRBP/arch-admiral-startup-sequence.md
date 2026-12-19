---
type: "Project"
title: "Admiral startup sequence (ArmadaServer.StartAsync)"
description: "Telemetry -> DB driver -> minimum upgrade source -> pre-migration backup -> migrate -> vault -> first credential -> services -> seeding -> fleet action runner -> auth -> handlers/hooks -> Watson REST+/ws+Harbor link -> MCP -> trackers, tunnel -> recovery -> health loop."
timestamp: "2026-12-19T12:00:00.0000000Z"
created: "2026-10-05T05:38:29.5427900Z"
slug: "arch-admiral-startup-sequence"
category: "cat_muusxpej_fFcrkl1kT8saFkSBRBP"
links: ["arch-admiral-health-check-loop", "data-pre-migration-backup", "term-admiral"]
version: "2"
salience: "0.5"
---
src/Armada.Server/ArmadaServer.cs StartAsync, in order:
1. ArmadaTelemetryHost.Start(settings.Telemetry).
2. DatabaseDriverFactory.Create; MigrationBackupService.PrepareAsync (SQLite file copy or server-provider dump warning/refusal); _Database.InitializeAsync (migrations).
3. Credentials, elevation and the vault (ServerVaultWiring); settings written back when a key or secret moved; FirstCredentialService (ARMADA_INITIAL_ADMIN_PASSWORD, or a generated password or one-time code in first-sign-in.txt; ARMADA_ENROLLMENT_CODE). An installation older than 1.7.0 was refused before step 2 wrote anything (MinimumUpgradeSource).
4. Services: GitService, DockService, CaptainService, PromptTemplateService, DefinitionOfDoneGate, MissionService, VoyageService, EscalationService, AdmiralService, MergeQueueService, JobService, VesselService, MissionRecoveryCoordinator, LandingService, MessageTemplateService, AgentRuntimeFactory, FleetCategorization/VesselImport, Workspace, RequestHistoryCapture, WorkflowProfile/ProjectProfile/VesselReadiness/Environment/CheckRun, VesselHealth (evaluator + service), Objective/Release/Deployment/Incident/Runbook, GitHubIntegration, LandingPreview, HistoricalTimeline, ModelEndpoint, Harbor (+HarborConnectionManager, HarborLinkEndpoint), RemoteTunnelManager + RemoteDashboardRelayService.
5. Seeding: prompt templates, pipelines, employees, deployment environments, fleet actions (all tenants); FleetActionRunner.StartAsync (restart recovery before any route can create a run).
6. Auth: AuthenticationService, LoginRateLimiter, AuthorizationService. LogRotation, DataExpiry, Retention.
7. MissionLandingHandler + AgentLifecycleHandler; wire AdmiralService hooks (OnLaunchAgent, OnStopAgent, OnCaptureDiff, OnMissionComplete, OnVoyageComplete, OnReconcilePullRequest), CanAssignMissionAsync (RequireHarborForLaunch).
8. Watson Webserver + OpenAPI tags; PreRouting (auth /ws upgrades, RouteAuthorizationRegistry check), PostRouting (CORS, request history); ArmadaWebSocketHub; CaptainToolService, CaptainChatService, the conversation services (src/Armada.Server/Ask); RegisterRoutes, MarkExperimentalRoutes, InitializeDashboard; /ws and Harbor.LinkPath WebSockets; _App.Start.
9. McpHttpServer (0.0.0.0 -> "*"), IncludeToolExceptionMessages, RateLimits.ToolCallsPerSecond, AuthenticationHandler; RegisterMcpTools; StartMcpListener.
10. AskWorkTracker.Start, RemoteTunnel.Start; recover vessel imports; HealthCheckLoopAsync.
