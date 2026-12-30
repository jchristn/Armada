namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// The single source of truth for what every MCP tool requires: one explicit <see cref="AuthorizationRequirement"/>
    /// per tool name. The Admiral checks it on every tool call (including Ask Armada proposals executed after approval)
    /// against the caller resolved for the MCP request. A tool registered without a declaration here is treated as
    /// <see cref="PermissionLevel.AdminOnly"/> (fail closed) and is reported by <c>AuthorizationCoverageSuite</c>.
    /// Each line also says what the call does (<see cref="ToolActionClassEnum"/>), whether the tool is for people or for runs
    /// only, and the authority an employee needs for it. A tool with no declaration is refused to employees.
    /// When adding a tool, add its line here in the same change.
    /// </summary>
    public static class McpToolAuthorizationRegistry
    {
        #region Private-Members

        private static readonly Dictionary<string, AuthorizationRequirement> _Requirements = new Dictionary<string, AuthorizationRequirement>(StringComparer.Ordinal);
        private static readonly List<string> _Names = new List<string>();

        #endregion

        #region Constructors-and-Factories

        static McpToolAuthorizationRegistry()
        {
            // Reads
            Add("enumerate", "All", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("status", "Status", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_captain_log", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_captain_tools", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_captain", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_captain_first_response", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_captain_stage_speed", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_stage_speed", "Captain", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_check_run", "CheckRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_deployment", "Deployment", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_dock", "Dock", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_fleet", "Fleet", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_harbor", "Harbor", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_harbor_metrics", "Harbor", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_harbor_jobs", "Harbor", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_memory", "Memory", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_merge_entry", "MergeQueue", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_mission_diff", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_mission_log", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_model_endpoint", "ModelEndpoint", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_model_endpoint_first_response", "ModelEndpoint", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_objective", "Objective", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_employee", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_employee_track_record", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_lineage", "Lineage", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_lineage_summary", "Lineage", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_insights", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_attention_summary", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_team_performance", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("compare_revisions", "Insight", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_consult", "Consult", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("explain_guard", "Guard", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_agent_task", "AgentTask", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_escalation", "Escalation", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_dispute", "Dispute", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("preview_freeze", "Freeze", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_organization_tree", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_organization_advice", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("export_manifest", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("preview_manifest", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("preview_stage_resolution", "Pipeline", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("explain_assignment", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("suggest_pipeline", "Pipeline", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_pipeline", "Pipeline", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_playbook", "Playbook", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_prompt_template", "PromptTemplate", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_release", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_runbook_execution", "Runbook", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_runbook", "Runbook", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_vessel", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_workflow_profile", "WorkflowProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("resolve_workflow_profile", "WorkflowProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("preview_workflow_profile", "WorkflowProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            // The conversation service holds a caller to their own conversations, and to reading those shared in their offices.
            Add("get_conversation", "Conversation", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("create_conversation", "Conversation", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("update_conversation", "Conversation", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("delete_conversation", "Conversation", ResourceOperationEnum.Delete, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("create_conversation_folder", "Conversation", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("update_conversation_folder", "Conversation", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("delete_conversation_folder", "Conversation", ResourceOperationEnum.Delete, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("move_conversations", "Conversation", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("send_conversation_message", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("cancel_turn", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("summarize_conversation", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("mark_conversation_read", "Conversation", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("run_conversation_action", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("approve_proposal", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Approve, ToolAudienceEnum.PeopleOnly);
            Add("deny_proposal", "Conversation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Approve, ToolAudienceEnum.PeopleOnly);
            Add("explain_proposal", "Proposal", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("answer_inbox_item", "Inbox", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Approve, ToolAudienceEnum.PeopleOnly);
            Add("snooze_inbox_item", "Inbox", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("list_objectives", "Objective", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_prompt_templates", "PromptTemplate", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("mission_status", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("papercut_summary", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            // RS-6.2: a captain submits its own mission's output; the tool itself requires the mission-scoped token.
            Add("armada_submit_plan", "Mission", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("armada_submit_verdict", "Mission", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("armada_submit_result", "Mission", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("armada_submit_report", "Mission", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("armada_submit_triage", "Mission", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("armada_submit_release", "Mission", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("get_mission_submissions", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("search_memory", "Memory", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("authorize_captain_selection_recovery", "Mission", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("get_captain_selection", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("preview_captain_selection", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("preview_employee_priorities", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_captain_selection_history", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_captain_selection_decision", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_usage_selection_settings", "Server", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly, ToolActionClassEnum.Read);
            Add("update_usage_selection_settings", "Server", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly, ToolActionClassEnum.Administer);
            Add("usage_status", "Usage", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_usage_pricing_status", "Usage", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("capture_captain_usage", "Usage", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("token_usage_summary", "TokenUsage", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("vessel_health", "VesselHealth", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_vessel_dependencies", "VesselHealth", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("voyage_status", "Voyage", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_voyage_blockers", "Voyage", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("voyage_tree", "Voyage", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("vessel_concurrency", "Vessel", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_voyage_progress", "Voyage", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("fleet_action_run_status", "FleetActionRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("evaluate_autoland", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_cli_permission_request", "CliPermission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);

            // Black box prevention, forensics and operations (read-only; BlackBoxInsightService scopes to the caller).
            Add("preview_mission_overlap", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_vessel_reservations", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("lint_mission_brief", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_vessel_blackbox_doctor", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("diff_blackbox_entries", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_blackbox_nearby_successes", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_blackbox_timeline", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_voyage_blackbox_cascade", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_blackbox_recovery_stats", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);

            // CLI tool permissions. The prompt tool is callable only by a captain with its run token and deciding only by a
            // person (checked in the handlers); rule and policy changes need an admin.
            Add("cli_permission_prompt", "CliPermission", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("decide_cli_permission_request", "CliPermission", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Approve, ToolAudienceEnum.PeopleOnly);
            Add("create_cli_permission_rule", "CliPermission", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer, ToolAudienceEnum.PeopleOnly);
            Add("update_cli_permission_rule", "CliPermission", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer, ToolAudienceEnum.PeopleOnly);
            Add("delete_cli_permission_rule", "CliPermission", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer, ToolAudienceEnum.PeopleOnly);
            Add("set_captain_cli_permission_policy", "Captain", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer, ToolAudienceEnum.PeopleOnly);
            Add("set_employee_cli_permission_policy", "Employee", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer, ToolAudienceEnum.PeopleOnly);

            // Stage outcomes and failure-cause rules (tenant scoping, global-rule and built-in-rule writes are checked by StageOutcomeAccessService)
            Add("list_stage_outcomes", "StageOutcome", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("get_stage_outcome", "StageOutcome", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("classify_stage_outcome", "StageOutcome", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("reclassify_stage_outcomes", "StageOutcome", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("get_handoff_artifact", "HandoffArtifact", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_artifact", "Artifact", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_handoff_artifacts", "HandoffArtifact", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("draft_failure_cause_rule", "StageOutcome", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("list_failure_cause_rules", "FailureCauseRule", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("get_failure_cause_rule", "FailureCauseRule", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("create_failure_cause_rule", "FailureCauseRule", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("update_failure_cause_rule", "FailureCauseRule", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("delete_failure_cause_rule", "FailureCauseRule", ResourceOperationEnum.Delete, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            // evaluate_captain covers captains (the service requires a global or tenant admin) and model endpoints (read access
            // for Quick, an admin for Full).
            Add("evaluate_captain", "ModelProbeRun", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("get_model_probe_run", "ModelProbeRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("list_model_probe_runs", "ModelProbeRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("cancel_model_probe_run", "ModelProbeRun", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("get_model_profile", "ModelProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_model_profiles", "ModelProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("update_model_profile", "ModelProfile", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("get_model_scorecard", "ModelProfile", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_model_alerts", "ModelAlert", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_model_alert", "ModelAlert", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("evaluate_model_alerts", "ModelAlert", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("get_model_alert_thresholds", "ModelAlert", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("update_model_alert_thresholds", "ModelAlert", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("apply_model_alert_action", "ModelAlert", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("ignore_model_alert", "ModelAlert", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("get_battery_pack", "BatteryPack", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("read_battery_pack_file", "BatteryPack", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("write_battery_pack_file", "BatteryPack", ResourceOperationEnum.Update, PermissionLevel.AdminOnly, ToolActionClassEnum.Administer);
            Add("delete_battery_pack_file", "BatteryPack", ResourceOperationEnum.Delete, PermissionLevel.AdminOnly, ToolActionClassEnum.Administer);
            Add("create_battery_pack", "BatteryPack", ResourceOperationEnum.Create, PermissionLevel.AdminOnly, ToolActionClassEnum.Administer);
            Add("update_battery_pack_manifest", "BatteryPack", ResourceOperationEnum.Update, PermissionLevel.AdminOnly, ToolActionClassEnum.Administer);
            Add("delete_battery_pack", "BatteryPack", ResourceOperationEnum.Delete, PermissionLevel.AdminOnly, ToolActionClassEnum.Administer);
            Add("validate_battery_pack", "BatteryPack", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("list_battery_packs", "BatteryPack", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("run_battery", "BatteryRun", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("run_reviewer_battery", "BatteryRun", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("get_battery_run", "BatteryRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("list_battery_runs", "BatteryRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("get_mission_attempts", "Mission", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_reliability_summary", "StageOutcome", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("list_gate_reports", "GateReport", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("get_gate_report", "GateReport", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);
            Add("cancel_battery_run", "BatteryRun", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("list_battery_results", "BatteryRun", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.PeopleOnly);

            // Mission and voyage black box (entry visibility is checked by IBlackBoxService: an invisible entry is NotFound;
            // recovery and recommendation steps are authorized as the underlying tool)
            Add("get_blackbox", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("read_blackbox_section", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_blackbox_objects", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("read_blackbox_object", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_blackbox_entries", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("search_blackbox", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_blackbox_notes", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_blackbox_bundle", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_blackbox_hotspots", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_blackbox_fingerprints", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("list_blackbox_resilience_gaps", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_blackbox_retention", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin, ToolActionClassEnum.Read);
            Add("get_blackbox_storage", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.AdminOnly, ToolActionClassEnum.Read);
            Add("annotate_blackbox", "BlackBox", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("resolve_blackbox", "BlackBox", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("run_blackbox_recovery", "BlackBox", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("apply_blackbox_recommendation", "BlackBox", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("pin_blackbox", "BlackBox", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("delete_blackbox_entries", "BlackBox", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("purge_blackbox", "BlackBox", ResourceOperationEnum.Delete, PermissionLevel.AdminOnly, ToolActionClassEnum.Administer);
            Add("run_blackbox_gc", "BlackBox", ResourceOperationEnum.Execute, PermissionLevel.AdminOnly, ToolActionClassEnum.Administer);
            Add("reanalyze_blackbox", "BlackBox", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("get_blackbox_fingerprint_trend", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("export_blackbox_fixture", "BlackBox", ResourceOperationEnum.Read, PermissionLevel.AdminOnly, ToolActionClassEnum.Read);

            // Writes to caller-owned resources (memories, model endpoints, harbors), scoped to the caller in the tool handlers
            Add("put_artifact", "Artifact", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("clean_scratch_workspace", "ScratchWorkspace", ResourceOperationEnum.Delete, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("create_memory", "Memory", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("update_memory", "Memory", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("delete_memory", "Memory", ResourceOperationEnum.Delete, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("create_model_endpoint", "ModelEndpoint", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("duplicate_model_endpoint", "ModelEndpoint", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("update_model_endpoint", "ModelEndpoint", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("delete_model_endpoint", "ModelEndpoint", ResourceOperationEnum.Delete, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("validate_model_endpoint", "ModelEndpoint", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("health_check_model_endpoints", "ModelEndpoint", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("create_harbor", "Harbor", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("update_harbor", "Harbor", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("delete_harbor", "Harbor", ResourceOperationEnum.Delete, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("set_harbor_enabled", "Harbor", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("stop_harbor_job", "Harbor", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);

            // Writes and executions, mirroring the REST routes for the same resources
            Add("add_vessel", "Vessel", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.CreateVessel);
            // scaffold_vessel creates the repository and registers it (AG-6.16).
            Add("scaffold_vessel", "VesselScaffold", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.CreateVessel);
            Add("preview_vessel_scaffold", "VesselScaffold", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("update_vessel", "Vessel", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_vessel", "Vessel", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_vessels", "Vessel", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("update_vessel_context", "Vessel", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("create_fleet", "Fleet", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("update_fleet", "Fleet", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_fleet", "Fleet", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_fleets", "Fleet", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            // Runtime logins: reads follow captain read, writes and host operations follow captain write.
            Add("get_runtime_login", "RuntimeLogin", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_runtime_logins_summary", "RuntimeLogin", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("create_runtime_login", "RuntimeLogin", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("update_runtime_login", "RuntimeLogin", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_runtime_login", "RuntimeLogin", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("verify_runtime_login", "RuntimeLogin", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("get_runtime_login_sign_in", "RuntimeLogin", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("open_runtime_login_terminal", "RuntimeLogin", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("discover_runtime_logins", "RuntimeLogin", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("create_captain", "Captain", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("update_captain", "Captain", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_captain", "Captain", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_captains", "Captain", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("stop_captain", "Captain", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            // FreezeService decides who may freeze and release what.
            Add("freeze", "Freeze", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("unfreeze", "Freeze", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("release_captain", "Captain", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("dispatch", "Voyage", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Dispatch);
            Add("create_mission", "Mission", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Dispatch);
            Add("update_mission", "Mission", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Dispatch);
            Add("cancel_mission", "Mission", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Dispatch);
            Add("restart_mission", "Mission", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Dispatch);
            Add("retry_landing", "Mission", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Land);
            Add("transition_mission_status", "Mission", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("approve_mission_review", "Mission", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Approve, ToolAudienceEnum.PeopleOnly);
            Add("deny_mission_review", "Mission", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Approve, ToolAudienceEnum.PeopleOnly);
            Add("delete_missions", "Mission", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("purge_mission", "Mission", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("cancel_voyage", "Voyage", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Dispatch);
            Add("delete_voyages", "Voyage", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("purge_voyage", "Voyage", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_dock", "Dock", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_docks", "Dock", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("purge_dock", "Dock", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("repair_dock", "Dock", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("unstick_dock", "Dock", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("delete_event", "Event", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_events", "Event", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("enqueue_merge", "MergeQueue", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Land);
            Add("cancel_merge", "MergeQueue", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("delete_merge", "MergeQueue", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("process_merge_entry", "MergeQueue", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Land);
            Add("process_merge_queue", "MergeQueue", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Land);
            Add("purge_merge_entries", "MergeQueue", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("purge_merge_entry", "MergeQueue", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("purge_merge_queue", "MergeQueue", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("create_objective", "Objective", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("update_objective", "Objective", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("delete_objective", "Objective", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("reorder_objectives", "Objective", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("create_playbook", "Playbook", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("update_playbook", "Playbook", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_playbook", "Playbook", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            // Workflow-profile writes match REST: TenantAdmin, with ownership re-checked in WorkflowProfileAccessService
            Add("validate_workflow_profile", "WorkflowProfile", ResourceOperationEnum.Read, PermissionLevel.TenantAdmin, ToolActionClassEnum.Read);
            Add("create_workflow_profile", "WorkflowProfile", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("update_workflow_profile", "WorkflowProfile", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_workflow_profile", "WorkflowProfile", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_workflow_profiles", "WorkflowProfile", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            // Authority of an employee. A person grants it, outside MCP. A manager passes a delegable item down.
            Add("whoami", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.RunsOnly);
            Add("grant_authority", "Employee", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            // SecretFetchService gives a value to the employee it was granted to, in a mission or in a person's turn. The grant is the approval.
            Add("get_secret", "Secret", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.RunsOnly);
            Add("grant_secret", "Secret", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("preview_secret_grant", "Secret", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("revoke_secret_grant", "Secret", ResourceOperationEnum.Delete, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("act_for_team", "Proposal", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("request_authority", "Proposal", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            // Every employee may ask and write; lines, freezes and guards decide whom (ConsultService, AgentMessageService).
            Add("consult_employee", "Consult", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("send_message", "AgentMessage", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            // assign_work dispatches a voyage or a mission under the assigner's Dispatch authority, which AgentTaskService checks.
            Add("assign_work", "AgentTask", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            // Asking changes nothing, so it needs no authority; ConversationQuestionService refuses it outside a conversation.
            Add("ask_user", "ConversationQuestion", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            // ManagerEscalationService and DisputeService let only the holder answer: the manager it waits for, or a signed-in person.
            Add("escalate", "Escalation", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("answer_escalation", "Escalation", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.Holder);
            Add("decide_dispute", "Dispute", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.Holder);
            // FindingService holds each call to the finding's addressee, its author, or a person of the lineage.
            Add("file_finding", "Finding", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("dispose_finding", "Finding", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("verify_finding", "Finding", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("armada_amend_plan", "Finding", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            // cancel_agent_task: AgentTaskService lets whoever asked, or an administrator, cancel. set_employee_exposure only lowers
            // (EmployeeExposureService); raising is the person-only act RaiseExposure and has no tool.
            Add("cancel_agent_task", "AgentTask", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("set_employee_exposure", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Administer, ToolAudienceEnum.PeopleOnly);
            // Inboxes and reports (AG-5.3, AG-5.10): a run reads and acknowledges its own inbox and files reports; the services hold
            // a read to what the caller may see.
            Add("read_incoming", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read, ToolAudienceEnum.RunsOnly);
            Add("ack_incoming_item", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("file_report", "Report", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("get_report", "Report", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            // Notification endpoints (AG-5.11) match REST: tenant admins. No authority covers them, so an executive's call is a proposal.
            Add("create_notification_endpoint", "NotificationEndpoint", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("update_notification_endpoint", "NotificationEndpoint", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_notification_endpoint", "NotificationEndpoint", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("test_notification_endpoint", "NotificationEndpoint", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("create_standing_order", "StandingOrder", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.SetStandingOrders);
            Add("update_standing_order", "StandingOrder", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.SetStandingOrders);
            Add("pause_standing_order", "StandingOrder", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.SetStandingOrders);
            Add("resume_standing_order", "StandingOrder", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.SetStandingOrders);
            Add("wake_standing_order", "StandingOrder", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.SetStandingOrders);
            // OneTimeWakeService holds a run to its own employee. A wake grants nothing: its turn acts under what the employee holds then.
            Add("schedule_wake", "OneTimeWake", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.Holder);
            Add("cancel_wake", "OneTimeWake", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.Holder);
            Add("armada_submit_wake_outcome", "Wake", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("preview_authority", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            // Reading the standing approvals only. Turning one on is a person's act with an elevation, and has no tool.
            Add("list_standing_approvals", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("revoke_authority", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            // Employee, pipeline, and prompt-template writes match REST: any authenticated caller, scoped in the tool handlers
            // (a regular user creates only UserSpecific objects and edits only their own).
            // create_employee stays a person's act; an employee hires through hire_employee under Hire (AG-3.1).
            Add("create_employee", "Employee", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.PeopleOnly);
            Add("hire_employee", "Employee", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Hire);
            Add("preview_hire", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("update_employee", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Retune);
            Add("retire_employee", "Employee", ResourceOperationEnum.Delete, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Retire);
            // The directory and Agent Cards (AG-3.9, AG-3.10): reads that the services hold to what the caller may see, so a
            // read across organizations needs no ReadAcross; a card and a skill are written for employees below the caller.
            Add("find_employees", "Directory", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("get_agent_card", "AgentCard", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("update_agent_card", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Retune);
            // Tool servers (AG-6.10): no authority kind covers these, so an employee's call becomes a proposal.
            Add("post_outward", "OutwardPost", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.PostOutward);
            Add("post_to_chat", "ChatPost", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.UseChat);
            Add("open_dependent_updates", "Propagation", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Dispatch);
            Add("start_release_workflow", "Release", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Publish);
            // Registries and releases (AG-8.9 to AG-8.15). The Publish stage's own tools check the release conditions, Publish
            // authority among them, in PublishStageGate and ReleasePreconditions. Approving a version or a withdrawal has no tool.
            Add("add_registry", "Registry", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("update_registry", "Registry", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("remove_registry", "Registry", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("probe_registry", "Registry", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("check_published", "Registry", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("preview_release", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("propose_version", "Release", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("propose_withdrawal", "Release", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("claim_publish_intent", "Release", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("publish_package", "Release", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act, ToolAudienceEnum.RunsOnly);
            Add("register_tool_server", "ToolServer", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("update_tool_server", "ToolServer", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("remove_tool_server", "ToolServer", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("probe_tool_server", "ToolServer", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("grant_tool_server", "ToolServer", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("revoke_tool_server_grant", "ToolServer", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("create_skill", "Employee", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Retune);
            Add("update_skill", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Retune);
            Add("delete_skill", "Employee", ResourceOperationEnum.Delete, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Retune);
            // Triggers (AG-5.7): no authority kind covers them, so an employee's call becomes a proposal a person approves.
            Add("create_trigger", "Trigger", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("update_trigger", "Trigger", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("delete_trigger", "Trigger", ResourceOperationEnum.Delete, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("test_trigger", "Trigger", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("connect_teams", "TeamConnection", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Retune);
            // Peers and remote employees (AG-4.24): hiring one needs Hire, and refreshing its card ConsultOutside for it.
            // Registering or widening a peer and accepting a changed card are a person's acts, with no tool.
            Add("add_remote_employee", "Employee", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Hire);
            Add("refresh_remote_agent_card", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.ConsultOutside);
            Add("remove_peer", "Peer", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("disconnect_teams", "TeamConnection", ResourceOperationEnum.Delete, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Retune);
            Add("rollback_employee", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Retune);
            // OrganizationManifestService checks each step of an apply as the act it is; a revert takes a signed-in person.
            Add("compose_pipeline", "Pipeline", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.ChoosePipeline);
            Add("apply_manifest", "Employee", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Hire);
            Add("revert_manifest", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Administer, ToolAudienceEnum.PeopleOnly);
            // The company structure: a person moves the built-in employees into it, from Needs You or by hand.
            Add("preview_company_structure", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("adopt_company_structure", "Employee", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer, ToolAudienceEnum.PeopleOnly);
            Add("preview_move", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("move_employee", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Retire);
            Add("preview_retire", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("preview_retune", "Employee", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("set_employee_envelope", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Retune);
            Add("preview_fit", "Plan", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("set_slice_target", "Plan", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.ChooseCaptain);
            Add("retune_employee", "Employee", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Retune);
            Add("start_trial", "Employee", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Act, authority: AuthorityKindEnum.Retune);
            Add("stop_trial", "Trial", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Act);
            Add("get_trial", "Trial", ResourceOperationEnum.Read, PermissionLevel.Authenticated, ToolActionClassEnum.Read);
            Add("create_pipeline", "Pipeline", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("update_pipeline", "Pipeline", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("delete_pipeline", "Pipeline", ResourceOperationEnum.Delete, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("create_prompt_template", "PromptTemplate", ResourceOperationEnum.Create, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("update_prompt_template", "PromptTemplate", ResourceOperationEnum.Update, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("reset_prompt_template", "PromptTemplate", ResourceOperationEnum.Execute, PermissionLevel.Authenticated, ToolActionClassEnum.Administer);
            Add("create_release", "Release", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("create_deployment", "Deployment", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("approve_deployment", "Deployment", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Approve, ToolAudienceEnum.PeopleOnly);
            Add("verify_deployment", "Deployment", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("deny_deployment", "Deployment", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Approve, ToolAudienceEnum.PeopleOnly);
            Add("rollback_deployment", "Deployment", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("start_runbook_execution", "Runbook", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("run_check", "CheckRun", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("retry_check_run", "CheckRun", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("create_fleet_action", "FleetAction", ResourceOperationEnum.Create, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("update_fleet_action", "FleetAction", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("delete_fleet_action", "FleetAction", ResourceOperationEnum.Delete, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("run_fleet_action", "FleetAction", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("cancel_fleet_action_run", "FleetActionRun", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("discover_vessels", "VesselImport", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("import_vessels", "VesselImport", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act, authority: AuthorityKindEnum.CreateVessel);
            Add("categorize_vessel_import", "VesselImport", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("apply_fleet_recommendations", "VesselImport", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);
            Add("evaluate_vessel_health", "VesselHealth", ResourceOperationEnum.Execute, PermissionLevel.TenantAdmin, ToolActionClassEnum.Act);
            Add("set_vessel_health_override", "VesselHealth", ResourceOperationEnum.Update, PermissionLevel.TenantAdmin, ToolActionClassEnum.Administer);

            // Server lifecycle and backup. A restore replaces every user and credential, so it is a person's act on REST.
            Add("backup", "Backup", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly, ToolActionClassEnum.Administer);
            Add("stop_server", "Server", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly, ToolActionClassEnum.Administer);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Every declared tool name, in declaration order.
        /// </summary>
        /// <returns>Declared tool names.</returns>
        public static List<string> GetDeclaredTools()
        {
            return new List<string>(_Names);
        }

        /// <summary>
        /// Look up the requirement declared for a tool.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <param name="requirement">The declared requirement, or null.</param>
        /// <returns>True when a requirement is declared.</returns>
        public static bool TryGet(string toolName, out AuthorizationRequirement? requirement)
        {
            requirement = null;
            if (String.IsNullOrEmpty(toolName)) return false;
            return _Requirements.TryGetValue(toolName, out requirement);
        }

        /// <summary>
        /// The requirement for a tool, or an AdminOnly requirement when the tool is undeclared (fail closed).
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <returns>Requirement.</returns>
        public static AuthorizationRequirement GetOrDefault(string toolName)
        {
            if (TryGet(toolName, out AuthorizationRequirement? requirement) && requirement != null) return requirement;
            return new AuthorizationRequirement("Undeclared", ResourceOperationEnum.Admin, PermissionLevel.AdminOnly);
        }

        #endregion

        #region Private-Methods

        private static void Add(string toolName, string resourceType, ResourceOperationEnum operation, PermissionLevel level, ToolActionClassEnum actionClass, ToolAudienceEnum audience = ToolAudienceEnum.Anyone, AuthorityKindEnum? authority = null)
        {
            if (_Requirements.ContainsKey(toolName)) throw new InvalidOperationException("Duplicate MCP tool authorization declaration: " + toolName);
            _Requirements[toolName] = new AuthorizationRequirement(resourceType, operation, level, PersonOnlyActs.ForTool(toolName), actionClass, audience, authority);
            _Names.Add(toolName);
        }

        #endregion
    }
}
