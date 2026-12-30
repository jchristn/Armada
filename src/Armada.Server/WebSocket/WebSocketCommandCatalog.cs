namespace Armada.Server.WebSocket
{
    using System.Collections.Generic;
    using Armada.Core;

    /// <summary>
    /// The declared WebSocket commands, the entity types of <c>enumerate</c>, and the routes that have no command with the
    /// reason for each. Read through <see cref="WebSocketSurface"/>. A route added to the Admiral needs a line here (a
    /// command, an enumerate type or an exception): E2E.WebSocketParity fails without it. A name is that of the MCP tool for
    /// the same act when there is one, and has the same verb_noun form when there is none.
    /// </summary>
    internal static class WebSocketCommandCatalog
    {
        #region Private-Members

        private const string _Api = "/api/v1";

        #endregion

        #region Internal-Members

        /// <summary>
        /// Reads a page of any collection.
        /// </summary>
        internal const string EnumerateCommand = "enumerate";

        /// <summary>
        /// Writes a backup on the Admiral's host.
        /// </summary>
        internal const string BackupCommand = "backup";

        /// <summary>
        /// Restores a backup from the Admiral's host.
        /// </summary>
        internal const string RestoreCommand = "restore";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Every command, in the order of the reference.
        /// </summary>
        /// <returns>Commands.</returns>
        internal static List<WebSocketCommandDescriptor> BuildCommands()
        {
            List<WebSocketCommandDescriptor> list = new List<WebSocketCommandDescriptor>();

            // Any collection, and the two commands that work on files of the Admiral's host
            list.Add(WebSocketCommandDescriptor.WithoutRoute("Collections", EnumerateCommand, "Calls the list route of the entity type it names"));
            list.Add(WebSocketCommandDescriptor.WithoutRoute("Backup and restore", BackupCommand, "Writes the backup to a path on the Admiral's host; the REST route returns the archive"));
            list.Add(WebSocketCommandDescriptor.WithoutRoute("Backup and restore", RestoreCommand, "Reads the backup from a path on the Admiral's host; the REST route takes the archive"));

            // Status and server
            list.Add(Call("Status and server", "status", "GET", "/status"));
            list.Add(Call("Status and server", "get_doctor", "GET", "/doctor"));
            list.Add(Call("Status and server", "get_upgrade_report", "GET", "/upgrade-report"));
            list.Add(Call("Status and server", "mark_upgrade_report_seen", "POST", "/upgrade-report/seen"));
            list.Add(Call("Status and server", "stop_server", "POST", "/server/stop"));
            list.Add(Call("Status and server", "restart_server", "POST", "/server/restart"));
            list.Add(Call("Status and server", "rebuild_server", "POST", "/server/rebuild"));
            list.Add(Call("Status and server", "get_server_rebuild_status", "GET", "/server/rebuild/status"));
            list.Add(Call("Status and server", "rollback_server", "POST", "/server/rollback"));
            list.Add(Call("Status and server", "reset_server", "POST", "/server/reset"));
            list.Add(Call("Status and server", "get_settings", "GET", "/settings"));
            list.Add(Call("Status and server", "update_settings", "PUT", "/settings"));
            list.Add(Call("Status and server", "get_storage", "GET", "/storage"));
            list.Add(Call("Status and server", "refresh_storage", "POST", "/storage/refresh"));
            list.Add(List("Status and server", "list_storage_hosts", "/storage/hosts/enumerate"));
            list.Add(Call("Status and server", "whoami", "GET", "/whoami"));
            list.Add(Call("Status and server", "generate_synthetic_activity", "POST", "/activity/synthetic"));

            // Tenants, users and credentials
            list.Add(List("Tenants, users and credentials", "list_tenants", "/tenants/enumerate"));
            list.Add(Call("Tenants, users and credentials", "get_tenant", "GET", "/tenants/{id}"));
            list.Add(Call("Tenants, users and credentials", "create_tenant", "POST", "/tenants"));
            list.Add(Call("Tenants, users and credentials", "update_tenant", "PUT", "/tenants/{id}"));
            list.Add(Call("Tenants, users and credentials", "delete_tenant", "DELETE", "/tenants/{id}"));
            list.Add(Call("Tenants, users and credentials", "set_tenant_state", "PUT", "/tenants/{id}/state"));
            list.Add(Call("Tenants, users and credentials", "get_tenant_entitlements", "GET", "/tenants/{id}/entitlements"));
            list.Add(Call("Tenants, users and credentials", "update_tenant_entitlements", "PUT", "/tenants/{id}/entitlements"));
            list.Add(Call("Tenants, users and credentials", "get_tenant_usage", "GET", "/tenants/{id}/usage"));
            list.Add(List("Tenants, users and credentials", "list_tenant_exports", "/tenants/{id}/exports/enumerate"));
            list.Add(Call("Tenants, users and credentials", "create_tenant_export", "POST", "/tenants/{id}/exports"));
            list.Add(Call("Tenants, users and credentials", "get_tenant_export", "GET", "/tenants/{id}/exports/{exportId}"));
            list.Add(List("Tenants, users and credentials", "list_users", "/users/enumerate"));
            list.Add(Call("Tenants, users and credentials", "get_user", "GET", "/users/{id}"));
            list.Add(Call("Tenants, users and credentials", "create_user", "POST", "/users"));
            list.Add(Call("Tenants, users and credentials", "update_user", "PUT", "/users/{id}"));
            list.Add(Call("Tenants, users and credentials", "delete_user", "DELETE", "/users/{id}"));
            list.Add(List("Tenants, users and credentials", "list_credentials", "/credentials/enumerate"));
            list.Add(Call("Tenants, users and credentials", "get_credential", "GET", "/credentials/{id}"));
            list.Add(Call("Tenants, users and credentials", "create_credential", "POST", "/credentials"));
            list.Add(Call("Tenants, users and credentials", "update_credential", "PUT", "/credentials/{id}"));
            list.Add(Call("Tenants, users and credentials", "delete_credential", "DELETE", "/credentials/{id}"));
            list.Add(Call("Tenants, users and credentials", "get_credential_approvals", "GET", "/credentials/{id}/approvals"));
            list.Add(Call("Tenants, users and credentials", "update_credential_approvals", "PUT", "/credentials/{id}/approvals"));
            list.Add(Call("Tenants, users and credentials", "create_harbor_credential", "POST", "/credentials/harbor"));
            list.Add(Call("Tenants, users and credentials", "create_harness_credential", "POST", "/credentials/harness"));
            list.Add(Call("Tenants, users and credentials", "create_provisioning_credential", "POST", "/credentials/provisioning"));
            list.Add(Call("Tenants, users and credentials", "create_enrollment_code", "POST", "/credentials/enrollment-codes"));
            list.Add(Call("Tenants, users and credentials", "rotate_credential", "POST", "/credentials/{id}/rotate"));
            list.Add(Call("Tenants, users and credentials", "rotate_credentials_issued_before_upgrade", "POST", "/credentials/rotate-issued-before-upgrade"));
            list.Add(Call("Tenants, users and credentials", "reveal_credential", "POST", "/credentials/{id}/reveal"));
            list.Add(List("Tenants, users and credentials", "list_reveals", "/reveals/enumerate"));
            list.Add(Call("Tenants, users and credentials", "get_credential_reveal_scope", "GET", "/credentials/{id}/reveal-scope"));
            list.Add(Call("Tenants, users and credentials", "update_credential_reveal_scope", "PUT", "/credentials/{id}/reveal-scope"));

            // Vault (AG-4.1 to AG-4.3)
            list.Add(List("Vault", "list_secret_grants", "/secret-grants/enumerate"));
            list.Add(Call("Vault", "grant_secret", "POST", "/secret-grants"));
            list.Add(Call("Vault", "preview_secret_grant", "POST", "/secret-grants/preview"));
            list.Add(Call("Vault", "get_secret_grant", "GET", "/secret-grants/{id}"));
            list.Add(Call("Vault", "revoke_secret_grant", "DELETE", "/secret-grants/{id}"));
            list.Add(List("Vault", "list_secret_uses", "/secret-uses/enumerate"));
            list.Add(List("Tool servers", "list_tool_servers", "/tool-servers/enumerate"));
            list.Add(Call("Tool servers", "register_tool_server", "POST", "/tool-servers"));
            list.Add(Call("Tool servers", "get_tool_server", "GET", "/tool-servers/{id}"));
            list.Add(Call("Tool servers", "update_tool_server", "PUT", "/tool-servers/{id}"));
            list.Add(Call("Tool servers", "remove_tool_server", "DELETE", "/tool-servers/{id}"));
            list.Add(Call("Tool servers", "probe_tool_server", "POST", "/tool-servers/{id}/probe"));
            list.Add(Call("Tool servers", "list_employee_tool_grants", "GET", "/employees/{id}/tool-grants"));
            list.Add(Call("Tool servers", "grant_tool_server", "POST", "/employees/{id}/tool-grants"));
            list.Add(Call("Tool servers", "revoke_tool_server_grant", "DELETE", "/employees/{id}/tool-grants/{serverId}"));
            list.Add(List("Vault", "list_secrets", "/secrets/enumerate"));
            list.Add(Call("Vault", "create_secret", "POST", "/secrets"));
            list.Add(Call("Vault", "get_secret", "GET", "/secrets/{id}"));
            list.Add(Call("Vault", "update_secret", "PUT", "/secrets/{id}"));
            list.Add(Call("Vault", "delete_secret", "DELETE", "/secrets/{id}"));
            list.Add(Call("Vault", "reveal_secret", "POST", "/secrets/{id}/reveal"));
            list.Add(Call("Vault", "rotate_master_key", "POST", "/vault/rotate-key"));
            // Slack and Teams (AG-16)
            list.Add(List("Chat", "list_chat_connections", "/chat/connections/enumerate"));
            list.Add(Call("Chat", "create_chat_connection", "POST", "/chat/connections"));
            list.Add(Call("Chat", "get_chat_connection", "GET", "/chat/connections/{id}"));
            list.Add(Call("Chat", "update_chat_connection", "PUT", "/chat/connections/{id}"));
            list.Add(Call("Chat", "delete_chat_connection", "DELETE", "/chat/connections/{id}"));
            list.Add(Call("Chat", "check_chat_channel", "POST", "/chat/connections/{id}/check-channel"));
            list.Add(Call("Chat", "get_chat_manifest", "GET", "/chat/manifests/{provider}"));
            list.Add(Call("Chat", "create_chat_link_code", "POST", "/chat/connections/{id}/link-code"));
            list.Add(List("Chat", "list_chat_links", "/chat/links/enumerate"));
            list.Add(Call("Chat", "create_chat_link", "POST", "/chat/links"));
            list.Add(Call("Chat", "get_chat_link", "GET", "/chat/links/{id}"));
            list.Add(Call("Chat", "update_chat_link", "PUT", "/chat/links/{id}"));
            list.Add(Call("Chat", "delete_chat_link", "DELETE", "/chat/links/{id}"));
            list.Add(Call("Chat", "test_chat_link", "POST", "/chat/links/{id}/test"));
            list.Add(List("Chat", "list_chat_people", "/chat/people/enumerate"));
            list.Add(Call("Chat", "delete_chat_person", "DELETE", "/chat/people/{id}"));
            list.Add(List("Chat", "list_chat_posts", "/chat/posts/enumerate"));

            // Triggers (AG-5.7)
            list.Add(List("Triggers", "list_triggers", "/triggers/enumerate"));
            list.Add(Call("Triggers", "create_trigger", "POST", "/triggers"));
            list.Add(Call("Triggers", "get_trigger", "GET", "/triggers/{id}"));
            list.Add(Call("Triggers", "update_trigger", "PUT", "/triggers/{id}"));
            list.Add(Call("Triggers", "delete_trigger", "DELETE", "/triggers/{id}"));
            list.Add(Call("Triggers", "test_trigger", "POST", "/triggers/{id}/test"));
            list.Add(List("Triggers", "list_trigger_fires", "/triggers/{id}/fires/enumerate"));
            list.Add(Call("Triggers", "get_trigger_fire", "GET", "/triggers/{id}/fires/{fireId}"));
            list.Add(Call("Vault", "get_outbound_allowed_networks", "GET", "/outbound/allowed-networks"));
            list.Add(Call("Vault", "update_outbound_allowed_networks", "PUT", "/outbound/allowed-networks"));
            list.Add(List("Tenants, users and credentials", "list_account_notices", "/account-notices/enumerate"));
            list.Add(Call("Tenants, users and credentials", "mark_account_notice_sent", "POST", "/account-notices/{id}/sent"));

            // Fleets
            list.Add(List("Fleets", "list_fleets", "/fleets/enumerate"));
            list.Add(Call("Fleets", "get_fleet", "GET", "/fleets/{id}"));
            list.Add(Call("Fleets", "create_fleet", "POST", "/fleets"));
            list.Add(Call("Fleets", "update_fleet", "PUT", "/fleets/{id}"));
            list.Add(Call("Fleets", "delete_fleet", "DELETE", "/fleets/{id}"));
            list.Add(Call("Fleets", "delete_fleets", "POST", "/fleets/delete/multiple"));

            // Vessels
            list.Add(List("Publishing", "list_fleet_dependencies", "/fleets/{id}/dependencies/enumerate"));
            list.Add(Call("Publishing", "scan_fleet_dependencies", "POST", "/fleets/{id}/dependencies/scan"));
            list.Add(List("Publishing", "list_propagations", "/propagations/enumerate"));
            list.Add(Call("Publishing", "get_propagation", "GET", "/propagations/{id}"));
            list.Add(Call("Publishing", "settle_propagation", "POST", "/propagations/{id}/settle"));
            list.Add(Call("Publishing", "open_dependent_updates", "POST", "/propagations"));
            list.Add(List("Publishing", "list_outward_posts", "/outward-posts/enumerate"));
            list.Add(Call("Publishing", "get_outward_post", "GET", "/outward-posts/{id}"));
            list.Add(Call("Publishing", "post_outward", "POST", "/outward-posts"));
            list.Add(List("Publishing", "list_toolchains", "/toolchains/enumerate"));
            list.Add(Call("Publishing", "probe_toolchains", "POST", "/toolchains/probe"));
            list.Add(Call("Publishing", "get_vessel_remote_protection", "GET", "/vessels/{id}/remote-protection"));
            list.Add(Call("Publishing", "get_release_workflow", "GET", "/releases/{id}/workflow"));
            list.Add(Call("Publishing", "start_release_workflow", "POST", "/releases/{id}/workflow"));
            list.Add(Call("Publishing", "get_release_audit", "GET", "/releases/{id}/audit"));
            list.Add(List("Publishing", "list_registries", "/registries/enumerate"));
            list.Add(Call("Publishing", "add_registry", "POST", "/registries"));
            list.Add(Call("Publishing", "get_registry", "GET", "/registries/{id}"));
            list.Add(Call("Publishing", "update_registry", "PUT", "/registries/{id}"));
            list.Add(Call("Publishing", "remove_registry", "DELETE", "/registries/{id}"));
            list.Add(Call("Publishing", "probe_registry", "POST", "/registries/{id}/probe"));
            list.Add(List("Publishing", "list_publish_intents", "/publish-intents/enumerate"));
            list.Add(Call("Publishing", "get_publish_intent", "GET", "/publish-intents/{id}"));
            list.Add(Call("Publishing", "abandon_publish_intent", "POST", "/publish-intents/{id}/abandon"));
            list.Add(Call("Publishing", "preview_release", "POST", "/releases/preview"));
            list.Add(Call("Publishing", "start_release", "POST", "/releases/start"));
            list.Add(Call("Publishing", "get_release_run", "GET", "/releases/{id}/run"));
            list.Add(Call("Publishing", "propose_version", "POST", "/releases/{id}/version"));
            list.Add(Call("Publishing", "retry_release", "POST", "/releases/{id}/retry"));
            list.Add(Call("Publishing", "cancel_release", "POST", "/releases/{id}/cancel"));
            list.Add(Call("Publishing", "propose_withdrawal", "POST", "/releases/{id}/withdraw"));
            list.Add(List("Publishing", "list_release_approvals", "/release-approvals/enumerate"));
            list.Add(Call("Publishing", "get_release_approval", "GET", "/release-approvals/{id}"));
            list.Add(Call("Publishing", "approve_release", "POST", "/release-approvals/{id}/approve"));
            list.Add(Call("Publishing", "deny_release", "POST", "/release-approvals/{id}/deny"));
            list.Add(Call("Publishing", "get_vessel_release_settings", "GET", "/vessels/{id}/release-settings"));
            list.Add(Call("Publishing", "update_vessel_release_settings", "PUT", "/vessels/{id}/release-settings"));
            list.Add(Call("Publishing", "list_objective_versions", "GET", "/objectives/{id}/versions"));
            list.Add(Call("Publishing", "approve_objective_version", "POST", "/objectives/{id}/versions"));
            list.Add(Call("Publishing", "revoke_objective_version", "DELETE", "/objectives/{id}/versions/{version}"));
            list.Add(List("Vessels", "list_vessels", "/vessels/enumerate"));
            list.Add(Call("Vessels", "get_vessel", "GET", "/vessels/{id}"));
            list.Add(Call("Vessels", "create_vessel", "POST", "/vessels"));
            list.Add(Call("Vessels", "scaffold_vessel", "POST", "/vessels/scaffold"));
            list.Add(Call("Vessels", "preview_vessel_scaffold", "POST", "/vessels/scaffold/preview"));
            list.Add(Call("Vessels", "update_vessel", "PUT", "/vessels/{id}"));
            list.Add(Call("Vessels", "update_vessel_context", "PATCH", "/vessels/{id}/context"));
            list.Add(Call("Vessels", "set_vessel_landing_mode", "PUT", "/vessels/{id}/landing-mode"));
            list.Add(Call("Vessels", "build_vessel_context", "POST", "/vessels/{id}/build-context"));
            list.Add(Call("Vessels", "delete_vessel", "DELETE", "/vessels/{id}"));
            list.Add(Call("Vessels", "delete_vessels", "POST", "/vessels/delete/multiple"));
            list.Add(Call("Vessels", "get_vessel_git_status", "GET", "/vessels/{id}/git-status"));
            list.Add(Call("Vessels", "get_vessel_readiness", "GET", "/vessels/{id}/readiness"));
            list.Add(Call("Vessels", "get_vessel_landing_preview", "GET", "/vessels/{id}/landing-preview"));
            list.Add(Call("Vessels", "get_vessel_activity_history", "GET", "/vessels/{id}/history/activity"));
            list.Add(Call("Vessels", "get_vessel_commit_history", "GET", "/vessels/{id}/history/commits"));
            list.Add(List("Vessels", "list_vessel_branches", "/vessels/{id}/branches/enumerate"));
            list.Add(Call("Vessels", "merge_vessel_branches", "POST", "/vessels/{id}/branches/merge"));
            list.Add(Call("Vessels", "push_vessel_branches", "POST", "/vessels/{id}/branches/push"));
            list.Add(Call("Vessels", "vessel_concurrency", "GET", "/vessels/{id}/concurrency"));
            list.Add(List("Vessels", "list_vessel_reservations", "/vessels/{id}/reservations/enumerate"));
            list.Add(Call("Vessels", "preview_mission_overlap", "POST", "/vessels/{id}/overlap-preview"));
            list.Add(Call("Vessels", "get_vessel_cleanup", "GET", "/vessels/{id}/cleanup"));
            list.Add(List("Vessels", "list_vessel_cleanup_resources", "/vessels/{id}/cleanup/resources/enumerate"));
            list.Add(Call("Vessels", "clean_up_vessel", "POST", "/vessels/{id}/cleanup"));
            list.Add(List("Vessels", "get_vessel_blackbox_doctor", "/vessels/{id}/blackbox-doctor/enumerate"));

            // Vessel import
            list.Add(Call("Vessel import", "discover_vessels", "POST", "/vessels/import/discover"));
            list.Add(Call("Vessel import", "browse_vessel_import_directories", "GET", "/vessels/import/browse"));
            list.Add(Call("Vessel import", "import_vessels", "POST", "/vessels/import"));
            list.Add(Call("Vessel import", "get_vessel_import_batch", "GET", "/vessels/import/batches/{id}"));
            list.Add(Call("Vessel import", "categorize_vessel_import", "POST", "/vessels/import/batches/{id}/categorize"));
            list.Add(Call("Vessel import", "get_vessel_import_default_prompt", "GET", "/vessels/import/categorization/default-prompt"));
            list.Add(Call("Vessel import", "apply_fleet_recommendations", "POST", "/vessels/import/batches/{id}/fleet-recommendations/apply"));

            // Vessel health
            list.Add(Call("Vessel health", "get_vessel_health_summary", "GET", "/vessel-health/summary"));
            list.Add(Call("Vessel health", "vessel_health", "GET", "/vessels/{id}/health"));
            list.Add(Call("Vessel health", "evaluate_vessel_health", "POST", "/vessel-health/evaluate"));
            list.Add(List("Vessel health", "list_vessel_dependencies", "/vessels/{id}/health/dependencies/enumerate"));
            list.Add(Call("Vessel health", "set_vessel_health_override", "PUT", "/vessels/{id}/health/overrides/{criterion}"));
            list.Add(Call("Vessel health", "delete_vessel_health_override", "DELETE", "/vessels/{id}/health/overrides/{criterion}"));

            // Workspace
            list.Add(Call("Workspace", "get_workspace_status", "GET", "/workspace/vessels/{vesselId}/status"));
            list.Add(Call("Workspace", "get_workspace_tree", "GET", "/workspace/vessels/{vesselId}/tree"));
            list.Add(Call("Workspace", "get_workspace_file", "GET", "/workspace/vessels/{vesselId}/file"));
            list.Add(Call("Workspace", "save_workspace_file", "PUT", "/workspace/vessels/{vesselId}/file"));
            list.Add(Call("Workspace", "create_workspace_directory", "POST", "/workspace/vessels/{vesselId}/directory"));
            list.Add(Call("Workspace", "rename_workspace_entry", "POST", "/workspace/vessels/{vesselId}/rename"));
            list.Add(Call("Workspace", "delete_workspace_entry", "DELETE", "/workspace/vessels/{vesselId}/entry"));
            list.Add(Call("Workspace", "get_workspace_changes", "GET", "/workspace/vessels/{vesselId}/changes"));
            list.Add(Call("Workspace", "get_workspace_diff", "GET", "/workspace/vessels/{vesselId}/diff"));
            list.Add(Call("Workspace", "search_workspace", "GET", "/workspace/vessels/{vesselId}/search"));
            list.Add(List("Workspace", "list_workspace_active_missions", "/workspace/vessels/{vesselId}/active-missions/enumerate"));
            list.Add(Call("Workspace", "run_workspace_command", "POST", "/workspace/vessels/{vesselId}/exec"));
            list.Add(Call("Workspace", "open_workspace_terminal", "POST", "/workspace/vessels/{vesselId}/open-terminal"));

            // Voyages
            list.Add(List("Voyages", "list_voyages", "/voyages/enumerate"));
            list.Add(List("Voyages", "list_voyage_progress", "/voyages/progress/enumerate").BodyFrom("status"));
            list.Add(Call("Voyages", "get_voyage", "GET", "/voyages/{id}"));
            list.Add(Call("Voyages", "create_voyage", "POST", "/voyages"));
            list.Add(Call("Voyages", "set_voyage_landing_mode", "PUT", "/voyages/{id}/landing-mode"));
            list.Add(Call("Voyages", "cancel_voyage", "DELETE", "/voyages/{id}"));
            list.Add(Call("Voyages", "purge_voyage", "DELETE", "/voyages/{id}/purge"));
            list.Add(Call("Voyages", "delete_voyages", "POST", "/voyages/delete/multiple"));
            list.Add(Call("Voyages", "get_voyage_blockers", "GET", "/voyages/{id}/blockers"));
            list.Add(Call("Voyages", "voyage_tree", "GET", "/voyages/{id}/tree"));
            list.Add(Call("Voyages", "get_voyage_flow", "GET", "/voyages/{id}/flow"));

            // Missions
            list.Add(List("Missions", "list_missions", "/missions/enumerate"));
            list.Add(List("Missions", "list_missions_summary", "/missions/summaries/enumerate"));
            list.Add(Call("Missions", "get_mission", "GET", "/missions/{id}"));
            list.Add(Call("Missions", "explain_assignment", "GET", "/missions/{id}/assignment"));
            list.Add(Call("Missions", "create_mission", "POST", "/missions"));
            list.Add(Call("Missions", "update_mission", "PUT", "/missions/{id}"));
            list.Add(Call("Missions", "transition_mission_status", "PUT", "/missions/{id}/status").BodyFrom("status"));
            list.Add(Call("Missions", "cancel_mission", "DELETE", "/missions/{id}"));
            list.Add(Call("Missions", "purge_mission", "DELETE", "/missions/{id}/purge"));
            list.Add(Call("Missions", "delete_missions", "POST", "/missions/delete/multiple"));
            list.Add(Call("Missions", "restart_mission", "POST", "/missions/{id}/restart"));
            list.Add(Call("Missions", "retry_landing", "POST", "/missions/{id}/retry-landing"));
            list.Add(Call("Missions", "approve_mission_review", "POST", "/missions/{id}/review/approve"));
            list.Add(Call("Missions", "deny_mission_review", "POST", "/missions/{id}/review/deny"));
            list.Add(Call("Missions", "get_mission_diff", "GET", "/missions/{id}/diff"));
            list.Add(Call("Missions", "get_mission_log", "GET", "/missions/{id}/log").QueryFrom("lines", "offset"));
            list.Add(Call("Missions", "get_mission_instructions", "GET", "/missions/{id}/instructions"));
            list.Add(Call("Missions", "get_mission_landing_preview", "GET", "/missions/{id}/landing-preview"));
            list.Add(Call("Missions", "evaluate_autoland", "GET", "/missions/{id}/evaluate-autoland"));
            list.Add(Call("Missions", "get_mission_flow", "GET", "/missions/{id}/flow"));
            list.Add(Call("Missions", "get_mission_attempts", "GET", "/missions/{id}/attempts"));
            list.Add(Call("Missions", "get_mission_submissions", "GET", "/missions/{id}/submissions"));
            list.Add(List("Missions", "list_mission_waits", "/missions/{id}/waits/enumerate"));
            list.Add(List("Missions", "list_handoff_artifacts", "/missions/{id}/handoff-artifacts/enumerate"));
            list.Add(Call("Missions", "get_handoff_artifact", "GET", "/handoff-artifacts/{id}"));
            list.Add(Call("Missions", "get_mission_history", "GET", "/missions/history"));
            list.Add(Call("Missions", "lint_mission_brief", "POST", "/missions/lint-brief"));
            list.Add(Call("Missions", "get_mission_pull_request", "GET", "/missions/{id}/github/pull-request"));
            list.Add(List("Missions", "list_mission_pull_request_checks", "/missions/{id}/github/pull-request/checks/enumerate"));
            list.Add(List("Missions", "list_mission_pull_request_comments", "/missions/{id}/github/pull-request/comments/enumerate"));
            list.Add(List("Missions", "list_mission_pull_request_reviews", "/missions/{id}/github/pull-request/reviews/enumerate"));
            list.Add(Call("Missions", "get_concurrency_metrics", "GET", "/metrics/concurrency"));

            // Captains
            list.Add(List("Captains", "list_captains", "/captains/enumerate"));
            list.Add(Call("Captains", "get_captain", "GET", "/captains/{id}"));
            list.Add(Call("Captains", "create_captain", "POST", "/captains"));
            list.Add(Call("Captains", "update_captain", "PUT", "/captains/{id}"));
            list.Add(Call("Captains", "delete_captain", "DELETE", "/captains/{id}"));
            list.Add(Call("Captains", "delete_captains", "POST", "/captains/delete/multiple"));
            list.Add(Call("Captains", "stop_captain", "POST", "/captains/{id}/stop").IdFrom("captainId"));
            list.Add(Call("Captains", "release_captain", "POST", "/captains/{id}/unquarantine"));
            list.Add(Call("Captains", "chat_with_captain", "POST", "/captains/{id}/chat"));
            list.Add(Call("Captains", "get_captain_log", "GET", "/captains/{id}/log").QueryFrom("lines", "offset"));
            list.Add(List("Captains", "get_captain_tools", "/captains/{id}/tools/enumerate"));
            list.Add(Call("Captains", "evaluate_captain", "POST", "/captains/{id}/evaluate"));
            list.Add(Call("Captains", "get_captain_first_response", "GET", "/captains/{id}/first-response"));
            list.Add(Call("Captains", "get_captain_stage_speed", "GET", "/captains/{id}/stage-speed"));
            list.Add(Call("Captains", "get_stage_speed", "GET", "/stage-speed"));
            list.Add(Call("Captains", "capture_captain_usage", "POST", "/captains/{id}/usage/capture"));
            list.Add(Call("Captains", "set_captain_cli_permission_policy", "PUT", "/captains/{id}/cli-permission-policy"));
            list.Add(Call("Captains", "list_installed_runtimes", "GET", "/runtimes/installed"));
            list.Add(List("Captains", "list_mux_endpoints", "/runtimes/mux/endpoints/enumerate"));
            list.Add(Call("Captains", "get_mux_endpoint", "GET", "/runtimes/mux/endpoints/{name}"));

            // Audit
            list.Add(List("Audit", "list_agent_acts", "/audit/agents/enumerate"));
            list.Add(Call("Audit", "get_agent_act", "GET", "/audit/agents/{id}"));

            // Captain selection
            list.Add(Call("Captain selection", "preview_captain_selection", "POST", "/captain-selection/preview"));
            list.Add(Call("Captain selection", "preview_mission_captain_selection", "POST", "/missions/{id}/captain-selection/preview"));
            list.Add(Call("Captain selection", "get_captain_selection", "GET", "/missions/{id}/captain-selection"));
            list.Add(List("Captain selection", "get_captain_selection_history", "/missions/{id}/captain-selection/history/enumerate"));
            list.Add(Call("Captain selection", "authorize_captain_selection_recovery", "POST", "/missions/{id}/captain-selection/recovery"));
            list.Add(Call("Captain selection", "get_captain_selection_decision", "GET", "/captain-selection-decisions/{id}"));
            list.Add(List("Captain selection", "list_captain_selection_candidates", "/captain-selection-decisions/{id}/candidates/enumerate"));

            // Runtime logins
            list.Add(List("Runtime logins", "list_runtime_logins", "/runtime-logins/enumerate"));
            list.Add(Call("Runtime logins", "get_runtime_login", "GET", "/runtime-logins/{id}"));
            list.Add(Call("Runtime logins", "create_runtime_login", "POST", "/runtime-logins"));
            list.Add(Call("Runtime logins", "update_runtime_login", "PUT", "/runtime-logins/{id}"));
            list.Add(Call("Runtime logins", "delete_runtime_login", "DELETE", "/runtime-logins/{id}"));
            list.Add(Call("Runtime logins", "verify_runtime_login", "POST", "/runtime-logins/{id}/verify"));
            list.Add(Call("Runtime logins", "drain_runtime_login", "POST", "/runtime-logins/{id}/drain"));
            list.Add(Call("Runtime logins", "get_runtime_logins_summary", "GET", "/runtime-logins/summary"));
            list.Add(Call("Runtime logins", "discover_runtime_logins", "GET", "/runtime-logins/discover"));
            list.Add(Call("Runtime logins", "adopt_runtime_login", "POST", "/runtime-logins/adopt"));
            list.Add(Call("Runtime logins", "import_runtime_login", "POST", "/runtime-logins/{id}/import"));
            list.Add(Call("Runtime logins", "get_runtime_login_sign_in", "GET", "/runtime-logins/{id}/sign-in"));
            list.Add(Call("Runtime logins", "open_runtime_login_terminal", "POST", "/runtime-logins/{id}/open-terminal"));
            list.Add(Call("Runtime logins", "set_runtime_login_api_key", "PUT", "/runtime-logins/{id}/api-key"));
            list.Add(Call("Runtime logins", "get_runtime_login_usage", "GET", "/runtime-logins/{id}/usage"));
            list.Add(List("Runtime logins", "list_runtime_login_captains", "/runtime-logins/{id}/captains/enumerate"));

            // CLI permissions
            list.Add(List("CLI permissions", "list_cli_permission_requests", "/cli-permissions/requests/enumerate").BodyFrom("status", "captainId"));
            list.Add(Call("CLI permissions", "get_cli_permission_request", "GET", "/cli-permissions/requests/{id}"));
            list.Add(Call("CLI permissions", "decide_cli_permission_request", "POST", "/cli-permissions/requests/{id}/decide"));
            list.Add(Call("CLI permissions", "get_cli_permission_rule", "GET", "/cli-permissions/rules/{id}"));
            list.Add(Call("CLI permissions", "create_cli_permission_rule", "POST", "/cli-permissions/rules"));
            list.Add(Call("CLI permissions", "update_cli_permission_rule", "PUT", "/cli-permissions/rules/{id}"));
            list.Add(Call("CLI permissions", "delete_cli_permission_rule", "DELETE", "/cli-permissions/rules/{id}"));

            // Events and history
            list.Add(List("Events and history", "list_events", "/events/enumerate"));
            list.Add(Call("Events and history", "get_event", "GET", "/events/{id}"));
            list.Add(Call("Events and history", "delete_event", "DELETE", "/events/{id}"));
            list.Add(Call("Events and history", "delete_events", "POST", "/events/delete/multiple"));
            list.Add(List("Events and history", "list_history", "/history/enumerate"));

            // Docks
            list.Add(List("Scratch workspaces and artifacts", "list_scratch_workspaces", "/scratch-workspaces/enumerate"));
            list.Add(Call("Scratch workspaces and artifacts", "get_scratch_workspace", "GET", "/scratch-workspaces/{id}"));
            list.Add(Call("Scratch workspaces and artifacts", "clean_scratch_workspace", "POST", "/scratch-workspaces/{id}/clean"));
            list.Add(Call("Scratch workspaces and artifacts", "get_scratch_tree", "GET", "/workspace/scratch/{id}/tree"));
            list.Add(Call("Scratch workspaces and artifacts", "get_scratch_file", "GET", "/workspace/scratch/{id}/file"));
            list.Add(Call("Scratch workspaces and artifacts", "save_scratch_file", "PUT", "/workspace/scratch/{id}/file"));
            list.Add(Call("Scratch workspaces and artifacts", "search_scratch_workspace", "GET", "/workspace/scratch/{id}/search"));
            list.Add(List("Scratch workspaces and artifacts", "list_artifacts", "/artifacts/enumerate"));
            list.Add(Call("Scratch workspaces and artifacts", "get_artifact", "GET", "/artifacts/{id}"));
            list.Add(Call("Scratch workspaces and artifacts", "attach_artifact", "POST", "/artifacts/{id}/attachments"));
            list.Add(Call("Scratch workspaces and artifacts", "delete_artifact", "DELETE", "/artifacts/{id}"));
            list.Add(List("Docks", "list_docks", "/docks/enumerate"));
            list.Add(Call("Docks", "get_dock", "GET", "/docks/{id}"));
            list.Add(Call("Docks", "delete_dock", "DELETE", "/docks/{id}"));
            list.Add(Call("Docks", "purge_dock", "DELETE", "/docks/{id}/purge"));
            list.Add(Call("Docks", "delete_docks", "POST", "/docks/delete/multiple"));
            list.Add(Call("Docks", "repair_dock", "POST", "/docks/{id}/repair"));
            list.Add(Call("Docks", "unstick_dock", "POST", "/docks/{id}/unstick"));

            // Merge queue
            list.Add(List("Merge queue", "list_merge_queue", "/merge-queue/enumerate"));
            list.Add(Call("Merge queue", "get_merge_entry", "GET", "/merge-queue/{id}"));
            list.Add(Call("Merge queue", "enqueue_merge", "POST", "/merge-queue"));
            list.Add(Call("Merge queue", "cancel_merge", "DELETE", "/merge-queue/{id}"));
            list.Add(Call("Merge queue", "process_merge_queue", "POST", "/merge-queue/process"));
            list.Add(Call("Merge queue", "process_merge_entry", "POST", "/merge-queue/{id}/process"));
            list.Add(Call("Merge queue", "purge_merge_entry", "DELETE", "/merge-queue/{id}/purge"));
            list.Add(Call("Merge queue", "purge_merge_entries", "POST", "/merge-queue/purge"));

            // Executives and conversations
            list.Add(List("Executives and conversations", "list_executives", "/executives/enumerate"));
            list.Add(Call("Executives and conversations", "get_executive", "GET", "/executives/{id}"));
            list.Add(Call("Executives and conversations", "get_executive_readiness", "GET", "/executives/{id}/readiness"));
            list.Add(Call("Executives and conversations", "list_executive_templates", "GET", "/executives/templates"));
            list.Add(Call("Executives and conversations", "preview_executive", "POST", "/executives/preview"));
            list.Add(Call("Executives and conversations", "create_executive", "POST", "/executives"));
            list.Add(Call("Executives and conversations", "update_executive", "PUT", "/executives/{id}"));
            list.Add(Call("Executives and conversations", "retire_executive", "DELETE", "/executives/{id}"));
            list.Add(List("Executives and conversations", "list_office_members", "/executives/{id}/members/enumerate"));
            list.Add(Call("Executives and conversations", "set_office_member", "PUT", "/executives/{id}/members/{userId}"));
            list.Add(Call("Executives and conversations", "remove_office_member", "DELETE", "/executives/{id}/members/{userId}"));
            list.Add(List("Executives and conversations", "list_conversations", "/conversations/enumerate"));
            list.Add(Call("Executives and conversations", "get_conversation", "GET", "/conversations/{id}"));
            list.Add(Call("Executives and conversations", "create_conversation", "POST", "/conversations"));
            list.Add(Call("Executives and conversations", "update_conversation", "PUT", "/conversations/{id}"));
            list.Add(Call("Executives and conversations", "delete_conversation", "DELETE", "/conversations/{id}"));
            list.Add(Call("Executives and conversations", "delete_conversations", "POST", "/conversations/delete/multiple"));
            list.Add(Call("Executives and conversations", "move_conversations", "POST", "/conversations/move"));
            list.Add(List("Executives and conversations", "list_conversation_folders", "/conversation-folders/enumerate"));
            list.Add(Call("Executives and conversations", "get_conversation_folder", "GET", "/conversation-folders/{id}"));
            list.Add(Call("Executives and conversations", "create_conversation_folder", "POST", "/conversation-folders"));
            list.Add(Call("Executives and conversations", "update_conversation_folder", "PUT", "/conversation-folders/{id}"));
            list.Add(Call("Executives and conversations", "delete_conversation_folder", "DELETE", "/conversation-folders/{id}"));
            list.Add(List("Executives and conversations", "list_conversation_messages", "/conversations/{id}/messages/enumerate"));
            list.Add(Call("Executives and conversations", "send_conversation_message", "POST", "/conversations/{id}/messages"));
            list.Add(List("Executives and conversations", "list_conversation_tool_calls", "/conversations/{id}/tool-calls/enumerate"));
            list.Add(Call("Executives and conversations", "answer_conversation_questions", "POST", "/conversations/{id}/questions/{questionSetId}/answer"));
            list.Add(Call("Executives and conversations", "dismiss_conversation_questions", "POST", "/conversations/{id}/questions/{questionSetId}/dismiss"));
            list.Add(Call("Executives and conversations", "cancel_turn", "POST", "/conversations/{id}/cancel"));
            list.Add(Call("Executives and conversations", "reassign_conversation_captain", "POST", "/conversations/{id}/captain-reassign"));
            list.Add(Call("Executives and conversations", "summarize_conversation", "POST", "/conversations/{id}/summarize"));
            list.Add(Call("Executives and conversations", "mark_conversation_read", "POST", "/conversations/{id}/read"));
            list.Add(Call("Executives and conversations", "mark_conversation_unread", "POST", "/conversations/{id}/unread"));
            list.Add(Call("Executives and conversations", "list_conversation_actions", "GET", "/conversations/actions"));
            list.Add(Call("Executives and conversations", "run_conversation_action", "POST", "/conversations/{id}/actions"));
            list.Add(List("Executives and conversations", "list_proposals", "/conversations/{id}/proposals/enumerate"));
            list.Add(Call("Executives and conversations", "approve_proposal", "POST", "/conversations/{id}/proposals/{pid}/approve"));
            list.Add(Call("Executives and conversations", "deny_proposal", "POST", "/conversations/{id}/proposals/{pid}/deny"));
            list.Add(Call("Inbox", "get_inbox_item", "GET", "/inbox/{id}"));
            list.Add(Call("Inbox", "answer_inbox_item", "POST", "/inbox/{id}/answer"));
            list.Add(Call("Inbox", "snooze_inbox_item", "POST", "/inbox/{id}/snooze"));
            list.Add(Call("Inbox", "dismiss_inbox_notices", "POST", "/inbox/dismiss"));
            list.Add(List("Executives and conversations", "list_conversation_work", "/conversations/{id}/work/enumerate"));
            list.Add(Call("Executives and conversations", "get_conversation_work", "GET", "/conversations/{id}/work/{workId}"));
            list.Add(List("Executives and conversations", "list_conversation_work_missions", "/conversations/{id}/work/{workId}/missions/enumerate"));
            list.Add(List("Executives and conversations", "list_conversation_work_targets", "/conversations/{id}/work/{workId}/targets/enumerate"));

            // Employees and the organization
            list.Add(Call("Employees and the organization", "get_employee", "GET", "/employees/{id}"));
            list.Add(Call("Employees and the organization", "set_employee_cli_permission_policy", "PUT", "/employees/{id}/cli-permission-policy"));
            list.Add(Call("Employees and the organization", "get_employee_by_name", "GET", "/employees/by-name/{name}"));
            list.Add(Call("Employees and the organization", "create_employee", "POST", "/employees"));
            list.Add(Call("Employees and the organization", "update_employee", "PUT", "/employees/{id}"));
            list.Add(Call("Employees and the organization", "retire_employee", "DELETE", "/employees/{id}"));
            list.Add(Call("Employees and the organization", "get_employee_duties", "GET", "/employees/{id}/duties"));
            list.Add(Call("Employees and the organization", "get_employee_track_record", "GET", "/employees/{id}/track-record"));
            list.Add(Call("Employees and the organization", "get_employee_revision", "GET", "/employees/{id}/revisions/{number}"));
            list.Add(Call("Employees and the organization", "rollback_employee", "POST", "/employees/{id}/revisions/{number}/rollback"));
            list.Add(List("Employees and the organization", "list_authority", "/employees/{id}/authority/enumerate"));
            list.Add(Call("Employees and the organization", "grant_authority", "POST", "/employees/{id}/authority"));
            list.Add(Call("Employees and the organization", "revoke_authority", "DELETE", "/employees/{id}/authority/{itemId}"));
            list.Add(Call("Employees and the organization", "preview_authority", "POST", "/employees/{id}/authority/preview"));
            list.Add(List("Employees and the organization", "list_standing_approvals", "/standing-approvals/enumerate"));
            list.Add(Call("Employees and the organization", "create_standing_approval", "POST", "/standing-approvals"));
            list.Add(Call("Employees and the organization", "revoke_standing_approval", "DELETE", "/standing-approvals/{id}"));
            list.Add(Call("Employees and the organization", "preview_move", "POST", "/employees/{id}/move/preview"));
            list.Add(Call("Employees and the organization", "move_employee", "POST", "/employees/{id}/move"));
            list.Add(Call("Employees and the organization", "preview_retire", "POST", "/employees/{id}/retire/preview"));
            list.Add(Call("Employees and the organization", "restore_employee", "POST", "/employees/{id}/restore"));
            list.Add(Call("Employees and the organization", "preview_retune", "POST", "/employees/{id}/retune/preview"));
            list.Add(Call("Employees and the organization", "retune_employee", "POST", "/employees/{id}/retune"));
            list.Add(Call("Employees and the organization", "get_employee_locks", "GET", "/employees/{id}/locks"));
            list.Add(Call("Employees and the organization", "lock_employee", "PUT", "/employees/{id}/locks"));
            list.Add(Call("Employees and the organization", "unlock_employee", "DELETE", "/employees/{id}/locks"));
            list.Add(Call("Employees and the organization", "get_employee_envelopes", "GET", "/employees/{id}/envelopes"));
            list.Add(Call("Employees and the organization", "set_employee_envelope", "PUT", "/employees/{id}/envelopes"));
            list.Add(Call("Employees and the organization", "preview_fit", "POST", "/plans/fit/preview"));
            list.Add(Call("Employees and the organization", "get_plan_fit", "GET", "/plans/{id}/fit"));
            list.Add(Call("Employees and the organization", "set_slice_target", "PUT", "/plans/{id}/slices/{n}/target"));
            list.Add(Call("Employees and the organization", "start_trial", "POST", "/employees/{id}/trials"));
            list.Add(Call("Employees and the organization", "get_trial", "GET", "/trials/{id}"));
            list.Add(Call("Employees and the organization", "stop_trial", "POST", "/trials/{id}/stop"));
            list.Add(Call("Employees and the organization", "list_evaluation_sets", "GET", "/evaluation-sets"));
            list.Add(Call("Employees and the organization", "approve_evaluation_set", "PUT", "/evaluation-sets/{packId}"));
            list.Add(Call("Employees and the organization", "withdraw_evaluation_set", "DELETE", "/evaluation-sets/{packId}"));
            list.Add(Call("Employees and the organization", "get_organization_tree", "GET", "/organization/tree").Or(new WebSocketCommandRoute(Constants.EmployeeIdPrefix, "employeeId", _Api + "/organization/tree/{id}")));
            list.Add(Call("Employees and the organization", "preview_employee_priorities", "POST", "/captain-selection/employee-priorities/preview"));
            list.Add(Call("Employees and the organization", "get_organization_advice", "GET", "/organization/advice"));
            list.Add(List("Employees and the organization", "list_organization_advice", "/organization/advice/enumerate"));
            list.Add(Call("Employees and the organization", "export_manifest", "GET", "/organization/manifest"));
            list.Add(Call("Employees and the organization", "preview_manifest", "POST", "/organization/manifest/apply/preview"));
            list.Add(Call("Employees and the organization", "apply_manifest", "POST", "/organization/manifest/apply"));
            list.Add(List("Employees and the organization", "list_manifest_applies", "/organization/manifest/applies/enumerate"));
            list.Add(Call("Employees and the organization", "get_manifest_apply", "GET", "/organization/manifest/applies/{id}"));
            list.Add(Call("Employees and the organization", "preview_company_structure", "GET", "/organization/company-structure"));
            list.Add(Call("Employees and the organization", "adopt_company_structure", "POST", "/organization/company-structure/adopt"));
            list.Add(Call("Employees and the organization", "revert_manifest", "POST", "/organization/manifest/applies/{id}/revert"));

            // Hiring and employee templates
            list.Add(Call("Hiring and templates", "hire_employee", "POST", "/employees/hire"));
            list.Add(Call("Hiring and templates", "preview_hire", "POST", "/employees/hire/preview"));
            list.Add(Call("Hiring and templates", "get_hire_request", "GET", "/hire-requests/{id}"));
            list.Add(Call("Hiring and templates", "approve_hire_request", "POST", "/hire-requests/{id}/approve"));
            list.Add(Call("Hiring and templates", "deny_hire_request", "POST", "/hire-requests/{id}/deny"));
            list.Add(Call("Hiring and templates", "create_employee_template", "POST", "/employee-templates"));
            list.Add(Call("Hiring and templates", "import_employee_template", "POST", "/employee-templates/import"));
            list.Add(Call("Hiring and templates", "get_employee_template", "GET", "/employee-templates/{id}"));
            list.Add(Call("Hiring and templates", "update_employee_template", "PUT", "/employee-templates/{id}"));
            list.Add(Call("Hiring and templates", "delete_employee_template", "DELETE", "/employee-templates/{id}"));
            list.Add(Call("Hiring and templates", "list_employee_template_library", "GET", "/employee-templates/library"));
            list.Add(Call("Hiring and templates", "get_employee_template_library_entry", "GET", "/employee-templates/library/{name}"));

            // Lineages and freezes
            list.Add(Call("Lineages and freezes", "get_lineage", "GET", "/lineages/{id}"));
            list.Add(Call("Lineages and freezes", "get_lineage_retrospective", "GET", "/lineages/{id}/retrospective"));
            list.Add(Call("Lineages and freezes", "close_lineage", "POST", "/lineages/{id}/close"));
            list.Add(Call("Lineages and freezes", "get_lineage_summary", "GET", "/lineages/{id}/summary"));
            list.Add(List("Lineages and freezes", "list_lineage_timeline", "/lineages/{id}/timeline/enumerate"));

            // Insights
            list.Add(Call("Insights", "get_insights_attention", "GET", "/insights/attention"));
            list.Add(Call("Insights", "get_insights_organization", "GET", "/insights/organization"));
            list.Add(Call("Insights", "get_insights_people", "GET", "/insights/people"));
            list.Add(Call("Insights", "get_insights_feedback", "GET", "/insights/feedback"));
            list.Add(Call("Insights", "get_insights_escalations", "GET", "/insights/escalations"));
            list.Add(Call("Insights", "get_insights_guards", "GET", "/insights/guards"));
            list.Add(Call("Insights", "get_insights_wakes", "GET", "/insights/wakes"));
            list.Add(Call("Insights", "get_insights_a2a", "GET", "/insights/a2a"));
            list.Add(Call("Insights", "get_insights_publishing", "GET", "/insights/publishing"));
            list.Add(Call("Insights", "get_insights_capacity", "GET", "/insights/capacity"));
            list.Add(Call("Insights", "get_insights_cost", "GET", "/insights/cost"));
            list.Add(Call("Insights", "get_insights_definitions", "GET", "/insights/definitions"));
            list.Add(Call("Insights", "get_insights_status", "GET", "/insights/status"));
            list.Add(Call("Insights", "roll_up_insights", "POST", "/insights/rollup"));
            list.Add(Call("Insights", "set_insights_time_zone", "PUT", "/insights/time-zone"));
            list.Add(Call("Insights", "get_employee_revision_effect", "GET", "/employees/{id}/revisions/{number}/effect"));

            // Consults and messages
            list.Add(Call("Consults and messages", "get_consult", "GET", "/consults/{id}"));
            list.Add(Call("Consults and messages", "send_message", "POST", "/messages"));
            list.Add(Call("Consults and messages", "get_message_thread", "GET", "/message-threads/{id}"));

            // Guards
            list.Add(Call("Guards", "get_guards", "GET", "/guards"));
            list.Add(Call("Guards", "set_guard", "PUT", "/guards"));
            list.Add(Call("Guards", "clear_guard", "DELETE", "/guards/{setting}"));
            list.Add(Call("Guards", "explain_guard", "GET", "/guards/effective"));

            // Agent tasks
            list.Add(Call("Agent tasks", "create_agent_task", "POST", "/agent-tasks"));
            list.Add(Call("Agent tasks", "get_agent_task", "GET", "/agent-tasks/{id}"));
            list.Add(Call("Escalations", "get_escalation", "GET", "/escalations/{id}"));
            list.Add(Call("Escalations", "answer_escalation", "POST", "/escalations/{id}/answer"));
            list.Add(Call("Escalations", "pass_up_escalation", "POST", "/escalations/{id}/pass-up"));
            list.Add(Call("Disputes", "get_dispute", "GET", "/disputes/{id}"));
            list.Add(Call("Disputes", "decide_dispute", "POST", "/disputes/{id}/decide"));

            // Findings
            list.Add(Call("Findings", "get_finding", "GET", "/findings/{id}"));
            list.Add(Call("Findings", "dispose_finding", "POST", "/findings/{id}/dispose"));
            list.Add(Call("Findings", "verify_finding", "POST", "/findings/{id}/verify"));
            list.Add(Call("Findings", "reopen_finding", "POST", "/findings/{id}/reopen"));
            list.Add(Call("Agent tasks", "cancel_agent_task", "POST", "/agent-tasks/{id}/cancel"));

            // A2A management (AG-4.23). The protocol endpoints under /a2a are exceptions: A2A has bindings of its own.
            list.Add(Call("A2A", "set_employee_exposure", "PUT", "/employees/{id}/exposure"));
            list.Add(Call("A2A", "list_a2a_signing_keys", "GET", "/a2a/signing-keys"));
            list.Add(Call("A2A", "rotate_a2a_signing_key", "POST", "/a2a/signing-keys/rotate"));

            // Desks, inboxes, reports, notification endpoints and delivery preferences
            list.Add(Call("Desks and reports", "get_employee_desk", "GET", "/employees/{id}/desk"));
            list.Add(List("Desks and reports", "list_employee_inbox", "/employees/{id}/inbox/enumerate"));
            list.Add(Call("Desks and reports", "get_report", "GET", "/reports/{id}"));
            list.Add(Call("Notification endpoints", "list_notification_events", "GET", "/notification-endpoints/events"));
            list.Add(Call("Notification endpoints", "create_notification_endpoint", "POST", "/notification-endpoints"));
            list.Add(Call("Notification endpoints", "get_notification_endpoint", "GET", "/notification-endpoints/{id}"));
            list.Add(Call("Notification endpoints", "update_notification_endpoint", "PUT", "/notification-endpoints/{id}"));
            list.Add(Call("Notification endpoints", "delete_notification_endpoint", "DELETE", "/notification-endpoints/{id}"));
            list.Add(Call("Notification endpoints", "test_notification_endpoint", "POST", "/notification-endpoints/{id}/test"));
            list.Add(List("Notification endpoints", "list_notification_deliveries", "/notification-endpoints/{id}/deliveries/enumerate"));
            list.Add(Call("Inbox", "get_delivery_preferences", "GET", "/inbox/preferences"));
            list.Add(Call("Inbox", "set_delivery_preferences", "PUT", "/inbox/preferences"));
            list.Add(Call("Standing orders", "create_standing_order", "POST", "/standing-orders"));
            list.Add(Call("Standing orders", "get_standing_order", "GET", "/standing-orders/{id}"));
            list.Add(Call("Standing orders", "update_standing_order", "PUT", "/standing-orders/{id}"));
            list.Add(Call("Standing orders", "pause_standing_order", "POST", "/standing-orders/{id}/pause"));
            list.Add(Call("Standing orders", "resume_standing_order", "POST", "/standing-orders/{id}/resume"));
            list.Add(Call("Standing orders", "wake_standing_order", "POST", "/standing-orders/{id}/wake"));
            list.Add(Call("Standing orders", "enumerate_standing_order_revisions", "POST", "/standing-orders/{id}/revisions/enumerate"));
            list.Add(Call("Standing orders", "get_wake", "GET", "/wakes/{id}"));
            list.Add(Call("Standing orders", "get_next_wake", "GET", "/employees/{id}/next-wake"));
            list.Add(Call("Standing orders", "schedule_wake", "POST", "/wakes"));
            list.Add(Call("Standing orders", "cancel_wake", "POST", "/wakes/{id}/cancel"));
            list.Add(Call("Lineages and freezes", "freeze", "POST", "/freezes"));
            list.Add(Call("Lineages and freezes", "preview_freeze", "POST", "/freezes/preview"));
            list.Add(Call("Lineages and freezes", "get_freeze", "GET", "/freezes/{id}"));
            list.Add(Call("Lineages and freezes", "unfreeze", "POST", "/freezes/{id}/release"));

            // Budgets
            list.Add(Call("Budgets", "set_budget", "POST", "/budgets"));
            list.Add(Call("Budgets", "get_budget", "GET", "/budgets/{id}"));
            list.Add(Call("Budgets", "clear_budget", "DELETE", "/budgets/{id}"));

            // Directory, Agent Cards and team connections
            list.Add(Call("Directory and cards", "find_employees", "GET", "/directory"));
            list.Add(Call("Directory and cards", "get_agent_card", "GET", "/employees/{id}/agent-card"));
            list.Add(Call("Directory and cards", "update_agent_card", "PUT", "/employees/{id}/agent-card"));
            list.Add(Call("Directory and cards", "lint_agent_card", "GET", "/employees/{id}/agent-card/lint"));
            list.Add(Call("Directory and cards", "connect_teams", "POST", "/team-connections"));
            list.Add(Call("Directory and cards", "get_team_connection", "GET", "/team-connections/{id}"));
            list.Add(Call("Directory and cards", "disconnect_teams", "DELETE", "/team-connections/{id}"));

            // Peers, remote employees and employees as MCP tools (AG-4.23)
            list.Add(Call("Peers and remote employees", "register_peer", "POST", "/a2a/peers"));
            list.Add(Call("Peers and remote employees", "get_peer", "GET", "/a2a/peers/{id}"));
            list.Add(Call("Peers and remote employees", "update_peer", "PUT", "/a2a/peers/{id}"));
            list.Add(Call("Peers and remote employees", "remove_peer", "DELETE", "/a2a/peers/{id}"));
            list.Add(Call("Peers and remote employees", "add_remote_employee", "POST", "/remote-employees"));
            list.Add(Call("Peers and remote employees", "get_remote_employee", "GET", "/remote-employees/{id}"));
            list.Add(Call("Peers and remote employees", "refresh_remote_agent_card", "POST", "/remote-employees/{id}/refresh"));
            list.Add(Call("Peers and remote employees", "accept_agent_card", "POST", "/remote-employees/{id}/accept-card"));
            list.Add(Call("Peers and remote employees", "hire_remote_employee", "POST", "/remote-employees/{id}/hire"));
            list.Add(Call("Peers and remote employees", "get_employee_mcp_tool", "GET", "/employees/{id}/mcp-tool"));
            list.Add(Call("Peers and remote employees", "offer_employee_mcp_tool", "PUT", "/employees/{id}/mcp-tool"));
            list.Add(Call("Peers and remote employees", "withdraw_employee_mcp_tool", "DELETE", "/employees/{id}/mcp-tool"));

            // Prompt templates and pipelines
            list.Add(List("Prompt templates and pipelines", "list_prompt_templates", "/prompt-templates/enumerate"));
            list.Add(Call("Prompt templates and pipelines", "get_prompt_template", "GET", "/prompt-templates/{name}"));
            list.Add(Call("Prompt templates and pipelines", "create_prompt_template", "POST", "/prompt-templates"));
            list.Add(Call("Prompt templates and pipelines", "update_prompt_template", "PUT", "/prompt-templates/{name}"));
            list.Add(Call("Prompt templates and pipelines", "reset_prompt_template", "POST", "/prompt-templates/{name}/reset"));
            list.Add(Call("Prompt templates and pipelines", "get_pipeline", "GET", "/pipelines/{name}"));
            list.Add(Call("Prompt templates and pipelines", "create_pipeline", "POST", "/pipelines"));
            list.Add(Call("Prompt templates and pipelines", "update_pipeline", "PUT", "/pipelines/{name}"));
            list.Add(Call("Prompt templates and pipelines", "delete_pipeline", "DELETE", "/pipelines/{name}"));
            list.Add(Call("Prompt templates and pipelines", "preview_stage_resolution", "POST", "/pipelines/{name}/resolution/preview"));
            list.Add(Call("Prompt templates and pipelines", "compose_pipeline", "POST", "/pipelines/compose"));
            list.Add(Call("Prompt templates and pipelines", "suggest_pipeline", "POST", "/pipelines/suggest"));

            // Objectives
            list.Add(List("Objectives", "list_objectives", "/objectives/enumerate"));
            list.Add(Call("Objectives", "get_objective", "GET", "/objectives/{id}"));
            list.Add(Call("Objectives", "create_objective", "POST", "/objectives"));
            list.Add(Call("Objectives", "update_objective", "PUT", "/objectives/{id}"));
            list.Add(Call("Objectives", "delete_objective", "DELETE", "/objectives/{id}"));
            list.Add(Call("Objectives", "reorder_objectives", "POST", "/objectives/reorder"));
            list.Add(Call("Objectives", "import_github_objectives", "POST", "/objectives/import/github"));

            // Playbooks, profiles, skills and memories
            list.Add(Call("Playbooks, profiles, skills and memories", "get_playbook", "GET", "/playbooks/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "create_playbook", "POST", "/playbooks"));
            list.Add(Call("Playbooks, profiles, skills and memories", "update_playbook", "PUT", "/playbooks/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "delete_playbook", "DELETE", "/playbooks/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "get_workflow_profile", "GET", "/workflow-profiles/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "create_workflow_profile", "POST", "/workflow-profiles"));
            list.Add(Call("Playbooks, profiles, skills and memories", "update_workflow_profile", "PUT", "/workflow-profiles/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "delete_workflow_profile", "DELETE", "/workflow-profiles/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "delete_workflow_profiles", "POST", "/workflow-profiles/delete/multiple"));
            list.Add(Call("Playbooks, profiles, skills and memories", "validate_workflow_profile", "POST", "/workflow-profiles/validate"));
            list.Add(Call("Playbooks, profiles, skills and memories", "resolve_workflow_profile", "GET", "/workflow-profiles/resolve/vessels/{vesselId}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "preview_workflow_profile", "GET", "/workflow-profiles/preview/vessels/{vesselId}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "get_project_profile", "GET", "/project-profiles/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "create_project_profile", "POST", "/project-profiles"));
            list.Add(Call("Playbooks, profiles, skills and memories", "update_project_profile", "PUT", "/project-profiles/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "delete_project_profile", "DELETE", "/project-profiles/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "validate_project_profile", "POST", "/project-profiles/validate"));
            list.Add(Call("Playbooks, profiles, skills and memories", "resolve_project_profile", "GET", "/project-profiles/resolve/vessels/{vesselId}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "preview_employee_prompt", "GET", "/project-profiles/{id}/employee-preview/{employee}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "get_skill", "GET", "/skills/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "create_skill", "POST", "/skills"));
            list.Add(Call("Playbooks, profiles, skills and memories", "update_skill", "PUT", "/skills/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "delete_skill", "DELETE", "/skills/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "get_employee_skills", "GET", "/employees/{id}/skills"));
            list.Add(Call("Playbooks, profiles, skills and memories", "set_employee_skills", "PUT", "/employees/{id}/skills"));
            list.Add(Call("Playbooks, profiles, skills and memories", "get_memory", "GET", "/memories/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "create_memory", "POST", "/memories"));
            list.Add(Call("Playbooks, profiles, skills and memories", "update_memory", "PUT", "/memories/{id}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "delete_memory", "DELETE", "/memories/{id}"));
            list.Add(List("Playbooks, profiles, skills and memories", "list_employee_memory", "/employees/{id}/memory/enumerate"));
            list.Add(Call("Playbooks, profiles, skills and memories", "create_employee_note", "POST", "/employees/{id}/memory"));
            list.Add(Call("Playbooks, profiles, skills and memories", "get_employee_note", "GET", "/employees/{id}/memory/{memoryId}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "update_employee_note", "PUT", "/employees/{id}/memory/{memoryId}"));
            list.Add(Call("Playbooks, profiles, skills and memories", "delete_employee_note", "DELETE", "/employees/{id}/memory/{memoryId}"));

            // Check runs and failure causes
            list.Add(Call("Check runs and failure causes", "run_check", "POST", "/check-runs"));
            list.Add(Call("Check runs and failure causes", "import_check_run", "POST", "/check-runs/import"));
            list.Add(Call("Check runs and failure causes", "sync_github_actions", "POST", "/check-runs/sync/github-actions"));
            list.Add(Call("Check runs and failure causes", "get_check_run", "GET", "/check-runs/{id}"));
            list.Add(Call("Check runs and failure causes", "retry_check_run", "POST", "/check-runs/{id}/retry"));
            list.Add(Call("Check runs and failure causes", "delete_check_run", "DELETE", "/check-runs/{id}"));
            list.Add(List("Check runs and failure causes", "list_stage_outcomes", "/stage-outcomes/enumerate"));
            list.Add(Call("Check runs and failure causes", "get_stage_outcome", "GET", "/stage-outcomes/{id}"));
            list.Add(Call("Check runs and failure causes", "classify_stage_outcome", "PUT", "/stage-outcomes/{id}/cause"));
            list.Add(Call("Check runs and failure causes", "reclassify_stage_outcomes", "POST", "/stage-outcomes/reclassify"));
            list.Add(Call("Check runs and failure causes", "draft_failure_cause_rule", "POST", "/stage-outcomes/{id}/rule"));
            list.Add(List("Check runs and failure causes", "list_failure_cause_rules", "/failure-cause-rules/enumerate"));
            list.Add(Call("Check runs and failure causes", "get_failure_cause_rule", "GET", "/failure-cause-rules/{id}"));
            list.Add(Call("Check runs and failure causes", "create_failure_cause_rule", "POST", "/failure-cause-rules"));
            list.Add(Call("Check runs and failure causes", "update_failure_cause_rule", "PUT", "/failure-cause-rules/{id}"));
            list.Add(Call("Check runs and failure causes", "delete_failure_cause_rule", "DELETE", "/failure-cause-rules/{id}"));

            // Releases, deployments and environments
            list.Add(Call("Releases, deployments and environments", "get_release", "GET", "/releases/{id}"));
            list.Add(Call("Releases, deployments and environments", "create_release", "POST", "/releases"));
            list.Add(Call("Releases, deployments and environments", "update_release", "PUT", "/releases/{id}"));
            list.Add(Call("Releases, deployments and environments", "delete_release", "DELETE", "/releases/{id}"));
            list.Add(Call("Releases, deployments and environments", "refresh_release", "POST", "/releases/{id}/refresh"));
            list.Add(List("Releases, deployments and environments", "list_release_pull_requests", "/releases/{id}/github/pull-requests/enumerate"));
            list.Add(Call("Releases, deployments and environments", "get_deployment", "GET", "/deployments/{id}"));
            list.Add(Call("Releases, deployments and environments", "create_deployment", "POST", "/deployments"));
            list.Add(Call("Releases, deployments and environments", "update_deployment", "PUT", "/deployments/{id}"));
            list.Add(Call("Releases, deployments and environments", "delete_deployment", "DELETE", "/deployments/{id}"));
            list.Add(Call("Releases, deployments and environments", "approve_deployment", "POST", "/deployments/{id}/approve"));
            list.Add(Call("Releases, deployments and environments", "deny_deployment", "POST", "/deployments/{id}/deny"));
            list.Add(Call("Releases, deployments and environments", "verify_deployment", "POST", "/deployments/{id}/verify"));
            list.Add(Call("Releases, deployments and environments", "rollback_deployment", "POST", "/deployments/{id}/rollback"));
            list.Add(List("Releases, deployments and environments", "list_environments", "/environments/enumerate"));
            list.Add(Call("Releases, deployments and environments", "get_environment", "GET", "/environments/{id}"));
            list.Add(Call("Releases, deployments and environments", "create_environment", "POST", "/environments"));
            list.Add(Call("Releases, deployments and environments", "update_environment", "PUT", "/environments/{id}"));
            list.Add(Call("Releases, deployments and environments", "delete_environment", "DELETE", "/environments/{id}"));

            // Incidents and runbooks
            list.Add(Call("Incidents and runbooks", "get_incident", "GET", "/incidents/{id}"));
            list.Add(Call("Incidents and runbooks", "create_incident", "POST", "/incidents"));
            list.Add(Call("Incidents and runbooks", "update_incident", "PUT", "/incidents/{id}"));
            list.Add(Call("Incidents and runbooks", "delete_incident", "DELETE", "/incidents/{id}"));
            list.Add(Call("Incidents and runbooks", "get_runbook", "GET", "/runbooks/{id}"));
            list.Add(Call("Incidents and runbooks", "create_runbook", "POST", "/runbooks"));
            list.Add(Call("Incidents and runbooks", "update_runbook", "PUT", "/runbooks/{id}"));
            list.Add(Call("Incidents and runbooks", "delete_runbook", "DELETE", "/runbooks/{id}"));
            list.Add(Call("Incidents and runbooks", "start_runbook_execution", "POST", "/runbooks/{id}/executions"));
            list.Add(Call("Incidents and runbooks", "get_runbook_execution", "GET", "/runbook-executions/{id}"));
            list.Add(Call("Incidents and runbooks", "update_runbook_execution", "PUT", "/runbook-executions/{id}"));
            list.Add(Call("Incidents and runbooks", "delete_runbook_execution", "DELETE", "/runbook-executions/{id}"));

            // Jobs and fleet actions
            list.Add(Call("Jobs and fleet actions", "get_job", "GET", "/jobs/{id}"));
            list.Add(Call("Jobs and fleet actions", "cancel_job", "POST", "/jobs/{id}/cancel"));
            list.Add(Call("Jobs and fleet actions", "get_fleet_action", "GET", "/fleet-actions/{id}"));
            list.Add(Call("Jobs and fleet actions", "create_fleet_action", "POST", "/fleet-actions"));
            list.Add(Call("Jobs and fleet actions", "update_fleet_action", "PUT", "/fleet-actions/{id}"));
            list.Add(Call("Jobs and fleet actions", "delete_fleet_action", "DELETE", "/fleet-actions/{id}"));
            list.Add(Call("Jobs and fleet actions", "run_fleet_action", "POST", "/fleet-actions/run"));
            list.Add(Call("Jobs and fleet actions", "run_saved_fleet_action", "POST", "/fleet-actions/{id}/run"));
            list.Add(Call("Jobs and fleet actions", "fleet_action_run_status", "GET", "/fleet-action-runs/{id}"));
            list.Add(Call("Jobs and fleet actions", "cancel_fleet_action_run", "POST", "/fleet-action-runs/{id}/cancel"));
            list.Add(Call("Jobs and fleet actions", "get_fleet_action_run_target", "GET", "/fleet-action-runs/{id}/targets/{targetId}"));

            // Harbors
            list.Add(Call("Harbors", "get_harbor", "GET", "/harbors/{id}"));
            list.Add(Call("Harbors", "create_harbor", "POST", "/harbors"));
            list.Add(Call("Harbors", "update_harbor", "PUT", "/harbors/{id}"));
            list.Add(Call("Harbors", "delete_harbor", "DELETE", "/harbors/{id}"));
            list.Add(Call("Harbors", "enable_harbor", "POST", "/harbors/{id}/enable"));
            list.Add(Call("Harbors", "disable_harbor", "POST", "/harbors/{id}/disable"));
            list.Add(Call("Harbors", "probe_harbor", "POST", "/harbors/{id}/probe"));
            list.Add(Call("Harbors", "get_harbor_metrics", "GET", "/harbors/{id}/metrics"));
            list.Add(List("Harbors", "list_harbor_jobs", "/harbors/{id}/jobs/enumerate"));
            list.Add(Call("Harbors", "stop_harbor_job", "POST", "/harbors/{id}/jobs/{jobId}/stop"));

            // Models
            list.Add(Call("Models", "get_model_endpoint", "GET", "/model-endpoints/{id}"));
            list.Add(Call("Models", "create_model_endpoint", "POST", "/model-endpoints"));
            list.Add(Call("Models", "update_model_endpoint", "PUT", "/model-endpoints/{id}"));
            list.Add(Call("Models", "delete_model_endpoint", "DELETE", "/model-endpoints/{id}"));
            list.Add(Call("Models", "duplicate_model_endpoint", "POST", "/model-endpoints/{id}/duplicate"));
            list.Add(Call("Models", "validate_model_endpoint", "POST", "/model-endpoints/{id}/validate"));
            list.Add(Call("Models", "evaluate_model_endpoint", "POST", "/model-endpoints/{id}/evaluate"));
            list.Add(Call("Models", "get_model_endpoint_first_response", "GET", "/model-endpoints/{id}/first-response"));
            list.Add(Call("Models", "health_check_model_endpoints", "POST", "/model-endpoints/health-check"));
            list.Add(List("Models", "list_model_probe_runs", "/model-probe-runs/enumerate"));
            list.Add(Call("Models", "get_model_probe_run", "GET", "/model-probe-runs/{id}"));
            list.Add(Call("Models", "cancel_model_probe_run", "POST", "/model-probe-runs/{id}/cancel"));
            list.Add(List("Models", "list_model_profiles", "/model-profiles/enumerate"));
            list.Add(Call("Models", "get_model_profile", "GET", "/model-profiles/{id}"));
            list.Add(Call("Models", "update_model_profile", "PUT", "/model-profiles/{id}"));
            list.Add(Call("Models", "set_model_profile_revision_compatibility", "PUT", "/model-profiles/{id}/revisions/{revisionId}/compatible-with"));
            list.Add(Call("Models", "get_model_scorecard", "GET", "/model-profiles/{id}/scorecard"));
            list.Add(List("Models", "list_model_alerts", "/model-alerts/enumerate"));
            list.Add(Call("Models", "get_model_alert", "GET", "/model-alerts/{id}"));
            list.Add(Call("Models", "evaluate_model_alerts", "POST", "/model-alerts/evaluate"));
            list.Add(Call("Models", "apply_model_alert_action", "POST", "/model-alerts/{id}/apply"));
            list.Add(Call("Models", "ignore_model_alert", "POST", "/model-alerts/{id}/ignore"));
            list.Add(Call("Models", "get_model_alert_thresholds", "GET", "/model-alerts/thresholds"));
            list.Add(Call("Models", "update_model_alert_thresholds", "PUT", "/model-alerts/thresholds"));

            // Batteries and reliability
            list.Add(List("Batteries and reliability", "list_battery_packs", "/battery/packs/enumerate"));
            list.Add(Call("Batteries and reliability", "get_battery_pack", "GET", "/battery/packs/{packId}"));
            list.Add(Call("Batteries and reliability", "create_battery_pack", "POST", "/battery/packs"));
            list.Add(Call("Batteries and reliability", "delete_battery_pack", "DELETE", "/battery/packs/{packId}"));
            list.Add(Call("Batteries and reliability", "update_battery_pack_manifest", "PUT", "/battery/packs/{packId}/manifest"));
            list.Add(Call("Batteries and reliability", "validate_battery_pack", "POST", "/battery/packs/{packId}/validate"));
            list.Add(Call("Batteries and reliability", "read_battery_pack_file", "GET", "/battery/packs/{packId}/files"));
            list.Add(Call("Batteries and reliability", "write_battery_pack_file", "PUT", "/battery/packs/{packId}/files"));
            list.Add(Call("Batteries and reliability", "delete_battery_pack_file", "DELETE", "/battery/packs/{packId}/files"));
            list.Add(List("Batteries and reliability", "list_battery_runs", "/battery/runs/enumerate"));
            list.Add(Call("Batteries and reliability", "get_battery_run", "GET", "/battery/runs/{id}"));
            list.Add(Call("Batteries and reliability", "run_battery", "POST", "/battery/runs"));
            list.Add(Call("Batteries and reliability", "run_reviewer_battery", "POST", "/battery/reviewer-runs"));
            list.Add(Call("Batteries and reliability", "cancel_battery_run", "POST", "/battery/runs/{id}/cancel"));
            list.Add(List("Batteries and reliability", "list_battery_results", "/battery/runs/{id}/results/enumerate"));
            list.Add(Call("Batteries and reliability", "get_reliability_summary", "GET", "/reliability/summary"));
            list.Add(List("Batteries and reliability", "list_gate_reports", "/reliability/gate-reports/enumerate"));
            list.Add(Call("Batteries and reliability", "get_gate_report", "GET", "/reliability/gate-reports/{id}"));
            list.Add(Call("Batteries and reliability", "create_gate_report", "POST", "/reliability/gate-reports"));

            // Usage
            list.Add(List("Usage", "usage_status", "/usage/latest/enumerate"));
            list.Add(List("Usage", "list_usage_snapshots", "/usage/snapshots/enumerate"));
            list.Add(List("Usage", "list_usage_missions", "/usage/missions/enumerate"));
            list.Add(Call("Usage", "get_usage_series", "GET", "/usage/series"));
            list.Add(Call("Usage", "get_usage_pricing_status", "GET", "/usage/pricing"));
            list.Add(Call("Usage", "refresh_usage_pricing", "POST", "/usage/pricing/refresh"));
            list.Add(Call("Usage", "token_usage_summary", "GET", "/token-usage/summary"));
            list.Add(List("Usage", "list_token_usage", "/token-usage/enumerate"));
            list.Add(Call("Usage", "delete_token_usage_by_filter", "POST", "/token-usage/delete/by-filter"));
            list.Add(Call("Usage", "generate_synthetic_token_usage", "POST", "/token-usage/synthetic"));

            // Request history
            list.Add(List("Request history", "list_request_history", "/request-history/enumerate"));
            list.Add(Call("Request history", "get_request_history", "GET", "/request-history/{id}"));
            list.Add(Call("Request history", "get_request_history_summary", "GET", "/request-history/summary"));
            list.Add(Call("Request history", "delete_request_history", "DELETE", "/request-history/{id}"));
            list.Add(Call("Request history", "delete_request_histories", "POST", "/request-history/delete/multiple"));
            list.Add(Call("Request history", "delete_request_history_by_filter", "POST", "/request-history/delete/by-filter"));

            // Push devices
            list.Add(List("Push devices", "list_push_devices", "/push/devices/enumerate"));
            list.Add(Call("Push devices", "register_push_device", "POST", "/push/devices"));
            list.Add(Call("Push devices", "update_push_device", "PUT", "/push/devices/{id}"));
            list.Add(Call("Push devices", "delete_push_device", "DELETE", "/push/devices/{id}"));
            list.Add(Call("Push devices", "test_push_device", "POST", "/push/devices/{id}/test"));

            // Black box
            list.Add(Call("Black box", "blackbox.get", "GET", "/blackbox/{id}").IdFrom("data.entryId").Or(new WebSocketCommandRoute(Constants.MissionIdPrefix, "missionId", _Api + "/missions/{id}/blackbox"), new WebSocketCommandRoute(Constants.VoyageIdPrefix, "voyageId", _Api + "/voyages/{id}/blackbox")));
            list.Add(Call("Black box", "blackbox.brief", "GET", "/blackbox/{id}/brief").IdFrom("data.entryId").Or(new WebSocketCommandRoute(Constants.MissionIdPrefix, "missionId", _Api + "/missions/{id}/blackbox/brief"), new WebSocketCommandRoute(Constants.VoyageIdPrefix, "voyageId", _Api + "/voyages/{id}/blackbox/brief")));
            list.Add(List("Black box", "blackbox.list", "/blackbox/enumerate"));
            list.Add(List("Black box", "list_mission_blackbox_entries", "/missions/{id}/blackbox/entries/enumerate"));
            list.Add(Call("Black box", "get_voyage_blackbox_cascade", "GET", "/voyages/{id}/blackbox/cascade"));
            list.Add(Call("Black box", "search_blackbox", "POST", "/blackbox/search"));
            list.Add(Call("Black box", "get_blackbox_bundle", "POST", "/blackbox/bundle"));
            list.Add(Call("Black box", "read_blackbox_section", "GET", "/blackbox/{id}/sections/{section}"));
            list.Add(List("Black box", "get_blackbox_timeline", "/blackbox/{id}/timeline/enumerate"));
            list.Add(List("Black box", "list_blackbox_objects", "/blackbox/{id}/objects/enumerate"));
            list.Add(List("Black box", "list_blackbox_notes", "/blackbox/{id}/notes/enumerate"));
            list.Add(Call("Black box", "annotate_blackbox", "POST", "/blackbox/{id}/notes"));
            list.Add(List("Black box", "list_blackbox_nearby_successes", "/blackbox/{id}/nearby-successes/enumerate"));
            list.Add(Call("Black box", "diff_blackbox_entries", "GET", "/blackbox/{id}/diff/{otherId}"));
            list.Add(Call("Black box", "reanalyze_blackbox", "POST", "/blackbox/{id}/reanalyze"));
            list.Add(Call("Black box", "run_blackbox_recovery", "POST", "/blackbox/{id}/recovery/{pathId}"));
            list.Add(Call("Black box", "apply_blackbox_recommendation", "POST", "/blackbox/{id}/recommendations/{recommendationId}/apply"));
            list.Add(Call("Black box", "resolve_blackbox", "POST", "/blackbox/{id}/resolve"));
            list.Add(Call("Black box", "pin_blackbox", "POST", "/blackbox/{id}/pin"));
            list.Add(Call("Black box", "unpin_blackbox", "POST", "/blackbox/{id}/unpin"));
            list.Add(Call("Black box", "delete_blackbox_entry", "DELETE", "/blackbox/{id}"));
            list.Add(Call("Black box", "delete_blackbox_entries", "POST", "/blackbox/delete"));
            list.Add(Call("Black box", "purge_blackbox", "POST", "/blackbox/purge"));
            list.Add(Call("Black box", "run_blackbox_gc", "POST", "/blackbox/gc"));
            list.Add(Call("Black box", "backfill_blackbox", "POST", "/blackbox/backfill"));
            list.Add(Call("Black box", "export_blackbox_fixture", "POST", "/blackbox/{id}/export-fixture"));
            list.Add(Call("Black box", "get_blackbox_retention", "GET", "/blackbox/retention"));
            list.Add(Call("Black box", "get_blackbox_storage", "GET", "/blackbox/storage"));
            list.Add(Call("Black box", "migrate_blackbox_storage", "POST", "/blackbox/storage/migrate"));
            list.Add(Call("Black box", "get_blackbox_storage_migration", "GET", "/blackbox/storage/migrations/{id}"));
            list.Add(List("Black box", "get_blackbox_recovery_stats", "/blackbox/recovery-stats/enumerate"));
            list.Add(List("Black box", "list_blackbox_fingerprints", "/blackbox/fingerprints/enumerate"));
            list.Add(Call("Black box", "get_blackbox_fingerprint_trend", "GET", "/blackbox/fingerprints/{fingerprint}/trend"));
            list.Add(List("Black box", "list_blackbox_hotspots", "/blackbox/hotspots/enumerate"));
            list.Add(List("Black box", "list_blackbox_resilience_gaps", "/blackbox/resilience-gaps/enumerate"));

            return list;
        }

        /// <summary>
        /// The entity types of the enumerate command.
        /// </summary>
        /// <returns>Types.</returns>
        internal static List<WebSocketEnumerateType> BuildEnumerateTypes()
        {
            return new List<WebSocketEnumerateType>
            {
                Type("fleets", "/fleets/enumerate", "fleet"),
                Type("vessels", "/vessels/enumerate", "vessel"),
                Type("captains", "/captains/enumerate", "captain"),
                Type("missions", "/missions/enumerate", "mission"),
                Type("voyages", "/voyages/enumerate", "voyage"),
                Type("docks", "/docks/enumerate", "dock"),
                Type("events", "/events/enumerate", "event"),
                Type("merge_queue", "/merge-queue/enumerate", "mergequeue", "merge_entries"),
                Type("objectives", "/objectives/enumerate", "objective"),
                Type("jobs", "/jobs/enumerate", "job"),
                Type("inbox", "/inbox/enumerate"),
                Type("model_endpoints", "/model-endpoints/enumerate", "model_endpoint", "endpoints"),
                Type("cli_permission_rules", "/cli-permissions/rules/enumerate"),
                Type("cli_permission_requests", "/cli-permissions/requests/enumerate"),
                Type("harbors", "/harbors/enumerate", "harbor"),
                Type("vessel_health", "/vessel-health/enumerate", "health"),
                Type("runtime_logins", "/runtime-logins/enumerate", "runtime_login", "logins"),
                Type("releases", "/releases/enumerate", "release"),
                Type("deployments", "/deployments/enumerate", "deployment"),
                Type("incidents", "/incidents/enumerate", "incident"),
                Type("runbooks", "/runbooks/enumerate", "runbook"),
                Type("runbook_executions", "/runbook-executions/enumerate", "runbook_execution", "runbookexecution"),
                Type("memories", "/memories/enumerate", "memory"),
                Type("employees", "/employees/enumerate", "employee"),
                Type("employee_revisions", "/employees/{id}/revisions/enumerate", "employee_revision"),
                Type("executives", "/executives/enumerate", "executive"),
                Type("conversations", "/conversations/enumerate", "conversation"),
                Type("conversation_folders", "/conversation-folders/enumerate", "conversation_folder"),
                Type("conversation_messages", "/conversations/{id}/messages/enumerate", "conversation_message"),
                Type("conversation_tool_calls", "/conversations/{id}/tool-calls/enumerate", "conversation_tool_call"),
                Type("proposals", "/conversations/{id}/proposals/enumerate", "proposal"),
                Type("lineages", "/lineages/enumerate", "lineage"),
                Type("consults", "/consults/enumerate", "consult"),
                Type("messages", "/messages/enumerate", "message"),
                Type("message_threads", "/message-threads/enumerate", "message_thread"),
                Type("agent_tasks", "/agent-tasks/enumerate", "agent_task"),
                Type("reports", "/reports/enumerate", "report"),
                Type("notification_endpoints", "/notification-endpoints/enumerate", "notification_endpoint"),
                Type("standing_orders", "/standing-orders/enumerate", "standing_order"),
                Type("wakes", "/wakes/enumerate", "wake"),
                Type("escalations", "/escalations/enumerate", "escalation"),
                Type("disputes", "/disputes/enumerate", "dispute"),
                Type("findings", "/findings/enumerate", "finding"),
                Type("freezes", "/freezes/enumerate", "freeze"),
                Type("guard_events", "/guards/events/enumerate", "guard_event"),
                Type("budgets", "/budgets/enumerate", "budget"),
                Type("team_connections", "/team-connections/enumerate", "team_connection", "connections"),
                Type("trials", "/trials/enumerate", "trial"),
                Type("employee_templates", "/employee-templates/enumerate", "employee_template"),
                Type("hire_requests", "/hire-requests/enumerate", "hire_request"),
                Type("employee_template_library", "/employee-templates/library/enumerate"),
                Type("peers", "/a2a/peers/enumerate", "peer"),
                Type("agent_audit", "/audit/agents/enumerate"),
                Type("prompt_templates", "/prompt-templates/enumerate", "prompt_template", "templates", "template"),
                Type("pipelines", "/pipelines/enumerate", "pipeline"),
                Type("playbooks", "/playbooks/enumerate", "playbook"),
                Type("workflow_profiles", "/workflow-profiles/enumerate", "workflow_profile", "workflowprofiles"),
                Type("project_profiles", "/project-profiles/enumerate", "project_profile", "projectprofiles"),
                Type("skills", "/skills/enumerate", "skill"),
                Type("check_runs", "/check-runs/enumerate", "check_run", "checkruns"),
                Type("vessel_import_batch", "/vessels/import/batches/enumerate", "vessel_import_batches", "import_batches"),
                Type("fleet_action", "/fleet-actions/enumerate", "fleet_actions"),
                Type("fleet_action_run", "/fleet-action-runs/enumerate", "fleet_action_runs"),
                Type("fleet_action_run_target", "/fleet-action-runs/{id}/targets/enumerate", "fleet_action_run_targets"),
                Type("captain_selection_decision", "/missions/{id}/captain-selection/history/enumerate", "captain_selection_decisions"),
                Type("captain_selection_candidate", "/captain-selection-decisions/{id}/candidates/enumerate", "captain_selection_candidates"),
                Type("reveals", "/reveals/enumerate", "reveal"),
                Type("secrets", "/secrets/enumerate", "secret"),
                Type("secret_grants", "/secret-grants/enumerate", "secret_grant"),
                Type("secret_uses", "/secret-uses/enumerate", "secret_use"),
                Type("artifacts", "/artifacts/enumerate", "artifact"),
                Type("scratch_workspaces", "/scratch-workspaces/enumerate", "scratch_workspace"),
                Type("propagations", "/propagations/enumerate", "propagation"),
                Type("outward_posts", "/outward-posts/enumerate", "outward_post"),
                Type("registries", "/registries/enumerate", "registry"),
                Type("publish_intents", "/publish-intents/enumerate", "publish_intent"),
                Type("tool_servers", "/tool-servers/enumerate", "tool_server"),
                Type("chat_connections", "/chat/connections/enumerate", "chat_connection"),
                Type("chat_links", "/chat/links/enumerate", "chat_link"),
                Type("chat_people", "/chat/people/enumerate", "chat_person"),
                Type("chat_posts", "/chat/posts/enumerate", "chat_post"),
                Type("triggers", "/triggers/enumerate", "trigger"),
                Type("trigger_fires", "/triggers/{id}/fires/enumerate", "trigger_fire"),
                Type("blackbox", "/blackbox/enumerate", "black_box", "blackbox_entries")
            };
        }

        /// <summary>
        /// The routes that have no command.
        /// </summary>
        /// <returns>Routes with reasons.</returns>
        internal static List<WebSocketRouteException> BuildRouteExceptions()
        {
            List<WebSocketRouteException> exceptions = new List<WebSocketRouteException>
            {
                new WebSocketRouteException("POST /api/v1/employees/{id}/retire", "Same act as DELETE /api/v1/employees/{id}, which the command retire_employee sends"),
                new WebSocketRouteException("POST /api/v1/authenticate", "Sign-in: a password stays off the socket, and a socket needs a credential to open"),
                new WebSocketRouteException("POST /api/v1/onboarding", "Sign-in: it creates the first credential of a person and takes a password"),
                new WebSocketRouteException("POST /api/v1/remote-employees/announcements", "A peer calls it with its peer credential, which opens no socket"),
                new WebSocketRouteException("POST /api/v1/tenants/lookup", "Sign-in: it is asked before there is a credential"),
                new WebSocketRouteException("PUT /api/v1/account/password", "Sign-in: a password stays off the socket"),
                new WebSocketRouteException("POST /api/v1/account/elevate", "Sign-in: a password stays off the socket. A command carries the elevation"),
                new WebSocketRouteException("DELETE /api/v1/account/session", "Sign-in: signing out ends the credential the socket is open with"),
                new WebSocketRouteException("POST /api/v1/credentials/enroll", "Sign-in: it is asked before there is a credential"),
                new WebSocketRouteException("POST /api/v1/users/verify-password", "Sign-in: a password stays off the socket"),
                new WebSocketRouteException("POST /api/v1/artifacts", "Upload: it takes the bytes of a file"),
                new WebSocketRouteException("GET /api/v1/artifacts/{id}/content", "Download: it returns the bytes of an artifact"),
                new WebSocketRouteException("GET /api/v1/backup", "Download: it returns an archive. The command backup writes one on the Admiral's host"),
                new WebSocketRouteException("POST /api/v1/restore", "Upload: it takes an archive. The command restore reads one on the Admiral's host"),
                new WebSocketRouteException("GET /api/v1/blackbox/{id}/download", "Download: it returns an archive"),
                new WebSocketRouteException("GET /api/v1/blackbox/{id}/objects/{name}", "Download: it returns the bytes of a stored object"),
                new WebSocketRouteException("GET /api/v1/tenants/{id}/exports/{exportId}/download", "Download: it returns an archive"),
                new WebSocketRouteException("GET /api/v1/insights/{view}/export", "Download: it returns a CSV file. The commands get_insights_attention to get_insights_cost read the same tables"),
                new WebSocketRouteException("GET /api/v1/audit/agents/export", "Download: it returns a CSV file. The command list_agent_acts pages through the same rows"),
                new WebSocketRouteException("POST /api/v1/chat/connections/{id}/teams", "Microsoft's delivery to a Teams bot: it takes no Armada credential, and the signed token of the call is the proof"),
                new WebSocketRouteException("POST /api/v1/triggers/{id}/webhook", "A sender's delivery: it takes no credential, and its signature over the exact body is the proof"),
                new WebSocketRouteException("GET /api/v1/status/health", "Health probe, for a caller with no credential"),
                new WebSocketRouteException("GET /openapi.json", "The OpenAPI document"),
                new WebSocketRouteException("GET /swagger", "The viewer of the OpenAPI document")
            };
            foreach (Armada.Server.A2A.A2AProtocolEndpoint endpoint in Armada.Server.A2A.A2AProtocolSurface.Endpoints)
                exceptions.Add(new WebSocketRouteException(endpoint.Method + " " + endpoint.Route, "A2A protocol: A2A has bindings of its own (JSON-RPC and HTTP+JSON)"));
            return exceptions;
        }

        #endregion

        #region Private-Methods

        private static WebSocketCommandDescriptor Call(string area, string name, string method, string path)
        {
            return WebSocketCommandDescriptor.ForRoute(area, name, method, _Api + path);
        }

        private static WebSocketCommandDescriptor List(string area, string name, string path)
        {
            return WebSocketCommandDescriptor.ForList(area, name, _Api + path);
        }

        private static WebSocketEnumerateType Type(string name, string path, params string[] aliases)
        {
            return new WebSocketEnumerateType(name, _Api + path, aliases);
        }

        #endregion
    }
}
