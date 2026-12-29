namespace Armada.Server.Mcp
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;
    using Armada.Server.Mcp.Tools;

    /// <summary>
    /// The arguments each entity type of the MCP <c>enumerate</c> tool reads, besides entityType and paging (AG-2.33). The
    /// tool's schema lists the union; a call that sends an argument its entity type does not read is refused with
    /// <see cref="UnknownFilterNotice.UnknownFilterCode"/>, as the list route of the same type refuses it.
    /// </summary>
    public static class McpEnumerateFilters
    {
        #region Public-Members

        /// <summary>
        /// Arguments every entity type takes.
        /// </summary>
        public static IReadOnlyList<string> Common { get; } = new string[] { "entityType", "maxResults", "skip", "continuationToken" };

        /// <summary>
        /// Each entity type by its name, with the other names it is called by and the arguments it reads.
        /// </summary>
        public static IReadOnlyList<McpEnumerateFilterSet> Types { get; } = Build();

        #endregion

        #region Private-Members

        private static readonly Dictionary<string, McpEnumerateFilterSet> _ByName = Index();

        // The types whose reads take any text as a status. The others refuse an unknown one themselves.
        private static readonly Dictionary<string, Type> _Statuses = new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            { "objectives", typeof(ObjectiveStatusEnum) },
            { "captains", typeof(CaptainStateEnum) },
            { "missions", typeof(MissionStatusEnum) },
            { "voyages", typeof(VoyageStatusEnum) },
            { "releases", typeof(ReleaseStatusEnum) },
            { "deployments", typeof(DeploymentStatusEnum) },
            { "merge_queue", typeof(MergeStatusEnum) },
            { "vessel_import_batch", typeof(VesselImportBatchStatusEnum) },
            { "fleet_action_run", typeof(FleetActionRunStatusEnum) },
            { "scratch_workspaces", typeof(ScratchWorkspaceStatusEnum) },
            { "propagations", typeof(PropagationStateEnum) },
            { "outward_posts", typeof(OutwardPostStateEnum) },
            { "chat_posts", typeof(ChatPostStateEnum) },
            { "tool_servers", typeof(ToolServerHealthEnum) }
        };

        #endregion

        #region Public-Methods

        /// <summary>
        /// The declaration of an entity type, by any of its names.
        /// </summary>
        /// <param name="entityType">Name, any case.</param>
        /// <returns>The declaration, or null for a type the tool does not have.</returns>
        public static McpEnumerateFilterSet? Find(string? entityType)
        {
            if (String.IsNullOrWhiteSpace(entityType)) return null;
            return _ByName.TryGetValue(entityType.Trim(), out McpEnumerateFilterSet? set) ? set : null;
        }

        /// <summary>
        /// The refusal of a call that sends an argument its entity type does not read, or null. A null value counts as not
        /// sent.
        /// </summary>
        /// <param name="entityType">Entity type as sent.</param>
        /// <param name="args">Arguments.</param>
        /// <returns>Notice, or null.</returns>
        public static UnknownFilterNotice? Check(string? entityType, JsonElement? args)
        {
            McpEnumerateFilterSet? set = Find(entityType);
            if (set == null || args == null || args.Value.ValueKind != JsonValueKind.Object) return null;
            JsonObject? members = JsonSerializer.Deserialize<JsonObject>(args.Value);
            if (members == null) return null;
            List<string> declared = Common.Skip(1).Concat(set.Filters).ToList();
            foreach (KeyValuePair<string, JsonNode?> member in members)
            {
                if (member.Value == null || Common.Contains(member.Key, StringComparer.OrdinalIgnoreCase)) continue;
                if (set.Filters.Contains(member.Key, StringComparer.OrdinalIgnoreCase)) continue;
                return ListFilterCheck.Notice("enumerate " + set.Name, member.Key, "arguments", declared);
            }

            return null;
        }

        /// <summary>
        /// The refusal of a call with a status its entity type does not have, or with an order or a date that cannot be
        /// read. It would otherwise match nothing, or be left out without a word.
        /// </summary>
        /// <param name="entityType">Entity type as sent.</param>
        /// <param name="args">Arguments as read.</param>
        /// <returns>Notice, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when args is null.</exception>
        public static InvalidFilterNotice? CheckValues(string? entityType, EnumerateArgs args)
        {
            ArgumentNullException.ThrowIfNull(args);
            McpEnumerateFilterSet? set = Find(entityType);
            if (set == null) return null;
            if (_Statuses.TryGetValue(set.Name, out Type? statuses))
            {
                InvalidFilterNotice? status = ListValueCheck.CheckStatus(statuses, args.Status);
                if (status != null) return status;
            }

            return ListValueCheck.Read(typeof(EnumerationOrderEnum), "order", args.Order)
                ?? ListValueCheck.Read(typeof(DateTime), "createdAfter", args.CreatedAfter)
                ?? ListValueCheck.Read(typeof(DateTime), "createdBefore", args.CreatedBefore);
        }

        #endregion

        #region Private-Methods

        private static List<McpEnumerateFilterSet> Build()
        {
            string[] dates = new string[] { "order", "createdAfter", "createdBefore" };
            return new List<McpEnumerateFilterSet>
            {
                Type("captain_selection_decision", Names("missionId", "status", "createdAfter", "createdBefore")),
                Type("captain_selection_candidate", Names("decisionId", "tenantId")),
                Type("objectives", Names("vesselId", "voyageId", "missionId", "search", "status"), "objective"),
                Type("jobs", Names(), "job"),
                Type("model_endpoints", dates, "model-endpoints", "model_endpoint", "endpoints"),
                Type("inbox", Names()),
                Type("cli_permission_rules", Names("vesselId", "captainId", "employeeId"), "cli-permission-rules"),
                Type("cli_permission_requests", Names("status", "missionId", "conversationId", "captainId", "vesselId"), "cli-permission-requests"),
                Type("conversations", Names("search", "employeeId", "vesselId", "objectiveId", "folderId", "unfiled", "sharedWithMe", "includeArchived"), "conversation"),
                Type("conversation_folders", Names("employeeId"), "conversation_folder"),
                Type("conversation_messages", Names("conversationId", "beforeSequence"), "conversation_message"),
                Type("conversation_tool_calls", Names("conversationId", "messageId", "turnId", "order"), "conversation_tool_call"),
                Type("proposals", Names("conversationId", "status", "order"), "proposal"),
                Type("harbors", dates, "harbor"),
                Type("vessel_health", Names("fleetId", "search", "status"), "vessel-health", "health"),
                Type("fleets", dates, "fleet"),
                Type("vessels", Names(dates, "fleetId", "includeContext"), "vessel"),
                Type("runtime_logins", Names(dates, "status", "runtime", "harborId", "name", "active", "includeNotes", "includeUsage", "sortBy"), "runtime-logins", "runtime_login", "logins"),
                Type("captains", Names(dates, "status", "loginId", "maxConcurrency"), "captain"),
                Type("missions", Names(dates, "search", "status", "vesselId", "captainId", "voyageId", "missionId", "employee", "parentMissionId", "rootsOnly", "waitingGate", "includeDescription"), "mission"),
                Type("voyages", Names(dates, "search", "status", "includeDescription"), "voyage"),
                Type("docks", Names(dates, "search", "vesselId", "captainId"), "dock"),
                Type("events", Names(dates, "search", "eventType", "captainId", "missionId", "vesselId", "voyageId", "includePayload"), "event"),
                Type("releases", Names("createdAfter", "createdBefore", "search", "vesselId", "status"), "release"),
                Type("deployments", Names("createdAfter", "createdBefore", "search", "vesselId", "missionId", "voyageId", "status"), "deployment"),
                Type("incidents", Names("search", "vesselId", "missionId", "voyageId"), "incident"),
                Type("runbooks", Names("search"), "runbook"),
                Type("runbook_executions", Names("search"), "runbook-executions", "runbookexecution"),
                Type("merge_queue", Names(dates, "search", "status", "vesselId", "missionId", "includeTestOutput"), "merge-queue", "mergequeue", "merge_entries"),
                Type("employees", Names(dates, "status", "parentEmployeeId", "duty"), "employee"),
                Type("executives", Names(dates, "status", "parentEmployeeId", "duty"), "executive"),
                Type("agent_audit", Names(dates, "employeeId", "missionId", "status")),
                Type("employee_revisions", Names(dates, "employeeId"), "employee_revision"),
                Type("lineages", Names(dates, "status", "rootKind", "rootEmployeeId", "rootLineageId"), "lineage"),
                Type("consults", Names(dates, "status", "employeeId"), "consult"),
                Type("messages", Names(dates, "employeeId", "messageThreadId"), "message"),
                Type("message_threads", Names(dates, "status", "employeeId"), "message_thread"),
                Type("agent_tasks", Names(dates, "status", "employeeId", "voyageId", "missionId", "objectiveId"), "agent_task"),
                Type("standing_orders", Names(dates, "status", "employeeId", "action"), "standing_order", "standing-orders"),
                Type("wakes", Names(dates, "status", "outcome", "source", "employeeId", "standingOrderId", "lineageId"), "wake"),
                Type("escalations", Names(dates, "status", "employeeId", "voyageId", "missionId"), "escalation"),
                Type("disputes", Names(dates, "status", "employeeId", "voyageId", "missionId"), "dispute"),
                Type("findings", Names(dates, "status", "subjectKind", "severity", "employeeId", "voyageId", "missionId", "vesselId"), "finding"),
                Type("freezes", Names(dates, "status", "scope", "scopeId", "placedBy"), "freeze"),
                Type("guard_events", Names(dates, "guard", "employeeId", "lineageId", "rootLineageId"), "guard_event"),
                Type("budgets", Names(dates, "scope", "scopeId"), "budget"),
                Type("team_connections", Names(dates, "employeeId"), "team_connection", "connections"),
                Type("trials", Names(dates, "status", "employeeId"), "trial"),
                Type("employee_templates", Names(dates, "source", "duty"), "employee_template"),
                Type("employee_template_library", Names()),
                Type("hire_requests", Names("employeeId", "status"), "hire_request"),
                Type("peers", Names(dates, "status"), "peer"),
                Type("memories", Names(dates, "search", "vesselId", "voyageId", "missionId"), "memory"),
                Type("prompt_templates", Names(dates, "includeDescription"), "prompt_template", "templates", "template"),
                Type("pipelines", dates, "pipeline"),
                Type("playbooks", Names(dates, "includeDescription"), "playbook"),
                Type("workflow_profiles", Names(), "workflow_profile", "workflowprofiles"),
                Type("project_profiles", Names(), "project_profile", "projectprofiles"),
                Type("skills", Names(), "skill"),
                Type("check_runs", Names(), "check_run", "checkruns"),
                Type("vessel_import_batch", Names(dates, "status"), "vessel_import_batches", "vessel-import-batch", "import_batches"),
                Type("fleet_action", Names(dates, "includeInactive"), "fleet_actions", "fleet-action", "fleet-actions"),
                Type("fleet_action_run", Names(dates, "status"), "fleet_action_runs", "fleet-action-run", "fleet-action-runs"),
                Type("fleet_action_run_target", Names("runId", "status", "includeOutput"), "fleet_action_run_targets", "fleet-action-run-target", "fleet-action-run-targets"),
                Type("blackbox", Names(dates, "status", "search", "fleetId", "vesselId", "voyageId", "missionId", "captainId"), "black_box", "blackbox_entries", "blackbox-entries"),
                Type("reveals", dates, "reveal"),
                Type("secrets", dates, "secret"),
                Type("secret_grants", Names(dates, "employeeId"), "secret_grant"),
                Type("secret_uses", Names(dates, "employeeId", "runId"), "secret_use"),
                Type("artifacts", Names(dates, "missionId", "employeeId", "lineageId", "conversationId"), "artifact"),
                Type("scratch_workspaces", Names(dates, "status", "missionId", "voyageId", "employeeId"), "scratch_workspace"),
                Type("propagations", Names(dates, "status", "vesselId", "employeeId", "releaseId"), "propagation"),
                Type("registries", dates, "registry"),
                Type("publish_intents", Names(dates, "status", "vesselId", "releaseId"), "publish_intent"),
                Type("outward_posts", Names(dates, "status", "vesselId", "missionId", "employeeId", "releaseId"), "outward_post"),
                Type("tool_servers", Names(dates, "status"), "tool_server"),
                Type("reports", Names(dates, "employeeId", "status"), "report"),
                Type("notification_endpoints", dates, "notification_endpoint"),
                Type("triggers", Names(dates, "employeeId", "status"), "trigger"),
                Type("trigger_fires", Names(dates, "triggerId", "status"), "trigger_fire"),
                Type("chat_connections", dates, "chat_connection"),
                Type("chat_links", Names(dates, "employeeId"), "chat_link"),
                Type("chat_people", dates, "chat_person"),
                Type("chat_posts", Names(dates, "status"), "chat_post")
            };
        }

        private static string[] Names(params object[] items)
        {
            List<string> names = new List<string>();
            foreach (object item in items)
            {
                if (item is string text) names.Add(text);
                else if (item is IEnumerable<string> many) names.AddRange(many);
            }

            return names.ToArray();
        }

        private static McpEnumerateFilterSet Type(string name, string[] filters, params string[] aliases)
        {
            return new McpEnumerateFilterSet(name, aliases, filters);
        }

        private static Dictionary<string, McpEnumerateFilterSet> Index()
        {
            Dictionary<string, McpEnumerateFilterSet> index = new Dictionary<string, McpEnumerateFilterSet>(StringComparer.OrdinalIgnoreCase);
            foreach (McpEnumerateFilterSet set in Types)
            {
                index.Add(set.Name, set);
                foreach (string alias in set.Aliases) index.Add(alias, set);
            }

            return index;
        }

        #endregion
    }
}
