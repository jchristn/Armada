namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// Whether each creating route and tool takes an idempotency key, one line each. A creating route is a POST that neither
    /// reads nor deletes, and a creating tool one that creates, executes or administers. <c>Services.Idempotency</c> fails when one has no
    /// line here: add it in the same change as the route or the tool. A route whose answer can hold a credential or a secret
    /// value is declared with Credential, and its answer is then never stored.
    /// </summary>
    public static class IdempotencyRegistry
    {
        #region Private-Members

        private static readonly Dictionary<string, IdempotencyDeclaration> _Declarations = new Dictionary<string, IdempotencyDeclaration>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        static IdempotencyRegistry()
        {
            // Routes
            Stores("POST /api/v1/captains/{id}/chat");
            Stores("POST /api/v1/conversations");
            Stores("POST /api/v1/conversations/move");
            Stores("POST /api/v1/conversation-folders");
            Stores("POST /api/v1/conversations/{id}/messages");
            Stores("POST /api/v1/conversations/{id}/questions/{questionSetId}/answer");
            Stores("POST /api/v1/conversations/{id}/questions/{questionSetId}/dismiss");
            Stores("POST /api/v1/conversations/{id}/cancel");
            Stores("POST /api/v1/conversations/{id}/captain-reassign");
            Stores("POST /api/v1/conversations/{id}/summarize");
            Stores("POST /api/v1/conversations/{id}/read");
            Stores("POST /api/v1/conversations/{id}/unread");
            Stores("POST /api/v1/conversations/{id}/actions");
            Stores("POST /api/v1/conversations/{id}/proposals/{pid}/approve");
            Stores("POST /api/v1/conversations/{id}/proposals/{pid}/deny");
            Stores("POST /api/v1/messages");
            Stores("POST /api/v1/inbox/{id}/answer");
            Stores("POST /api/v1/inbox/dismiss");
            Stores("POST /api/v1/escalations/{id}/answer");
            Stores("POST /api/v1/escalations/{id}/pass-up");
            Stores("POST /api/v1/disputes/{id}/decide");
            Stores("POST /api/v1/inbox/{id}/snooze");
            Stores("POST /api/v1/cli-permissions/requests/{id}/decide");
            Stores("POST /api/v1/cli-permissions/rules");
            Stores("POST /api/v1/missions/{id}/captain-selection/recovery");
            Stores("POST /api/v1/stage-outcomes/reclassify");
            Stores("POST /api/v1/reliability/gate-reports");
            Stores("POST /api/v1/failure-cause-rules");
            Stores("POST /api/v1/captains/{id}/evaluate");
            Stores("POST /api/v1/model-endpoints/{id}/evaluate");
            Stores("POST /api/v1/model-probe-runs/{id}/cancel");
            Stores("POST /api/v1/model-alerts/evaluate");
            Stores("POST /api/v1/model-alerts/{id}/apply");
            Stores("POST /api/v1/model-alerts/{id}/ignore");
            Stores("POST /api/v1/battery/packs");
            Stores("POST /api/v1/battery/runs");
            Stores("POST /api/v1/battery/reviewer-runs");
            Stores("POST /api/v1/battery/runs/{id}/cancel");
            Credential("POST /api/v1/push/devices");
            Stores("POST /api/v1/push/devices/{id}/test");
            None("POST /api/v1/employees/{id}/move", "A repeat moves the employee to where it already is, which is refused and changes nothing.");
            None("POST /api/v1/employees/{id}/restore", "A repeat finds the employee active and is refused with NotRetired.");
            None("POST /api/v1/organization/company-structure/adopt", "A repeat finds the company structure in place and changes nothing.");
            None("POST /api/v1/trials/{id}/stop", "A repeat finds the trial ended and changes nothing.");
            None("POST /api/v1/authenticate", "Nobody is known before it, and its answer is a session.");
            None("POST /api/v1/onboarding", "Nobody is known before it.");
            Stores("POST /api/v1/storage/refresh");
            Stores("POST /api/v1/storage/hosts/enumerate");
            None("POST /api/v1/restore", "It stops or replaces the Admiral, which could then not answer a repeat.");
            Stores("POST /api/v1/captains");
            Stores("POST /api/v1/captains/{id}/unquarantine");
            Stores("POST /api/v1/captains/{id}/stop");
            Stores("POST /api/v1/freezes");
            Stores("POST /api/v1/budgets");
            Stores("POST /api/v1/employees/hire");
            Stores("POST /api/v1/hire-requests/{id}/approve");
            Stores("POST /api/v1/hire-requests/{id}/deny");
            Stores("POST /api/v1/employee-templates");
            Stores("POST /api/v1/employee-templates/import");
            Stores("POST /api/v1/freezes/{id}/release");
            Stores("POST /api/v1/organization/manifest/apply");
            Stores("POST /api/v1/organization/manifest/applies/{id}/revert");
            Stores("POST /api/v1/standing-orders");
            Stores("POST /api/v1/standing-orders/{id}/wake");
            Stores("POST /api/v1/wakes");
            None("POST /api/v1/wakes/{id}/cancel", "Cancelling a cancelled wake again leaves it as it is.");
            None("POST /api/v1/standing-orders/{id}/pause", "Pausing a paused order again leaves it as it is.");
            None("POST /api/v1/standing-orders/{id}/resume", "Resuming an active order again leaves it as it is.");
            Stores("POST /api/v1/lineages/{id}/close");
            Stores("POST /api/v1/findings/{id}/dispose");
            Stores("POST /api/v1/findings/{id}/verify");
            Stores("POST /api/v1/findings/{id}/reopen");
            Stores("POST /api/v1/employees/{id}/authority");
            Stores("POST /api/v1/standing-approvals");
            Stores("POST /api/v1/employees/{id}/retune");
            Stores("POST /api/v1/employees/{id}/trials");
            Stores("POST /api/v1/agent-tasks");
            Stores("POST /api/v1/agent-tasks/{id}/cancel");
            Stores("POST /api/v1/a2a/signing-keys/rotate");
            Stores("POST /api/v1/runtime-logins");
            Stores("POST /api/v1/runtime-logins/adopt");
            Stores("POST /api/v1/runtime-logins/{id}/verify");
            Stores("POST /api/v1/runtime-logins/{id}/open-terminal");
            Stores("POST /api/v1/runtime-logins/{id}/import");
            Stores("POST /api/v1/runtime-logins/{id}/drain");
            Stores("POST /api/v1/check-runs");
            Stores("POST /api/v1/check-runs/import");
            Stores("POST /api/v1/check-runs/sync/github-actions");
            Stores("POST /api/v1/check-runs/{id}/retry");
            Stores("POST /api/v1/deployments");
            Stores("POST /api/v1/deployments/{id}/approve");
            Stores("POST /api/v1/deployments/{id}/deny");
            Stores("POST /api/v1/deployments/{id}/verify");
            Stores("POST /api/v1/deployments/{id}/rollback");
            Stores("POST /api/v1/docks/{id}/repair");
            Stores("POST /api/v1/docks/{id}/unstick");
            Stores("POST /api/v1/environments");
            Stores("POST /api/v1/fleet-actions");
            Stores("POST /api/v1/fleet-actions/run");
            Stores("POST /api/v1/fleet-actions/{id}/run");
            Stores("POST /api/v1/fleet-action-runs/{id}/cancel");
            Stores("POST /api/v1/fleets");
            Stores("POST /api/v1/harbors");
            Stores("POST /api/v1/harbors/{id}/enable");
            Stores("POST /api/v1/harbors/{id}/disable");
            Stores("POST /api/v1/harbors/{id}/probe");
            Stores("POST /api/v1/harbors/{id}/jobs/{jobId}/stop");
            Stores("POST /api/v1/incidents");
            Stores("POST /api/v1/jobs/{id}/cancel");
            Stores("POST /api/v1/memories");
            Stores("POST /api/v1/employees/{id}/memory");
            Stores("POST /api/v1/merge-queue");
            Stores("POST /api/v1/merge-queue/{id}/process");
            Stores("POST /api/v1/merge-queue/process");
            Stores("POST /api/v1/missions");
            Stores("POST /api/v1/blackbox/storage/migrate");
            Stores("POST /api/v1/blackbox/gc");
            Stores("POST /api/v1/blackbox/backfill");
            Stores("POST /api/v1/blackbox/{id}/notes");
            Stores("POST /api/v1/blackbox/{id}/resolve");
            Stores("POST /api/v1/blackbox/{id}/pin");
            Stores("POST /api/v1/blackbox/{id}/unpin");
            Stores("POST /api/v1/blackbox/{id}/recovery/{pathId}");
            Stores("POST /api/v1/blackbox/{id}/recommendations/{recommendationId}/apply");
            Stores("POST /api/v1/blackbox/{id}/reanalyze");
            Stores("POST /api/v1/missions/{id}/review/approve");
            Stores("POST /api/v1/missions/{id}/review/deny");
            Stores("POST /api/v1/missions/{id}/restart");
            Stores("POST /api/v1/missions/{id}/retry-landing");
            Credential("POST /api/v1/model-endpoints");
            Credential("POST /api/v1/model-endpoints/{id}/duplicate");
            Stores("POST /api/v1/model-endpoints/health-check");
            Stores("POST /api/v1/objectives/reorder");
            Stores("POST /api/v1/objectives");
            Stores("POST /api/v1/objectives/import/github");
            Stores("POST /api/v1/employees");
            Stores("POST /api/v1/executives");
            Stores("POST /api/v1/employees/{id}/revisions/{number}/rollback");
            Stores("POST /api/v1/pipelines");
            Stores("POST /api/v1/pipelines/compose");
            Stores("POST /api/v1/playbooks");
            Stores("POST /api/v1/project-profiles");
            Stores("POST /api/v1/prompt-templates");
            Stores("POST /api/v1/prompt-templates/{name}/reset");
            Stores("POST /api/v1/releases");
            Stores("POST /api/v1/releases/{id}/refresh");
            Stores("POST /api/v1/runbooks");
            Stores("POST /api/v1/runbooks/{id}/executions");
            Stores("POST /api/v1/skills");
            Stores("POST /api/v1/team-connections");
            Stores("POST /api/v1/a2a/peers");
            Stores("POST /api/v1/remote-employees");
            Stores("POST /api/v1/remote-employees/{id}/hire");
            None("POST /api/v1/remote-employees/announcements", "A peer, not a person, calls it, and announcing the same card URL again renews the one draft employee.");
            None("POST /api/v1/remote-employees/{id}/refresh", "It fetches the card again and creates nothing; a repeat finds the card unchanged.");
            None("POST /api/v1/remote-employees/{id}/accept-card", "It accepts the card kept aside, which a repeat finds already accepted and answers 409.");
            None("POST /api/v1/insights/rollup", "It counts the days again from the same records; a repeat writes the same rows.");
            None("POST /api/v1/server/stop", "It stops or replaces the Admiral, which could then not answer a repeat.");
            None("POST /api/v1/server/restart", "It stops or replaces the Admiral, which could then not answer a repeat.");
            None("POST /api/v1/server/rebuild", "It stops or replaces the Admiral, which could then not answer a repeat.");
            None("POST /api/v1/server/rollback", "It stops or replaces the Admiral, which could then not answer a repeat.");
            None("POST /api/v1/server/reset", "It stops or replaces the Admiral, which could then not answer a repeat.");
            Credential("POST /api/v1/tenants");
            Stores("POST /api/v1/tenants/{id}/exports");
            None("POST /api/v1/users/verify-password", "It changes nothing.");
            Credential("POST /api/v1/users");
            Stores("POST /api/v1/account-notices/{id}/sent");
            Credential("POST /api/v1/credentials");
            Credential("POST /api/v1/credentials/harbor");
            Credential("POST /api/v1/credentials/harness");
            Credential("POST /api/v1/credentials/provisioning");
            Credential("POST /api/v1/credentials/enrollment-codes");
            None("POST /api/v1/credentials/enroll", "Nobody is known before it, and its code works once.");
            Stores("POST /api/v1/credentials/rotate-issued-before-upgrade");
            Credential("POST /api/v1/credentials/{id}/rotate");
            Stores("POST /api/v1/secrets");
            Stores("POST /api/v1/secret-grants");
            Stores("POST /api/v1/artifacts");
            None("POST /api/v1/artifacts/{id}/attachments", "A repeat finds the attachment and changes nothing.");
            Stores("POST /api/v1/outward-posts");
            None("POST /api/v1/propagations", "A release has one propagation: a repeat returns it.");
            None("POST /api/v1/propagations/{id}/settle", "Settling twice leaves what settling once left.");
            None("POST /api/v1/releases/{id}/workflow", "A release and its approval have one workflow: a repeat returns it.");
            None("POST /api/v1/fleets/{id}/dependencies/scan", "A scan replaces what the last one stored.");
            None("POST /api/v1/toolchains/probe", "A probe replaces what the last one stored.");
            Stores("POST /api/v1/registries");
            None("POST /api/v1/publish-intents/{id}/abandon", "An intent is given up once: a repeat finds it given up.");
            None("POST /api/v1/releases/start", "A vessel has one release under way: a repeat names it.");
            None("POST /api/v1/releases/{id}/version", "A repeat proposes the same version.");
            None("POST /api/v1/releases/{id}/retry", "A release that runs does not stop: a repeat is refused.");
            None("POST /api/v1/releases/{id}/cancel", "A release ends once: a repeat is refused.");
            None("POST /api/v1/releases/{id}/withdraw", "A release has one open question for its withdrawal: a repeat returns it.");
            None("POST /api/v1/vault/rotate-key", "Rotating again makes one more key and loses nothing.");
            None("POST /api/v1/release-approvals/{id}/approve", "A question is answered once: a repeat is refused.");
            None("POST /api/v1/release-approvals/{id}/deny", "A question is answered once: a repeat is refused.");
            None("POST /api/v1/objectives/{id}/versions", "An approval is keyed by the objective and the version: a repeat changes nothing.");
            Stores("POST /api/v1/tool-servers");
            None("POST /api/v1/employees/{id}/tool-grants", "A grant is keyed by the employee and the server: a repeat changes nothing.");
            None("POST /api/v1/tool-servers/{id}/probe", "A probe stores only the server's last health, and a repeat probes again.");
            Credential("POST /api/v1/notification-endpoints");
            Stores("POST /api/v1/notification-endpoints/{id}/test");
            None("POST /api/v1/chat/connections", "A connection is keyed by its name: a repeat is refused.");
            None("POST /api/v1/chat/connections/{id}/link-code", "A repeat gives a new code, which replaces the first.");
            None("POST /api/v1/chat/connections/{id}/teams", "The id of the message is the key: a repeat stores nothing.");
            None("POST /api/v1/chat/links", "A link is keyed by its connection, channel and kind: a repeat is refused.");
            Stores("POST /api/v1/chat/links/{id}/test");
            Credential("POST /api/v1/triggers");
            Stores("POST /api/v1/triggers/{id}/test");
            None("POST /api/v1/triggers/{id}/webhook", "The signature or the delivery id is the key: a repeat answers Replayed and starts nothing.");
            None("POST /api/v1/account/elevate", "A repeat gives a new elevation, and its answer is a secret.");
            None("POST /api/v1/upgrade-report/seen", "It records that a page was seen, and a repeat records the same.");
            Stores("POST /api/v1/activity/synthetic");
            Stores("POST /api/v1/usage/pricing/refresh");
            Stores("POST /api/v1/captains/{id}/usage/capture");
            Stores("POST /api/v1/token-usage/synthetic");
            Stores("POST /api/v1/vessel-health/evaluate");
            Stores("POST /api/v1/vessels/import/discover");
            Stores("POST /api/v1/vessels/import");
            Stores("POST /api/v1/vessels/import/batches/{id}/categorize");
            Stores("POST /api/v1/vessels/import/batches/{id}/fleet-recommendations/apply");
            Stores("POST /api/v1/vessels");
            Stores("POST /api/v1/vessels/scaffold");
            Stores("POST /api/v1/vessels/{id}/branches/push");
            Stores("POST /api/v1/vessels/{id}/branches/merge");
            Stores("POST /api/v1/vessels/{id}/build-context");
            Stores("POST /api/v1/voyages");
            Stores("POST /api/v1/workflow-profiles");
            Stores("POST /api/v1/workspace/vessels/{vesselId}/exec");
            Stores("POST /api/v1/workspace/vessels/{vesselId}/open-terminal");
            Stores("POST /api/v1/workspace/vessels/{vesselId}/directory");
            Stores("POST /api/v1/workspace/vessels/{vesselId}/rename");

            // Tools
            Stores("create_conversation");
            Stores("create_conversation_folder");
            Stores("send_conversation_message");
            Stores("cancel_turn");
            Stores("summarize_conversation");
            Stores("run_conversation_action");
            Stores("approve_proposal");
            Stores("deny_proposal");
            Stores("answer_inbox_item");
            Stores("file_report");
            Credential("create_notification_endpoint");
            Stores("test_notification_endpoint");
            None("get_usage_selection_settings", "It only reads.");
            None("update_usage_selection_settings", "It sets values, and a repeat sets the same ones.");
            Stores("capture_captain_usage");
            None("cli_permission_prompt", "It waits for a decision and changes nothing itself.");
            Stores("decide_cli_permission_request");
            Stores("create_cli_permission_rule");
            Stores("reclassify_stage_outcomes");
            Stores("create_failure_cause_rule");
            Stores("evaluate_captain");
            Stores("cancel_model_probe_run");
            Stores("create_battery_pack");
            Stores("run_battery");
            Stores("run_reviewer_battery");
            Stores("cancel_battery_run");
            Stores("annotate_blackbox");
            Stores("run_blackbox_recovery");
            Stores("apply_blackbox_recommendation");
            Stores("run_blackbox_gc");
            Stores("reanalyze_blackbox");
            Stores("create_memory");
            Stores("put_artifact");
            Credential("create_model_endpoint");
            Credential("duplicate_model_endpoint");
            Stores("validate_model_endpoint");
            Stores("health_check_model_endpoints");
            Stores("create_harbor");
            Stores("stop_harbor_job");
            Stores("add_vessel");
            Stores("create_fleet");
            Stores("create_runtime_login");
            Stores("verify_runtime_login");
            None("get_runtime_login_sign_in", "It only reads.");
            Stores("open_runtime_login_terminal");
            Stores("discover_runtime_logins");
            Stores("create_captain");
            Stores("stop_captain");
            Stores("release_captain");
            Stores("dispatch");
            Stores("create_mission");
            Stores("cancel_mission");
            Stores("restart_mission");
            Stores("retry_landing");
            Stores("cancel_voyage");
            Stores("repair_dock");
            Stores("unstick_dock");
            Stores("enqueue_merge");
            Stores("cancel_merge");
            Stores("process_merge_entry");
            Stores("process_merge_queue");
            Stores("create_objective");
            Stores("create_playbook");
            Stores("create_workflow_profile");
            Stores("create_employee");
            Stores("create_skill");
            Stores("post_outward");
            Stores("post_to_chat");
            None("open_dependent_updates", "A release has one propagation: a repeat returns it.");
            None("start_release_workflow", "A release and its approval have one workflow: a repeat returns it.");
            Stores("add_registry");
            None("propose_withdrawal", "A release has one open question for its withdrawal: a repeat returns it.");
            None("publish_package", "A package is pushed once: a repeat is told that it is there or on its way.");
            Stores("register_tool_server");
            None("grant_tool_server", "A grant is keyed by the employee and the server: a repeat changes nothing.");
            None("probe_tool_server", "A probe stores only the server's last health, and a repeat probes again.");
            Stores("connect_teams");
            Stores("apply_manifest");
            Stores("hire_employee");
            Stores("add_remote_employee");
            Credential("create_trigger");
            Stores("test_trigger");
            Stores("create_pipeline");
            Stores("compose_pipeline");
            Stores("create_prompt_template");
            Stores("reset_prompt_template");
            Stores("create_release");
            Stores("create_deployment");
            Stores("approve_deployment");
            Stores("verify_deployment");
            Stores("rollback_deployment");
            Stores("start_runbook_execution");
            Stores("run_check");
            Stores("retry_check_run");
            Stores("create_fleet_action");
            Stores("run_fleet_action");
            Stores("cancel_fleet_action_run");
            Stores("discover_vessels");
            Stores("import_vessels");
            Stores("categorize_vessel_import");
            Stores("apply_fleet_recommendations");
            Stores("evaluate_vessel_health");
            Stores("backup");
            Stores("freeze");
            Stores("grant_authority");
            Stores("grant_secret");
            Stores("start_trial");
            Stores("act_for_team");
            Stores("request_authority");
            Stores("assign_work");
            Stores("scaffold_vessel");
            Stores("create_standing_order");
            Stores("wake_standing_order");
            Stores("schedule_wake");
            Stores("retune_employee");
            Stores("rollback_employee");
            Stores("consult_employee");
            Stores("send_message");
            Stores("ask_user");
            Stores("escalate");
            Stores("answer_escalation");
            Stores("decide_dispute");
            Stores("file_finding");
            Stores("dispose_finding");
            Stores("verify_finding");
            Stores("armada_amend_plan");
            Stores("deny_deployment");
            None("stop_server", "It stops or replaces the Admiral, which could then not answer a repeat.");
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Every declaration, by operation.
        /// </summary>
        /// <returns>The declarations.</returns>
        public static List<IdempotencyDeclaration> GetDeclarations()
        {
            return _Declarations.Values.OrderBy(d => d.Operation, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// The declaration of a route.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="template">Route template.</param>
        /// <returns>The declaration, or null when the route creates nothing or is not declared.</returns>
        public static IdempotencyDeclaration? FindRoute(string method, string template)
        {
            return FindTool(method + " " + template);
        }

        /// <summary>
        /// The declaration of a tool.
        /// </summary>
        /// <param name="name">Tool name.</param>
        /// <returns>The declaration, or null when the tool creates nothing or is not declared.</returns>
        public static IdempotencyDeclaration? FindTool(string name)
        {
            return _Declarations.TryGetValue(name ?? String.Empty, out IdempotencyDeclaration? declaration) ? declaration : null;
        }

        /// <summary>
        /// Whether a tool with this requirement needs a declaration.
        /// </summary>
        /// <param name="operation">What the tool does.</param>
        /// <returns>True when it creates, executes or administers.</returns>
        public static bool ToolNeedsDeclaration(ResourceOperationEnum operation)
        {
            return operation == ResourceOperationEnum.Create || operation == ResourceOperationEnum.Execute || operation == ResourceOperationEnum.Admin;
        }

        /// <summary>
        /// Whether a route with this requirement needs a declaration.
        /// </summary>
        /// <param name="method">HTTP method.</param>
        /// <param name="operation">What the route does.</param>
        /// <returns>True for a POST that neither reads nor deletes.</returns>
        public static bool RouteNeedsDeclaration(string method, ResourceOperationEnum operation)
        {
            return String.Equals(method, "POST", StringComparison.OrdinalIgnoreCase) && operation != ResourceOperationEnum.Read && operation != ResourceOperationEnum.Delete;
        }

        #endregion

        #region Private-Methods

        private static void Stores(string operation)
        {
            _Declarations.Add(operation, new IdempotencyDeclaration(operation, IdempotencyModeEnum.StoresAnswer, null));
        }

        private static void Credential(string operation)
        {
            _Declarations.Add(operation, new IdempotencyDeclaration(operation, IdempotencyModeEnum.CredentialAnswer, null));
        }

        private static void None(string operation, string reason)
        {
            _Declarations.Add(operation, new IdempotencyDeclaration(operation, IdempotencyModeEnum.None, reason));
        }

        #endregion
    }
}
