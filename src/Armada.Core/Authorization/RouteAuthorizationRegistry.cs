namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The single source of truth for what every REST route requires: one explicit
    /// <see cref="AuthorizationRequirement"/> per HTTP method and route template. The Admiral checks it centrally before
    /// any route handler runs (matching the request to the template Watson routes it to), and route handlers check it
    /// again through <see cref="Services.Interfaces.IAuthorizationService"/>. A route registered without a declaration
    /// here is treated as <see cref="PermissionLevel.AdminOnly"/> (fail closed) and is reported by
    /// <c>AuthorizationCoverageSuite</c>, which fails when any registered route or MCP tool is undeclared.
    /// When adding a route, add its line here in the same change.
    /// </summary>
    public static class RouteAuthorizationRegistry
    {
        #region Private-Members

        private static readonly Dictionary<string, AuthorizationRequirement> _Requirements = new Dictionary<string, AuthorizationRequirement>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<RouteAuthorizationEntry> _Templates = new List<RouteAuthorizationEntry>();

        #endregion

        #region Constructors-and-Factories

        static RouteAuthorizationRegistry()
        {
            // Non-API documents served by the Admiral (OpenAPI document and Swagger UI)
            Add("GET", "/openapi.json", "ApiDocumentation", ResourceOperationEnum.Read, PermissionLevel.NoAuthRequired);
            Add("GET", "/swagger", "ApiDocumentation", ResourceOperationEnum.Read, PermissionLevel.NoAuthRequired);

            // Account (self-service password change)
            Add("PUT", "/api/v1/account/password", "User", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/account/elevate", "User", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/account/session", "User", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);

            // Agent audit (the caller's scope is applied by AgentAuditService)
            Add("POST", "/api/v1/audit/agents/enumerate", "AgentAct", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/audit/agents/export", "AgentAct", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/audit/agents/{id}", "AgentAct", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // ConversationRoutes
            Add("POST", "/api/v1/captains/{id}/chat", "Captain", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/conversations/enumerate", "Conversation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations", "Conversation", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/conversations/{id}", "Conversation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/conversations/{id}", "Conversation", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/conversations/{id}", "Conversation", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/delete/multiple", "Conversation", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/move", "Conversation", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversation-folders/enumerate", "Conversation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversation-folders", "Conversation", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/conversation-folders/{id}", "Conversation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/conversation-folders/{id}", "Conversation", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/conversation-folders/{id}", "Conversation", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/messages/enumerate", "Conversation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/messages", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/questions/{questionSetId}/answer", "ConversationQuestion", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/questions/{questionSetId}/dismiss", "ConversationQuestion", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/cancel", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/captain-reassign", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/summarize", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/read", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/unread", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/actions", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/proposals/{pid}/approve", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/proposals/{pid}/deny", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/conversations/{id}/work/{workId}", "Conversation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/work/enumerate", "Conversation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/work/{workId}/missions/enumerate", "Conversation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/work/{workId}/targets/enumerate", "Conversation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/proposals/enumerate", "Conversation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/conversations/{id}/tool-calls/enumerate", "Conversation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/conversations/actions", "Conversation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // CLI tool permissions (decisions and visibility are checked per request by CliPermissionAccess)
            Add("GET", "/api/v1/cli-permissions/requests/{id}", "CliPermission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/cli-permissions/requests/enumerate", "CliPermission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/cli-permissions/requests/{id}/decide", "CliPermission", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/cli-permissions/rules/enumerate", "CliPermission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/cli-permissions/rules", "CliPermission", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/cli-permissions/rules/{id}", "CliPermission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/cli-permissions/rules/{id}", "CliPermission", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/cli-permissions/rules/{id}", "CliPermission", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // Captain selection: shared service enforces tenant/owner and mission-token scope.
            Add("GET", "/api/v1/missions/{id}/waits", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/missions/{id}/waits/enumerate", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/voyages/{id}/tree", "Voyage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/voyages/{id}/flow", "Voyage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/vessels/{id}/concurrency", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/metrics/concurrency", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/missions/{id}/captain-selection/recovery", "Mission", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/missions/{id}/captain-selection", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/missions/{id}/captain-selection/history/enumerate", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/captain-selection-decisions/{id}/candidates/enumerate", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/missions/{id}/captain-selection/history", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/missions/{id}/captain-selection/preview", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/captain-selection-decisions/{id}", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/captain-selection-decisions/{id}/candidates", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // StageOutcomeRoutes (tenant scoping, global-rule and built-in-rule writes are checked by StageOutcomeAccessService)
            Add("GET", "/api/v1/stage-outcomes", "StageOutcome", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/stage-outcomes/enumerate", "StageOutcome", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/stage-outcomes/{id}", "StageOutcome", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/stage-outcomes/{id}/cause", "StageOutcome", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/stage-outcomes/{id}/rule", "StageOutcome", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/stage-outcomes/reclassify", "StageOutcome", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/missions/{id}/handoff-artifacts", "HandoffArtifact", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/missions/{id}/handoff-artifacts/enumerate", "HandoffArtifact", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/handoff-artifacts/{id}", "HandoffArtifact", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/missions/{id}/submissions", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/missions/{id}/flow", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/missions/{id}/attempts", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/reliability/summary", "StageOutcome", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/reliability/gate-reports", "GateReport", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/reliability/gate-reports/enumerate", "GateReport", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/reliability/gate-reports", "GateReport", ResourceOperationEnum.Create, PermissionLevel.AdminOnly);
            Add("GET", "/api/v1/reliability/gate-reports/{id}", "GateReport", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/failure-cause-rules", "FailureCauseRule", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/failure-cause-rules/enumerate", "FailureCauseRule", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/failure-cause-rules", "FailureCauseRule", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/failure-cause-rules/{id}", "FailureCauseRule", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/failure-cause-rules/{id}", "FailureCauseRule", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/failure-cause-rules/{id}", "FailureCauseRule", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/captains/{id}/evaluate", "ModelProbeRun", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/model-endpoints/{id}/evaluate", "ModelProbeRun", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/model-probe-runs", "ModelProbeRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/model-probe-runs/enumerate", "ModelProbeRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/model-probe-runs/{id}", "ModelProbeRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/model-probe-runs/{id}/cancel", "ModelProbeRun", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/model-profiles", "ModelProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/model-profiles/enumerate", "ModelProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/model-profiles/{id}", "ModelProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/model-profiles/{id}/scorecard", "ModelProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/model-alerts", "ModelAlert", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/model-alerts/enumerate", "ModelAlert", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/model-alerts/evaluate", "ModelAlert", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/model-alerts/thresholds", "ModelAlert", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/model-alerts/thresholds", "ModelAlert", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/model-alerts/{id}", "ModelAlert", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/model-alerts/{id}/apply", "ModelAlert", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/model-alerts/{id}/ignore", "ModelAlert", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/model-profiles/{id}", "ModelProfile", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/model-profiles/{id}/revisions/{revisionId}/compatible-with", "ModelProfile", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/battery/packs/{packId}", "BatteryPack", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/battery/packs/{packId}/files", "BatteryPack", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/battery/packs", "BatteryPack", ResourceOperationEnum.Create, PermissionLevel.AdminOnly);
            Add("PUT", "/api/v1/battery/packs/{packId}/manifest", "BatteryPack", ResourceOperationEnum.Update, PermissionLevel.AdminOnly);
            Add("PUT", "/api/v1/battery/packs/{packId}/files", "BatteryPack", ResourceOperationEnum.Update, PermissionLevel.AdminOnly);
            Add("DELETE", "/api/v1/battery/packs/{packId}/files", "BatteryPack", ResourceOperationEnum.Delete, PermissionLevel.AdminOnly);
            Add("DELETE", "/api/v1/battery/packs/{packId}", "BatteryPack", ResourceOperationEnum.Delete, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/battery/packs/{packId}/validate", "BatteryPack", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/battery/packs", "BatteryPack", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/battery/packs/enumerate", "BatteryPack", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/battery/runs", "BatteryRun", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/battery/reviewer-runs", "BatteryRun", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/battery/runs", "BatteryRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/battery/runs/enumerate", "BatteryRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/battery/runs/{id}/cancel", "BatteryRun", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/battery/runs/{id}", "BatteryRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/battery/runs/{id}/results", "BatteryRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/battery/runs/{id}/results/enumerate", "BatteryRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // PushRoutes (owner / tenant admin / global admin scoping is checked per device by PushDeviceAccess)
            Add("POST", "/api/v1/push/devices", "PushDevice", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/push/devices/enumerate", "PushDevice", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/push/devices/{id}", "PushDevice", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/push/devices/{id}", "PushDevice", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/push/devices/{id}/test", "PushDevice", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);

            // AuthRoutes
            Add("POST", "/api/v1/authenticate", "Session", ResourceOperationEnum.Execute, PermissionLevel.NoAuthRequired);
            Add("GET", "/api/v1/whoami", "Session", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/tenants/lookup", "Session", ResourceOperationEnum.Read, PermissionLevel.NoAuthRequired);
            Add("POST", "/api/v1/onboarding", "User", ResourceOperationEnum.Execute, PermissionLevel.NoAuthRequired);

            Add("GET", "/api/v1/storage", "Storage", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/storage/refresh", "Storage", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);
            Add("GET", "/api/v1/storage/hosts", "Storage", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/storage/hosts/enumerate", "Storage", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);

            // BackupRoutes
            Add("GET", "/api/v1/backup", "Backup", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/restore", "Backup", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);

            // CaptainRoutes
            Add("GET", "/api/v1/captains", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/captains/enumerate", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/captains", "Captain", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/captains/{id}", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/captains/{id}/tools", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/captains/{id}/first-response", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/captains/{id}/stage-speed", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/stage-speed", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/captains/{id}/tools/enumerate", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/captains/{id}", "Captain", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/captains/{id}/cli-permission-policy", "Captain", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/employees/{id}/cli-permission-policy", "Employee", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/captains/{id}/unquarantine", "Captain", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/captains/{id}/stop", "Captain", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/captains/{id}/log", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/captains/{id}", "Captain", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/captains/delete/multiple", "Captain", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // RuntimeLoginRoutes: reads follow captain read, writes and host operations follow captain write.
            Add("GET", "/api/v1/runtime-logins", "RuntimeLogin", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/runtime-logins/enumerate", "RuntimeLogin", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/runtime-logins/summary", "RuntimeLogin", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/runtime-logins", "RuntimeLogin", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/runtime-logins/discover", "RuntimeLogin", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/runtime-logins/adopt", "RuntimeLogin", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/runtime-logins/{id}", "RuntimeLogin", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/runtime-logins/{id}", "RuntimeLogin", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/runtime-logins/{id}", "RuntimeLogin", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/runtime-logins/{id}/verify", "RuntimeLogin", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/runtime-logins/{id}/sign-in", "RuntimeLogin", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/runtime-logins/{id}/open-terminal", "RuntimeLogin", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/runtime-logins/{id}/usage", "RuntimeLogin", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/runtime-logins/{id}/captains", "RuntimeLogin", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/runtime-logins/{id}/captains/enumerate", "RuntimeLogin", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/runtime-logins/{id}/import", "RuntimeLogin", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/runtime-logins/{id}/api-key", "RuntimeLogin", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/runtime-logins/{id}/drain", "RuntimeLogin", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/captain-selection/preview", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/captain-selection/employee-priorities/preview", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // CheckRunRoutes
            Add("GET", "/api/v1/check-runs", "CheckRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/check-runs/enumerate", "CheckRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/check-runs", "CheckRun", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/check-runs/import", "CheckRun", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/check-runs/sync/github-actions", "CheckRun", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/check-runs/{id}", "CheckRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/check-runs/{id}/retry", "CheckRun", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/check-runs/{id}", "CheckRun", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // DeploymentRoutes
            Add("GET", "/api/v1/deployments", "Deployment", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/deployments/enumerate", "Deployment", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/deployments", "Deployment", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/deployments/{id}", "Deployment", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/deployments/{id}", "Deployment", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/deployments/{id}/approve", "Deployment", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/deployments/{id}/deny", "Deployment", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/deployments/{id}/verify", "Deployment", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/deployments/{id}/rollback", "Deployment", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/deployments/{id}", "Deployment", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // DockRoutes
            Add("GET", "/api/v1/docks", "Dock", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/docks/enumerate", "Dock", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/docks/{id}", "Dock", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/docks/{id}", "Dock", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/docks/{id}/purge", "Dock", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/docks/{id}/repair", "Dock", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/docks/{id}/unstick", "Dock", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/docks/delete/multiple", "Dock", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // EnvironmentRoutes
            Add("GET", "/api/v1/environments", "Environment", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/environments/enumerate", "Environment", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/environments", "Environment", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/environments/{id}", "Environment", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/environments/{id}", "Environment", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/environments/{id}", "Environment", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // EventRoutes
            Add("GET", "/api/v1/events", "Event", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/events/enumerate", "Event", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/events/{id}", "Event", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/events/{id}", "Event", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/events/delete/multiple", "Event", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // FleetActionRoutes
            Add("POST", "/api/v1/fleet-actions/enumerate", "FleetAction", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/fleet-actions", "FleetAction", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/fleet-actions/run", "FleetAction", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/fleet-actions/{id}", "FleetAction", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/fleet-actions/{id}", "FleetAction", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/fleet-actions/{id}", "FleetAction", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/fleet-actions/{id}/run", "FleetAction", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/fleet-action-runs/enumerate", "FleetActionRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/fleet-action-runs/{id}", "FleetActionRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/fleet-action-runs/{id}/targets/enumerate", "FleetActionRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/fleet-action-runs/{id}/targets/{targetId}", "FleetActionRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/fleet-action-runs/{id}/cancel", "FleetActionRun", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);

            // FleetRoutes
            Add("GET", "/api/v1/fleets", "Fleet", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/fleets/enumerate", "Fleet", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/fleets", "Fleet", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/fleets/{id}", "Fleet", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/fleets/{id}", "Fleet", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/fleets/{id}", "Fleet", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/fleets/delete/multiple", "Fleet", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // HarborRoutes
            Add("POST", "/api/v1/harbors/enumerate", "Harbor", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/harbors", "Harbor", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/harbors/{id}", "Harbor", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/harbors/{id}/metrics", "Harbor", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/harbors/{id}", "Harbor", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/harbors/{id}", "Harbor", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/harbors/{id}/enable", "Harbor", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/harbors/{id}/disable", "Harbor", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/harbors/{id}/probe", "Harbor", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/harbors/{id}/jobs", "Harbor", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/harbors/{id}/jobs/enumerate", "Harbor", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/harbors/{id}/jobs/{jobId}/stop", "Harbor", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);

            // HistoryRoutes
            Add("GET", "/api/v1/history", "History", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/history/enumerate", "History", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // InboxRoutes
            Add("POST", "/api/v1/inbox/enumerate", "Inbox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/inbox/{id}", "Inbox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/inbox/dismiss", "Inbox", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/inbox/{id}/answer", "Inbox", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/inbox/{id}/snooze", "Inbox", ResourceOperationEnum.Update, PermissionLevel.Authenticated);

            // IncidentRoutes
            Add("GET", "/api/v1/incidents", "Incident", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/incidents/enumerate", "Incident", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/incidents/{id}", "Incident", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/incidents", "Incident", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/incidents/{id}", "Incident", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/incidents/{id}", "Incident", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // JobRoutes
            Add("GET", "/api/v1/jobs", "Job", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/jobs/enumerate", "Job", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/jobs/{id}", "Job", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/jobs/{id}/cancel", "Job", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);

            // MemoryRoutes
            Add("GET", "/api/v1/memories", "Memory", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/memories", "Memory", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/memories/enumerate", "Memory", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/memories/{id}", "Memory", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/memories/{id}", "Memory", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/memories/{id}", "Memory", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);

            // EmployeeMemoryRoutes: EmployeeMemoryService decides who reads and writes an employee's notes (AG-5.1).
            Add("GET", "/api/v1/employees/{id}/memory", "Memory", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/memory/enumerate", "Memory", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/memory", "Memory", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employees/{id}/memory/{memoryId}", "Memory", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/employees/{id}/memory/{memoryId}", "Memory", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/employees/{id}/memory/{memoryId}", "Memory", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);

            // MergeQueueRoutes
            Add("GET", "/api/v1/merge-queue", "MergeQueue", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/merge-queue/enumerate", "MergeQueue", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/merge-queue", "MergeQueue", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/merge-queue/{id}", "MergeQueue", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/merge-queue/{id}", "MergeQueue", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/merge-queue/{id}/process", "MergeQueue", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/merge-queue/process", "MergeQueue", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/merge-queue/{id}/purge", "MergeQueue", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/merge-queue/purge", "MergeQueue", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // MissionRoutes
            Add("GET", "/api/v1/missions", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/missions/enumerate", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/missions/summaries", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/missions/summaries/enumerate", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/missions/history", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/missions", "Mission", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/missions/{id}", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/missions/{id}/github/pull-request", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/missions/{id}/github/pull-request/reviews/enumerate", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/missions/{id}/github/pull-request/comments/enumerate", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/missions/{id}/github/pull-request/checks/enumerate", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/missions/{id}/landing-preview", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // BlackBoxRoutes (entry visibility is checked per request by IBlackBoxService: an invisible entry is 404;
            // recovery and recommendation steps are authorized as the underlying tool)
            Add("GET", "/api/v1/missions/{id}/blackbox", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/missions/{id}/blackbox/brief", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/missions/{id}/blackbox/entries", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/missions/{id}/blackbox/entries/enumerate", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/voyages/{id}/blackbox", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/voyages/{id}/blackbox/brief", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/blackbox", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/enumerate", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/search", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/bundle", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/hotspots/enumerate", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/fingerprints/enumerate", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/resilience-gaps/enumerate", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/blackbox/fingerprints/{fingerprint}/trend", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/{id}/export-fixture", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.AdminOnly);
            Add("GET", "/api/v1/blackbox/retention", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/blackbox/storage", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/blackbox/storage/migrate", "BlackBox", ResourceOperationEnum.Execute, PermissionLevel.AdminOnly);
            Add("GET", "/api/v1/blackbox/storage/migrations/{id}", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/blackbox/purge", "BlackBox", ResourceOperationEnum.Delete, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/blackbox/gc", "BlackBox", ResourceOperationEnum.Execute, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/blackbox/backfill", "BlackBox", ResourceOperationEnum.Execute, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/blackbox/delete", "BlackBox", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/blackbox/{id}", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/blackbox/{id}", "BlackBox", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/blackbox/{id}/brief", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/blackbox/{id}/sections/{section}", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/blackbox/{id}/objects", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/{id}/objects/enumerate", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/blackbox/{id}/objects/{name}", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/blackbox/{id}/download", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/blackbox/{id}/notes", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/{id}/notes/enumerate", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/{id}/notes", "BlackBox", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/{id}/resolve", "BlackBox", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/{id}/pin", "BlackBox", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/{id}/unpin", "BlackBox", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/{id}/recovery/{pathId}", "BlackBox", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/{id}/recommendations/{recommendationId}/apply", "BlackBox", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/{id}/reanalyze", "BlackBox", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);

            Add("GET", "/api/v1/missions/{id}/evaluate-autoland", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/missions/{id}", "Mission", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/missions/{id}/status", "Mission", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/missions/{id}/review/approve", "Mission", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/missions/{id}/review/deny", "Mission", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/missions/{id}", "Mission", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/missions/{id}/purge", "Mission", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/missions/delete/multiple", "Mission", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/missions/{id}/restart", "Mission", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/missions/{id}/retry-landing", "Mission", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/missions/{id}/diff", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/missions/{id}/log", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/missions/{id}/instructions", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // ModelEndpointRoutes
            Add("POST", "/api/v1/model-endpoints/enumerate", "ModelEndpoint", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/model-endpoints", "ModelEndpoint", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/model-endpoints/{id}/duplicate", "ModelEndpoint", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/model-endpoints/{id}", "ModelEndpoint", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/model-endpoints/{id}/first-response", "ModelEndpoint", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/model-endpoints/{id}", "ModelEndpoint", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/model-endpoints/{id}", "ModelEndpoint", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/model-endpoints/{id}/validate", "ModelEndpoint", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/model-endpoints/health-check", "ModelEndpoint", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);

            // ObjectiveRefinementRoutes

            // ObjectiveRoutes
            Add("GET", "/api/v1/objectives", "Objective", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/objectives/enumerate", "Objective", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/objectives/reorder", "Objective", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/objectives/{id}", "Objective", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/objectives", "Objective", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/objectives/import/github", "Objective", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/objectives/{id}", "Objective", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/objectives/{id}", "Objective", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // FreezeRoutes and LineageRoutes: FreezeService and LineageService decide who may place, release, see and close.
            Add("POST", "/api/v1/freezes", "Freeze", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/freezes/preview", "Freeze", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/freezes/enumerate", "Freeze", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/freezes/{id}", "Freeze", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/freezes/{id}/release", "Freeze", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            // GuardRoutes (AG-7.10): GuardService lets a signed-in person change a limit, for the tenant or a team.
            Add("GET", "/api/v1/guards", "Guard", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/guards", "Guard", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/guards/{setting}", "Guard", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/guards/effective", "Guard", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/guards/events/enumerate", "Guard", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            // BudgetRoutes: BudgetService decides who may set, see and clear one.
            Add("POST", "/api/v1/budgets", "Budget", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/budgets/enumerate", "Budget", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/budgets/{id}", "Budget", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/budgets/{id}", "Budget", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            // Hiring (AG-3.1): a person hires as with create employee; approving a hire request runs it as the approver.
            Add("POST", "/api/v1/employees/hire", "Employee", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/hire/preview", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/hire-requests/enumerate", "Proposal", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/hire-requests/{id}", "Proposal", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/hire-requests/{id}/approve", "Proposal", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/hire-requests/{id}/deny", "Proposal", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            // Employee templates (AG-3.2): anyone reads them; the service lets only a tenant admin write.
            Add("POST", "/api/v1/employee-templates", "EmployeeTemplate", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/employee-templates/enumerate", "EmployeeTemplate", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employee-templates/import", "EmployeeTemplate", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/employee-templates/library", "EmployeeTemplate", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employee-templates/library/enumerate", "EmployeeTemplate", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employee-templates/library/{name}", "EmployeeTemplate", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employee-templates/{id}", "EmployeeTemplate", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/employee-templates/{id}", "EmployeeTemplate", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/employee-templates/{id}", "EmployeeTemplate", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/lineages/enumerate", "Lineage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/lineages/{id}", "Lineage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // ConsultRoutes and AgentMessageRoutes: ConsultService and AgentMessageService decide who may see one and who may send.
            Add("POST", "/api/v1/consults/enumerate", "Consult", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/consults/{id}", "Consult", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/messages", "AgentMessage", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/messages/enumerate", "AgentMessage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/message-threads/enumerate", "AgentMessage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/message-threads/{id}", "AgentMessage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // EscalationRoutes and DisputeRoutes: their services decide who may see one and who may answer.
            Add("POST", "/api/v1/escalations/enumerate", "Escalation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/escalations/{id}", "Escalation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/escalations/{id}/answer", "Escalation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/escalations/{id}/pass-up", "Escalation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/disputes/enumerate", "Dispute", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/disputes/{id}", "Dispute", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/disputes/{id}/decide", "Dispute", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);

            // AgentTaskRoutes: AgentTaskService decides who may see a task, and whom a person may ask.
            Add("POST", "/api/v1/agent-tasks", "AgentTask", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/agent-tasks/enumerate", "AgentTask", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/agent-tasks/{id}", "AgentTask", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/lineages/{id}/retrospective", "Lineage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // FindingRoutes: FindingService decides who may see a finding, answer it and check the answer.
            Add("POST", "/api/v1/findings/enumerate", "Finding", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/findings/{id}", "Finding", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/findings/{id}/dispose", "Finding", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/findings/{id}/verify", "Finding", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/findings/{id}/reopen", "Finding", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/agent-tasks/{id}/cancel", "AgentTask", ResourceOperationEnum.Update, PermissionLevel.Authenticated);

            // A2AManagementRoutes: EmployeeExposureService holds a change to the owner and admins, and a raise to a person.
            Add("PUT", "/api/v1/employees/{id}/exposure", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/a2a/signing-keys", "A2ASigningKey", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/a2a/signing-keys/rotate", "A2ASigningKey", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);

            // DeskRoutes, ReportRoutes, NotificationEndpointRoutes, DeliveryPreferenceRoutes (AG-5.3, AG-5.4, AG-5.10 to AG-5.12)
            Add("GET", "/api/v1/employees/{id}/desk", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/inbox/enumerate", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/reports/enumerate", "Report", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/reports/{id}", "Report", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            // Insights (AG-9.4): the service holds each caller to its scope.
            Add("GET", "/api/v1/insights/attention", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/insights/organization", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/insights/people", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/insights/feedback", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/insights/escalations", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/insights/guards", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/insights/wakes", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/insights/a2a", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/insights/publishing", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/insights/capacity", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/insights/cost", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/insights/definitions", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/insights/status", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/insights/{view}/export", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/insights/rollup", "Insight", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/insights/time-zone", "Insight", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/employees/{id}/revisions/{number}/effect", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/lineages/{id}/summary", "Lineage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/lineages/{id}/timeline", "Lineage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/lineages/{id}/timeline/enumerate", "Lineage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/notification-endpoints/events", "NotificationEndpoint", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/notification-endpoints", "NotificationEndpoint", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/notification-endpoints/enumerate", "NotificationEndpoint", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/notification-endpoints/{id}", "NotificationEndpoint", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/notification-endpoints/{id}", "NotificationEndpoint", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/notification-endpoints/{id}", "NotificationEndpoint", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/notification-endpoints/{id}/test", "NotificationEndpoint", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/notification-endpoints/{id}/deliveries/enumerate", "NotificationEndpoint", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/inbox/preferences", "DeliveryPreference", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/inbox/preferences", "DeliveryPreference", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/standing-orders", "StandingOrder", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/standing-orders/enumerate", "StandingOrder", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/standing-orders/{id}", "StandingOrder", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/standing-orders/{id}", "StandingOrder", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/standing-orders/{id}/pause", "StandingOrder", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/standing-orders/{id}/resume", "StandingOrder", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/standing-orders/{id}/wake", "StandingOrder", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/standing-orders/{id}/revisions/enumerate", "StandingOrder", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/wakes/enumerate", "Wake", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/wakes/{id}", "Wake", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employees/{id}/next-wake", "Wake", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/wakes", "Wake", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/wakes/{id}/cancel", "Wake", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/lineages/{id}/close", "Lineage", ResourceOperationEnum.Update, PermissionLevel.Authenticated);

            // ExecutiveRoutes: OfficeService holds a caller to the executives they may talk to, and changes of an office to its owner and admins.
            Add("POST", "/api/v1/executives/enumerate", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/executives/templates", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/executives/preview", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/executives", "Employee", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/executives/{id}", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/executives/{id}/readiness", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/executives/{id}", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/executives/{id}", "Employee", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/executives/{id}/members/enumerate", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/executives/{id}/members/{userId}", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/executives/{id}/members/{userId}", "Employee", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);

            // EmployeeRoutes: EmployeeService holds a caller who is no admin to its own employees.
            Add("POST", "/api/v1/employees", "Employee", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/enumerate", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employees/by-name/{name}", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employees/{id}", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/employees/{id}", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/employees/{id}", "Employee", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employees/{id}/duties", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employees/{id}/track-record", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/revisions/enumerate", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employees/{id}/revisions/{number}", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/revisions/{number}/rollback", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/authority/enumerate", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/authority/preview", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/authority", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/employees/{id}/authority/{itemId}", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/standing-approvals/enumerate", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/standing-approvals", "Employee", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/standing-approvals/{id}", "Employee", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/employees/{id}/move/preview", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/move", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/retire/preview", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/retire", "Employee", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/restore", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employees/{id}/envelopes", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/employees/{id}/envelopes", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/plans/fit/preview", "Plan", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/plans/{id}/fit", "Plan", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/plans/{id}/slices/{n}/target", "Plan", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/employees/{id}/retune/preview", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/retune", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employees/{id}/locks", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/employees/{id}/locks", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/employees/{id}/locks", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/trials", "Trial", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/trials/enumerate", "Trial", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/trials/{id}", "Trial", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/trials/{id}/stop", "Trial", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/evaluation-sets", "EvaluationSet", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/evaluation-sets/{packId}", "EvaluationSet", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/evaluation-sets/{packId}", "EvaluationSet", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/organization/tree", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/organization/tree/{id}", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            // OrganizationManifestService and OrganizationAdviceService scope these to what the caller may see and do.
            Add("GET", "/api/v1/organization/manifest", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/organization/manifest/apply/preview", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/organization/manifest/apply", "Employee", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/organization/manifest/applies/enumerate", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/organization/manifest/applies/{id}", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/organization/manifest/applies/{id}/revert", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/organization/company-structure", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/organization/company-structure/adopt", "Employee", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/organization/advice", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/organization/advice/enumerate", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/pipelines/{name}/resolution/preview", "Pipeline", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // RoutingRoutes
            Add("GET", "/api/v1/missions/{id}/assignment", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/pipelines/compose", "Pipeline", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/pipelines/suggest", "Pipeline", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // PipelineRoutes
            Add("GET", "/api/v1/pipelines", "Pipeline", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/pipelines/enumerate", "Pipeline", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/pipelines/{name}", "Pipeline", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/pipelines", "Pipeline", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/pipelines/{name}", "Pipeline", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/pipelines/{name}", "Pipeline", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);

            // PlaybookRoutes
            Add("GET", "/api/v1/playbooks", "Playbook", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/playbooks/enumerate", "Playbook", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/playbooks", "Playbook", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/playbooks/{id}", "Playbook", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/playbooks/{id}", "Playbook", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/playbooks/{id}", "Playbook", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // ProjectProfileRoutes
            Add("GET", "/api/v1/project-profiles", "ProjectProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/project-profiles/enumerate", "ProjectProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/project-profiles/validate", "ProjectProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/project-profiles/resolve/vessels/{vesselId}", "ProjectProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/project-profiles/{id}/employee-preview/{employee}", "ProjectProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/project-profiles", "ProjectProfile", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/project-profiles/{id}", "ProjectProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/project-profiles/{id}", "ProjectProfile", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/project-profiles/{id}", "ProjectProfile", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);

            // PromptTemplateRoutes
            Add("GET", "/api/v1/prompt-templates", "PromptTemplate", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/prompt-templates/enumerate", "PromptTemplate", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/prompt-templates", "PromptTemplate", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/prompt-templates/{name}", "PromptTemplate", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/prompt-templates/{name}", "PromptTemplate", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/prompt-templates/{name}/reset", "PromptTemplate", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);

            // ReleaseRoutes
            Add("GET", "/api/v1/releases", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/releases/enumerate", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/releases", "Release", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/releases/{id}", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/releases/{id}/github/pull-requests/enumerate", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/releases/{id}", "Release", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/releases/{id}/refresh", "Release", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/releases/{id}", "Release", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // RequestHistoryRoutes
            Add("GET", "/api/v1/request-history", "RequestHistory", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/request-history/enumerate", "RequestHistory", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/request-history/summary", "RequestHistory", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/request-history/{id}", "RequestHistory", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/request-history/{id}", "RequestHistory", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/request-history/delete/multiple", "RequestHistory", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/request-history/delete/by-filter", "RequestHistory", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // RunbookRoutes
            Add("GET", "/api/v1/runbooks", "Runbook", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/runbooks/enumerate", "Runbook", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/runbooks/{id}", "Runbook", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/runbooks", "Runbook", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/runbooks/{id}", "Runbook", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/runbooks/{id}", "Runbook", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/runbook-executions", "RunbookExecution", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/runbook-executions/enumerate", "RunbookExecution", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/runbook-executions/{id}", "RunbookExecution", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/runbooks/{id}/executions", "RunbookExecution", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/runbook-executions/{id}", "RunbookExecution", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/runbook-executions/{id}", "RunbookExecution", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // RuntimeRoutes
            Add("GET", "/api/v1/runtimes/installed", "Runtime", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/runtimes/mux/endpoints", "Runtime", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/runtimes/mux/endpoints/enumerate", "Runtime", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/runtimes/mux/endpoints/{name}", "Runtime", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // SignalRoutes

            // SkillRoutes
            Add("GET", "/api/v1/skills", "Skill", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/skills/enumerate", "Skill", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/skills", "Skill", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/skills/{id}", "Skill", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/skills/{id}", "Skill", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/skills/{id}", "Skill", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employees/{id}/skills", "Skill", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/employees/{id}/skills", "Skill", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/directory", "Directory", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employees/{id}/agent-card", "AgentCard", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/employees/{id}/agent-card", "AgentCard", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/employees/{id}/agent-card/lint", "AgentCard", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/team-connections", "TeamConnection", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/team-connections/enumerate", "TeamConnection", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/team-connections/{id}", "TeamConnection", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/team-connections/{id}", "TeamConnection", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);

            // PeerRoutes (AG-4.12 to AG-4.15)
            Add("POST", "/api/v1/a2a/peers", "Peer", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/a2a/peers/enumerate", "Peer", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/a2a/peers/{id}", "Peer", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/a2a/peers/{id}", "Peer", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/a2a/peers/{id}", "Peer", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/remote-employees", "RemoteEmployee", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/remote-employees/{id}", "RemoteEmployee", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/remote-employees/{id}/refresh", "RemoteEmployee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/remote-employees/{id}/accept-card", "RemoteEmployee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/remote-employees/{id}/hire", "RemoteEmployee", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/remote-employees/announcements", "RemoteEmployee", ResourceOperationEnum.Create, PermissionLevel.NoAuthRequired);
            Add("GET", "/api/v1/employees/{id}/mcp-tool", "EmployeeTool", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/employees/{id}/mcp-tool", "EmployeeTool", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/employees/{id}/mcp-tool", "EmployeeTool", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);

            // StatusRoutes
            Add("GET", "/api/v1/status", "Status", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/status/health", "Status", ResourceOperationEnum.Read, PermissionLevel.NoAuthRequired);
            Add("GET", "/api/v1/doctor", "Status", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/server/stop", "Server", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/server/restart", "Server", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/server/rebuild", "Server", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);
            Add("GET", "/api/v1/server/rebuild/status", "Server", ResourceOperationEnum.Read, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/server/rollback", "Server", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);
            Add("GET", "/api/v1/settings", "Settings", ResourceOperationEnum.Read, PermissionLevel.AdminOnly);
            Add("PUT", "/api/v1/settings", "Settings", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/server/reset", "Server", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);

            // TenantRoutes
            Add("GET", "/api/v1/tenants", "Tenant", ResourceOperationEnum.Read, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/tenants/enumerate", "Tenant", ResourceOperationEnum.Read, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/tenants", "Tenant", ResourceOperationEnum.Create, PermissionLevel.AdminOnly);
            Add("GET", "/api/v1/tenants/{id}", "Tenant", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/tenants/{id}", "Tenant", ResourceOperationEnum.Update, PermissionLevel.AdminOnly);
            Add("DELETE", "/api/v1/tenants/{id}", "Tenant", ResourceOperationEnum.Delete, PermissionLevel.AdminOnly);
            Add("PUT", "/api/v1/tenants/{id}/state", "Tenant", ResourceOperationEnum.Update, PermissionLevel.AdminOnly);
            Add("GET", "/api/v1/tenants/{id}/entitlements", "Tenant", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/tenants/{id}/entitlements", "Tenant", ResourceOperationEnum.Update, PermissionLevel.AdminOnly);
            Add("GET", "/api/v1/tenants/{id}/usage", "Tenant", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/tenants/{id}/exports", "Tenant", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/tenants/{id}/exports", "Tenant", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/tenants/{id}/exports/enumerate", "Tenant", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/tenants/{id}/exports/{exportId}", "Tenant", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/tenants/{id}/exports/{exportId}/download", "Tenant", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/users/verify-password", "User", ResourceOperationEnum.Execute, PermissionLevel.AdminOnly);
            Add("GET", "/api/v1/users", "User", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/users/enumerate", "User", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/users", "User", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/users/{id}", "User", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/users/{id}", "User", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/users/{id}", "User", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/credentials", "Credential", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/credentials/enumerate", "Credential", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/credentials", "Credential", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/credentials/{id}", "Credential", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/credentials/{id}", "Credential", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/credentials/{id}", "Credential", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/credentials/{id}/approvals", "Credential", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/credentials/{id}/approvals", "Credential", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/credentials/harbor", "Credential", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/credentials/harness", "Credential", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/credentials/provisioning", "Credential", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/credentials/enrollment-codes", "Credential", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/credentials/enroll", "Credential", ResourceOperationEnum.Create, PermissionLevel.NoAuthRequired);
            Add("POST", "/api/v1/credentials/rotate-issued-before-upgrade", "Credential", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/credentials/{id}/rotate", "Credential", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/credentials/{id}/reveal", "Credential", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/reveals", "Credential", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/reveals/enumerate", "Credential", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/credentials/{id}/reveal-scope", "Credential", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/credentials/{id}/reveal-scope", "Credential", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);

            // SecretRoutes (AG-4.1, AG-4.2)
            Add("GET", "/api/v1/secrets", "Secret", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/secrets/enumerate", "Secret", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/secrets", "Secret", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/secrets/{id}", "Secret", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/secrets/{id}", "Secret", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/secrets/{id}", "Secret", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/secrets/{id}/reveal", "Secret", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/vault/rotate-key", "Secret", ResourceOperationEnum.Update, PermissionLevel.AdminOnly);

            // SecretGrantRoutes (AG-8.4, AG-8.5)
            Add("GET", "/api/v1/secret-grants", "Secret", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/secret-grants/enumerate", "Secret", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/secret-grants", "Secret", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/secret-grants/preview", "Secret", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/secret-grants/{id}", "Secret", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/secret-grants/{id}", "Secret", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/secret-uses", "Secret", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/secret-uses/enumerate", "Secret", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // PublishingRoutes (AG-8.16 to AG-8.21)
            Add("GET", "/api/v1/fleets/{id}/dependencies", "Fleet", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/fleets/{id}/dependencies/enumerate", "Fleet", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/fleets/{id}/dependencies/scan", "Fleet", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/propagations", "Propagation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/propagations/enumerate", "Propagation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/propagations", "Propagation", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/propagations/{id}/settle", "Propagation", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/propagations/{id}", "Propagation", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/toolchains", "Toolchain", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/toolchains/enumerate", "Toolchain", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/toolchains/probe", "Toolchain", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/vessels/{id}/remote-protection", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/outward-posts", "OutwardPost", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/outward-posts/enumerate", "OutwardPost", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/outward-posts", "OutwardPost", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/outward-posts/{id}", "OutwardPost", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/releases/{id}/workflow", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/releases/{id}/workflow", "Release", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/releases/{id}/audit", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // ReleasePipelineRoutes (AG-8.9 to AG-8.15). The services decide who manages a release; approving takes a person.
            Add("GET", "/api/v1/registries", "Registry", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/registries/enumerate", "Registry", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/registries", "Registry", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/registries/{id}", "Registry", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/registries/{id}", "Registry", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/registries/{id}", "Registry", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/registries/{id}/probe", "Registry", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/publish-intents", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/publish-intents/enumerate", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/publish-intents/{id}", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/publish-intents/{id}/abandon", "Release", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/releases/preview", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/releases/start", "Release", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/releases/{id}/run", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/releases/{id}/version", "Release", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/releases/{id}/retry", "Release", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/releases/{id}/cancel", "Release", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/releases/{id}/withdraw", "Release", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/release-approvals", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/release-approvals/enumerate", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/release-approvals/{id}", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/release-approvals/{id}/approve", "Release", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/release-approvals/{id}/deny", "Release", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/vessels/{id}/release-settings", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/vessels/{id}/release-settings", "Vessel", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/objectives/{id}/versions", "Objective", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/objectives/{id}/versions", "Objective", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/objectives/{id}/versions/{version}", "Objective", ResourceOperationEnum.Update, PermissionLevel.Authenticated);

            // ToolServerRoutes (AG-6.10)
            Add("GET", "/api/v1/tool-servers", "ToolServer", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/tool-servers/enumerate", "ToolServer", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/tool-servers", "ToolServer", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/tool-servers/{id}", "ToolServer", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/tool-servers/{id}", "ToolServer", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/tool-servers/{id}", "ToolServer", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/tool-servers/{id}/probe", "ToolServer", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/employees/{id}/tool-grants", "ToolServer", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/employees/{id}/tool-grants", "ToolServer", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/employees/{id}/tool-grants/{serverId}", "ToolServer", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // Slack and Teams (AG-16). The Teams route takes no Armada credential: Microsoft's signed token is the proof.
            Add("POST", "/api/v1/chat/connections/enumerate", "Chat", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/chat/connections", "Chat", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/chat/connections/{id}", "Chat", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/chat/connections/{id}", "Chat", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/chat/connections/{id}", "Chat", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/chat/connections/{id}/check-channel", "Chat", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/chat/manifests/{provider}", "Chat", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/chat/connections/{id}/link-code", "Chat", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/chat/connections/{id}/teams", "Chat", ResourceOperationEnum.Execute, PermissionLevel.NoAuthRequired);
            Add("POST", "/api/v1/chat/links/enumerate", "Chat", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/chat/links", "Chat", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/chat/links/{id}", "Chat", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/chat/links/{id}", "Chat", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/chat/links/{id}", "Chat", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/chat/links/{id}/test", "Chat", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/chat/people/enumerate", "Chat", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/chat/people/{id}", "Chat", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/chat/posts/enumerate", "Chat", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);

            // Triggers (AG-5.7). The webhook takes no credential: its signature is the proof.
            Add("GET", "/api/v1/triggers", "Trigger", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/triggers/enumerate", "Trigger", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/triggers", "Trigger", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/triggers/{id}", "Trigger", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/triggers/{id}", "Trigger", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/triggers/{id}", "Trigger", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/triggers/{id}/test", "Trigger", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/triggers/{id}/fires/enumerate", "Trigger", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/triggers/{id}/fires/{fireId}", "Trigger", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/triggers/{id}/webhook", "Trigger", ResourceOperationEnum.Execute, PermissionLevel.NoAuthRequired);

            // OutboundRoutes (AG-4.3)
            Add("GET", "/api/v1/outbound/allowed-networks", "Outbound", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/outbound/allowed-networks", "Outbound", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/account-notices", "User", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/account-notices/enumerate", "User", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/account-notices/{id}/sent", "User", ResourceOperationEnum.Execute, PermissionLevel.AdminOnly);

            // UpgradeReportRoutes
            Add("GET", "/api/v1/upgrade-report", "Status", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/upgrade-report/seen", "Status", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);

            Add("POST", "/api/v1/activity/synthetic", "TokenUsage", ResourceOperationEnum.Create, PermissionLevel.AdminOnly);

            // TokenUsageRoutes
            Add("POST", "/api/v1/usage/snapshots/enumerate", "Usage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/usage/latest/enumerate", "Usage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/usage/missions/enumerate", "Usage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/usage/snapshots", "Usage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/usage/latest", "Usage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/usage/series", "Usage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/usage/missions", "Usage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/usage/pricing", "Usage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/usage/pricing/refresh", "Usage", ResourceOperationEnum.Update, PermissionLevel.AdminOnly);
            Add("POST", "/api/v1/captains/{id}/usage/capture", "Usage", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/token-usage/summary", "TokenUsage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/token-usage/synthetic", "TokenUsage", ResourceOperationEnum.Create, PermissionLevel.AdminOnly);
            Add("GET", "/api/v1/token-usage", "TokenUsage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/token-usage/enumerate", "TokenUsage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/token-usage/delete/by-filter", "TokenUsage", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);

            // BlackBoxInsightRoutes (read-only; BlackBoxInsightService scopes to the caller)
            Add("POST", "/api/v1/vessels/{id}/overlap-preview", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/vessels/{id}/reservations", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/vessels/{id}/reservations/enumerate", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/missions/lint-brief", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/vessels/{id}/blackbox-doctor", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/vessels/{id}/blackbox-doctor/enumerate", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/blackbox/recovery-stats", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/recovery-stats/enumerate", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/blackbox/{id}/diff/{otherId}", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/blackbox/{id}/nearby-successes", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/{id}/nearby-successes/enumerate", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/blackbox/{id}/timeline", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/blackbox/{id}/timeline/enumerate", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/voyages/{id}/blackbox/cascade", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated);

            // VesselHealthRoutes
            Add("POST", "/api/v1/vessel-health/enumerate", "VesselHealth", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/vessel-health/summary", "VesselHealth", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/vessel-health/evaluate", "VesselHealth", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/vessels/{id}/health", "VesselHealth", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/vessels/{id}/health/dependencies", "VesselHealth", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/vessels/{id}/health/dependencies/enumerate", "VesselHealth", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/vessels/{id}/health/overrides/{criterion}", "VesselHealth", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/vessels/{id}/health/overrides/{criterion}", "VesselHealth", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // VesselImportRoutes
            Add("GET", "/api/v1/vessels/import/browse", "VesselImport", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/vessels/import/discover", "VesselImport", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/vessels/import", "VesselImport", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/vessels/import/batches/enumerate", "VesselImport", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/vessels/import/batches/{id}", "VesselImport", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/vessels/import/categorization/default-prompt", "VesselImport", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/vessels/import/batches/{id}/categorize", "VesselImport", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/vessels/import/batches/{id}/fleet-recommendations/apply", "VesselImport", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);

            // VesselRoutes
            Add("GET", "/api/v1/vessels", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/vessels/enumerate", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/vessels", "Vessel", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/vessels/scaffold", "VesselScaffold", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/vessels/scaffold/preview", "VesselScaffold", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/vessels/{id}/landing-mode", "Vessel", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/vessels/{id}", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/vessels/{id}", "Vessel", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("PATCH", "/api/v1/vessels/{id}/context", "Vessel", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/vessels/{id}/git-status", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/vessels/{id}/branches/enumerate", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/vessels/{id}/history/activity", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/vessels/{id}/history/commits", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/vessels/{id}/branches/push", "Vessel", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/vessels/{id}/branches/merge", "Vessel", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/vessels/{id}/readiness", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/vessels/{id}/landing-preview", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/vessels/{id}/cleanup", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/vessels/{id}/cleanup/resources", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/vessels/{id}/cleanup/resources/enumerate", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/vessels/{id}/cleanup", "Vessel", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/vessels/{id}/build-context", "Vessel", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/vessels/{id}", "Vessel", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/vessels/delete/multiple", "Vessel", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // VoyageRoutes
            Add("GET", "/api/v1/voyages", "Voyage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/voyages/enumerate", "Voyage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/voyages/progress/enumerate", "Voyage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/voyages", "Voyage", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("PUT", "/api/v1/voyages/{id}/landing-mode", "Voyage", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/voyages/{id}", "Voyage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/voyages/{id}/blockers", "Voyage", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/voyages/{id}", "Voyage", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/voyages/{id}/purge", "Voyage", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/voyages/delete/multiple", "Voyage", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // WorkflowProfileRoutes
            Add("GET", "/api/v1/workflow-profiles", "WorkflowProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/workflow-profiles/enumerate", "WorkflowProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/workflow-profiles/validate", "WorkflowProfile", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/workflow-profiles/preview/vessels/{vesselId}", "WorkflowProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/workflow-profiles/resolve/vessels/{vesselId}", "WorkflowProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/workflow-profiles", "WorkflowProfile", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin);
            Add("GET", "/api/v1/workflow-profiles/{id}", "WorkflowProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/workflow-profiles/{id}", "WorkflowProfile", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin);
            Add("DELETE", "/api/v1/workflow-profiles/{id}", "WorkflowProfile", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/workflow-profiles/delete/multiple", "WorkflowProfile", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin);

            // WorkspaceRoutes
            // ScratchWorkspaceRoutes and ArtifactRoutes (AG-6.8, AG-6.9). The owner rule of cleaning, saving and deleting is in the service.
            Add("GET", "/api/v1/scratch-workspaces", "ScratchWorkspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/scratch-workspaces/enumerate", "ScratchWorkspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/scratch-workspaces/{id}", "ScratchWorkspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/scratch-workspaces/{id}/clean", "ScratchWorkspace", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/workspace/scratch/{id}/tree", "Workspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/workspace/scratch/{id}/file", "Workspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/workspace/scratch/{id}/file", "Workspace", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/workspace/scratch/{id}/search", "Workspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/artifacts", "Artifact", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/artifacts/enumerate", "Artifact", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/artifacts", "Artifact", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/artifacts/{id}", "Artifact", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/artifacts/{id}/content", "Artifact", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/artifacts/{id}/attachments", "Artifact", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/artifacts/{id}", "Artifact", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);

            Add("GET", "/api/v1/workspace/vessels/{vesselId}/tree", "Workspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/workspace/vessels/{vesselId}/diff", "Workspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/workspace/vessels/{vesselId}/file", "Workspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("PUT", "/api/v1/workspace/vessels/{vesselId}/file", "Workspace", ResourceOperationEnum.Update, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/workspace/vessels/{vesselId}/exec", "Workspace", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin);
            Add("POST", "/api/v1/workspace/vessels/{vesselId}/open-terminal", "Workspace", ResourceOperationEnum.Execute, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/workspace/vessels/{vesselId}/directory", "Workspace", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/workspace/vessels/{vesselId}/rename", "Workspace", ResourceOperationEnum.Create, PermissionLevel.Authenticated);
            Add("DELETE", "/api/v1/workspace/vessels/{vesselId}/entry", "Workspace", ResourceOperationEnum.Delete, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/workspace/vessels/{vesselId}/search", "Workspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/workspace/vessels/{vesselId}/changes", "Workspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/workspace/vessels/{vesselId}/status", "Workspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("GET", "/api/v1/workspace/vessels/{vesselId}/active-missions", "Workspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
            Add("POST", "/api/v1/workspace/vessels/{vesselId}/active-missions/enumerate", "Workspace", ResourceOperationEnum.Read, PermissionLevel.Authenticated);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Every declared route as "METHOD template" keys, in declaration order.
        /// </summary>
        /// <returns>Declared route keys.</returns>
        public static List<string> GetDeclaredRoutes()
        {
            List<string> keys = new List<string>();
            foreach (RouteAuthorizationEntry template in _Templates) keys.Add(template.Method + " " + template.Template);
            return keys;
        }

        /// <summary>
        /// Look up the requirement declared for an exact method and route template (as registered with Watson).
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="template">Route template, for example /api/v1/fleets/{id}.</param>
        /// <param name="requirement">The declared requirement, or null.</param>
        /// <returns>True when a requirement is declared.</returns>
        public static bool TryGetByTemplate(string method, string template, out AuthorizationRequirement? requirement)
        {
            requirement = null;
            if (String.IsNullOrEmpty(method) || String.IsNullOrEmpty(template)) return false;
            return _Requirements.TryGetValue(Key(method, template), out requirement);
        }

        /// <summary>
        /// Resolve a concrete request path (no query string) to the requirement of the declared template it matches.
        /// Literal segments win over parameters, so /api/v1/missions/history resolves to its own declaration rather
        /// than /api/v1/missions/{id}.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="path">Request path.</param>
        /// <param name="requirement">The matched requirement, or null.</param>
        /// <param name="template">The matched template, or null.</param>
        /// <returns>True when a declared template matches.</returns>
        public static bool TryResolvePath(string method, string path, out AuthorizationRequirement? requirement, out string? template)
        {
            requirement = null;
            template = null;
            if (String.IsNullOrEmpty(method) || String.IsNullOrEmpty(path)) return false;

            string[] segments = SplitPath(path);
            RouteAuthorizationEntry? best = null;
            int bestLiterals = -1;
            foreach (RouteAuthorizationEntry candidate in _Templates)
            {
                if (!String.Equals(candidate.Method, method, StringComparison.OrdinalIgnoreCase)) continue;
                if (candidate.Segments.Length != segments.Length) continue;

                bool matched = true;
                int literals = 0;
                for (int i = 0; i < segments.Length; i++)
                {
                    string expected = candidate.Segments[i];
                    if (expected.StartsWith("{", StringComparison.Ordinal) && expected.EndsWith("}", StringComparison.Ordinal))
                    {
                        if (segments[i].Length == 0) { matched = false; break; }
                        continue;
                    }

                    if (!String.Equals(expected, segments[i], StringComparison.OrdinalIgnoreCase)) { matched = false; break; }
                    literals++;
                }

                if (matched && literals > bestLiterals)
                {
                    best = candidate;
                    bestLiterals = literals;
                }
            }

            if (best == null) return false;
            template = best.Template;
            requirement = best.Requirement;
            return true;
        }

        #endregion

        #region Private-Methods

        private static void Add(string method, string template, string resourceType, ResourceOperationEnum operation, PermissionLevel level)
        {
            AuthorizationRequirement requirement = new AuthorizationRequirement(resourceType, operation, level, PersonOnlyActs.ForRoute(method, template));
            string key = Key(method, template);
            if (_Requirements.ContainsKey(key)) throw new InvalidOperationException("Duplicate route authorization declaration: " + key);
            _Requirements[key] = requirement;
            _Templates.Add(new RouteAuthorizationEntry(method.ToUpperInvariant(), template, SplitPath(template), requirement));
        }

        private static string Key(string method, string template)
        {
            return method.ToUpperInvariant() + " " + NormalizePath(template);
        }

        private static string NormalizePath(string path)
        {
            if (path.Length > 1 && path.EndsWith("/", StringComparison.Ordinal)) return path.TrimEnd('/');
            return path;
        }

        private static string[] SplitPath(string path)
        {
            string normalized = NormalizePath(path).Trim('/');
            if (normalized.Length == 0) return new string[0];
            return normalized.Split('/');
        }

        #endregion
    }
}
