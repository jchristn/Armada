namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Text.RegularExpressions;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Holds every surface to "Names on every surface" in archive/AGENTS_PLAN.md (AG-1.35). Each iteration adds its rows here when
    /// its surface lands, and a name that has to change is changed in the plan first.
    /// </summary>
    public sealed class NameTableSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.NameTable";

        private static readonly List<NameTableRow> _Rows = new List<NameTableRow>
        {
            new NameTableRow("Employee")
            {
                Word = "employee",
                Routes = new List<string>
                {
                    "POST /api/v1/employees", "POST /api/v1/employees/enumerate", "GET /api/v1/employees/{id}", "GET /api/v1/employees/by-name/{name}",
                    "PUT /api/v1/employees/{id}", "DELETE /api/v1/employees/{id}", "GET /api/v1/employees/{id}/duties", "GET /api/v1/employees/{id}/track-record",
                    "POST /api/v1/captain-selection/employee-priorities/preview", "GET /api/v1/project-profiles/{id}/employee-preview/{employee}"
                },
                Tools = new List<string> { "create_employee", "get_employee", "update_employee", "retire_employee", "preview_employee_priorities", "get_employee_track_record" },
                SocketCommands = new List<string> { "get_employee_by_name", "get_employee_duties", "preview_employee_prompt" },
                EntityTypes = new List<string> { "employees" },
                Commands = new List<string> { "employee list", "employee show", "employee priorities", "employee ladder", "employee stage-time" },
                Client = "EmployeesClient",
                Events = new List<string> { "employee.changed" },
                IdPrefix = "emp_"
            },
            new NameTableRow("Revision")
            {
                Word = "employee",
                Routes = new List<string> { "POST /api/v1/employees/{id}/revisions/enumerate", "GET /api/v1/employees/{id}/revisions/{number}", "GET /api/v1/employees/{id}/revisions/{number}/effect", "POST /api/v1/employees/{id}/revisions/{number}/rollback" },
                Tools = new List<string> { "rollback_employee" },
                SocketCommands = new List<string> { "get_employee_revision", "get_employee_revision_effect" },
                EntityTypes = new List<string> { "employee_revisions" },
                Commands = new List<string> { "employee revisions", "employee rollback" },
                Client = "EmployeesClient",
                Events = new List<string> { "employee.changed" },
                IdPrefix = "erv_"
            },
            new NameTableRow("Tree operations")
            {
                Word = "employee",
                Routes = new List<string>
                {
                    "POST /api/v1/employees/{id}/move/preview", "POST /api/v1/employees/{id}/move", "POST /api/v1/employees/{id}/retire/preview",
                    "POST /api/v1/employees/{id}/retire", "POST /api/v1/employees/{id}/restore"
                },
                Tools = new List<string> { "move_employee", "preview_move", "preview_retire" },
                SocketCommands = new List<string> { "restore_employee" },
                Commands = new List<string> { "employee move", "employee retire", "employee restore" },
                Client = "EmployeesClient"
            },
            new NameTableRow("Retune")
            {
                Word = "employee",
                Routes = new List<string>
                {
                    "POST /api/v1/employees/{id}/retune", "POST /api/v1/employees/{id}/retune/preview", "GET /api/v1/employees/{id}/locks",
                    "PUT /api/v1/employees/{id}/locks", "DELETE /api/v1/employees/{id}/locks"
                },
                Tools = new List<string> { "retune_employee", "preview_retune" },
                SocketCommands = new List<string> { "get_employee_locks", "lock_employee", "unlock_employee" },
                Commands = new List<string> { "employee retune", "employee lock", "employee unlock" },
                Client = "RetuneClient",
                Events = new List<string> { "employee.retuned" }
            },
            new NameTableRow("Envelope and fit")
            {
                Word = "employee",
                Routes = new List<string>
                {
                    "GET /api/v1/employees/{id}/envelopes", "PUT /api/v1/employees/{id}/envelopes", "POST /api/v1/plans/fit/preview",
                    "GET /api/v1/plans/{id}/fit", "PUT /api/v1/plans/{id}/slices/{n}/target"
                },
                Tools = new List<string> { "preview_fit", "set_slice_target", "set_employee_envelope" },
                SocketCommands = new List<string> { "get_employee_envelopes", "set_employee_envelope", "preview_fit", "get_plan_fit", "set_slice_target" },
                Commands = new List<string> { "employee envelope show", "employee envelope set", "plan fit" },
                Client = "EnvelopesClient",
                Events = new List<string> { "plan.fit" }
            },
            new NameTableRow("Trial")
            {
                Word = "trial",
                Routes = new List<string>
                {
                    "POST /api/v1/employees/{id}/trials", "POST /api/v1/trials/enumerate", "GET /api/v1/trials/{id}", "POST /api/v1/trials/{id}/stop",
                    "GET /api/v1/evaluation-sets", "PUT /api/v1/evaluation-sets/{packId}", "DELETE /api/v1/evaluation-sets/{packId}"
                },
                Tools = new List<string> { "start_trial", "stop_trial", "get_trial" },
                SocketCommands = new List<string> { "list_evaluation_sets", "approve_evaluation_set", "withdraw_evaluation_set" },
                EntityTypes = new List<string> { "trials" },
                Commands = new List<string> { "trial list", "trial show", "trial start", "trial stop" },
                Client = "RetuneClient",
                Events = new List<string> { "trial.changed" },
                IdPrefix = "trl_"
            },
            new NameTableRow("Employee memory")
            {
                Word = "employee",
                Routes = new List<string>
                {
                    "GET /api/v1/employees/{id}/memory", "POST /api/v1/employees/{id}/memory/enumerate", "POST /api/v1/employees/{id}/memory",
                    "GET /api/v1/employees/{id}/memory/{memoryId}",
                    "PUT /api/v1/employees/{id}/memory/{memoryId}", "DELETE /api/v1/employees/{id}/memory/{memoryId}"
                },
                Tools = new List<string> { "get_memory", "create_memory", "update_memory", "delete_memory" },
                SocketCommands = new List<string> { "list_employee_memory", "create_employee_note", "get_employee_note", "update_employee_note", "delete_employee_note" },
                Commands = new List<string>
                {
                    "employee memory list", "employee memory show", "employee memory add", "employee memory update", "employee memory pin",
                    "employee memory unpin", "employee memory remove"
                },
                Client = "MemoriesClient",
                IdPrefix = "mem_"
            },
            new NameTableRow("Lineage")
            {
                Word = "lineage",
                Routes = new List<string> { "POST /api/v1/lineages/enumerate", "GET /api/v1/lineages/{id}", "GET /api/v1/lineages/{id}/retrospective", "GET /api/v1/lineages/{id}/summary", "GET /api/v1/lineages/{id}/timeline", "POST /api/v1/lineages/{id}/timeline/enumerate", "POST /api/v1/lineages/{id}/close" },
                Tools = new List<string> { "get_lineage", "get_lineage_summary" },
                SocketCommands = new List<string> { "close_lineage", "get_lineage_retrospective", "get_lineage_summary", "list_lineage_timeline" },
                EntityTypes = new List<string> { "lineages" },
                Commands = new List<string> { "lineage list", "lineage show", "lineage retro" },
                Client = "LineagesClient",
                Events = new List<string> { "lineage.changed" },
                IdPrefix = "lin_"
            },
            new NameTableRow("Insight")
            {
                Word = "insights",
                Routes = new List<string>
                {
                    "GET /api/v1/insights/attention",
                    "GET /api/v1/insights/organization",
                    "GET /api/v1/insights/people",
                    "GET /api/v1/insights/feedback",
                    "GET /api/v1/insights/escalations",
                    "GET /api/v1/insights/guards",
                    "GET /api/v1/insights/wakes",
                    "GET /api/v1/insights/a2a",
                    "GET /api/v1/insights/publishing",
                    "GET /api/v1/insights/capacity",
                    "GET /api/v1/insights/cost",
                    "GET /api/v1/insights/definitions", "GET /api/v1/insights/status", "GET /api/v1/insights/{view}/export", "POST /api/v1/insights/rollup", "PUT /api/v1/insights/time-zone"
                },
                Tools = new List<string> { "get_insights", "get_attention_summary", "get_team_performance", "compare_revisions" },
                SocketCommands = new List<string>
                {
                    "get_insights_attention",
                    "get_insights_organization",
                    "get_insights_people",
                    "get_insights_feedback",
                    "get_insights_escalations",
                    "get_insights_guards",
                    "get_insights_wakes",
                    "get_insights_a2a",
                    "get_insights_publishing",
                    "get_insights_capacity",
                    "get_insights_cost",
                    "get_insights_definitions", "get_insights_status", "roll_up_insights", "set_insights_time_zone"
                },
                Commands = new List<string> { "insights attention", "insights organization", "insights people", "insights feedback", "insights escalations", "insights guards", "insights wakes", "insights a2a", "insights publishing", "insights capacity", "insights cost", "insights status", "insights rollup", "insights time-zone", "usage" },
                Client = "InsightsClient",
                IdPrefix = "rlp_"
            },
            new NameTableRow("Task")
            {
                Word = "agent_task",
                Routes = new List<string> { "POST /api/v1/agent-tasks/enumerate", "POST /api/v1/agent-tasks", "GET /api/v1/agent-tasks/{id}", "POST /api/v1/agent-tasks/{id}/cancel" },
                Tools = new List<string> { "assign_work", "get_agent_task", "cancel_agent_task" },
                SocketCommands = new List<string> { "create_agent_task" },
                EntityTypes = new List<string> { "agent_tasks" },
                Client = "AgentTasksClient",
                Events = new List<string> { "task.changed" },
                IdPrefix = "tsk_"
            },
            new NameTableRow("Consult")
            {
                Word = "consult",
                Routes = new List<string> { "POST /api/v1/consults/enumerate", "GET /api/v1/consults/{id}" },
                Tools = new List<string> { "consult_employee", "get_consult" },
                EntityTypes = new List<string> { "consults" },
                Commands = new List<string> { "consult list", "consult show" },
                Client = "ConsultsClient",
                Events = new List<string> { "consult.changed" },
                IdPrefix = "cns_"
            },
            new NameTableRow("Message")
            {
                Word = "message-thread",
                Routes = new List<string> { "POST /api/v1/messages", "POST /api/v1/messages/enumerate", "POST /api/v1/message-threads/enumerate", "GET /api/v1/message-threads/{id}" },
                Tools = new List<string> { "send_message" },
                SocketCommands = new List<string> { "get_message_thread" },
                EntityTypes = new List<string> { "messages", "message_threads" },
                Commands = new List<string> { "message send", "message thread" },
                Client = "MessagesClient",
                Events = new List<string> { "message.sent" },
                IdPrefix = "emg_"
            },
            new NameTableRow("Escalation")
            {
                Word = "escalation",
                Routes = new List<string> { "POST /api/v1/escalations/enumerate", "GET /api/v1/escalations/{id}", "POST /api/v1/escalations/{id}/answer", "POST /api/v1/escalations/{id}/pass-up" },
                Tools = new List<string> { "escalate", "get_escalation", "answer_escalation" },
                SocketCommands = new List<string> { "pass_up_escalation" },
                EntityTypes = new List<string> { "escalations" },
                Commands = new List<string> { "escalation list", "escalation answer" },
                Client = "EscalationsClient",
                Events = new List<string> { "escalation.changed" },
                IdPrefix = "esc_"
            },
            new NameTableRow("Dispute")
            {
                Word = "dispute",
                Routes = new List<string> { "POST /api/v1/disputes/enumerate", "GET /api/v1/disputes/{id}", "POST /api/v1/disputes/{id}/decide" },
                Tools = new List<string> { "get_dispute", "decide_dispute" },
                EntityTypes = new List<string> { "disputes" },
                Commands = new List<string> { "dispute list", "dispute decide" },
                Client = "DisputesClient",
                Events = new List<string> { "dispute.changed" }
            },
            new NameTableRow("Finding")
            {
                Word = "finding",
                Routes = new List<string> { "POST /api/v1/findings/enumerate", "GET /api/v1/findings/{id}", "POST /api/v1/findings/{id}/dispose", "POST /api/v1/findings/{id}/verify", "POST /api/v1/findings/{id}/reopen" },
                Tools = new List<string> { "file_finding", "dispose_finding", "verify_finding" },
                SocketCommands = new List<string> { "get_finding", "reopen_finding" },
                EntityTypes = new List<string> { "findings" },
                Commands = new List<string> { "finding list", "finding show", "finding dispose", "finding verify" },
                Client = "FindingsClient",
                Events = new List<string> { "finding.changed" },
                IdPrefix = "fnd_"
            },
            new NameTableRow("A2A exposure")
            {
                Word = "employee",
                Routes = new List<string> { "PUT /api/v1/employees/{id}/exposure" },
                Tools = new List<string> { "set_employee_exposure" },
                Commands = new List<string> { "employee expose" },
                Client = "A2AManagementClient"
            },
            new NameTableRow("A2A")
            {
                Word = "a2a",
                Routes = new List<string> { "GET /api/v1/a2a/signing-keys", "POST /api/v1/a2a/signing-keys/rotate" },
                SocketCommands = new List<string> { "list_a2a_signing_keys", "rotate_a2a_signing_key" },
                Commands = new List<string> { "a2a agent-card", "a2a directory", "a2a send", "a2a tasks" },
                Client = "A2AManagementClient",
                IdPrefix = "csk_"
            },
            new NameTableRow("Fan-out")
            {
                Tools = new List<string> { "assign_work" },
                IdPrefix = "tfo_"
            },
            new NameTableRow("Vessel scaffold")
            {
                Word = "scaffold",
                Routes = new List<string> { "POST /api/v1/vessels/scaffold", "POST /api/v1/vessels/scaffold/preview" },
                Tools = new List<string> { "scaffold_vessel", "preview_vessel_scaffold" },
                Client = "VesselsClient",
                IdPrefix = "vsf_"
            },
            new NameTableRow("Standing order")
            {
                Word = "standing_order",
                Routes = new List<string>
                {
                    "POST /api/v1/standing-orders", "POST /api/v1/standing-orders/enumerate", "GET /api/v1/standing-orders/{id}", "PUT /api/v1/standing-orders/{id}",
                    "POST /api/v1/standing-orders/{id}/pause", "POST /api/v1/standing-orders/{id}/resume", "POST /api/v1/standing-orders/{id}/wake",
                    "POST /api/v1/standing-orders/{id}/revisions/enumerate"
                },
                Tools = new List<string> { "create_standing_order", "update_standing_order", "pause_standing_order", "resume_standing_order", "wake_standing_order" },
                SocketCommands = new List<string> { "get_standing_order", "enumerate_standing_order_revisions" },
                EntityTypes = new List<string> { "standing_orders" },
                Commands = new List<string> { "order list", "order show", "order create", "order update", "order pause", "order resume", "order wake" },
                Client = "StandingOrdersClient",
                Events = new List<string> { "wake.changed" },
                IdPrefix = "sor_"
            },
            new NameTableRow("Wake")
            {
                Word = "wake",
                Routes = new List<string> { "POST /api/v1/wakes/enumerate", "GET /api/v1/wakes/{id}", "POST /api/v1/wakes", "POST /api/v1/wakes/{id}/cancel", "GET /api/v1/employees/{id}/next-wake" },
                // Waking an order is a verb of both concepts.
                Tools = new List<string> { "armada_submit_wake_outcome", "wake_standing_order", "schedule_wake", "cancel_wake" },
                SocketCommands = new List<string> { "get_wake", "get_next_wake" },
                EntityTypes = new List<string> { "wakes" },
                Commands = new List<string> { "wake list", "wake show", "wake schedule", "wake cancel" },
                Client = "WakesClient",
                Events = new List<string> { "wake.changed" },
                IdPrefix = "wak_"
            },
            new NameTableRow("Freeze")
            {
                Word = "freeze",
                Routes = new List<string> { "POST /api/v1/freezes", "POST /api/v1/freezes/preview", "POST /api/v1/freezes/enumerate", "GET /api/v1/freezes/{id}", "POST /api/v1/freezes/{id}/release" },
                Tools = new List<string> { "freeze", "preview_freeze", "unfreeze" },
                SocketCommands = new List<string> { "get_freeze" },
                EntityTypes = new List<string> { "freezes" },
                Commands = new List<string> { "freeze list", "freeze tenant", "freeze server", "freeze employee", "freeze subtree", "freeze lineage", "unfreeze" },
                Client = "FreezesClient",
                Events = new List<string> { "freeze.changed" },
                IdPrefix = "frz_"
            },
            new NameTableRow("Guard")
            {
                Word = "guard",
                Routes = new List<string> { "GET /api/v1/guards", "PUT /api/v1/guards", "DELETE /api/v1/guards/{setting}", "GET /api/v1/guards/effective", "POST /api/v1/guards/events/enumerate" },
                Tools = new List<string> { "explain_guard" },
                SocketCommands = new List<string> { "get_guards", "set_guard", "clear_guard" },
                EntityTypes = new List<string> { "guard_events" },
                Commands = new List<string> { "guard show", "guard set", "guard events", "guard explain" },
                Client = "GuardsClient",
                Events = new List<string> { "guard.tripped" },
                IdPrefix = "gev_"
            },
            new NameTableRow("Budget")
            {
                Word = "budget",
                Routes = new List<string> { "POST /api/v1/budgets", "POST /api/v1/budgets/enumerate", "GET /api/v1/budgets/{id}", "DELETE /api/v1/budgets/{id}" },
                SocketCommands = new List<string> { "set_budget", "get_budget", "clear_budget" },
                EntityTypes = new List<string> { "budgets" },
                Commands = new List<string> { "budget list", "budget set", "budget clear" },
                Client = "BudgetsClient",
                // Shipped in 1.7.0 for the time budget of a stage, which is another thing; the name stays.
                Events = new List<string> { "mission.stage_over_budget", "budget.changed" },
                IdPrefix = "bdg_"
            },
            new NameTableRow("Hiring")
            {
                Word = "employee",
                Routes = new List<string>
                {
                    "POST /api/v1/employees/hire", "POST /api/v1/employees/hire/preview", "POST /api/v1/hire-requests/enumerate", "GET /api/v1/hire-requests/{id}",
                    "POST /api/v1/hire-requests/{id}/approve", "POST /api/v1/hire-requests/{id}/deny"
                },
                Tools = new List<string> { "hire_employee", "preview_hire" },
                SocketCommands = new List<string> { "get_hire_request", "approve_hire_request", "deny_hire_request" },
                EntityTypes = new List<string> { "hire_requests" },
                Commands = new List<string> { "employee hire" },
                Client = "HiringClient",
                Events = new List<string> { "employee.hired" }
            },
            new NameTableRow("Template")
            {
                Word = "employee",
                Routes = new List<string>
                {
                    "POST /api/v1/employee-templates", "POST /api/v1/employee-templates/enumerate", "POST /api/v1/employee-templates/import",
                    "GET /api/v1/employee-templates/library", "POST /api/v1/employee-templates/library/enumerate", "GET /api/v1/employee-templates/library/{name}",
                    "GET /api/v1/employee-templates/{id}", "PUT /api/v1/employee-templates/{id}", "DELETE /api/v1/employee-templates/{id}"
                },
                SocketCommands = new List<string>
                {
                    "create_employee_template", "import_employee_template", "get_employee_template", "update_employee_template", "delete_employee_template",
                    "list_employee_template_library", "get_employee_template_library_entry"
                },
                EntityTypes = new List<string> { "employee_templates", "employee_template_library" },
                Commands = new List<string> { "employee-template list", "employee-template show", "employee-template import", "employee-template library" },
                Client = "EmployeeTemplatesClient",
                IdPrefix = "etp_"
            },
            new NameTableRow("Executive")
            {
                Word = "executive",
                Routes = new List<string>
                {
                    "GET /api/v1/executives/templates", "POST /api/v1/executives/preview", "POST /api/v1/executives", "POST /api/v1/executives/enumerate",
                    "GET /api/v1/executives/{id}", "PUT /api/v1/executives/{id}", "DELETE /api/v1/executives/{id}",
                    "POST /api/v1/executives/{id}/members/enumerate", "PUT /api/v1/executives/{id}/members/{userId}", "DELETE /api/v1/executives/{id}/members/{userId}",
                    "GET /api/v1/executives/{id}/readiness"
                },
                SocketCommands = new List<string> { "list_executives", "list_executive_templates", "preview_executive", "create_executive", "get_executive", "update_executive", "retire_executive", "get_executive_readiness" },
                EntityTypes = new List<string> { "executives" },
                Tools = new List<string> { "whoami" },
                Commands = new List<string>
                {
                    "executive create", "executive list", "executive show", "executive retire", "executive conversations", "executive say", "executive members list", "executive members add",
                    "executive members remove"
                },
                Client = "ExecutivesClient"
            },
            new NameTableRow("Conversation and turn")
            {
                Routes = new List<string> { "POST /api/v1/conversations", "POST /api/v1/conversations/enumerate", "POST /api/v1/conversations/{id}/messages", "POST /api/v1/conversations/{id}/cancel" },
                Tools = new List<string> { "create_conversation", "send_conversation_message", "cancel_turn" },
                EntityTypes = new List<string> { "conversations" },
                Commands = new List<string> { "employee say" },
                Client = "ConversationsClient",
                Events = new List<string> { "conversation.changed", "turn.changed" }
            },
            new NameTableRow("Conversation folder")
            {
                Word = "conversation-folder",
                Routes = new List<string>
                {
                    "POST /api/v1/conversation-folders", "POST /api/v1/conversation-folders/enumerate", "GET /api/v1/conversation-folders/{id}",
                    "PUT /api/v1/conversation-folders/{id}", "DELETE /api/v1/conversation-folders/{id}"
                },
                Tools = new List<string> { "create_conversation_folder", "update_conversation_folder", "delete_conversation_folder", "move_conversations" },
                SocketCommands = new List<string> { "list_conversation_folders", "get_conversation_folder" },
                EntityTypes = new List<string> { "conversation_folders" },
                Commands = new List<string> { "executive folders list", "executive folders create", "executive folders update", "executive folders move", "executive folders delete" },
                Client = "ConversationFoldersClient",
                Events = new List<string> { "conversation.folders.changed" },
                IdPrefix = "cfl_"
            },
            new NameTableRow("Organization tree")
            {
                Word = "organization",
                Routes = new List<string> { "GET /api/v1/organization/tree", "GET /api/v1/organization/tree/{id}", "GET /api/v1/organization/advice", "POST /api/v1/organization/advice/enumerate", "GET /api/v1/organization/company-structure", "POST /api/v1/organization/company-structure/adopt" },
                Tools = new List<string> { "get_organization_tree", "get_organization_advice", "preview_company_structure", "adopt_company_structure" },
                SocketCommands = new List<string> { "list_organization_advice" },
                Commands = new List<string> { "org tree", "org advice", "org adopt-company" },
                Client = "OrganizationClient"
            },
            // No word and no commands: "pipeline" and "mission" name 1.x surfaces this table does not list. Services.HelmRouting runs the commands.
            // "Envelope and fit": the routes and tools of envelopes and the fit check join this row with them.
            new NameTableRow("Choices and composed pipelines")
            {
                Routes = new List<string> { "GET /api/v1/missions/{id}/assignment", "POST /api/v1/pipelines/compose", "POST /api/v1/pipelines/suggest" },
                SocketCommands = new List<string> { "explain_assignment", "compose_pipeline", "suggest_pipeline" },
                Tools = new List<string> { "explain_assignment", "compose_pipeline", "suggest_pipeline" },
                Client = "PipelinesClient"
            },
            new NameTableRow("Agent Card and directory")
            {
                Word = "employee",
                Routes = new List<string> { "GET /api/v1/employees/{id}/agent-card", "PUT /api/v1/employees/{id}/agent-card", "GET /api/v1/employees/{id}/agent-card/lint" },
                Tools = new List<string> { "get_agent_card", "update_agent_card" },
                SocketCommands = new List<string> { "lint_agent_card" },
                Commands = new List<string> { "employee agent-card show", "employee agent-card set", "employee agent-card lint" },
                Client = "AgentCardsClient"
            },
            new NameTableRow("Directory")
            {
                Word = "employee",
                Routes = new List<string> { "GET /api/v1/directory" },
                Tools = new List<string> { "find_employees" },
                Commands = new List<string> { "directory search" },
                Client = "DirectoryClient"
            },
            new NameTableRow("Skill of an employee")
            {
                Word = "employee",
                Routes = new List<string> { "GET /api/v1/employees/{id}/skills", "PUT /api/v1/employees/{id}/skills" },
                Tools = new List<string> { "create_skill", "update_skill", "delete_skill" },
                SocketCommands = new List<string> { "get_employee_skills", "set_employee_skills" },
                Client = "SkillsClient"
            },
            new NameTableRow("Team connection")
            {
                Word = "team-connection",
                Routes = new List<string> { "POST /api/v1/team-connections", "POST /api/v1/team-connections/enumerate", "GET /api/v1/team-connections/{id}", "DELETE /api/v1/team-connections/{id}" },
                Tools = new List<string> { "connect_teams", "disconnect_teams" },
                SocketCommands = new List<string> { "get_team_connection" },
                EntityTypes = new List<string> { "team_connections" },
                Commands = new List<string> { "org connect", "org disconnect" },
                Client = "OrganizationClient",
                IdPrefix = "tcn_"
            },
            new NameTableRow("Secret")
            {
                Word = "secret",
                Routes = new List<string> { "GET /api/v1/secrets", "POST /api/v1/secrets", "POST /api/v1/secrets/enumerate", "GET /api/v1/secrets/{id}", "PUT /api/v1/secrets/{id}", "DELETE /api/v1/secrets/{id}", "POST /api/v1/secrets/{id}/reveal", "POST /api/v1/vault/rotate-key" },
                SocketCommands = new List<string> { "list_secrets", "create_secret", "get_secret", "update_secret", "delete_secret", "reveal_secret", "rotate_master_key" },
                EntityTypes = new List<string> { "secrets" },
                Commands = new List<string> { "secret add", "secret replace", "secret list", "secret remove", "secret reveal", "secret reveals", "secret rotate-key" },
                Client = "SecretsClient",
                Events = new List<string> { "secret.revealed", "secret.expiring" },
                IdPrefix = "sec_"
            },
            new NameTableRow("Secret grant")
            {
                Word = "secret",
                Routes = new List<string> { "GET /api/v1/secret-grants", "POST /api/v1/secret-grants", "POST /api/v1/secret-grants/enumerate", "POST /api/v1/secret-grants/preview", "GET /api/v1/secret-grants/{id}", "DELETE /api/v1/secret-grants/{id}" },
                Tools = new List<string> { "get_secret", "grant_secret", "preview_secret_grant", "revoke_secret_grant" },
                SocketCommands = new List<string> { "list_secret_grants", "grant_secret", "preview_secret_grant", "get_secret_grant", "revoke_secret_grant" },
                EntityTypes = new List<string> { "secret_grants" },
                Commands = new List<string> { "secret grant", "secret grants", "secret revoke" },
                Client = "SecretGrantsClient",
                Events = new List<string> { "secret.granted", "secret.grant_revoked", "secret.withheld" },
                IdPrefix = "sgr_"
            },
            new NameTableRow("Secret use")
            {
                Word = "secret",
                Routes = new List<string> { "GET /api/v1/secret-uses", "POST /api/v1/secret-uses/enumerate" },
                SocketCommands = new List<string> { "list_secret_uses" },
                EntityTypes = new List<string> { "secret_uses" },
                Commands = new List<string> { "secret uses" },
                Client = "SecretGrantsClient",
                IdPrefix = "sus_"
            },
            new NameTableRow("Artifact")
            {
                Word = "artifact",
                Routes = new List<string> { "GET /api/v1/artifacts", "POST /api/v1/artifacts", "POST /api/v1/artifacts/enumerate", "GET /api/v1/artifacts/{id}", "GET /api/v1/artifacts/{id}/content", "POST /api/v1/artifacts/{id}/attachments", "DELETE /api/v1/artifacts/{id}" },
                Tools = new List<string> { "put_artifact", "get_artifact" },
                SocketCommands = new List<string> { "list_artifacts", "get_artifact", "attach_artifact", "delete_artifact" },
                EntityTypes = new List<string> { "artifacts" },
                Commands = new List<string> { "artifact get", "artifact list", "artifact put" },
                Client = "ArtifactsClient",
                Events = new List<string> { "artifact.created" },
                IdPrefix = "atf_"
            },
            new NameTableRow("Handoff artifact")
            {
                Word = "artifact",
                Routes = new List<string> { "GET /api/v1/missions/{id}/handoff-artifacts", "POST /api/v1/missions/{id}/handoff-artifacts/enumerate", "GET /api/v1/handoff-artifacts/{id}" },
                Tools = new List<string> { "get_handoff_artifact", "list_handoff_artifacts" }
            },
            new NameTableRow("Scratch workspace")
            {
                Word = "scratch-workspace",
                Routes = new List<string> { "GET /api/v1/scratch-workspaces", "POST /api/v1/scratch-workspaces/enumerate", "GET /api/v1/scratch-workspaces/{id}", "POST /api/v1/scratch-workspaces/{id}/clean" },
                Tools = new List<string> { "clean_scratch_workspace" },
                SocketCommands = new List<string> { "list_scratch_workspaces", "get_scratch_workspace", "clean_scratch_workspace" },
                EntityTypes = new List<string> { "scratch_workspaces" },
                Commands = new List<string> { "scratch clean", "scratch list", "scratch show" },
                Client = "ScratchWorkspacesClient",
                IdPrefix = "swk_"
            },
            new NameTableRow("Tool server")
            {
                Word = "tool-server",
                Routes = new List<string> { "GET /api/v1/tool-servers", "POST /api/v1/tool-servers", "POST /api/v1/tool-servers/enumerate", "GET /api/v1/tool-servers/{id}", "PUT /api/v1/tool-servers/{id}", "DELETE /api/v1/tool-servers/{id}", "POST /api/v1/tool-servers/{id}/probe" },
                Tools = new List<string> { "register_tool_server", "update_tool_server", "remove_tool_server", "probe_tool_server" },
                SocketCommands = new List<string> { "list_tool_servers", "get_tool_server" },
                EntityTypes = new List<string> { "tool_servers" },
                Commands = new List<string> { "toolserver list", "toolserver add", "toolserver update", "toolserver remove", "toolserver probe" },
                Client = "ToolServersClient",
                IdPrefix = "tls_"
            },
            new NameTableRow("Fleet dependency")
            {
                Routes = new List<string> { "GET /api/v1/fleets/{id}/dependencies", "POST /api/v1/fleets/{id}/dependencies/enumerate", "POST /api/v1/fleets/{id}/dependencies/scan" },
                SocketCommands = new List<string> { "list_fleet_dependencies", "scan_fleet_dependencies" },
                Commands = new List<string> { "deps show" },
                Client = "FleetsClient"
            },
            new NameTableRow("Registry")
            {
                Word = "registr",
                Routes = new List<string> { "GET /api/v1/registries", "POST /api/v1/registries", "POST /api/v1/registries/enumerate", "GET /api/v1/registries/{id}", "PUT /api/v1/registries/{id}", "DELETE /api/v1/registries/{id}", "POST /api/v1/registries/{id}/probe" },
                Tools = new List<string> { "add_registry", "update_registry", "remove_registry", "probe_registry" },
                SocketCommands = new List<string> { "list_registries", "add_registry", "get_registry", "update_registry", "remove_registry", "probe_registry" },
                EntityTypes = new List<string> { "registries" },
                Commands = new List<string> { "registry list", "registry add", "registry update", "registry remove", "registry probe" },
                Client = "RegistriesClient",
                Events = new List<string> { "registry.changed" },
                IdPrefix = "reg_"
            },
            new NameTableRow("Publish intent")
            {
                Word = "publish",
                Routes = new List<string> { "GET /api/v1/publish-intents", "POST /api/v1/publish-intents/enumerate", "GET /api/v1/publish-intents/{id}", "POST /api/v1/publish-intents/{id}/abandon" },
                Tools = new List<string> { "claim_publish_intent", "publish_package", "check_published" },
                SocketCommands = new List<string> { "list_publish_intents", "get_publish_intent", "abandon_publish_intent" },
                EntityTypes = new List<string> { "publish_intents" },
                Client = "RegistriesClient",
                IdPrefix = "pin_"
            },
            new NameTableRow("Release")
            {
                Routes = new List<string> { "POST /api/v1/releases/preview", "POST /api/v1/releases/start", "GET /api/v1/releases/{id}/run", "POST /api/v1/releases/{id}/version", "POST /api/v1/releases/{id}/retry", "POST /api/v1/releases/{id}/cancel", "POST /api/v1/releases/{id}/withdraw", "GET /api/v1/vessels/{id}/release-settings", "PUT /api/v1/vessels/{id}/release-settings" },
                Tools = new List<string> { "preview_release", "propose_version", "armada_submit_release", "propose_withdrawal" },
                SocketCommands = new List<string> { "start_release", "get_release_run", "retry_release", "cancel_release", "get_vessel_release_settings", "update_vessel_release_settings" },
                Commands = new List<string> { "release list", "release start", "release status", "release retry", "release cancel", "release withdraw" },
                Client = "ReleasesClient",
                Events = new List<string> { "release.approval", "release.intent", "release.progress" }
            },
            new NameTableRow("Release approval")
            {
                Word = "release-approval",
                Routes = new List<string> { "GET /api/v1/release-approvals", "POST /api/v1/release-approvals/enumerate", "GET /api/v1/release-approvals/{id}", "POST /api/v1/release-approvals/{id}/approve", "POST /api/v1/release-approvals/{id}/deny" },
                SocketCommands = new List<string> { "list_release_approvals", "get_release_approval", "approve_release", "deny_release" },
                Commands = new List<string> { "release approve" },
                Client = "ReleaseApprovalsClient",
                IdPrefix = "rap_"
            },
            new NameTableRow("Propagation")
            {
                Word = "propagation",
                Routes = new List<string> { "GET /api/v1/propagations", "POST /api/v1/propagations", "POST /api/v1/propagations/enumerate", "GET /api/v1/propagations/{id}", "POST /api/v1/propagations/{id}/settle" },
                Tools = new List<string> { "open_dependent_updates" },
                SocketCommands = new List<string> { "list_propagations", "get_propagation", "settle_propagation" },
                Commands = new List<string> { "release settle" },
                EntityTypes = new List<string> { "propagations" },
                Events = new List<string> { "propagation.changed" },
                Client = "ReleasesClient",
                IdPrefix = "pgn_"
            },
            new NameTableRow("Outward post")
            {
                Word = "outward",
                Routes = new List<string> { "GET /api/v1/outward-posts", "POST /api/v1/outward-posts", "POST /api/v1/outward-posts/enumerate", "GET /api/v1/outward-posts/{id}" },
                Tools = new List<string> { "post_outward" },
                SocketCommands = new List<string> { "list_outward_posts", "get_outward_post" },
                EntityTypes = new List<string> { "outward_posts" },
                Events = new List<string> { "outward.changed" },
                Client = "ReleasesClient",
                IdPrefix = "owp_"
            },
            new NameTableRow("Toolchain")
            {
                Word = "toolchain",
                Routes = new List<string> { "GET /api/v1/toolchains", "POST /api/v1/toolchains/enumerate", "POST /api/v1/toolchains/probe" },
                SocketCommands = new List<string> { "list_toolchains", "probe_toolchains" },
                Commands = new List<string> { "toolchain list" },
                Client = "HarborsClient"
            },
            new NameTableRow("Release workflow")
            {
                Routes = new List<string> { "GET /api/v1/releases/{id}/workflow", "POST /api/v1/releases/{id}/workflow" },
                Tools = new List<string> { "start_release_workflow" },
                SocketCommands = new List<string> { "get_release_workflow" },
                Client = "ReleasesClient"
            },
            new NameTableRow("Release audit")
            {
                Routes = new List<string> { "GET /api/v1/releases/{id}/audit" },
                SocketCommands = new List<string> { "get_release_audit" },
                Commands = new List<string> { "release audit" },
                Client = "ReleasesClient"
            },
            new NameTableRow("Remote protection")
            {
                Word = "remote-protection",
                Routes = new List<string> { "GET /api/v1/vessels/{id}/remote-protection" },
                SocketCommands = new List<string> { "get_vessel_remote_protection" },
                Client = "VesselsClient"
            },
            new NameTableRow("Tool grant")
            {
                Word = "employee",
                Routes = new List<string> { "GET /api/v1/employees/{id}/tool-grants", "POST /api/v1/employees/{id}/tool-grants", "DELETE /api/v1/employees/{id}/tool-grants/{serverId}" },
                Tools = new List<string> { "grant_tool_server", "revoke_tool_server_grant" },
                SocketCommands = new List<string> { "list_employee_tool_grants" },
                Commands = new List<string> { "toolserver grant", "toolserver revoke" },
                Client = "ToolServersClient"
            },
            new NameTableRow("Organization manifest")
            {
                Word = "organization/manifest",
                Routes = new List<string>
                {
                    "GET /api/v1/organization/manifest", "POST /api/v1/organization/manifest/apply/preview", "POST /api/v1/organization/manifest/apply",
                    "POST /api/v1/organization/manifest/applies/enumerate", "GET /api/v1/organization/manifest/applies/{id}", "POST /api/v1/organization/manifest/applies/{id}/revert"
                },
                Tools = new List<string> { "export_manifest", "preview_manifest", "apply_manifest", "revert_manifest" },
                SocketCommands = new List<string> { "list_manifest_applies", "get_manifest_apply" },
                Commands = new List<string> { "org export", "org apply", "org revert" },
                Client = "ManifestClient",
                IdPrefix = "mfa_"
            },
            new NameTableRow("Peer and remote employee")
            {
                Word = "employee",
                Routes = new List<string>
                {
                    "POST /api/v1/a2a/peers", "POST /api/v1/a2a/peers/enumerate", "GET /api/v1/a2a/peers/{id}", "PUT /api/v1/a2a/peers/{id}", "DELETE /api/v1/a2a/peers/{id}",
                    "POST /api/v1/remote-employees", "GET /api/v1/remote-employees/{id}", "POST /api/v1/remote-employees/{id}/refresh", "POST /api/v1/remote-employees/{id}/accept-card",
                    "POST /api/v1/remote-employees/{id}/hire", "POST /api/v1/remote-employees/announcements"
                },
                Tools = new List<string> { "add_remote_employee", "refresh_remote_agent_card", "remove_peer" },
                SocketCommands = new List<string> { "register_peer", "get_peer", "update_peer", "get_remote_employee", "accept_agent_card", "hire_remote_employee" },
                EntityTypes = new List<string> { "peers" },
                Commands = new List<string> { "a2a peer add", "a2a peer list", "a2a peer remove", "remote add", "remote refresh", "remote accept" },
                Client = "A2AManagementClient",
                Events = new List<string> { "peer.changed" },
                IdPrefix = "apr_"
            },
            new NameTableRow("Employee as an MCP tool")
            {
                Word = "employee",
                Routes = new List<string> { "GET /api/v1/employees/{id}/mcp-tool", "PUT /api/v1/employees/{id}/mcp-tool", "DELETE /api/v1/employees/{id}/mcp-tool" },
                SocketCommands = new List<string> { "get_employee_mcp_tool", "offer_employee_mcp_tool", "withdraw_employee_mcp_tool" },
                Client = "A2AManagementClient"
            },
            new NameTableRow("Chat connection")
            {
                Word = "chat/connections",
                Routes = new List<string> { "POST /api/v1/chat/connections/enumerate", "POST /api/v1/chat/connections", "GET /api/v1/chat/connections/{id}", "PUT /api/v1/chat/connections/{id}", "DELETE /api/v1/chat/connections/{id}", "POST /api/v1/chat/connections/{id}/check-channel", "POST /api/v1/chat/connections/{id}/link-code", "POST /api/v1/chat/connections/{id}/teams" },
                SocketCommands = new List<string> { "list_chat_connections", "create_chat_connection", "get_chat_connection", "update_chat_connection", "delete_chat_connection", "check_chat_channel", "create_chat_link_code" },
                EntityTypes = new List<string> { "chat_connections" },
                Client = "ChatClient",
                Events = new List<string> { "chat.changed" },
                IdPrefix = "chc_"
            },
            new NameTableRow("Chat link")
            {
                Word = "chat/links",
                Routes = new List<string> { "POST /api/v1/chat/links/enumerate", "POST /api/v1/chat/links", "GET /api/v1/chat/links/{id}", "PUT /api/v1/chat/links/{id}", "DELETE /api/v1/chat/links/{id}", "POST /api/v1/chat/links/{id}/test" },
                SocketCommands = new List<string> { "list_chat_links", "create_chat_link", "get_chat_link", "update_chat_link", "delete_chat_link", "test_chat_link" },
                EntityTypes = new List<string> { "chat_links" },
                Client = "ChatClient",
                IdPrefix = "chl_"
            },
            new NameTableRow("Linked chat account")
            {
                Word = "chat/people",
                Routes = new List<string> { "POST /api/v1/chat/people/enumerate", "DELETE /api/v1/chat/people/{id}" },
                SocketCommands = new List<string> { "list_chat_people", "delete_chat_person" },
                EntityTypes = new List<string> { "chat_people" },
                Client = "ChatClient",
                IdPrefix = "chp_"
            },
            new NameTableRow("Chat post")
            {
                Word = "chat/posts",
                Routes = new List<string> { "POST /api/v1/chat/posts/enumerate" },
                SocketCommands = new List<string> { "list_chat_posts" },
                EntityTypes = new List<string> { "chat_posts" },
                Client = "ChatClient",
                IdPrefix = "cho_"
            },
            new NameTableRow("Employees write in chat")
            {
                Word = "post_to_chat",
                Tools = new List<string> { "post_to_chat" }
            },
            new NameTableRow("Chat app manifest")
            {
                Word = "chat/manifests",
                Routes = new List<string> { "GET /api/v1/chat/manifests/{provider}" },
                SocketCommands = new List<string> { "get_chat_manifest" },
                Client = "ChatClient"
            },
            new NameTableRow("Chat link code")
            {
                IdPrefix = "chn_"
            },
            new NameTableRow("Chat thread")
            {
                IdPrefix = "cht_"
            },
            new NameTableRow("Chat event")
            {
                IdPrefix = "che_"
            },
            new NameTableRow("Trigger")
            {
                Word = "trigger",
                Routes = new List<string> { "GET /api/v1/triggers", "POST /api/v1/triggers", "POST /api/v1/triggers/enumerate", "GET /api/v1/triggers/{id}", "PUT /api/v1/triggers/{id}", "DELETE /api/v1/triggers/{id}", "POST /api/v1/triggers/{id}/test", "POST /api/v1/triggers/{id}/webhook", "POST /api/v1/triggers/{id}/fires/enumerate", "GET /api/v1/triggers/{id}/fires/{fireId}" },
                Tools = new List<string> { "create_trigger", "update_trigger", "delete_trigger", "test_trigger" },
                SocketCommands = new List<string> { "list_triggers", "create_trigger", "get_trigger", "update_trigger", "delete_trigger", "test_trigger", "list_trigger_fires", "get_trigger_fire" },
                EntityTypes = new List<string> { "triggers", "trigger_fires" },
                Commands = new List<string> { "trigger list", "trigger show", "trigger create", "trigger update", "trigger delete", "trigger test", "trigger fires" },
                Client = "TriggersClient",
                Events = new List<string> { "trigger.fired" },
                IdPrefix = "trg_"
            },
            new NameTableRow("Trigger fire")
            {
                IdPrefix = "tfr_"
            },
            new NameTableRow("Agent act")
            {
                Word = "audit/agents",
                Routes = new List<string> { "POST /api/v1/audit/agents/enumerate", "GET /api/v1/audit/agents/{id}", "GET /api/v1/audit/agents/export" },
                SocketCommands = new List<string> { "list_agent_acts", "get_agent_act" },
                EntityTypes = new List<string> { "agent_audit" },
                Commands = new List<string> { "audit agents" },
                Client = "AgentAuditClient",
                IdPrefix = "aga_"
            },
            new NameTableRow("Attention event") { IdPrefix = "ate_" },
            new NameTableRow("Authority")
            {
                Word = "authority",
                Routes = new List<string>
                {
                    "POST /api/v1/employees/{id}/authority/enumerate", "POST /api/v1/employees/{id}/authority",
                    "DELETE /api/v1/employees/{id}/authority/{itemId}", "POST /api/v1/employees/{id}/authority/preview"
                },
                Tools = new List<string> { "grant_authority", "preview_authority", "revoke_authority", "request_authority", "act_for_team" },
                SocketCommands = new List<string> { "list_authority" },
                Commands = new List<string> { "authority show", "authority grant", "authority revoke" },
                Client = "AuthorityClient",
                Events = new List<string> { "authority.changed" },
                IdPrefix = "aui_"
            },
            new NameTableRow("Needs You and proposals")
            {
                Tools = new List<string> { "answer_inbox_item", "snooze_inbox_item" },
                EntityTypes = new List<string> { "proposals" },
                Commands = new List<string> { "inbox", "inbox answer", "inbox snooze" },
                Client = "InboxClient",
                IdPrefix = "aap_"
            },
            new NameTableRow("Consult of an employee")
            {
                Word = "employee",
                Tools = new List<string> { "consult_employee" }
            },
            new NameTableRow("Employee inbox")
            {
                Word = "employee",
                Routes = new List<string> { "POST /api/v1/employees/{id}/inbox/enumerate" },
                Tools = new List<string> { "read_incoming", "ack_incoming_item" },
                SocketCommands = new List<string> { "list_employee_inbox" },
                Commands = new List<string> { "employee inbox" },
                Client = "EmployeeInboxClient",
                Events = new List<string> { "employee.inbox.changed" },
                IdPrefix = "eib_"
            },
            new NameTableRow("Desk")
            {
                Word = "employee",
                Routes = new List<string> { "GET /api/v1/employees/{id}/desk" },
                SocketCommands = new List<string> { "get_employee_desk" },
                Client = "EmployeeInboxClient"
            },
            new NameTableRow("Report and brief")
            {
                Word = "/reports",
                Routes = new List<string> { "POST /api/v1/reports/enumerate", "GET /api/v1/reports/{id}" },
                Tools = new List<string> { "file_report", "get_report" },
                SocketCommands = new List<string> { "get_report" },
                EntityTypes = new List<string> { "reports" },
                Commands = new List<string> { "report list", "report show", "brief show" },
                Client = "ReportsClient",
                Events = new List<string> { "report.filed" },
                IdPrefix = "rpt_"
            },
            new NameTableRow("Notification endpoint")
            {
                Word = "notification-endpoint",
                Routes = new List<string>
                {
                    "GET /api/v1/notification-endpoints/events", "POST /api/v1/notification-endpoints", "POST /api/v1/notification-endpoints/enumerate",
                    "GET /api/v1/notification-endpoints/{id}", "PUT /api/v1/notification-endpoints/{id}", "DELETE /api/v1/notification-endpoints/{id}",
                    "POST /api/v1/notification-endpoints/{id}/test", "POST /api/v1/notification-endpoints/{id}/deliveries/enumerate"
                },
                Tools = new List<string> { "create_notification_endpoint", "update_notification_endpoint", "delete_notification_endpoint", "test_notification_endpoint" },
                SocketCommands = new List<string> { "list_notification_events", "get_notification_endpoint", "list_notification_deliveries" },
                EntityTypes = new List<string> { "notification_endpoints" },
                Commands = new List<string> { "notify list", "notify add", "notify update", "notify remove", "notify test" },
                Client = "NotificationEndpointsClient",
                IdPrefix = "nep_"
            },
            new NameTableRow("Notification delivery") { IdPrefix = "ndl_" },
            new NameTableRow("Delivery preferences")
            {
                Routes = new List<string> { "GET /api/v1/inbox/preferences", "PUT /api/v1/inbox/preferences" },
                SocketCommands = new List<string> { "get_delivery_preferences", "set_delivery_preferences" },
                Client = "InboxClient"
            },
            new NameTableRow("Command policy of an employee")
            {
                Word = "employee",
                Routes = new List<string> { "PUT /api/v1/employees/{id}/cli-permission-policy" },
                SocketCommands = new List<string> { "set_employee_cli_permission_policy" },
                Tools = new List<string> { "set_employee_cli_permission_policy" },
                Client = "CliPermissionsClient"
            },
            new NameTableRow("Account notice")
            {
                Word = "account-notice",
                Routes = new List<string> { "GET /api/v1/account-notices", "POST /api/v1/account-notices/enumerate", "POST /api/v1/account-notices/{id}/sent" },
                SocketCommands = new List<string> { "list_account_notices", "mark_account_notice_sent" },
                Client = "UsersClient",
                Events = new List<string> { "account.changed_from_outside" },
                IdPrefix = "acn_"
            },
            new NameTableRow("Upgrade report")
            {
                Word = "upgrade-report",
                Routes = new List<string> { "GET /api/v1/upgrade-report", "POST /api/v1/upgrade-report/seen" },
                SocketCommands = new List<string> { "get_upgrade_report", "mark_upgrade_report_seen" },
                Client = "StatusClient",
                IdPrefix = "upr_"
            }
        };

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("every_name_exists", "Each name of the table is on its surface", TestTags.Positive, EveryNameExists),
                Case("no_other_names", "A route, tool, command or event about a concept of the table is in the table", TestTags.Negative, NoOtherNames),
                Case("shapes", "Routes are kebab case, tools snake case, commands kebab case and events dotted lower case", TestTags.Positive, Shapes),
                Case("id_prefixes", "Each id prefix of the table is declared once", TestTags.Positive, live => IdPrefixes())
            };
            return new TestSuiteDescriptor(SuiteId, "Names on every surface", cases);
        }

        private static void EveryNameExists(ApiSurfaceDocument live)
        {
            List<string> missing = new List<string>();
            string entityTypes = Armada.Server.Mcp.Tools.McpEnumerateTools.EntityTypes;
            foreach (NameTableRow row in _Rows)
            {
                missing.AddRange(row.Routes.Where(r => !live.Rest.Any(l => l.Method + " " + l.Route == r)).Select(r => row.Concept + ": route " + r));
                missing.AddRange(row.Tools.Where(t => !live.Mcp.Any(l => l.Name == t)).Select(t => row.Concept + ": tool " + t));
                // The tools of Insights answer an agent in few words; a person reads the view itself with get_insights_<view>.
                // A tool for the runs of employees has no command: a socket is a person's. An upload goes over HTTP only, and a person asks with probe_registry. A person writes in the channel itself and not with post_to_chat.
                missing.AddRange(row.Tools.Where(t => t != "put_artifact" && t != "check_published" && t != "post_to_chat" && row.Client != "InsightsClient" && McpToolAuthorizationRegistry.GetOrDefault(t).Audience != ToolAudienceEnum.RunsOnly).Concat(row.SocketCommands).Where(t => !live.WebSocket.Commands.Contains(t)).Select(t => row.Concept + ": WebSocket command " + t));
                missing.AddRange(row.EntityTypes.Where(t => Regex.Matches(entityTypes, @"(?<![a-z_])" + t + @"(?![a-z_])").Count != 1).Select(t => row.Concept + ": enumerate names " + t + " exactly once"));
                missing.AddRange(row.Commands.Where(c => !live.Cli.Any(l => l.Command == c)).Select(c => row.Concept + ": command armada " + c));
                missing.AddRange(row.Events.Where(e => !live.WebSocket.Events.Any(l => l.Type == e)).Select(e => row.Concept + ": event " + e));
                if (row.Client.Length > 0 && !typeof(ArmadaClient).Assembly.GetExportedTypes().Any(t => t.Name == row.Client)) missing.Add(row.Concept + ": client " + row.Client);
            }

            AssertTrue(missing.Count == 0, "not on the surface:\n" + String.Join("\n", missing));
        }

        private static void NoOtherNames(ApiSurfaceDocument live)
        {
            List<string> extra = new List<string>();
            foreach (string word in _Rows.Select(r => r.Word).Where(w => w.Length > 0).Distinct())
            {
                List<NameTableRow> rows = _Rows.Where(r => r.Word == word).ToList();
                extra.AddRange(live.Rest.Select(r => r.Method + " " + r.Route).Where(r => r.Contains(word, StringComparison.Ordinal) && !_Rows.Any(x => x.Routes.Contains(r))));
                extra.AddRange(live.Mcp.Select(t => t.Name).Where(t => t.Contains(word, StringComparison.Ordinal) && !rows.Any(x => x.Tools.Contains(t))));
                extra.AddRange(live.WebSocket.Commands.Where(c => c.Contains(word, StringComparison.Ordinal) && !_Rows.Any(x => x.Tools.Contains(c) || x.SocketCommands.Contains(c))).Select(c => "WebSocket " + c));
                extra.AddRange(live.WebSocket.Events.Select(e => e.Type).Where(e => e.Contains(word, StringComparison.Ordinal) && !rows.Any(x => x.Events.Contains(e))));
            }

            foreach (string group in _Rows.SelectMany(r => r.Commands).Select(c => c.Split(' ')[0]).Distinct())
            {
                extra.AddRange(live.Cli.Select(c => c.Command).Where(c => c.StartsWith(group + " ", StringComparison.Ordinal) && !_Rows.Any(r => r.Commands.Contains(c))).Select(c => "armada " + c));
            }

            AssertTrue(extra.Count == 0, "not in the name table; add the name to archive/AGENTS_PLAN.md first:\n" + String.Join("\n", extra));
        }

        private static void Shapes(ApiSurfaceDocument live)
        {
            List<string> wrong = new List<string>();
            foreach (NameTableRow row in _Rows)
            {
                wrong.AddRange(row.Routes.Where(r => !Regex.IsMatch(r, @"^[A-Z]+ /api/v1(/([a-z0-9]+(-[a-z0-9]+)*|\{[a-zA-Z]+\}))+$")));
                wrong.AddRange(row.Tools.Concat(row.SocketCommands).Concat(row.EntityTypes).Where(t => !Regex.IsMatch(t, "^[a-z0-9]+(_[a-z0-9]+)*$")));
                wrong.AddRange(row.Commands.Where(c => !Regex.IsMatch(c, "^[a-z0-9]+(-[a-z0-9]+)*( [a-z0-9]+(-[a-z0-9]+)*)*$")));
                wrong.AddRange(row.Events.Where(e => !Regex.IsMatch(e, @"^[a-z_]+(\.[a-z_]+)+$")));
            }

            AssertTrue(wrong.Count == 0, "wrong shape:\n" + String.Join("\n", wrong));
        }

        private static void IdPrefixes()
        {
            List<string> declared = typeof(Constants).GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(f => f.FieldType == typeof(string) && f.Name.EndsWith("IdPrefix", StringComparison.Ordinal))
                .Select(f => (string)f.GetValue(null)!).ToList();
            foreach (NameTableRow row in _Rows.Where(r => r.IdPrefix.Length > 0))
            {
                AssertEqual(1, declared.Count(p => p == row.IdPrefix), row.Concept + " " + row.IdPrefix);
            }
        }

        private TestCaseDescriptor Case(string id, string name, string tag, Action<ApiSurfaceDocument> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                body(ApiSurfaceBuilder.Build(fx.Server));
            }, tags: new List<string> { TestTags.EndToEnd, tag });
        }
    }
}
