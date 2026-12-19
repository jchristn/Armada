namespace Armada.Core.ApiSurface
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// The removal list: every public name Armada removed, what replaced it, the release and the item that removed it.
    /// A name that is in effect is gone, and a call to it answers with a <see cref="RemovedNotice"/> built from its
    /// entry: REST with 410 and the error code Removed, WebSocket with a <c>command.error</c>, the CLI on
    /// standard error with a non-zero exit. A name that is not in effect yet still works. The <c>E2E.ApiContract</c>
    /// suite reads the list in both directions: nothing leaves the surface without an entry, and nothing listed as in
    /// effect still exists. Thread safe.
    /// </summary>
    public static class RetiredSurface
    {
        #region Public-Members

        /// <summary>
        /// The upgrade guide every removal notice links to.
        /// </summary>
        public const string UpgradeGuideUrl = "https://github.com/jchristn/Armada/blob/main/docs/UPGRADING.md";

        /// <summary>
        /// Every entry, whether in effect or still to come.
        /// </summary>
        public static IReadOnlyList<RetiredSurfaceEntry> Entries
        {
            get { return _Entries; }
        }

        #endregion

        #region Private-Members

        private static readonly IReadOnlyList<RetiredSurfaceEntry> _Entries = new List<RetiredSurfaceEntry>
        {
            Removed(RetiredSurfaceKindEnum.Tool, "inbox", "enumerate with entityType inbox", "1.3.0", "D-012"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_cli_permission_rules", "enumerate with entityType cli_permission_rules", "1.3.0", "D-013"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_cli_permission_requests", "enumerate with entityType cli_permission_requests", "1.3.0", "D-017"),

            // Personas become employees (AG-1.15).
            Removed(RetiredSurfaceKindEnum.Route, "GET /api/v1/personas", "POST /api/v1/employees/enumerate", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/personas/enumerate", "POST /api/v1/employees/enumerate", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/personas", "POST /api/v1/employees", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Route, "GET /api/v1/personas/{name}", "GET /api/v1/employees/by-name/{name}", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Route, "PUT /api/v1/personas/{name}", "PUT /api/v1/employees/{id}", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Route, "DELETE /api/v1/personas/{name}", "DELETE /api/v1/employees/{id}, which retires the employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/captain-selection/persona-priorities/preview", "POST /api/v1/captain-selection/employee-priorities/preview", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Route, "GET /api/v1/project-profiles/{id}/persona-preview/{persona}", "GET /api/v1/project-profiles/{id}/employee-preview/{employee}", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Tool, "create_persona", "create_employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Tool, "get_persona", "get_employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Tool, "update_persona", "update_employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Tool, "delete_persona", "retire_employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Tool, "preview_persona_priorities", "preview_employee_priorities", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.WebSocketCommand, "create_persona", "create_employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.WebSocketCommand, "get_persona", "get_employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.WebSocketCommand, "update_persona", "update_employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.WebSocketCommand, "delete_persona", "retire_employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "persona list", "armada employee list", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "persona show", "armada employee show", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "persona priorities", "armada employee priorities", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "persona ladder", "armada employee ladder", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "persona stage-time", "armada employee stage-time", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "persona", "armada employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "mission create --persona", "armada mission create --employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "voyage create --persona", "armada voyage create --employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "enumerate entityType personas", "entityType employees", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "persona (query and body field)", "employee, or duty", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "Mission.Persona", "Mission.EmployeeId and Mission.EmployeeName", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "create_fleet_action.persona", "create_fleet_action.employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "create_mission.persona", "create_mission.employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "get_model_scorecard.persona", "get_model_scorecard.employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "get_reliability_summary.persona", "get_reliability_summary.employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "list_model_alerts.persona", "list_model_alerts.employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "list_stage_outcomes.persona", "list_stage_outcomes.employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "preview_captain_selection.persona", "preview_captain_selection.employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "reclassify_stage_outcomes.persona", "reclassify_stage_outcomes.employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "update_fleet_action.persona", "update_fleet_action.employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "update_mission.persona", "update_mission.employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "evaluate_captain.personas", "evaluate_captain.employees", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "mission.attempt_changed:persona", "employeeId and employeeName", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "mission.changed:persona", "employeeId and employeeName", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "mission.repaired:persona", "employeeId and employeeName", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "PipelineStage.PersonaName", "PipelineStage.EmployeeId, EmployeeName and Duty", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Field, "ProjectProfile.PersonaOverrides", "ProjectProfile.EmployeeOverrides", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Setting, "modelAlerts.thresholds.defaults.persona", "modelAlerts.thresholds.defaults.employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.Setting, "modelAlerts.thresholds.overrides[].persona", "modelAlerts.thresholds.overrides[].employee", "2.0.0", "AG-1.15"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "PersonasClient", "EmployeesClient", "2.0.0", "AG-1.15"),

            // Captain restrictions by persona name become restrictions by duty (AG-1.5).
            Removed(RetiredSurfaceKindEnum.Field, "Captain.AllowedPersonas", "Captain.AllowedDuties", "2.0.0", "AG-1.5"),
            Removed(RetiredSurfaceKindEnum.Field, "Captain.PreferredPersona", "the captain priorities of the employee", "2.0.0", "AG-1.5"),
            Removed(RetiredSurfaceKindEnum.Field, "create_captain.allowedPersonas", "create_captain.allowedDuties", "2.0.0", "AG-1.5"),
            Removed(RetiredSurfaceKindEnum.Field, "update_captain.allowedPersonas", "update_captain.allowedDuties", "2.0.0", "AG-1.5"),
            Removed(RetiredSurfaceKindEnum.Field, "create_captain.preferredPersona", "the captain priorities of the employee", "2.0.0", "AG-1.5"),
            Removed(RetiredSurfaceKindEnum.Field, "update_captain.preferredPersona", "the captain priorities of the employee", "2.0.0", "AG-1.5"),

            // "Escalation" to a more capable captain becomes "tier-up" (AG-1.9, D11).
            Removed(RetiredSurfaceKindEnum.Event, "mission.escalated", "mission.tiered_up", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Event, "mission.stage_escalated_for_time", "mission.stage_tiered_up_for_time", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "model-profile update --escalate-after-resumes", "armada model-profile update --tier-up-after-resumes", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Setting, "maxEscalations", "maxTierUps", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Setting, "escalateOnOpenEndpointBreaker", "tierUpOnOpenEndpointBreaker", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Setting, "modelAlerts.thresholds.defaults.escalationsInARow", "modelAlerts.thresholds.defaults.tierUpsInARow", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Setting, "modelAlerts.thresholds.overrides[].escalationsInARow", "modelAlerts.thresholds.overrides[].tierUpsInARow", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Field, "escalationLadder", "ladder", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Field, "Mission.EscalationCount", "Mission.TierUpCount", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Field, "Mission.EscalatedFromCaptainId", "Mission.TieredUpFromCaptainId", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Field, "Mission.EscalatedFromModel", "Mission.TieredUpFromModel", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Field, "Mission.EscalatedFromLoginId", "Mission.TieredUpFromLoginId", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Field, "Mission.ReworkEscalated", "Mission.ReworkTieredUp", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Field, "mission.attempt_changed:escalationCount", "tierUpCount", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Field, "mission.attempt_changed:escalatedFromCaptainId", "tieredUpFromCaptainId", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Field, "mission.attempt_changed:escalatedFromModel", "tieredUpFromModel", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Field, "mission.changed:escalationCount", "tierUpCount", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Field, "mission.repaired:escalationCount", "tierUpCount", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Field, "mission.repaired:escalatedFromCaptainId", "tieredUpFromCaptainId", "2.0.0", "AG-1.9"),
            Removed(RetiredSurfaceKindEnum.Field, "mission.repaired:escalatedFromModel", "tieredUpFromModel", "2.0.0", "AG-1.9"),

            // Removals announced in 1.x, and names nothing reads (AG-1.16).
            Removed(RetiredSurfaceKindEnum.Field, "Captain.RuntimeOptionsJson.configDirectory", "a Mux runtime login (LoginId)", "2.0.0", "AG-1.16"),
            Removed(RetiredSurfaceKindEnum.Field, "create_captain.muxConfigDirectory", "create_captain.loginId", "2.0.0", "AG-1.16"),
            Removed(RetiredSurfaceKindEnum.Field, "update_captain.muxConfigDirectory", "update_captain.loginId", "2.0.0", "AG-1.16"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "captain add --mux-config-dir", "armada captain add --login", "2.0.0", "AG-1.16"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "captain update --mux-config-dir", "armada captain update --login", "2.0.0", "AG-1.16"),
            Removed(RetiredSurfaceKindEnum.Field, "Voyage.CaptainOverridesJson", "Voyage.CaptainAssignments", "2.0.0", "AG-1.16"),
            Removed(RetiredSurfaceKindEnum.Field, "Voyage.AutoPush", "Voyage.LandingMode", "2.0.0", "AG-1.16"),
            Removed(RetiredSurfaceKindEnum.Field, "Voyage.AutoCreatePullRequests", "Voyage.LandingMode", "2.0.0", "AG-1.16"),
            Removed(RetiredSurfaceKindEnum.Setting, "idleCaptainTimeoutSeconds", "nothing: it had no effect", "2.0.0", "AG-1.16"),
            Removed(RetiredSurfaceKindEnum.Setting, "requireAuthForShutdown", "nothing: shutting down always needs a global admin", "2.0.0", "AG-1.16"),
            Removed(RetiredSurfaceKindEnum.Field, "PromptTemplate agent.launch_prompt", "nothing: no launch read it", "2.0.0", "AG-1.16"),

            // The stored prompt templates and their placeholders, renamed in place by the upgrade (AG-1.13).
            Removed(RetiredSurfaceKindEnum.Field, "PromptTemplate persona.*", "employee.*, with the same rest of the name", "2.0.0", "AG-1.13"),
            Removed(RetiredSurfaceKindEnum.Field, "PromptTemplate ask.system", "executive.system", "2.0.0", "AG-2.13"),
            Removed(RetiredSurfaceKindEnum.Field, "PromptTemplate {MissionPersona}", "{MissionEmployee}", "2.0.0", "AG-1.13"),
            Removed(RetiredSurfaceKindEnum.Field, "PromptTemplate {PersonaPrompt}", "{EmployeePrompt}", "2.0.0", "AG-1.13"),

            // Arguments 1.3.0 stopped honoring and still named in its tools (AG-1.17).
            Removed(RetiredSurfaceKindEnum.Field, "add_vessel.allowConcurrentMissions", "maxParallelVoyages and maxParallelMissionsPerVoyage", "2.0.0", "AG-1.17"),
            Removed(RetiredSurfaceKindEnum.Field, "update_vessel.allowConcurrentMissions", "maxParallelVoyages and maxParallelMissionsPerVoyage", "2.0.0", "AG-1.17"),

            // Paging by page number becomes paging by position (AG-1.19).
            // A field named without a tool, and an option without a command, stand for every tool, request and command.
            Removed(RetiredSurfaceKindEnum.Field, "pageNumber", "skip, or continuationToken", "2.0.0", "AG-1.19"),
            Removed(RetiredSurfaceKindEnum.Field, "pageSize", "maxResults", "2.0.0", "AG-1.19"),
            Removed(RetiredSurfaceKindEnum.Field, "EnumerationResult.TotalPages", "TotalRecords and MaxResults, or ContinuationToken, which is null on the last page", "2.0.0", "AG-1.19"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ArmadaPaging.StreamAsync and ReadAllAsync over page numbers", "the overloads that take a query and follow ContinuationToken", "2.0.0", "AG-1.19"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "--page", "--skip or --continuation-token", "2.0.0", "AG-1.19"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "--page-size", "--max-results", "2.0.0", "AG-1.19"),

            // Ask Armada becomes an executive with conversations (AG-2.32).
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads", "POST /api/v1/conversations", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/enumerate", "POST /api/v1/conversations/enumerate", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/delete/multiple", "POST /api/v1/conversations/delete/multiple", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "GET /api/v1/ask/threads/{id}", "GET /api/v1/conversations/{id}", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "PUT /api/v1/ask/threads/{id}", "PUT /api/v1/conversations/{id}", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "DELETE /api/v1/ask/threads/{id}", "DELETE /api/v1/conversations/{id}", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/messages", "POST /api/v1/conversations/{id}/messages", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/messages/enumerate", "POST /api/v1/conversations/{id}/messages/enumerate", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/messages/{messageId}/tool-calls/enumerate", "POST /api/v1/conversations/{id}/tool-calls/enumerate with messageId", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/turn/tool-calls/enumerate", "POST /api/v1/conversations/{id}/tool-calls/enumerate with the running turnId", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/cancel", "POST /api/v1/conversations/{id}/cancel", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/summarize", "POST /api/v1/conversations/{id}/summarize", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/read", "POST /api/v1/conversations/{id}/read", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/unread", "POST /api/v1/conversations/{id}/unread", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "PUT /api/v1/ask/threads/{id}/cli-permission-policy", "PUT /api/v1/conversations/{id} with CliPermissionPolicy", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/actions", "POST /api/v1/conversations/{id}/actions", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "GET /api/v1/ask/quick-actions", "GET /api/v1/conversations/actions", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/proposals/enumerate", "POST /api/v1/conversations/{id}/proposals/enumerate", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/proposals/{pid}/approve", "POST /api/v1/conversations/{id}/proposals/{pid}/approve", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/proposals/{pid}/reject", "POST /api/v1/conversations/{id}/proposals/{pid}/reject", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/work/enumerate", "POST /api/v1/conversations/{id}/work/enumerate", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "GET /api/v1/ask/threads/{id}/work/{workId}", "GET /api/v1/conversations/{id}/work/{workId}", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/work/{workId}/missions/enumerate", "POST /api/v1/conversations/{id}/work/{workId}/missions/enumerate", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/ask/threads/{id}/work/{workId}/targets/enumerate", "POST /api/v1/conversations/{id}/work/{workId}/targets/enumerate", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "create_ask_thread", "create_conversation", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "get_ask_thread", "get_conversation", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "update_ask_thread", "update_conversation", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "delete_ask_thread", "delete_conversation", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "delete_ask_threads", "delete_conversation, once for each", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_ask_threads", "enumerate with entityType conversations", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_ask_messages", "enumerate with entityType conversation_messages", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_ask_tool_calls", "enumerate with entityType conversation_tool_calls", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_ask_proposals", "enumerate with entityType proposals", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "send_ask_message", "send_conversation_message", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "cancel_ask_turn", "cancel_turn", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "summarize_ask_thread", "summarize_conversation", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "mark_ask_thread_read", "mark_conversation_read", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "approve_ask_proposal", "approve_proposal, with a token that was lent approval", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "reject_ask_proposal", "reject_proposal", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "run_ask_quick_action", "run_conversation_action", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_ask_quick_actions", "the actions named in the description of run_conversation_action", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "get_ask_work", "get_lineage, or GET /api/v1/conversations/{id}/work/{workId}", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_ask_work", "enumerate with entityType lineages", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_ask_work_missions", "get_lineage", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_ask_work_targets", "get_lineage", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Event, "ask.chunk", "conversation.chunk", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Event, "ask.message", "conversation.message", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Event, "ask.thinking", "conversation.thinking", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Event, "ask.thread", "conversation.changed", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Event, "ask.tool", "conversation.tool", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Event, "ask.turn", "turn.changed", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Event, "ask.work", "conversation.work", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Event, "ask.proposal", "proposal.changed", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Setting, "ask", "executives", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Setting, "ask.historyTurns", "executives.historyTurns", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Setting, "ask.narrateMilestones", "executives.narrateMilestones", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Setting, "ask.narrationTimeoutSeconds", "executives.narrationTimeoutSeconds", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Setting, "ask.reportResultsOnCompletion", "executives.reportResultsOnCompletion", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Setting, "ask.trackerIntervalSeconds", "executives.trackerIntervalSeconds", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Setting, "ask.turnTimeoutMinutes", "executives.turnTimeoutMinutes", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Setting, "ask.proposalExpiryMinutes", "nothing: a proposal waits until a person answers it", "2.0.0", "AG-2.21"),
            Removed(RetiredSurfaceKindEnum.Setting, "ask.captainAutoApprove", "permissions.turnDefaultPolicy, or the command policy of the employee", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Setting, "retention.askThreadArchiveAfterDays", "retention.conversationArchiveAfterDays", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Setting, "retention.askThreadDeleteAfterDays", "retention.conversationDeleteAfterDays", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Field, "threadId", "conversationId", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "AskClient", "ConversationsClient and ExecutivesClient, and CaptainsClient.ChatAsync for captain chat", "2.0.0", "AG-2.32"),
            Removed(RetiredSurfaceKindEnum.Tool, "restore", "POST /api/v1/restore from a signed-in session", "2.0.0", "AG-2.4"),

            // Stopping everything became a freeze.
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/captains/stop-all", "POST /api/v1/freezes with Scope Tenant and Cancel", "2.0.0", "AG-2.20"),
            Removed(RetiredSurfaceKindEnum.Tool, "stop_all", "freeze with cancel", "2.0.0", "AG-2.20"),
            Removed(RetiredSurfaceKindEnum.WebSocketCommand, "stop_all", "freeze with Cancel", "2.0.0", "AG-2.20"),
            Removed(RetiredSurfaceKindEnum.CliCommand, "captain stop-all", "armada freeze tenant --cancel", "2.0.0", "AG-2.20"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "CaptainsClient.StopAllAsync", "FreezesClient.CreateAsync", "2.0.0", "AG-2.20"),

            // Automatic approval becomes authority and a command policy (AG-2.14, AG-2.24).
            Removed(RetiredSurfaceKindEnum.Field, "AskThread.AutoApprove", "an authority grant to the executive: POST /api/v1/employees/{id}/authority", "2.0.0", "AG-2.14"),
            Removed(RetiredSurfaceKindEnum.Field, "create_ask_thread.autoApprove", "an authority grant to the executive", "2.0.0", "AG-2.14"),
            Removed(RetiredSurfaceKindEnum.Field, "update_ask_thread.autoApprove", "an authority grant to the executive", "2.0.0", "AG-2.14"),
            Removed(RetiredSurfaceKindEnum.Field, "Captain.RuntimeOptionsJson.autoApprove", "the command policy of the captain or the employee", "2.0.0", "AG-2.24"),
            Removed(RetiredSurfaceKindEnum.Field, "Vessel.AutoApprove", "the command policy of the employee, or a command rule of the vessel", "2.0.0", "AG-2.24"),
            Removed(RetiredSurfaceKindEnum.Field, "add_vessel.autoApprove", "set_employee_cli_permission_policy, or create_cli_permission_rule with scope Vessel", "2.0.0", "AG-2.24"),
            Removed(RetiredSurfaceKindEnum.Field, "update_vessel.autoApprove", "set_employee_cli_permission_policy, or create_cli_permission_rule with scope Vessel", "2.0.0", "AG-2.24"),
            Removed(RetiredSurfaceKindEnum.Field, "update_vessel.clearAutoApprove", "set_employee_cli_permission_policy, or create_cli_permission_rule with scope Vessel", "2.0.0", "AG-2.24"),
            Removed(RetiredSurfaceKindEnum.Field, "create_captain.autoApprove", "set_captain_cli_permission_policy", "2.0.0", "AG-2.24"),
            Removed(RetiredSurfaceKindEnum.Field, "update_captain.autoApprove", "set_captain_cli_permission_policy", "2.0.0", "AG-2.24"),
            Removed(RetiredSurfaceKindEnum.Setting, "permissions.askDefaultPolicy", "permissions.turnDefaultPolicy", "2.0.0", "AG-2.24"),
            Removed(RetiredSurfaceKindEnum.Setting, "permissions.promptTimeoutSeconds", "permissions.promptParkSeconds", "2.0.0", "AG-2.24"),
            Removed(RetiredSurfaceKindEnum.Setting, "permissions.timeoutDecision", "nothing: an unanswered prompt is parked", "2.0.0", "AG-2.24"),

            // Acting without an identity (AG-2.1, AG-2.5, AG-2.6).
            Removed(RetiredSurfaceKindEnum.Setting, "apiKey", "a credential from armada login or armada token create", "2.0.0", "AG-2.6"),
            Removed(RetiredSurfaceKindEnum.Setting, "sessionTokenEncryptionKey", "nothing: sessions are stored rows", "2.0.0", "AG-2.6"),
            Removed(RetiredSurfaceKindEnum.Setting, "allowDefaultCredentialsOnNetwork", "nothing: no default credential exists", "2.0.0", "AG-2.6"),
            Removed(RetiredSurfaceKindEnum.Setting, "isolateCaptainLaunch", "nothing: every captain launch is isolated", "2.0.0", "AG-2.9"),
            Removed(RetiredSurfaceKindEnum.Setting, "mcp.allowUnauthenticatedLoopback", "the harness token armada mcp install writes", "2.0.0", "AG-2.6"),
            Removed(RetiredSurfaceKindEnum.Setting, "mcp.missionScopedTokens", "nothing: every employee run has its own token", "2.0.0", "AG-2.1"),

            // Planning sessions become conversations on a vessel (AG-3.17).
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/planning-sessions", "POST /api/v1/conversations with vesselId", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/planning-sessions/enumerate", "POST /api/v1/conversations/enumerate with vesselId", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "GET /api/v1/planning-sessions/{id}", "GET /api/v1/conversations/{id}", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "DELETE /api/v1/planning-sessions/{id}", "DELETE /api/v1/conversations/{id}", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/planning-sessions/{id}/messages", "POST /api/v1/conversations/{id}/messages", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/planning-sessions/{id}/messages/enumerate", "POST /api/v1/conversations/{id}/messages/enumerate", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/planning-sessions/{id}/stop", "PUT /api/v1/conversations/{id} with Archived", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/planning-sessions/{id}/stop-turn", "POST /api/v1/conversations/{id}/cancel", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/planning-sessions/{id}/summarize", "POST /api/v1/conversations/{id}/summarize", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/planning-sessions/{id}/dispatch", "plan review, for a plan submitted in the conversation", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "create_backlog_planning_session", "create_conversation with vesselId", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "get_backlog_planning_session", "get_conversation", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_backlog_planning_session_messages", "enumerate with entityType conversation_messages", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "dispatch_backlog_planning_session", "dispatch", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "planning-session.changed", "conversation.changed", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "planning-session.created", "conversation.changed", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "planning-session.deleted", "conversation.changed", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "planning-session.stopped", "conversation.changed", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "planning-session.dispatch.created", "voyage.changed", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "planning-session.message.created", "conversation.message", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "planning-session.message.updated", "conversation.message", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "planning-session.summary.created", "conversation.changed", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "planning-session.thinking", "conversation.thinking", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "planning-session.tool", "conversation.tool", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Setting, "planningSessionInactivityTimeoutMinutes", "conversations.readingDockIdleMinutes", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Setting, "planningSessionAbandonmentTimeoutMinutes", "conversations.readingDockIdleMinutes", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Setting, "planningSessionRetentionDays", "the retention of conversations", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "Voyage.SourcePlanningSessionId", "Voyage.SourceConversationId", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "Voyage.SourcePlanningMessageId", "Voyage.SourceMessageId", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "planningSessionIds", "conversationIds", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "create_objective.planningSessionIds", "create_objective.conversationIds", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "update_objective.planningSessionIds", "update_objective.conversationIds", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "PlanningSessionsClient", "ConversationsClient", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "Captain.SupportsPlanningSessions", "any captain can take a conversation turn", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "Captain.PlanningSessionSupportReason", "any captain can take a conversation turn", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "CaptainState Planning", "a conversation turn holds no captain", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "CaptainState Refining", "a conversation turn holds no captain", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "objectives query planningSessionId", "conversationId", "2.0.0", "AG-3.17"),

            // Refinement sessions become conversations on an objective (AG-3.17).
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/objectives/{id}/refinement-sessions", "POST /api/v1/conversations with objectiveId", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/objectives/{id}/refinement-sessions/enumerate", "POST /api/v1/conversations/enumerate with objectiveId", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/backlog/{id}/refinement-sessions", "POST /api/v1/conversations with objectiveId", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/backlog/{id}/refinement-sessions/enumerate", "POST /api/v1/conversations/enumerate with objectiveId", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "GET /api/v1/objective-refinement-sessions/{id}", "GET /api/v1/conversations/{id}", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "DELETE /api/v1/objective-refinement-sessions/{id}", "DELETE /api/v1/conversations/{id}", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/objective-refinement-sessions/{id}/messages", "POST /api/v1/conversations/{id}/messages", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/objective-refinement-sessions/{id}/messages/enumerate", "POST /api/v1/conversations/{id}/messages/enumerate", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/objective-refinement-sessions/{id}/summarize", "POST /api/v1/conversations/{id}/summarize", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/objective-refinement-sessions/{id}/apply", "PUT /api/v1/objectives/{id}", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/objective-refinement-sessions/{id}/stop", "PUT /api/v1/conversations/{id} with Archived", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "create_backlog_refinement_session", "create_conversation with objectiveId", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "get_backlog_refinement_session", "get_conversation", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_backlog_refinement_sessions", "enumerate with entityType conversations", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_backlog_refinement_session_messages", "enumerate with entityType conversation_messages", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "send_backlog_refinement_message", "send_conversation_message", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "summarize_backlog_refinement_session", "summarize_conversation", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "apply_backlog_refinement_summary", "update_objective", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "stop_backlog_refinement_session", "update_conversation", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "objective-refinement-session.applied", "objective.changed", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "objective-refinement-session.changed", "conversation.changed", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "objective-refinement-session.created", "conversation.changed", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "objective-refinement-session.deleted", "conversation.changed", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "objective-refinement-session.stopped", "conversation.changed", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "objective-refinement-session.message.created", "conversation.message", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "objective-refinement-session.message.updated", "conversation.message", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Event, "objective-refinement-session.summary.created", "conversation.changed", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "refinementSessionIds", "conversationIds", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "create_objective.refinementSessionIds", "create_objective.conversationIds", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "update_objective.refinementSessionIds", "update_objective.conversationIds", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.ListRefinementSessionsAsync", "ConversationsClient.EnumerateAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.ListBacklogRefinementSessionsAsync", "ConversationsClient.EnumerateAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.ListRefinementMessagesAsync", "ConversationsClient.EnumerateMessagesAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.CreateRefinementSessionAsync", "ConversationsClient.CreateAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.CreateBacklogRefinementSessionAsync", "ConversationsClient.CreateAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.GetRefinementSessionAsync", "ConversationsClient.GetAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.SendRefinementMessageAsync", "ConversationsClient.SendMessageAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.SummarizeRefinementSessionAsync", "ConversationsClient.SummarizeAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.StopRefinementSessionAsync", "ConversationsClient.UpdateAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.DeleteRefinementSessionAsync", "ConversationsClient.DeleteAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.ApplyRefinementSummaryAsync", "ObjectivesClient.UpdateAsync", "2.0.0", "AG-3.17"),

            // The second name for objectives (AG-3.17).
            Removed(RetiredSurfaceKindEnum.Route, "GET /api/v1/backlog", "POST /api/v1/objectives/enumerate", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/backlog", "POST /api/v1/objectives", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/backlog/enumerate", "POST /api/v1/objectives/enumerate", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/backlog/reorder", "POST /api/v1/objectives/reorder", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "GET /api/v1/backlog/{id}", "GET /api/v1/objectives/{id}", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "PUT /api/v1/backlog/{id}", "PUT /api/v1/objectives/{id}", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Route, "DELETE /api/v1/backlog/{id}", "DELETE /api/v1/objectives/{id}", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "list_backlog", "list_objectives", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "create_backlog_item", "create_objective", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "get_backlog_item", "get_objective", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "update_backlog_item", "update_objective", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "delete_backlog_item", "delete_objective", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Tool, "reorder_backlog_items", "reorder_objectives", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.Field, "enumerate entityType backlog", "entityType objectives", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.ListBacklogAsync", "ObjectivesClient.ListAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.EnumerateBacklogAsync", "ObjectivesClient.EnumerateAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.ReorderBacklogAsync", "ObjectivesClient.ReorderAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.GetBacklogItemAsync", "ObjectivesClient.GetAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.CreateBacklogItemAsync", "ObjectivesClient.CreateAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.UpdateBacklogItemAsync", "ObjectivesClient.UpdateAsync", "2.0.0", "AG-3.17"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "ObjectivesClient.DeleteBacklogItemAsync", "ObjectivesClient.DeleteAsync", "2.0.0", "AG-3.17"),

            // Escalation rules become notification endpoints and Event triggers on the five events (AG-5.17).
            Removed(RetiredSurfaceKindEnum.Setting, "escalationRules", "a notification endpoint (POST /api/v1/notification-endpoints)", "2.0.0", "AG-5.17"),
            Removed(RetiredSurfaceKindEnum.Setting, "escalationRules[].action", "a notification endpoint (POST /api/v1/notification-endpoints)", "2.0.0", "AG-5.17"),
            Removed(RetiredSurfaceKindEnum.Setting, "escalationRules[].cooldownMinutes", "a notification endpoint (POST /api/v1/notification-endpoints)", "2.0.0", "AG-5.17"),
            Removed(RetiredSurfaceKindEnum.Setting, "escalationRules[].enabled", "a notification endpoint (POST /api/v1/notification-endpoints)", "2.0.0", "AG-5.17"),
            Removed(RetiredSurfaceKindEnum.Setting, "escalationRules[].thresholdMinutes", "a notification endpoint (POST /api/v1/notification-endpoints)", "2.0.0", "AG-5.17"),
            Removed(RetiredSurfaceKindEnum.Setting, "escalationRules[].trigger", "a notification endpoint (POST /api/v1/notification-endpoints)", "2.0.0", "AG-5.17"),
            Removed(RetiredSurfaceKindEnum.Setting, "escalationRules[].webhookUrl", "a notification endpoint (POST /api/v1/notification-endpoints)", "2.0.0", "AG-5.17"),

            // Handoff schema version 2 (AG-7.1).
            Removed(RetiredSurfaceKindEnum.Field, "HandoffFinding.Resolved", "the disposition and verification of the finding", "2.0.0", "AG-7.1"),

            // Signals become events and messages (AG-7.18).
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/signals", "POST /api/v1/messages", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Route, "GET /api/v1/signals", "POST /api/v1/events/enumerate", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/signals/enumerate", "POST /api/v1/events/enumerate", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Route, "GET /api/v1/signals/{id}", "GET /api/v1/events/{id}", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Route, "DELETE /api/v1/signals/{id}", "DELETE /api/v1/events/{id}", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Route, "POST /api/v1/signals/delete/multiple", "POST /api/v1/events/delete/multiple", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Route, "PUT /api/v1/signals/{id}/read", "nothing: an event has no read state", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Tool, "send_signal", "send_message", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Tool, "delete_signals", "delete_events", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.WebSocketCommand, "send_signal", "send_message", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.WebSocketCommand, "list_signals", "enumerate with entityType events", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Event, "signal.batch_deleted", "event.batch_deleted", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Field, "enumerate entityType signals", "entityType events", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Field, "enumerate.signalType", "enumerate.eventType", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Field, "enumerate.toCaptainId", "enumerate.captainId", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Field, "enumerate.unreadOnly", "nothing: an event has no read state", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Field, "enumerate.includeMessage", "nothing: an event always carries its message", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.Field, "ArmadaStatus.RecentSignals", "ArmadaStatus.RecentEvents", "2.0.0", "AG-7.18"),
            Removed(RetiredSurfaceKindEnum.SdkMember, "SignalsClient", "EventsClient and MessagesClient", "2.0.0", "AG-7.18"),

            // Secrets left the settings file for the vault (AG-8.3).
            Removed(RetiredSurfaceKindEnum.Setting, "gitHubToken", "the secret settings.github-token in the vault, named by gitHubTokenSecret", "2.0.0", "AG-8.3"),
            Removed(RetiredSurfaceKindEnum.Setting, "push.expoAccessToken", "the secret settings.expo-access-token in the vault, named by push.expoAccessTokenSecret", "2.0.0", "AG-8.3"),
            Removed(RetiredSurfaceKindEnum.Setting, "remoteControl.password", "the secret settings.remote-control-password in the vault, named by remoteControl.passwordSecret", "2.0.0", "AG-8.3"),
            Removed(RetiredSurfaceKindEnum.Setting, "remoteControl.enrollmentToken", "the secret settings.remote-control-enrollment-token in the vault, named by remoteControl.enrollmentTokenSecret", "2.0.0", "AG-8.3"),
            Removed(RetiredSurfaceKindEnum.Setting, "blackBox.storage.s3.accessKey", "the secret settings.black-box-s3-access-key in the vault, named by blackBox.storage.s3.accessKeySecret", "2.0.0", "AG-8.3"),
            Removed(RetiredSurfaceKindEnum.Setting, "blackBox.storage.s3.secretKey", "the secret settings.black-box-s3-secret-key in the vault, named by blackBox.storage.s3.secretKeySecret", "2.0.0", "AG-8.3"),
            Removed(RetiredSurfaceKindEnum.Setting, "blackBox.storage.azureBlob.accessKey", "the secret settings.black-box-azure-access-key in the vault, named by blackBox.storage.azureBlob.accessKeySecret", "2.0.0", "AG-8.3"),
            Removed(RetiredSurfaceKindEnum.Setting, "blackBox.storage.azureBlob.connectionString", "the secret settings.black-box-azure-connection-string in the vault, named by blackBox.storage.azureBlob.connectionStringSecret", "2.0.0", "AG-8.3"),
            Removed(RetiredSurfaceKindEnum.Setting, "blackBox.storage.cifs.password", "the secret settings.black-box-cifs-password in the vault, named by blackBox.storage.cifs.passwordSecret", "2.0.0", "AG-8.3"),
            // The inputs of a workflow profile are references only (AG-8.23).
            Removed(RetiredSurfaceKindEnum.Field, "WorkflowProfile.RequiredSecrets", "WorkflowProfile.RequiredInputs", "2.0.0", "AG-8.23"),
        }.AsReadOnly();

        #endregion

        #region Public-Methods

        /// <summary>
        /// The removed names of a kind that are in effect.
        /// </summary>
        /// <param name="kind">Surface kind.</param>
        /// <returns>The names.</returns>
        public static IReadOnlyCollection<string> Names(RetiredSurfaceKindEnum kind)
        {
            return _Entries.Where(e => e.InEffect && e.Kind == kind).Select(e => e.Name).ToList();
        }

        /// <summary>
        /// Every removed REST route that is in effect, as "METHOD template".
        /// </summary>
        /// <returns>The routes.</returns>
        public static IReadOnlyCollection<string> Routes()
        {
            return Names(RetiredSurfaceKindEnum.Route);
        }

        /// <summary>
        /// Every removed MCP tool that is in effect.
        /// </summary>
        /// <returns>The tool names.</returns>
        public static IReadOnlyCollection<string> Tools()
        {
            return Names(RetiredSurfaceKindEnum.Tool);
        }

        /// <summary>
        /// The entry of a removed name that is in effect, or null. Routes are compared without case, other names
        /// exactly.
        /// </summary>
        /// <param name="kind">Surface kind.</param>
        /// <param name="name">Name.</param>
        /// <returns>The entry, or null.</returns>
        public static RetiredSurfaceEntry? Find(RetiredSurfaceKindEnum kind, string? name)
        {
            if (String.IsNullOrEmpty(name)) return null;
            StringComparison comparison = kind == RetiredSurfaceKindEnum.Route ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            return _Entries.FirstOrDefault(e => e.InEffect && e.Kind == kind && String.Equals(e.Name, name, comparison));
        }

        /// <summary>
        /// The entry of a removed settings key, compared without case, or null.
        /// </summary>
        /// <param name="key">Settings key.</param>
        /// <returns>The entry, or null.</returns>
        public static RetiredSurfaceEntry? FindSetting(string? key)
        {
            if (String.IsNullOrEmpty(key)) return null;
            return _Entries.FirstOrDefault(e => e.InEffect && e.Kind == RetiredSurfaceKindEnum.Setting && String.Equals(e.Name, key, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The entry of an argument removed from an MCP tool, or from every tool, or null. The argument is compared without
        /// case, as the tool handlers bind it.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <param name="argument">Argument name.</param>
        /// <returns>The entry, or null.</returns>
        public static RetiredSurfaceEntry? FindArgument(string? toolName, string? argument)
        {
            if (String.IsNullOrEmpty(toolName) || String.IsNullOrEmpty(argument)) return null;
            return FindField(toolName + "." + argument) ?? FindField(argument);
        }

        /// <summary>
        /// The entry of an argument removed from every MCP tool, or null.
        /// </summary>
        /// <param name="argument">Argument name, compared without case.</param>
        /// <returns>The entry, or null.</returns>
        public static RetiredSurfaceEntry? FindArgument(string? argument)
        {
            return String.IsNullOrEmpty(argument) ? null : FindField(argument);
        }

        /// <summary>
        /// The entry that covers a name of one surface file that a later file lacks, or null: the name itself, an argument
        /// removed from every tool, or an option removed from every command.
        /// </summary>
        /// <param name="kind">Surface kind.</param>
        /// <param name="name">Name as the surface file has it, for example list_fleets.pageSize or "fleet list --page".</param>
        /// <returns>The entry, or null.</returns>
        public static RetiredSurfaceEntry? FindCovering(RetiredSurfaceKindEnum kind, string? name)
        {
            RetiredSurfaceEntry? entry = Find(kind, name);
            if (entry != null || String.IsNullOrEmpty(name)) return entry;
            if (kind == RetiredSurfaceKindEnum.Field && name.Contains('.')) return Find(kind, name.Substring(name.LastIndexOf('.') + 1));
            int option = name.LastIndexOf(" --", StringComparison.Ordinal);
            return kind == RetiredSurfaceKindEnum.CliCommand && option > 0 ? Find(kind, name.Substring(option + 1)) : null;
        }

        /// <summary>
        /// The replacement for a removed REST route template, or null when the route is not removed.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="template">Route template, for example /api/v1/inbox.</param>
        /// <returns>The replacement, or null.</returns>
        public static string? RouteReplacement(string method, string template)
        {
            if (String.IsNullOrEmpty(method) || String.IsNullOrEmpty(template)) return null;
            return Find(RetiredSurfaceKindEnum.Route, method + " " + template)?.Replacement;
        }

        /// <summary>
        /// The replacement for a removed MCP tool, or null when the tool is not removed.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <returns>The replacement, or null.</returns>
        public static string? ToolReplacement(string toolName)
        {
            return Find(RetiredSurfaceKindEnum.Tool, toolName)?.Replacement;
        }

        /// <summary>
        /// Match a concrete request against the removed routes that are in effect. A <c>{name}</c> template segment
        /// matches any one non-empty path segment; a trailing slash is ignored.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="path">Request path without the querystring, for example /api/v1/vessels/vsl_1/branches.</param>
        /// <returns>The entry, or null when the request is not for a removed route.</returns>
        public static RetiredSurfaceEntry? MatchRoute(string? method, string? path)
        {
            return MatchRoute(method, path, _Entries);
        }

        /// <summary>
        /// <see cref="MatchRoute(string, string)"/> against a given list, for tests.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="path">Request path without the querystring.</param>
        /// <param name="entries">Entries to match against.</param>
        /// <returns>The entry, or null.</returns>
        /// <exception cref="ArgumentNullException">entries is null.</exception>
        internal static RetiredSurfaceEntry? MatchRoute(string? method, string? path, IEnumerable<RetiredSurfaceEntry> entries)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            if (String.IsNullOrEmpty(method) || String.IsNullOrEmpty(path)) return null;
            string[] requested = Segments(path);
            foreach (RetiredSurfaceEntry entry in entries)
            {
                if (!entry.InEffect || entry.Kind != RetiredSurfaceKindEnum.Route) continue;
                int space = entry.Name.IndexOf(' ');
                if (!String.Equals(entry.Name.Substring(0, space), method, StringComparison.OrdinalIgnoreCase)) continue;
                string[] template = Segments(entry.Name.Substring(space + 1));
                if (template.Length != requested.Length) continue;
                bool matched = true;
                for (int i = 0; i < template.Length && matched; i++)
                {
                    bool parameter = template[i].StartsWith("{", StringComparison.Ordinal) && template[i].EndsWith("}", StringComparison.Ordinal);
                    if (!parameter && !String.Equals(template[i], requested[i], StringComparison.OrdinalIgnoreCase)) matched = false;
                }

                if (matched) return entry;
            }

            return null;
        }

        /// <summary>
        /// Match an armada command line against the removed commands and options that are in effect.
        /// </summary>
        /// <param name="args">Command line arguments.</param>
        /// <returns>The entry, or null when nothing on the command line was removed.</returns>
        /// <exception cref="ArgumentNullException">args is null.</exception>
        public static RetiredSurfaceEntry? MatchCommandLine(IReadOnlyList<string> args)
        {
            return MatchCommandLine(args, _Entries);
        }

        /// <summary>
        /// Match an armada command line against the entries given. The longest command path wins. An entry such as
        /// "mission create --persona" matches when the command line starts with the path and has the option, written
        /// alone or as --persona=value. An entry that is only an option, such as "--page", matches on every command.
        /// </summary>
        /// <param name="args">Command line arguments.</param>
        /// <param name="entries">Entries to match.</param>
        /// <returns>The entry, or null.</returns>
        /// <exception cref="ArgumentNullException">args or entries is null.</exception>
        public static RetiredSurfaceEntry? MatchCommandLine(IReadOnlyList<string> args, IEnumerable<RetiredSurfaceEntry> entries)
        {
            if (args == null) throw new ArgumentNullException(nameof(args));
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            foreach (RetiredSurfaceEntry entry in entries.Where(e => e.InEffect && e.Kind == RetiredSurfaceKindEnum.CliCommand).OrderByDescending(e => e.Name.Length))
            {
                string[] tokens = entry.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                string[] path = tokens.Where(t => !t.StartsWith("--", StringComparison.Ordinal)).ToArray();
                string? option = tokens.FirstOrDefault(t => t.StartsWith("--", StringComparison.Ordinal));
                if (args.Count < path.Length) continue;
                bool matched = true;
                for (int i = 0; i < path.Length && matched; i++) matched = String.Equals(path[i], args[i], StringComparison.OrdinalIgnoreCase);
                if (!matched) continue;
                if (option == null || args.Skip(path.Length).TakeWhile(a => a != "--").Any(a => a == option || a.StartsWith(option + "=", StringComparison.Ordinal))) return entry;
            }

            return null;
        }

        #endregion

        #region Private-Methods

        private static RetiredSurfaceEntry Removed(RetiredSurfaceKindEnum kind, string name, string replacement, string retiredIn, string item)
        {
            return new RetiredSurfaceEntry(kind, name, replacement, retiredIn, item, true);
        }

        private static RetiredSurfaceEntry Planned(RetiredSurfaceKindEnum kind, string name, string replacement, string item)
        {
            return new RetiredSurfaceEntry(kind, name, replacement, "2.0.0", item, false);
        }

        private static RetiredSurfaceEntry? FindField(string name)
        {
            return _Entries.FirstOrDefault(e => e.InEffect && e.Kind == RetiredSurfaceKindEnum.Field && String.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        private static string[] Segments(string path)
        {
            return path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        }

        #endregion
    }
}
