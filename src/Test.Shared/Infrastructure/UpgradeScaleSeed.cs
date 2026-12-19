namespace Test.Shared.Infrastructure
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;

    /// <summary>
    /// Fills a database of 1.7.0 or 1.8.0 with rows in every table the upgrade to 2.0 moves, renames, rewrites or drops,
    /// written by SQL on the old schema so that a database large enough to time takes seconds. Rows are spread over three
    /// tenants: default, the tenant ten_system of the 1.x API key, and one more. The names of
    /// personas and pipelines repeat across tenants, so those of ten_system meet those of default.
    /// </summary>
    public sealed class UpgradeScaleSeed
    {
        /// <summary>
        /// The tenant beside default and ten_system.
        /// </summary>
        public const string TenantId = "ten_scale";

        private const string _Day = "'2026-11-01T00:00:00.000Z'";
        private const int _Pool = 90;
        private readonly IsolatedTestDatabase _Database;
        private readonly CancellationToken _Token;

        // 1.x never created the planning tables on PostgreSQL.
        private bool _HasPlanning => _Database.Type == DatabaseTypeEnum.Sqlite;

        private UpgradeScaleSeed(IsolatedTestDatabase database, CancellationToken token)
        {
            _Database = database;
            _Token = token;
        }

        /// <summary>
        /// Seed the database.
        /// </summary>
        /// <param name="database">Database at the schema of 1.7.0 or 1.8.0, with nothing connected to it.</param>
        /// <param name="thousands">Missions in thousands; every other volume follows from it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">The database is missing.</exception>
        public static async Task RunAsync(IsolatedTestDatabase database, int thousands, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            UpgradeScaleSeed seed = new UpgradeScaleSeed(database, token);
            await seed.SeedPoolsAsync().ConfigureAwait(false);
            await seed.SeedWorkAsync(thousands * 1000).ConfigureAwait(false);
            await seed.SeedConversationsAsync(thousands * 1000).ConfigureAwait(false);
            await seed.SeedShapesAsync().ConfigureAwait(false);
        }

        private async Task SeedPoolsAsync()
        {
            string yes = Bool("1 = 1");
            string no = Bool("1 = 0");
            await _Database.QueryStringsAsync("INSERT INTO tenants (id, name, active, created_utc, last_update_utc, is_protected) SELECT '" + TenantId + "', 'Scale', " + yes + ", " + _Day + ", " + _Day + ", " + no, _Token).ConfigureAwait(false);
            await InsertAsync("users", _Pool, "id, tenant_id, email, password_sha256, is_admin, active, created_utc, last_update_utc, is_protected, is_tenant_admin",
                "'usr_scale_' || i, " + Tenant("i") + ", 'scale-' || i || '@example.invalid', 'not-a-hash', " + no + ", " + yes + ", " + _Day + ", " + _Day + ", " + no + ", " + Bool("i <= 3")).ConfigureAwait(false);
            await InsertAsync("credentials", _Pool, "id, tenant_id, user_id, name, bearer_token, active, created_utc, last_update_utc, is_protected",
                "'crd_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || i, 'scale ' || i, 'token-of-scale-' || i, " + yes + ", " + _Day + ", " + _Day + ", " + no).ConfigureAwait(false);
            await InsertAsync("fleets", _Pool, "id, tenant_id, user_id, name, active, created_utc, last_update_utc",
                "'flt_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || i, 'scale-fleet-' || i, " + yes + ", " + _Day + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("vessels", _Pool, "id, tenant_id, user_id, fleet_id, name, repo_url, active, auto_approve, github_token_override, created_utc, last_update_utc",
                "'vsl_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || i, 'flt_scale_' || i, 'scale-vessel-' || i, 'https://example.invalid/scale-' || i || '.git', " + yes + ", "
                + "CASE WHEN i % 10 = 0 THEN " + yes + " WHEN i % 10 = 5 THEN " + no + " ELSE NULL END, CASE WHEN i % 4 = 0 THEN 'vessel-token-' || i WHEN i % 4 = 1 THEN '' ELSE NULL END, " + _Day + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("captains", _Pool, "id, tenant_id, user_id, name, runtime, state, current_session_id, active, allowed_personas, preferred_persona, runtime_options_json, overrun_action, created_utc, last_update_utc",
                "'cpt_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || i, 'scale-captain-' || i, CASE WHEN i % 11 = 0 THEN 'Mux' ELSE 'ClaudeCode' END, CASE WHEN i % 10 = 0 THEN 'Planning' WHEN i % 10 = 1 THEN 'Refining' ELSE 'Idle' END, "
                + "CASE WHEN i % 10 < 2 THEN 'pls_scale_' || i ELSE NULL END, " + no + ", CASE WHEN i % 7 = 0 THEN '[\"Worker\",\"Judge\"]' ELSE NULL END, CASE WHEN i % 7 = 0 THEN 'Worker' ELSE NULL END, "
                + "CASE WHEN i % 11 = 0 THEN '{\"schemaVersion\":1,\"configDirectory\":\"/srv/scale-mux-' || (i % 22) || '\",\"endpoint\":\"scale\"}' WHEN i % 5 = 0 THEN '{\"autoApprove\":true}' WHEN i % 5 = 1 THEN '{\"autoApprove\":false,\"endpoint\":\"scale\"}' ELSE NULL END, "
                + "CASE WHEN i % 6 = 0 THEN 'RerouteThenEscalate' ELSE NULL END, " + _Day + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("personas", _Pool, "id, tenant_id, name, description, prompt_template_name, is_built_in, active, created_utc, last_update_utc, overrun_action",
                "'prs_scale_' || i, " + Tenant("i") + ", " + Name("scale-persona-", "i") + ", 'Scale ' || i, 'persona.worker', " + no + ", " + yes + ", " + _Day + ", " + _Day + ", CASE WHEN i % 6 = 0 THEN 'RerouteThenEscalate' ELSE NULL END").ConfigureAwait(false);
            await InsertAsync("persona_captain_priorities", _Pool * 2, "persona_id, priority_order, runtime, minimum_tier", "'prs_scale_' || ((i + 1) / 2), (i + 1) % 2, 'ClaudeCode', 'Premium'").ConfigureAwait(false);
            await InsertAsync("persona_escalation_rungs", _Pool * 2, "persona_id, rung_order, runtime, minimum_tier", "'prs_scale_' || ((i + 1) / 2), (i + 1) % 2, 'ClaudeCode', 'Premium'").ConfigureAwait(false);
            await InsertAsync("pipelines", 30, "id, tenant_id, name, is_built_in, active, created_utc, last_update_utc",
                "'ppl_scale_' || i, " + Tenant("i") + ", " + Name("scale-pipeline-", "i") + ", " + no + ", " + yes + ", " + _Day + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("pipeline_stages", _Pool, "id, pipeline_id, stage_order, persona_name, is_optional, requires_review, overrun_action",
                "'pps_scale_' || i, 'ppl_scale_' || ((i - 1) % 30 + 1), (i - 1) / 30 + 1, CASE (i - 1) / 30 WHEN 0 THEN 'Worker' WHEN 1 THEN " + Name("scale-persona-", "((i - 1) % 30 + 1)") + " ELSE 'Judge' END, " + no + ", " + no
                + ", CASE WHEN i % 6 = 0 THEN 'RerouteThenEscalate' ELSE NULL END").ConfigureAwait(false);
            await InsertAsync("model_endpoints", 30, "id, tenant_id, user_id, name, kind, provider, base_url, api_key, model, enabled, created_utc, last_update_utc",
                "'mep_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || i, 'scale-endpoint-' || i, 'Inference', 'OpenAICompatible', 'http://127.0.0.1:9', CASE WHEN i % 2 = 0 THEN 'endpoint-key-' || i WHEN i % 4 = 1 THEN '  ' ELSE NULL END, 'm', " + no + ", " + _Day + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("workflow_profiles", 30, "id, tenant_id, user_id, name, active, required_secrets_json, created_utc, last_update_utc",
                "'wfp_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || i, 'scale-profile-' || i, " + yes + ", CASE WHEN i % 3 = 0 THEN NULL WHEN i % 3 = 1 THEN '[]' ELSE '[\"env:SCALE_' || i || '\",\"file:/srv/key\"]' END, " + _Day + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("project_profiles", 12, "id, tenant_id, user_id, name, active, persona_overrides_json, created_utc, last_update_utc",
                "'prj_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || i, 'scale-project-' || i, " + yes + ", '[{\"PersonaName\":\"Worker\",\"Enabled\":true,\"PromptTemplateName\":\"persona.worker\"}]', " + _Day + ", " + _Day).ConfigureAwait(false);
        }

        private async Task SeedWorkAsync(int missions)
        {
            string yes = Bool("1 = 1");
            string no = Bool("1 = 0");
            int voyages = missions / 10 / _Pool * _Pool + _Pool;
            string persona = "CASE i % 4 WHEN 0 THEN 'Worker' WHEN 1 THEN 'Judge' WHEN 2 THEN 'Architect' ELSE " + Name("scale-persona-", Pool("i")) + " END";
            await InsertAsync("voyages", voyages, "id, tenant_id, user_id, title, status, created_utc, completed_utc, last_update_utc, auto_push" + (_HasPlanning ? ", source_planning_session_id, source_planning_message_id" : ""),
                "'vyg_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || " + Pool("i") + ", 'Scale voyage ' || i, 'Complete', " + _Day + ", " + _Day + ", " + _Day + ", " + yes + (_HasPlanning ? ", CASE WHEN i <= " + _Pool + " THEN 'pls_scale_' || i ELSE NULL END, CASE WHEN i <= " + _Pool + " THEN 'psm_scale_' || i ELSE NULL END" : "")).ConfigureAwait(false);
            await InsertAsync("missions", missions, "id, tenant_id, user_id, voyage_id, vessel_id, captain_id, title, description, status, created_utc, completed_utc, last_update_utc, persona, captain_target_kind, captain_target_captain_id, captain_target_source, stage_overrun_action, notes_json",
                "'msn_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || " + Pool("i") + ", 'vyg_scale_' || ((i - 1) % " + voyages + " + 1), 'vsl_scale_' || " + Pool("i") + ", 'cpt_scale_' || " + Pool("i") + ", 'Scale mission ' || i, 'A description of ordinary length for mission ' || i || ', with a few words more.', 'Complete', "
                + _Day + ", " + _Day + ", " + _Day + ", " + persona + ", CASE WHEN i % 9 = 0 THEN 'Captain' ELSE NULL END, CASE WHEN i % 9 = 0 THEN 'cpt_scale_' || " + Pool("i") + " ELSE NULL END, CASE WHEN i % 9 = 0 THEN 'Persona' ELSE NULL END, CASE WHEN i % 9 = 1 THEN 'RerouteThenEscalate' ELSE NULL END, "
                + "CASE WHEN i % 50 = 0 THEN '[{\"Kind\":\"Escalation\",\"Body\":\"Moved up.\",\"UpdatedUtc\":\"2026-11-01T00:00:00Z\"}]' ELSE NULL END").ConfigureAwait(false);
            await InsertAsync("stage_outcomes", missions, "id, tenant_id, user_id, mission_id, voyage_id, vessel_id, captain_id, persona, attempt, rework_round, stage_check_reason, disposition, suspected_cause, cause_source, is_evaluation, ended_utc, created_utc, last_update_utc",
                "'sto_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || " + Pool("i") + ", 'msn_scale_' || i, 'vyg_scale_' || ((i - 1) % " + voyages + " + 1), 'vsl_scale_' || " + Pool("i") + ", 'cpt_scale_' || " + Pool("i") + ", " + persona + ", 1, 0, CASE WHEN i % 4 = 1 THEN 'ReviewPersona' ELSE NULL END, "
                + "CASE WHEN i % 20 = 0 THEN 'Escalated' ELSE 'Completed' END, 'None', 'Rule', " + no + ", " + _Day + ", " + _Day + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("events", missions * 6, "id, tenant_id, user_id, event_type, entity_type, entity_id, mission_id, message, payload, created_utc",
                "'evt_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || " + Pool("i") + ", CASE i % 5 WHEN 0 THEN 'mission.escalated' WHEN 1 THEN 'papercut' ELSE 'mission.completed' END, 'mission', 'msn_scale_' || ((i - 1) % " + missions + " + 1), 'msn_scale_' || ((i - 1) % " + missions + " + 1), "
                + "'Scale event ' || i, CASE WHEN i % 5 = 1 THEN '{\"title\":\"Slow restore\",\"persona\":\"Worker\"}' ELSE NULL END, " + _Day).ConfigureAwait(false);
            await InsertAsync("token_usage", missions * 2, "id, tenant_id, user_id, model, runtime, source, source_id, vessel_id, captain_id, input_tokens, output_tokens, cached_tokens, total_tokens, estimated, created_utc",
                "'tku_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || " + Pool("i") + ", 'm', 'ClaudeCode', 'Mission', 'msn_scale_' || ((i - 1) % " + missions + " + 1), 'vsl_scale_' || " + Pool("i") + ", 'cpt_scale_' || " + Pool("i") + ", 100, 20, 0, 120, " + no + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("signals", missions / 2, "id, tenant_id, user_id, from_captain_id, to_captain_id, type, payload, " + Quote("read") + ", created_utc",
                "'sig_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || " + Pool("i") + ", 'cpt_scale_' || " + Pool("i") + ", NULL, CASE i % 6 WHEN 0 THEN 'Assignment' WHEN 1 THEN 'Progress' WHEN 2 THEN 'Mail' WHEN 3 THEN 'Nudge' WHEN 4 THEN 'Error' ELSE 'Completion' END, "
                + "CASE i % 6 WHEN 4 THEN 'Landing failed: scale' WHEN 5 THEN 'Mission completed: scale' ELSE 'scale ' || i END, " + no + ", " + _Day).ConfigureAwait(false);
        }

        private async Task SeedConversationsAsync(int missions)
        {
            string yes = Bool("1 = 1");
            string no = Bool("1 = 0");
            int threads = missions / 10 / _Pool * _Pool + _Pool;
            if (_HasPlanning)
            {
                await InsertAsync("planning_sessions", _Pool * 2, "id, tenant_id, user_id, captain_id, vessel_id, title, status, created_utc, last_update_utc",
                    "'pls_scale_' || i, CASE WHEN i = " + (_Pool * 2) + " THEN NULL ELSE " + Tenant("i") + " END, CASE WHEN i % 5 = 0 THEN NULL ELSE 'usr_scale_' || " + Pool("i") + " END, 'cpt_scale_' || " + Pool("i") + ", 'vsl_scale_' || " + Pool("i") + ", 'Scale session ' || i, 'Stopped', " + _Day + ", " + _Day).ConfigureAwait(false);
                await InsertAsync("planning_session_messages", missions, "id, planning_session_id, tenant_id, user_id, role, sequence, content, is_selected_for_dispatch, created_utc, last_update_utc",
                    "'psm_scale_' || i, 'pls_scale_' || ((i - 1) % " + (_Pool * 2) + " + 1), " + Tenant("i") + ", NULL, CASE WHEN i % 2 = 0 THEN 'Assistant' ELSE 'User' END, (i - 1) / " + (_Pool * 2) + " + 1, 'Planning text ' || i, " + no + ", " + _Day + ", " + _Day).ConfigureAwait(false);
            }

            await InsertAsync("objectives", _Pool * 2, "id, tenant_id, user_id, title, planning_session_ids_json, refinement_session_ids_json, created_utc, last_update_utc",
                "'obj_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || " + Pool("i") + ", 'Scale objective ' || i, " + (_HasPlanning ? "CASE i % 4 WHEN 0 THEN NULL WHEN 1 THEN '[]' ELSE '[\"pls_scale_' || i || '\"]' END" : "NULL") + ", CASE WHEN i <= " + _Pool + " THEN '[\"ors_scale_' || i || '\"]' ELSE NULL END, " + _Day + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("objective_refinement_sessions", _Pool, "id, objective_id, tenant_id, user_id, captain_id, title, status, created_utc, last_update_utc",
                "'ors_scale_' || i, 'obj_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || i, 'cpt_scale_' || i, 'Scale refinement ' || i, 'Stopped', " + _Day + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("objective_refinement_messages", _Pool * 5, "id, objective_refinement_session_id, objective_id, tenant_id, role, sequence, content, is_selected, created_utc, last_update_utc",
                "'orm_scale_' || i, 'ors_scale_' || " + Pool("i") + ", 'obj_scale_' || " + Pool("i") + ", " + Tenant("i") + ", 'User', 1, 'Refinement text ' || i, " + no + ", " + _Day + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("ask_threads", threads, "id, tenant_id, user_id, title, auto_approve, created_utc, last_update_utc",
                "'ath_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || " + Pool("i") + ", 'Scale thread ' || i, " + Bool("i % 10 = 0") + ", " + _Day + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("ask_messages", threads * 10, "id, tenant_id, user_id, thread_id, sequence, role, kind, content_text, created_utc, last_update_utc",
                "'amg_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || " + Pool("i") + ", 'ath_scale_' || ((i - 1) % " + threads + " + 1), (i - 1) / " + threads + " + 1, 'User', 'Text', 'Scale question ' || i, " + _Day + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("ask_action_proposals", _Pool, "id, tenant_id, user_id, thread_id, tool_name, arguments_text, summary_text, source, status, created_utc, last_update_utc",
                "'apr_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || i, 'ath_scale_' || i, CASE WHEN i % 2 = 0 THEN 'create_persona' ELSE 'create_fleet' END, '{\"name\":\"scale\"}', 'Scale proposal', 'Captain', CASE WHEN i % 3 = 0 THEN 'Executed' ELSE 'Pending' END, " + _Day + ", " + _Day).ConfigureAwait(false);
            await InsertAsync("ask_tracked_work", _Pool, "id, tenant_id, user_id, thread_id, entity_type, entity_id, title, state, created_utc, last_update_utc",
                "'atw_scale_' || i, " + Tenant("i") + ", 'usr_scale_' || i, 'ath_scale_' || i, 'mission', 'msn_scale_' || i, 'Scale work', 'Completed', " + _Day + ", " + _Day).ConfigureAwait(false);
        }

        // One row of 1.8.0 for every stored shape that carries a renamed word and is not among the rows above.
        private async Task SeedShapesAsync()
        {
            string yes = Bool("1 = 1");
            string no = Bool("1 = 0");
            string[] rows = new[]
            {
                "INSERT INTO cli_permission_rules (id, tenant_id, scope, pattern, action, created_utc, last_update_utc) SELECT 'cpr_shape_1', 'default', 'Global', 'mcp__armada__delete_persona', 'Deny', " + _Day + ", " + _Day,
                "INSERT INTO cli_permission_rules (id, tenant_id, scope, pattern, action, created_utc, last_update_utc) SELECT 'cpr_shape_2', 'default', 'Global', 'mcp__armada__get_mission_log', 'Allow', " + _Day + ", " + _Day,
                "INSERT INTO cli_permission_rules (id, tenant_id, scope, vessel_id, created_by_user_id, pattern, action, created_utc, last_update_utc) SELECT 'cpr_shape_3', 'default', 'Vessel', 'vsl_scale_2', 'usr_scale_2', 'mcp__armada__create_persona', 'Deny', " + _Day + ", " + _Day,
                "INSERT INTO cli_permission_rules (id, tenant_id, scope, vessel_id, created_by_user_id, pattern, action, created_utc, last_update_utc) SELECT 'cpr_shape_4', 'default', 'Global', NULL, NULL, 'mcp__armada__delete_backlog_item(objectiveId:obj_1)', 'Deny', " + _Day + ", " + _Day,
                "INSERT INTO cli_permission_rules (id, tenant_id, scope, vessel_id, created_by_user_id, pattern, action, created_utc, last_update_utc) SELECT 'cpr_shape_5', 'default', 'Global', NULL, NULL, 'mcp__armada__delete_ask_thread(threadId:ath_1)', 'Deny', " + _Day + ", " + _Day,
                "INSERT INTO cli_permission_rules (id, tenant_id, scope, vessel_id, created_by_user_id, pattern, action, created_utc, last_update_utc) SELECT 'cpr_shape_6', 'default', 'Global', NULL, NULL, 'mcp__armada__list_ask_threads', 'Deny', " + _Day + ", " + _Day,
                "INSERT INTO cli_permission_rules (id, tenant_id, scope, vessel_id, created_by_user_id, pattern, action, created_utc, last_update_utc) SELECT 'cpr_shape_7', 'default', 'Global', NULL, NULL, 'mcp__armada__update_persona', 'Allow', " + _Day + ", " + _Day,
                "INSERT INTO cli_permission_rules (id, tenant_id, scope, vessel_id, created_by_user_id, pattern, action, created_utc, last_update_utc) SELECT 'cpr_shape_8', 'default', 'Global', NULL, NULL, 'mcp__armada__restore', 'Deny', " + _Day + ", " + _Day,
                "INSERT INTO push_devices (id, tenant_id, user_id, platform, expo_push_token, categories, active, created_utc, last_seen_utc, last_update_utc) SELECT 'psd_shape', 'default', 'usr_scale_2', 'Ios', 'ExponentPushToken[shape]', 'AskProposal,MissionEscalated,CliPermission', " + yes + ", " + _Day + ", " + _Day + ", " + _Day,
                "INSERT INTO model_profiles (id, tenant_id, identity_key, runtime, model, created_utc, last_update_utc) SELECT 'mpf_shape', 'default', 'shape', 'ClaudeCode', 'm', " + _Day + ", " + _Day,
                "INSERT INTO model_alerts (id, tenant_id, alert_key, profile_id, revision_group, persona, rule, status, title, actions_json, created_utc, last_raised_utc, last_evaluated_utc, last_update_utc) SELECT 'mal_shape', 'default', 'shape', 'mpf_shape', 'g', 'Judge', 'EscalationsInARow', 'Open', 'Shape', '[{\"Action\":\"RemoveFromPersona\"}]', " + _Day + ", " + _Day + ", " + _Day + ", " + _Day,
                "INSERT INTO battery_runs (id, tenant_id, packs, battery_version, run_count, status, is_evaluation, pipeline, configuration_json, total_tasks, passed_count, failed_count, could_not_run_count, pending_evaluation_count, created_utc, last_update_utc) SELECT 'btr_shape', 'default', 'core', '1', 1, 'Completed', " + yes + ", " + no + ", '{\"captainOverrides\":[{\"persona\":\"Judge\",\"captainId\":\"cpt_scale_2\"}]}', 0, 0, 0, 0, 0, " + _Day + ", " + _Day,
                "INSERT INTO model_profile_revisions (id, profile_id, tenant_id, first_seen_utc, evaluation_report_json) SELECT 'mpr_shape', 'mpf_shape', 'default', " + _Day + ", '{\"personas\":[\"Judge\"],\"personaOutcomes\":[{\"persona\":\"Judge\"}]}'",
                "INSERT INTO recovery_state (kind, state_key, payload_json, expires_utc, last_update_utc) SELECT 'ShapeKind', 'msn_scale_1', '{\"action\":\"Escalate\",\"stageBudgetSource\":\"Persona\"}', '2099-01-01T00:00:00.000Z', " + _Day,
                "INSERT INTO prompt_templates (id, tenant_id, name, category, content, is_built_in, active, created_utc, last_update_utc) SELECT 'ptp_shape', 'default', 'persona.shape', 'persona', 'You are {MissionPersona}. {PersonaPrompt}', " + no + ", " + yes + ", " + _Day + ", " + _Day
            };
            foreach (string row in rows) await _Database.QueryStringsAsync(row, _Token).ConfigureAwait(false);
        }

        private async Task InsertAsync(string table, int count, string columns, string values)
        {
            await _Database.QueryStringsAsync("INSERT INTO " + table + " (" + columns + ") SELECT " + values + " FROM (WITH RECURSIVE numbers(i) AS (SELECT 1 UNION ALL SELECT i + 1 FROM numbers WHERE i < " + count + ") SELECT i FROM numbers) counted", _Token).ConfigureAwait(false);
        }

        private string Bool(string condition)
        {
            return _Database.Type == DatabaseTypeEnum.Postgresql ? "(" + condition + ")" : "CASE WHEN " + condition + " THEN 1 ELSE 0 END";
        }

        private static string Quote(string column)
        {
            return "\"" + column + "\"";
        }

        // Every pool holds a multiple of three rows, so a row and the pool row it names have the same tenant.
        private static string Tenant(string i)
        {
            return "CASE " + i + " % 3 WHEN 0 THEN '" + TenantId + "' WHEN 1 THEN 'ten_system' ELSE 'default' END";
        }

        private static string Pool(string i)
        {
            return "((" + i + " - 1) % " + _Pool + " + 1)";
        }

        // The same name in the three tenants, except that every third one of ten_system has a name of its own.
        private static string Name(string prefix, string i)
        {
            return "'" + prefix + "' || ((" + i + " - 1) / 3) || CASE WHEN " + i + " % 9 = 1 THEN '-own' ELSE '' END";
        }
    }
}
