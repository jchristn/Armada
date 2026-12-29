namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The filters of every list of the REST API, in one place (AG-2.33). A list is a GET route that answers a page, a POST
    /// <c>.../enumerate</c> route, or <c>POST /api/v1/blackbox/search</c>. The API document declares each list's query
    /// parameters from here, the MCP enumerate types and the WebSocket list commands are checked against it, and a request
    /// that names a filter its list does not declare is refused with <see cref="UnknownFilterNotice.UnknownFilterCode"/>.
    /// A filter is written in the short form of <see cref="ListFilter.Parse"/>; "*" stands for every member the query type
    /// declares below <see cref="EnumerationQuery"/>, and "-name" leaves one of them out. Paging is declared by the query
    /// type: a <see cref="PagedQuery"/> takes maxResults, skip and continuationToken.
    /// </summary>
    public static class ListFilterCatalog
    {
        #region Public-Members

        /// <summary>
        /// Every list.
        /// </summary>
        public static IReadOnlyList<ListDeclaration> Lists { get; } = Build();

        #endregion

        #region Private-Members

        private const string _Api = "/api/v1";
        private const string _Enumerate = "/enumerate";

        private static string[] _Dates
        {
            get { return new string[] { "order", "createdAfter", "createdBefore" }; }
        }

        private static string[] _Owner
        {
            get { return new string[] { "tenantId", "userId" }; }
        }

        private static readonly Dictionary<string, ListDeclaration> _ByRoute = Index();

        #endregion

        #region Public-Methods

        /// <summary>
        /// The list a route belongs to.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="template">Route template, as registered.</param>
        /// <returns>The list, or null when the route is not a list.</returns>
        public static ListDeclaration? Find(string? method, string? template)
        {
            if (String.IsNullOrEmpty(method) || String.IsNullOrEmpty(template)) return null;
            return _ByRoute.TryGetValue(method.ToUpperInvariant() + " " + template, out ListDeclaration? list) ? list : null;
        }

        /// <summary>
        /// Every route of every list, as "METHOD template".
        /// </summary>
        /// <returns>Routes.</returns>
        public static List<string> Routes()
        {
            return _ByRoute.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList();
        }

        #endregion

        #region Private-Methods

        private static List<ListDeclaration> Build()
        {
            Type query = typeof(EnumerationQuery);
            return new List<ListDeclaration>
            {
                // Tenants, users and credentials
                Pair("/tenants", query, _Dates),
                Pair("/tenants/{id}/exports", query),
                Pair("/users", query, _Dates),
                Pair("/credentials", query, _Dates),
                Pair("/reveals", query, _Dates),
                Pair("/secrets", query, _Dates),
                Pair("/secret-grants", typeof(Armada.Core.Models.SecretGrantQuery), With(new string[] { "*" }, _Dates)),
                Pair("/secret-uses", typeof(Armada.Core.Models.SecretUseQuery), With(new string[] { "*" }, _Dates)),
                Pair("/tool-servers", query, With(_Dates, "status")).Statuses<ToolServerHealthEnum>(),
                Pair("/account-notices", query, With(_Dates, "?unsent")),
                Post("/push/devices/enumerate", query, _Owner),
                Pair("/storage/hosts", query),

                // Fleets, vessels, captains and docks
                Pair("/fleets", query, With(_Owner, _Dates)),
                Pair("/fleets/{id}/dependencies", query),
                Pair("/vessels", query, With(_Owner, _Dates, "fleetId")),
                Post("/vessels/{id}/branches/enumerate", query),
                Pair("/vessels/{id}/cleanup/resources", query, "status"),
                Pair("/vessels/{id}/health/dependencies", query),
                Pair("/vessels/{id}/reservations", query),
                Post("/vessels/import/batches/enumerate", query, With(_Dates, "status")).Statuses<VesselImportBatchStatusEnum>(),
                Post("/vessel-health/enumerate", typeof(VesselHealthEnumerateRequest), "*").PostReads(ListPostQuerystringEnum.Nothing),
                Pair("/captains", query, With(_Owner, _Dates, "status", "loginId", "maxConcurrency")).Statuses<CaptainStateEnum>(),
                Pair("/captains/{id}/tools", typeof(CaptainToolsQuery), "*"),
                Pair("/docks", query, With(_Owner, _Dates, "search", "vesselId", "captainId")),
                Pair("/workspace/vessels/{vesselId}/active-missions", query),
                Get("/workspace/vessels/{vesselId}/tree", query, "?path"),
                Get("/workspace/vessels/{vesselId}/search", query, "?q"),
                Get("/workspace/vessels/{vesselId}/changes", query),
                Pair("/scratch-workspaces", query, With(_Dates, "status", "missionId", "voyageId", "employee")).Statuses<ScratchWorkspaceStatusEnum>(),
                Get("/workspace/scratch/{id}/tree", query, "?path"),
                Get("/workspace/scratch/{id}/search", query, "?q"),
                Pair("/artifacts", query, With(_Dates, "missionId", "employee", "lineageId", "conversationId")),
                Get("/vessels/import/browse", query, "?path"),
                Pair("/runtime-logins", typeof(RuntimeLoginEnumerateRequest), With(new string[] { "*" }, _Dates, "status")),
                Pair("/runtime-logins/{id}/captains", query),
                Pair("/runtimes/mux/endpoints", query, "?configDirectory", "?harborId"),
                Post("/harbors/enumerate", query, _Dates),
                Pair("/harbors/{id}/jobs", query, With(_Dates, "?open")),
                Post("/model-endpoints/enumerate", query, _Dates),

                // Missions and voyages
                Pair("/missions", query, Missions()).Statuses<MissionStatusEnum>(),
                Pair("/missions/summaries", query, With(Missions(), "@updatedAfter", "@updatedBefore")).Statuses<MissionStatusEnum>(),
                Pair("/missions/{id}/waits", query, "order").PostReads(ListPostQuerystringEnum.Nothing),
                Pair("/missions/{id}/handoff-artifacts", query),
                Pair("/missions/{id}/blackbox/entries", query, _Dates),
                Post("/missions/{id}/github/pull-request/reviews/enumerate", query, "order"),
                Post("/missions/{id}/github/pull-request/comments/enumerate", query, "order"),
                Post("/missions/{id}/github/pull-request/checks/enumerate", query, "order"),
                Pair("/missions/{id}/captain-selection/history", typeof(CaptainSelectionHistoryQuery), "trigger", "outcome", "@fromUtc", "@toUtc", "from=fromUtc", "to=toUtc").PostReads(ListPostQuerystringEnum.Paging),
                Pair("/captain-selection-decisions/{id}/candidates", typeof(CaptainSelectionHistoryQuery), "?tenantId"),
                Get("/captain-selection-decisions/{id}", typeof(PagedQuery), "?tenantId"),
                Post("/missions/{id}/captain-selection/preview", typeof(PagedQuery), "?tenantId").PostReads(ListPostQuerystringEnum.Filters),
                Pair("/voyages", query, With(_Owner, _Dates, "search", "status")).Statuses<VoyageStatusEnum>(),
                Post("/voyages/progress/enumerate", query, With(_Dates, "search", "status", "?includeBlockers")).Statuses<VoyageStatusEnum>(),
                Pair("/merge-queue", query, With(_Owner, _Dates, "search", "status", "vesselId", "missionId")).Statuses<MergeStatusEnum>(),
                Pair("/events", query, With(_Owner, _Dates, "search", "@eventType", "type=eventType", "captainId", "missionId", "vesselId", "voyageId", "limit=maxResults")),

                // Employees, executives, conversations and authority
                Post("/employees/enumerate", typeof(EmployeeEnumerateRequest), With(new string[] { "*", "status" }, _Dates)),
                Post("/employees/{id}/revisions/enumerate", query, _Dates),
                Post("/employees/{id}/authority/enumerate", query, _Dates),
                Get("/organization/tree", query, "?includeRetired"),
                Pair("/organization/advice", typeof(OrganizationAdviceQuery), "*"),
                Post("/organization/manifest/applies/enumerate", query, _Dates),
                Post("/executives/enumerate", typeof(EmployeeEnumerateRequest), With(new string[] { "*", "-hasOffice", "status" }, _Dates)),
                Post("/executives/{id}/members/enumerate", query),
                Post("/conversations/enumerate", typeof(ConversationEnumerateRequest), "*").PostReads(ListPostQuerystringEnum.Nothing),
                Post("/conversation-folders/enumerate", typeof(ConversationFolderEnumerateRequest), "*").PostReads(ListPostQuerystringEnum.Nothing),
                Post("/conversations/{id}/messages/enumerate", typeof(ConversationMessageEnumerateRequest), "*").PostReads(ListPostQuerystringEnum.Nothing),
                Post("/conversations/{id}/tool-calls/enumerate", typeof(ConversationToolCallQuery), "*", "order"),
                Post("/conversations/{id}/proposals/enumerate", query, "status", "order"),
                Post("/conversations/{id}/work/enumerate", query, "status", "order"),
                Post("/conversations/{id}/work/{workId}/missions/enumerate", query, "order"),
                Post("/conversations/{id}/work/{workId}/targets/enumerate", query),
                Post("/inbox/enumerate", query, "status").Statuses<InboxStatusEnum>(),
                Post("/lineages/enumerate", typeof(LineageEnumerateRequest), With(new string[] { "*", "status" }, _Dates)),
                Pair("/lineages/{id}/timeline", query),
                Post("/consults/enumerate", typeof(ConsultEnumerateRequest), With(new string[] { "*", "lineageId", "status" }, _Dates)),
                Post("/messages/enumerate", typeof(AgentMessageEnumerateRequest), With(new string[] { "*", "lineageId" }, _Dates)),
                Post("/message-threads/enumerate", typeof(MessageThreadEnumerateRequest), With(new string[] { "*", "lineageId", "status" }, _Dates)),
                Post("/escalations/enumerate", typeof(EscalationEnumerateRequest), With(new string[] { "*", "lineageId", "status", "voyageId", "missionId" }, _Dates)),
                Post("/disputes/enumerate", typeof(DisputeEnumerateRequest), With(new string[] { "*", "lineageId", "status", "voyageId", "missionId" }, _Dates)),
                Post("/findings/enumerate", typeof(FindingEnumerateRequest), With(new string[] { "*", "lineageId", "status", "voyageId", "missionId", "vesselId" }, _Dates)),
                Post("/agent-tasks/enumerate", typeof(AgentTaskEnumerateRequest), With(new string[] { "*", "status", "voyageId", "missionId", "lineageId" }, _Dates)),
                Post("/employees/{id}/inbox/enumerate", typeof(EmployeeInboxEnumerateRequest), "*"),
                Post("/reports/enumerate", typeof(ReportEnumerateRequest), With(new string[] { "*" }, _Dates)),
                Post("/notification-endpoints/enumerate", query, _Dates),
                Post("/notification-endpoints/{id}/deliveries/enumerate", typeof(NotificationDeliveryQuery), With(new string[] { "*", "status" }, _Dates)),
                Post("/chat/connections/enumerate", typeof(ChatConnectionEnumerateRequest), With(new string[] { "*" }, _Dates)),
                Post("/chat/links/enumerate", typeof(ChatLinkEnumerateRequest), With(new string[] { "*" }, _Dates)),
                Post("/chat/people/enumerate", typeof(ChatPersonEnumerateRequest), With(new string[] { "*", "userId" }, _Dates)),
                Post("/chat/posts/enumerate", typeof(ChatPostEnumerateRequest), With(new string[] { "*" }, _Dates)),
                Pair("/triggers", typeof(TriggerEnumerateRequest), With(new string[] { "*", "-triggerId", "-outcome" }, _Dates)),
                Post("/triggers/{id}/fires/enumerate", typeof(TriggerEnumerateRequest), With(new string[] { "*", "-kind", "-employeeId", "-enabled", "-triggerId", "status" }, _Dates)),
                Post("/freezes/enumerate", typeof(FreezeEnumerateRequest), With(new string[] { "*", "status" }, _Dates)),
                Post("/standing-approvals/enumerate", query),
                Post("/standing-orders/enumerate", typeof(StandingOrderEnumerateRequest), With(new string[] { "*", "status" }, _Dates)),
                Post("/standing-orders/{id}/revisions/enumerate", query),
                Post("/wakes/enumerate", typeof(WakeEnumerateRequest), With(new string[] { "*", "status", "lineageId" }, _Dates)),
                Post("/guards/events/enumerate", typeof(GuardEventEnumerateRequest), With(new string[] { "*", "lineageId" }, _Dates)),
                Post("/budgets/enumerate", typeof(BudgetEnumerateRequest), With(new string[] { "*" }, _Dates)),
                Get("/directory", typeof(DirectorySearchRequest), "*"),
                Post("/team-connections/enumerate", typeof(TeamConnectionEnumerateRequest), With(new string[] { "*" }, _Dates)),
                Post("/trials/enumerate", typeof(TrialEnumerateRequest), With(new string[] { "*", "status" }, _Dates)),
                Post("/employee-templates/enumerate", typeof(EmployeeTemplateEnumerateRequest), With(new string[] { "*" }, _Dates)),
                Get("/employee-templates/library", typeof(PagedQuery)),
                Post("/employee-templates/library/enumerate", typeof(PagedQuery)),
                Post("/hire-requests/enumerate", typeof(HireRequestEnumerateRequest), "*", "order"),
                Post("/a2a/peers/enumerate", typeof(A2APeerEnumerateRequest), With(new string[] { "*", "state" }, _Dates)),
                Post("/audit/agents/enumerate", typeof(AgentActQuery), "*"),
                Pair("/memories", typeof(MemoryEnumerateRequest), With(new string[] { "*", "-memoryScope", "-employeeId", "-pinned", "search", "vesselId", "voyageId", "missionId" }, _Owner, _Dates)),
                Pair("/employees/{id}/memory", typeof(EmployeeMemoryEnumerateRequest), With(new string[] { "*", "-employeeId", "-scope", "search", "vesselId" }, _Dates)),

                // Configuration
                Pair("/pipelines", query, _Dates),
                Pair("/playbooks", query, _Dates),
                Pair("/prompt-templates", query, _Dates),
                Pair("/workflow-profiles", typeof(WorkflowProfileQuery), "*", "@tenantId", "@userId"),
                Pair("/project-profiles", typeof(ProjectProfileQuery), "*", "@tenantId", "@userId"),
                Pair("/skills", typeof(SkillQuery), "*", "@tenantId", "@userId", "@fromUtc", "@toUtc"),
                Pair("/failure-cause-rules", query).PostReads(ListPostQuerystringEnum.Nothing),
                Post("/cli-permissions/rules/enumerate", query, "vesselId", "captainId", "?employeeId", "?scope"),
                Post("/cli-permissions/requests/enumerate", typeof(CliPermissionRequestEnumerateRequest), "*", "status", "missionId", "captainId", "vesselId", "conversationId"),
                Post("/fleet-actions/enumerate", typeof(FleetActionEnumerateRequest), With(new string[] { "*", "@includeInactive" }, _Dates)),
                Post("/fleet-action-runs/enumerate", query, With(_Dates, "status")).Statuses<FleetActionRunStatusEnum>(),
                Post("/fleet-action-runs/{id}/targets/enumerate", typeof(FleetActionTargetEnumerateRequest), "*").PostReads(ListPostQuerystringEnum.Nothing),

                // Delivery
                Pair("/objectives", typeof(ObjectiveQuery), "*", "@tenantId", "@userId"),
                Pair("/check-runs", typeof(CheckRunQuery), "*", "@tenantId", "@userId"),
                Pair("/propagations", query, With(_Dates, "status", "vesselId", "employee", "?releaseId")).Statuses<PropagationStateEnum>(),
                Pair("/outward-posts", query, With(_Dates, "status", "vesselId", "missionId", "employee", "?releaseId")).Statuses<OutwardPostStateEnum>(),
                Pair("/toolchains", query, "?hostId"),
                Pair("/registries", query, With(_Dates)),
                Pair("/publish-intents", query, With(_Dates, "status", "vesselId", "?releaseId")),
                Pair("/release-approvals", query, With(_Dates, "status", "vesselId")),
                Pair("/releases", typeof(ReleaseQuery), "*", "@tenantId", "@userId"),
                Post("/releases/{id}/github/pull-requests/enumerate", query),
                Pair("/environments", typeof(DeploymentEnvironmentQuery), "*", "@tenantId", "@userId"),
                Pair("/deployments", typeof(DeploymentQuery), "*", "@tenantId", "@userId"),
                Pair("/incidents", typeof(IncidentQuery), "*", "@tenantId", "@userId", "@hasFailureKind"),
                Pair("/runbooks", typeof(RunbookQuery), "*", "@tenantId", "@visibleToUserId"),
                Pair("/runbook-executions", typeof(RunbookExecutionQuery), "*", "@tenantId", "@userId"),
                Pair("/history", typeof(HistoricalTimelineQuery), "*", "@sourceTypes", "sourceType=sourceTypes", "vesselId", "missionId", "voyageId", "order"),

                // Jobs, usage and reliability
                Pair("/jobs", typeof(JobQuery), "*", "@statuses", "status=statuses", "@tenantId", "@userId").PostReads(ListPostQuerystringEnum.Paging),
                Pair("/usage/latest", typeof(UsageQuery), "*", "from=fromUtc", "to=toUtc").PostReads(ListPostQuerystringEnum.Nothing),
                Pair("/usage/snapshots", typeof(UsageQuery), "*", "from=fromUtc", "to=toUtc").PostReads(ListPostQuerystringEnum.Nothing),
                Pair("/usage/missions", typeof(UsageQuery), "*", "from=fromUtc", "to=toUtc").PostReads(ListPostQuerystringEnum.Nothing),
                Pair("/token-usage", typeof(TokenUsageQuery), "*"),
                Pair("/request-history", typeof(RequestHistoryQuery), "*", "@excludeReadMethods", "successOnly=isSuccess"),
                Pair("/stage-outcomes", typeof(StageOutcomeQuery), "*").PostReads(ListPostQuerystringEnum.Nothing),
                Pair("/model-alerts", typeof(ModelAlertQuery), "*", "@notIgnoredAtUtc").PostReads(ListPostQuerystringEnum.Nothing),
                Pair("/model-probe-runs", typeof(ModelProbeRunQuery), "*", "@fromUtc").PostReads(ListPostQuerystringEnum.Nothing),
                Pair("/model-profiles", typeof(ModelProfileQuery), "*", "@modelContains", "model=modelContains").PostReads(ListPostQuerystringEnum.Nothing),
                Pair("/reliability/gate-reports", typeof(GateReportQuery)).PostReads(ListPostQuerystringEnum.Nothing),
                Get("/reliability/summary", typeof(ReliabilitySummaryQuery), "*"),

                // Battery
                Pair("/battery/packs", query),
                Pair("/battery/runs", typeof(BatteryRunQuery), "*").PostReads(ListPostQuerystringEnum.Nothing),
                Pair("/battery/runs/{id}/results", query, "status", "order"),

                // Black box
                Pair("/blackbox", typeof(BlackBoxEnumerateRequest), BlackBoxEntries()).PostReads(ListPostQuerystringEnum.Paging),
                Post("/blackbox/search", typeof(BlackBoxSearchRequest), BlackBoxEntries()).PostReads(ListPostQuerystringEnum.Paging),
                Post("/blackbox/hotspots/enumerate", typeof(BlackBoxHotspotEnumerateRequest), With(_Owner, "*", "vesselId", "createdAfter", "createdBefore")).PostReads(ListPostQuerystringEnum.Paging),
                Post("/blackbox/resilience-gaps/enumerate", typeof(BlackBoxResilienceGapRequest), With(_Owner, "*", "vesselId", "createdAfter", "createdBefore")).PostReads(ListPostQuerystringEnum.Paging),
                Post("/blackbox/fingerprints/enumerate", typeof(BlackBoxFingerprintEnumerateRequest), With(_Owner, "*", "vesselId", "createdAfter", "createdBefore")).PostReads(ListPostQuerystringEnum.Paging),
                Pair("/blackbox/recovery-stats", typeof(BlackBoxRecoveryStatsRequest), "*", "vesselId"),
                Pair("/blackbox/{id}/objects", query),
                Pair("/blackbox/{id}/notes", query, "order"),
                Pair("/blackbox/{id}/nearby-successes", query),
                Pair("/blackbox/{id}/timeline", query, "order"),
                Pair("/vessels/{id}/blackbox-doctor", typeof(BlackBoxDoctorRequest), "*")
            };
        }

        private static string[] Missions()
        {
            return With(_Owner, _Dates, "search", "status", "vesselId", "captainId", "voyageId", "missionId", "employee", "parentMissionId", "rootsOnly", "waitingGate");
        }

        private static string[] BlackBoxEntries()
        {
            return With(_Owner, _Dates, "*", "fleetId", "vesselId", "voyageId", "missionId", "captainId");
        }

        private static string[] With(string[] first, params object[] rest)
        {
            List<string> all = new List<string>(first);
            foreach (object item in rest)
            {
                if (item is string text) all.Add(text);
                else if (item is IEnumerable<string> many) all.AddRange(many);
            }

            return all.ToArray();
        }

        private static ListDeclaration Pair(string path, Type type, params string[] filters)
        {
            return new ListDeclaration(_Api + path, _Api + path + _Enumerate, type, Expand(type, filters));
        }

        private static ListDeclaration Post(string path, Type type, params string[] filters)
        {
            return new ListDeclaration(null, _Api + path, type, Expand(type, filters));
        }

        private static ListDeclaration Get(string path, Type type, params string[] filters)
        {
            return new ListDeclaration(_Api + path, null, type, Expand(type, filters));
        }

        private static List<string> Expand(Type type, string[] filters)
        {
            List<string> named = filters.Where(f => f != "*" && !f.StartsWith("-", StringComparison.Ordinal)).ToList();
            if (!filters.Contains("*")) return named;
            HashSet<string> left = new HashSet<string>(filters.Where(f => f.StartsWith("-", StringComparison.Ordinal)).Select(f => f.Substring(1)), StringComparer.OrdinalIgnoreCase);
            HashSet<string> given = new HashSet<string>(named.Select(f => ListFilter.Parse(f)).Where(f => f.AliasOf == null).Select(f => f.Name), StringComparer.OrdinalIgnoreCase);
            List<string> result = new List<string>();
            foreach (string member in ListQueryMembers.Own(type))
            {
                if (!left.Contains(member) && !given.Contains(member)) result.Add(member);
            }

            result.AddRange(named);
            return result;
        }

        private static Dictionary<string, ListDeclaration> Index()
        {
            Dictionary<string, ListDeclaration> index = new Dictionary<string, ListDeclaration>(StringComparer.OrdinalIgnoreCase);
            foreach (ListDeclaration list in Lists)
            {
                if (list.GetRoute != null) index.Add("GET " + list.GetRoute, list);
                if (list.PostRoute != null) index.Add("POST " + list.PostRoute, list);
            }

            return index;
        }

        #endregion
    }
}
