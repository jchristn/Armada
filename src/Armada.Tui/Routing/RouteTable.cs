namespace Armada.Tui.Routing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// Every route of the web dashboard (<c>src/Armada.Dashboard/src/App.tsx</c>), including its redirects, plus the
    /// TUI-only extensions. Screens not built yet render a placeholder naming the route and the workstream that builds
    /// it. Thread-safe (immutable after construction).
    /// </summary>
    public static class RouteTable
    {
        #region Public-Members

        /// <summary>
        /// The route shown for paths that match nothing.
        /// </summary>
        public static RouteDefinition NotFound { get; } = new RouteDefinition("/__not-found", "Not Found", "NotFoundScreen", "W1.12", null, null, true);

        /// <summary>
        /// All routes. Never null.
        /// </summary>
        public static IReadOnlyList<RouteDefinition> All { get; } = Build();

        /// <summary>
        /// The sections of Settings, CLI Tool Permissions (query parameter <c>section</c>): pending and past Requests,
        /// and allow and deny Rules. Mirrors the dashboard's CLI permissions sub-sections.
        /// </summary>
        public static HubDefinition CliPermissionSections { get; } = new HubDefinition(TabLinks.SectionParam,
            new HubTab("requests", "Requests", "CliPermissionRequestsScreen", "W3.3"),
            new HubTab("rules", "Rules", "CliPermissionRulesScreen", "W3.3"));

        /// <summary>
        /// Sections of Vessels, Workspace: the working directories of vessels, and the scratch workspaces beside them.
        /// </summary>
        public static HubDefinition WorkspaceSections { get; } = new HubDefinition(TabLinks.SectionParam,
            new HubTab("vessels", "Vessels", "WorkspacePickerScreen", "W4.6"),
            new HubTab("scratch", "Scratch Workspaces", "ScratchWorkspacesScreen", "AG-6.24"));

        /// <summary>
        /// Sections of Settings, Notifications: what reaches the person, the addresses Armada posts to, and what it posted.
        /// </summary>
        public static HubDefinition NotificationSections { get; } = new HubDefinition(TabLinks.SectionParam,
            new HubTab("mine", "What reaches you", "DeliveryPreferencesScreen", "AG-5.23"),
            new HubTab("endpoints", "Webhooks", "NotificationEndpointsScreen", "AG-5.23", false, true),
            new HubTab("deliveries", "Deliveries", "NotificationDeliveriesScreen", "AG-5.23", false, true));

        /// <summary>
        /// Sections of Organization, Standing Orders: the orders, the times employees woke, and what starts work from outside. The
        /// parameter and the key of the triggers are those of the dashboard.
        /// </summary>
        public static HubDefinition OrderSections { get; } = new HubDefinition("view",
            new HubTab("orders", "Standing Orders", "StandingOrdersScreen", "AG-5.23"),
            new HubTab("wakes", "Wakes", "WakesScreen", "AG-5.23"),
            new HubTab("triggers", "Triggers", "TriggersScreen", "AG-5.23"));

        /// <summary>
        /// The sections of Missions, Feedback (query parameter <c>view</c>): what reviewers found, what is argued over, what
        /// was asked of a manager or a person, and what employees asked and told each other.
        /// </summary>
        public static HubDefinition FeedbackSections { get; } = new HubDefinition(FeedbackLinks.ViewParam,
            new HubTab("findings", "Findings", "FindingsScreen", "AG-7.24"),
            new HubTab("disputes", "Disputes", "DisputesScreen", "AG-7.24"),
            new HubTab("escalations", "Escalations", "EscalationsScreen", "AG-7.24"),
            new HubTab("consults", "Consults", "ConsultsScreen", "AG-7.24"),
            new HubTab("messages", "Messages", "MessageThreadsScreen", "AG-7.24"));

        /// <summary>
        /// The sections of Settings, Guards (query parameter <c>view</c>): the limits in force, what they stopped, what is
        /// frozen, and the budgets people set.
        /// </summary>
        public static HubDefinition GuardSections { get; } = new HubDefinition(FeedbackLinks.ViewParam,
            new HubTab("freezes", "Freezes", "FreezesScreen", "AG-2.38"),
            new HubTab("limits", "Limits", "GuardsScreen", "AG-7.24"),
            new HubTab("trips", "Limits reached", "GuardTripsScreen", "AG-7.24"),
            new HubTab("budgets", "Budgets", "BudgetsScreen", "AG-7.24"));

        /// <summary>
        /// Sections of Settings, Access (query parameter <c>part</c>, as in the dashboard): sign-ins and tokens, the people who
        /// can sign in, and the tenants.
        /// </summary>
        public static HubDefinition AccessSections { get; } = new HubDefinition(TabLinks.PartParam,
            new HubTab("access", "Access", "AccessScreen", "AG-2.38"),
            new HubTab("users", "Users", "UsersScreen", "W7.9", false, true),
            new HubTab("tenants", "Tenants", "TenantsScreen", "W7.9", true, false));

        /// <summary>
        /// Sections of Settings, Security (query parameter <c>part</c>): the vault, CLI Tool Permissions, auto-approve and
        /// the guards.
        /// </summary>
        public static HubDefinition SecuritySections { get; } = new HubDefinition(TabLinks.PartParam,
            new HubTab("vault", "Vault", "VaultSectionsScreen", "AG-8.29"),
            new HubTab("cli-permissions", "CLI Tool Permissions", "CliPermissionsScreen", "W3.3"),
            new HubTab("auto-approve", "Auto-approve", "StandingApprovalsScreen", "AG-11.1", false, true),
            new HubTab("guards", "Guards", "GuardSectionsScreen", "AG-7.24"));

        /// <summary>
        /// Sections of Settings, Integrations (query parameter <c>part</c>): Slack and Microsoft Teams, notifications, and
        /// agents outside Armada.
        /// </summary>
        public static HubDefinition IntegrationSections { get; } = new HubDefinition(TabLinks.PartParam,
            new HubTab("chat", "Chat", "ChatConnectionsScreen", "AG-16.17"),
            new HubTab("notifications", "Notifications", "NotificationsScreen", "AG-5.23"),
            new HubTab("a2a", "Outside Agents", "A2AScreen", "AG-4.27", false, true));

        /// <summary>
        /// Sections of Settings, Diagnostics (query parameter <c>part</c>): the checks, and the storage the server uses.
        /// </summary>
        public static HubDefinition DiagnosticsSections { get; } = new HubDefinition(TabLinks.PartParam,
            new HubTab("diagnostics", "Diagnostics", "DiagnosticsScreen", "W7.8"),
            new HubTab("storage", "Storage", "StorageScreen", "Storage", true, false));

        /// <summary>
        /// Sections of Settings, Vault: the secrets, who may use them, and which run received one.
        /// </summary>
        public static HubDefinition VaultSections { get; } = new HubDefinition(TabLinks.SectionParam,
            new HubTab("secrets", "Secrets", "VaultScreen", "AG-8.29"),
            new HubTab("grants", "Who uses them", "SecretGrantsScreen", "AG-8.29"),
            new HubTab("uses", "Uses", "SecretUsesScreen", "AG-8.29"));

        #endregion

        #region Public-Methods

        /// <summary>
        /// Find a route by its exact pattern.
        /// </summary>
        /// <param name="pattern">Pattern, for example <c>/missions/:id</c>.</param>
        /// <returns>The route, or null.</returns>
        public static RouteDefinition? Find(string pattern)
        {
            return All.FirstOrDefault(r => String.Equals(r.Pattern, pattern, StringComparison.Ordinal));
        }

        #endregion

        #region Private-Methods

        private static IReadOnlyList<RouteDefinition> Build()
        {
            List<RouteDefinition> r = new List<RouteDefinition>();

            HubDefinition dispatch = new HubDefinition("tab",
                new HubTab("dispatch", "Dispatch", "DispatchScreen", "W3.5"),
                new HubTab("backlog", "Backlog", "BacklogScreen", "W3.6"));
            HubDefinition vessels = new HubDefinition("tab",
                new HubTab("vessels", "Vessels", "VesselsScreen", "W4.1"),
                new HubTab("health", "Health", "VesselHealthScreen", "W4.3"),
                new HubTab("fleets", "Fleets", "FleetsScreen", "W4.5"),
                new HubTab("workspace", "Workspace", "WorkspaceScreen", "W4.6"));
            HubDefinition captains = new HubDefinition("tab",
                new HubTab("captains", "Captains", "CaptainsScreen", "W4.7"),
                new HubTab("logins", "Logins", "RuntimeLoginsScreen", "ML-8.4"),
                new HubTab("profiles", "Model Profiles", "ModelProfilesScreen", "RS-12.9"),
                new HubTab("reliability", "Reliability", "ReliabilityScreen", "RS-12.9"),
                new HubTab("docks", "Docks", "DocksScreen", "W4.8"),
                new HubTab("battery-runs", "Battery Runs", "BatteryRunsScreen", "RS-12.9"));
            HubDefinition missions = new HubDefinition("tab",
                new HubTab("missions", "Missions", "MissionsScreen", "W3.8"),
                new HubTab("voyages", "Voyages", "VoyagesScreen", "W3.9"),
                new HubTab("merge-queue", "Merge Queue", "MergeQueueScreen", "W3.10"),
                new HubTab("feedback", "Feedback", "FeedbackScreen", "AG-7.24"),
                new HubTab("blackbox", "Black Box", "BlackBoxScreen", "BB"));
            HubDefinition activity = new HubDefinition("source",
                new HubTab("history", "All Activity", "ActivityScreen", "W7.1"),
                new HubTab("requests", "API Requests", "RequestHistoryScreen", "W7.2"),
                new HubTab("events", "Events", "EventsScreen", "W7.3"),
                new HubTab("tokens", "Token Usage", "TokenUsageScreen", "W7.5"),
                new HubTab("usage-limits", "Account Limits", "UsageLimitsScreen", "AC6"),
                new HubTab("concurrency", "Concurrency", "ConcurrencyScreen", "AG-9.15"),
                new HubTab("agent-acts", "Agent Acts", "AgentActsScreen", "AG-2.38"),
                new HubTab("tasks", "Tasks", "AgentTasksScreen", "AG-4.27"),
                new HubTab("lineages", "Lineages", "LineagesScreen", "AG-2.38"),
                new HubTab("jobs", "Jobs", "JobsScreen", "W3.11"));
            HubDefinition insights = new HubDefinition("tab",
                new HubTab("overview", "Overview", "InsightsOverviewScreen", "AG-9.15"),
                new HubTab("attention", "Attention", "InsightsAttentionScreen", "AG-9.15"),
                new HubTab("organization", "Organization", "InsightsOrganizationScreen", "AG-9.15"),
                new HubTab("people", "People", "InsightsPeopleScreen", "AG-9.15"),
                new HubTab("feedback", "Feedback", "InsightsFeedbackScreen", "AG-9.15") { HiddenWithout = InsightViewEnum.Feedback },
                new HubTab("guards", "Guards", "InsightsGuardsScreen", "AG-9.15") { HiddenWithout = InsightViewEnum.Guards },
                new HubTab("wakes", "Wakes", "InsightsWakesScreen", "AG-9.15") { HiddenWithout = InsightViewEnum.Wakes },
                new HubTab("a2a", "A2A", "InsightsA2aScreen", "AG-9.15") { HiddenWithout = InsightViewEnum.A2a },
                new HubTab("publishing", "Publishing", "InsightsPublishingScreen", "AG-9.15") { HiddenWithout = InsightViewEnum.Publishing },
                new HubTab("capacity", "Capacity", "InsightsCapacityScreen", "AG-9.15"));
            HubDefinition configuration = new HubDefinition("tab",
                new HubTab("workflow-profiles", "Workflow Profiles", "WorkflowProfilesScreen", "W6.1"),
                new HubTab("project-profiles", "Project Profiles", "ProjectProfilesScreen", "W6.2"),
                new HubTab("skills", "Skills", "SkillsScreen", "W6.3"),
                new HubTab("pipelines", "Pipelines", "PipelinesScreen", "W6.5"),
                new HubTab("prompts", "Prompts", "PromptTemplatesScreen", "W6.6"),
                new HubTab("playbooks", "Playbooks", "PlaybooksScreen", "W6.7"),
                new HubTab("endpoints", "Endpoints", "EndpointsScreen", "W6.8"),
                new HubTab("harbors", "Harbors", "HarborsScreen", "W6.9"),
                new HubTab("memory", "Memory", "MemoryScreen", "W6.10"),
                new HubTab("tool-servers", "Tool Servers", "ToolServersScreen", "AG-6.24"));
            HubDefinition organization = new HubDefinition("tab",
                new HubTab("chart", "Org Chart", "OrgTreeScreen", "AG-1.28"),
                new HubTab("employees", "Employees", "EmployeesScreen", "W6.4"),
                new HubTab("directory", "Directory", "DirectoryScreen", "AG-3.23"),
                new HubTab("orders", "Standing Orders", "OrderSectionsScreen", "AG-5.23"),
                new HubTab("reports", "Reports", "ReportsScreen", "AG-5.23"),
                new HubTab("peers", "Peers", "PeersScreen", "AG-4.27"));
            HubDefinition delivery = new HubDefinition("tab",
                new HubTab("deployments", "Deployments", "DeploymentsScreen", "W5.1"),
                new HubTab("environments", "Environments", "EnvironmentsScreen", "W5.2"),
                new HubTab("releases", "Releases", "ReleasesScreen", "W5.3"),
                new HubTab("registries", "Registries", "RegistriesScreen", "AG-8.29"),
                new HubTab("incidents", "Incidents", "IncidentsScreen", "W5.4"),
                new HubTab("checks", "Checks", "ChecksScreen", "W5.5"),
                new HubTab("runbooks", "Runbooks", "RunbooksScreen", "W5.6"));
            HubDefinition fleetActions = new HubDefinition("tab",
                new HubTab("actions", "Actions", "FleetActionsScreen", "W3.7"),
                new HubTab("runs", "Runs", "FleetActionRunsScreen", "W3.7"));
            HubDefinition server = new HubDefinition("tab",
                new HubTab("server", "Server", "ServerSettingsScreen", "W7.7"),
                new HubTab("access", "Access", "SettingsAccessScreen", "AG-2.38"),
                new HubTab("security", "Security", "SettingsSecurityScreen", "AG-8.29"),
                new HubTab("integrations", "Integrations", "SettingsIntegrationsScreen", "AG-16.17"),
                new HubTab("diagnostics", "Diagnostics", "SettingsDiagnosticsScreen", "W7.8"),
                new HubTab("what-changed", "What Changed", "WhatChangedScreen", "AG-2.31") { UpgradedOnly = true });

            r.Add(Screen("/", "Dashboard", "HomeScreen", "W3.1"));
            r.Add(Redirect("/dashboard", "/"));
            r.Add(Hub("/dispatch", "Dispatch", dispatch));
            r.Add(Redirect("/backlog", "/dispatch?tab=backlog"));
            r.Add(Screen("/backlog/:id", "Backlog Item", "BacklogItemScreen", "W3.6"));
            r.Add(Screen("/objectives", "Backlog", "BacklogScreen", "W3.6"));
            r.Add(Screen("/objectives/:id", "Backlog Item", "BacklogItemScreen", "W3.6"));
            r.Add(Redirect("/fleets", "/vessels?tab=fleets"));
            r.Add(Screen("/fleets/:id", "Fleet", "FleetScreen", "W4.5"));
            r.Add(Hub("/vessels", "Vessels", vessels));
            r.Add(Screen("/vessels/import", "Import Repositories", "ImportWizard", "W4.2"));
            r.Add(Hub("/vessels/health", "Vessel Health", vessels, "health"));
            r.Add(Screen("/vessels/:id", "Vessel", "VesselScreen", "W4.4"));
            r.Add(Screen("/vessels/:id/onboarding", "Vessel Onboarding", "VesselOnboardingScreen", "W4.4"));
            r.Add(Screen("/vessels/:id/history", "Vessel History", "VesselHistoryScreen", "W4.4"));
            r.Add(Redirect("/workspace", "/vessels?tab=workspace"));
            r.Add(Screen("/workspace/scratch/:id", "Scratch Workspace", "ScratchWorkspaceScreen", "AG-6.24"));
            r.Add(Screen("/workspace/:vesselId", "Workspace", "WorkspaceScreen", "W4.6"));
            r.Add(Screen("/workspace/:vesselId/:panel", "Workspace", "WorkspaceScreen", "W4.6"));
            r.Add(Hub("/captains", "Captains", captains));
            r.Add(Redirect("/captains/logins", "/captains?tab=logins"));
            r.Add(Screen("/captains/logins/:id", "Login", "RuntimeLoginScreen", "ML-8.4"));
            r.Add(Screen("/captains/:id", "Captain", "CaptainScreen", "W4.7"));
            r.Add(Redirect("/model-profiles", "/captains?tab=profiles"));
            r.Add(Screen("/model-profiles/:id", "Model Profile", "ModelProfileScreen", "RS-12.9"));
            // The dashboard Evaluations list and run page; the TUI shows evaluation runs per captain in the Evaluate view.
            r.Add(Redirect("/evaluations", "/captains"));
            r.Add(Redirect("/evaluations/:id", "/captains"));
            r.Add(Hub("/missions", "Missions", missions));
            r.Add(Screen("/missions/:id", "Mission", "MissionScreen", "W3.8"));
            r.Add(Screen("/plans/:id", "Plan Review", "PlanReviewScreen", "AG-6.24"));
            r.Add(Screen("/artifacts", "Artifacts", "ArtifactsScreen", "AG-6.24"));
            r.Add(Screen("/artifacts/:id", "Artifact", "ArtifactScreen", "AG-6.24"));
            r.Add(Redirect("/voyages", "/missions?tab=voyages"));
            r.Add(Screen("/voyages/create", "Create Voyage", "VoyageCreateScreen", "W3.9"));
            r.Add(Screen("/voyages/:id", "Voyage", "VoyageScreen", "W3.9"));
            r.Add(Redirect("/findings", FeedbackLinks.FeedbackPath));
            r.Add(Screen("/findings/:id", "Finding", "FindingScreen", "AG-7.24"));
            r.Add(Redirect("/disputes", FeedbackLinks.FeedbackPath + "&view=disputes"));
            r.Add(Redirect("/disputes/:id", "/findings/:id"));
            r.Add(Redirect("/escalations", FeedbackLinks.FeedbackPath + "&view=escalations"));
            r.Add(Screen("/escalations/:id", "Escalation", "EscalationScreen", "AG-7.24"));
            r.Add(Redirect("/consults", FeedbackLinks.FeedbackPath + "&view=consults"));
            r.Add(Screen("/consults/:id", "Consult", "ConsultScreen", "AG-7.24"));
            r.Add(Redirect("/message-threads", FeedbackLinks.FeedbackPath + "&view=messages"));
            r.Add(Screen("/message-threads/:id", "Message thread", "MessageThreadScreen", "AG-7.24"));
            r.Add(Hub("/activity", "Activity", activity));
            r.Add(Hub("/insights", "Insights", insights));
            r.Add(Redirect("/history", "/activity?source=history"));
            r.Add(Redirect("/events", "/activity?source=events"));
            r.Add(Redirect("/lineages", TabLinks.LineagesPath));
            r.Add(Screen("/lineages/:id", "Lineage", "LineageScreen", "AG-2.38"));
            r.Add(Redirect("/agent-tasks", TabLinks.AgentTasksPath));
            r.Add(Screen("/agent-tasks/:id", "Task", "AgentTaskScreen", "AG-4.27"));
            r.Add(Screen("/events/:id", "Event", "EventScreen", "W7.3"));
            r.Add(Redirect("/docks", "/captains?tab=docks"));
            r.Add(Screen("/docks/:id", "Dock", "DockScreen", "W4.8"));
            r.Add(Redirect("/merge-queue", "/missions?tab=merge-queue"));
            r.Add(Screen("/merge-queue/:id", "Merge Entry", "MergeEntryScreen", "W3.10"));
            r.Add(Redirect("/jobs", TabLinks.JobsPath));
            r.Add(Hub("/configuration", "Configuration", configuration));
            r.Add(Hub("/organization", "Organization", organization));
            r.Add(Redirect("/employees", TabLinks.EmployeesPath));
            r.Add(Screen("/employees/:id", "Employee", "EmployeeScreen", "W6.4"));
            r.Add(Redirect("/peers", TabLinks.PeersPath));
            r.Add(Screen("/peers/:id", "Peer", "PeerScreen", "AG-4.27"));
            r.Add(Redirect("/standing-orders", TabLinks.StandingOrdersPath));
            r.Add(Screen("/standing-orders/:id", "Standing order", "StandingOrderScreen", "AG-5.23"));
            r.Add(Redirect("/wakes", TabLinks.WakesPath));
            r.Add(Screen("/wakes/:id", "Wake", "WakeScreen", "AG-5.23"));
            r.Add(Redirect("/triggers", TabLinks.TriggersPath));
            r.Add(Screen("/triggers/:id", "Trigger", "TriggerScreen", "AG-5.23"));
            r.Add(Redirect("/reports", TabLinks.ReportsPath));
            r.Add(Screen("/reports/:id", "Report", "ReportScreen", "AG-5.23"));
            foreach (KeyValuePair<string, string> retired in RetiredAddresses.Paths) r.Add(Redirect(retired.Key, retired.Value));
            r.Add(Redirect("/pipelines", "/configuration?tab=pipelines"));
            r.Add(Screen("/pipelines/compose", "Put a pipeline together", "PipelineComposeScreen", "AG-6.24"));
            r.Add(Screen("/pipelines/:name", "Pipeline", "PipelineScreen", "W6.5"));
            r.Add(Redirect("/prompt-templates", "/configuration?tab=prompts"));
            r.Add(Screen("/prompt-templates/create", "Create Prompt Template", "PromptTemplateScreen", "W6.6"));
            r.Add(Screen("/prompt-templates/:name", "Prompt Template", "PromptTemplateScreen", "W6.6"));
            r.Add(Redirect("/playbooks", "/configuration?tab=playbooks"));
            r.Add(Screen("/playbooks/:id", "Playbook", "PlaybookScreen", "W6.7"));
            r.Add(Redirect("/workflow-profiles", "/configuration?tab=workflow-profiles"));
            r.Add(Screen("/workflow-profiles/:id", "Workflow Profile", "WorkflowProfileScreen", "W6.1"));
            r.Add(Redirect("/project-profiles", "/configuration?tab=project-profiles"));
            r.Add(Screen("/project-profiles/:id", "Project Profile", "ProjectProfileScreen", "W6.2"));
            r.Add(Redirect("/tool-servers", TabLinks.ToolServersPath));
            r.Add(Screen("/tool-servers/:id", "Tool Server", "ToolServerScreen", "AG-6.24"));
            r.Add(Redirect("/skills", "/configuration?tab=skills"));
            r.Add(Screen("/skills/:id", "Skill", "SkillScreen", "W6.3"));
            r.Add(Screen("/executives", "Executives", "AskScreen", "AG-2.38"));
            r.Add(Screen("/executives/new", "New executive", "ExecutiveCreateScreen", "AG-2.38"));
            r.Add(Screen("/executives/:executiveId", "Executive", "AskScreen", "AG-2.38"));
            r.Add(Screen("/conversations/:conversationId", "Conversation", "AskScreen", "AG-2.38"));
            r.Add(Screen("/inbox", "Needs You", "InboxScreen", "W3.2"));
            r.Add(new RouteDefinition("/blackbox", "", "", "", TabLinks.BlackBoxPath, null, false, null,
                new Dictionary<string, string>(StringComparer.Ordinal) { ["tab"] = TabLinks.BlackBoxSectionParam }));
            r.Add(Screen("/blackbox/gaps", "Armada Resilience Gaps", "BlackBoxGapsScreen", "BB"));
            r.Add(Screen("/blackbox/:id", "Black Box Entry", "BlackBoxEntryScreen", "BB"));
            r.Add(Hub("/delivery", "Delivery", delivery));
            r.Add(Hub("/fleet-actions", "Fleet Actions", fleetActions));
            r.Add(Screen("/fleet-actions/runs/:id", "Fleet Action Run", "FleetActionRunScreen", "W3.7"));
            r.Add(Redirect("/checks", "/delivery?tab=checks"));
            r.Add(Screen("/checks/:id", "Check Run", "CheckRunScreen", "W5.5"));
            r.Add(Redirect("/environments", "/delivery?tab=environments"));
            r.Add(Screen("/environments/:id", "Environment", "EnvironmentScreen", "W5.2"));
            r.Add(Redirect("/deployments", "/delivery?tab=deployments"));
            r.Add(Screen("/deployments/:id", "Deployment", "DeploymentScreen", "W5.1"));
            r.Add(Redirect("/releases", "/delivery?tab=releases"));
            r.Add(Screen("/releases/new", "New Release", "ReleaseScreen", "W5.3"));
            r.Add(Screen("/releases/:id", "Release", "ReleaseScreen", "W5.3"));
            r.Add(Redirect("/registries", TabLinks.RegistriesPath));
            r.Add(Screen("/registries/:id", "Registry", "RegistryScreen", "AG-8.29"));
            r.Add(Redirect("/vault", TabLinks.VaultPath));
            r.Add(Redirect("/chat", TabLinks.ChatPath));
            r.Add(Redirect("/chat/connections/new", TabLinks.ChatPath));
            r.Add(Screen("/chat/connections/:id", "Chat connection", "ChatConnectionScreen", "AG-16.17"));
            r.Add(Redirect("/incidents", "/delivery?tab=incidents"));
            r.Add(Screen("/incidents/:id", "Incident", "IncidentScreen", "W5.4"));
            r.Add(Redirect("/runbooks", "/delivery?tab=runbooks"));
            r.Add(Screen("/runbooks/:id", "Runbook", "RunbookScreen", "W5.6"));
            r.Add(Redirect("/requests", "/activity?source=requests"));
            r.Add(Screen("/requests/:id", "API Request", "RequestHistoryScreen", "W7.2"));
            r.Add(Screen("/api-explorer", "API Explorer", "ApiExplorerScreen", "W7.6"));
            r.Add(Screen("/api-explorer/:operationId", "API Explorer", "ApiExplorerScreen", "W7.6"));
            r.Add(Redirect("/notifications", "/inbox"));
            r.Add(new RouteDefinition("/cli-permissions", "", "", "", TabLinks.CliPermissionsPath, null, false, null,
                new Dictionary<string, string>(StringComparer.Ordinal) { ["tab"] = TabLinks.SectionParam }));
            r.Add(Redirect("/admin/tenants", TabLinks.TenantsPath));
            r.Add(Redirect("/admin/users", TabLinks.UsersPath));
            r.Add(Redirect("/admin/credentials", TabLinks.AccessPath));
            r.Add(Redirect("/storage", TabLinks.StoragePath));
            r.Add(Hub("/server", "Settings", server));
            r.Add(Redirect("/doctor", "/server?tab=diagnostics"));
            r.Add(Redirect("/settings", "/server"));

            // TUI extensions beyond the dashboard.
            r.Add(new RouteDefinition("/setup", "Setup Wizard", "SetupWizard", "W7.10", null, null, true));
            return r.AsReadOnly();
        }

        private static RouteDefinition Screen(string pattern, string title, string screen, string workstream)
        {
            return new RouteDefinition(pattern, title, screen, workstream);
        }

        private static RouteDefinition Redirect(string pattern, string target)
        {
            return new RouteDefinition(pattern, "", "", "", target);
        }

        private static RouteDefinition Hub(string pattern, string title, HubDefinition hub, string? fixedTab = null)
        {
            return new RouteDefinition(pattern, title, "HubScreen", "W1.2", null, hub, false, fixedTab);
        }

        #endregion
    }
}
