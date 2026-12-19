namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.ApiSurface;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The part of the upgrade check (<see cref="UpgradeCheckService"/>) about the steps after the move of the personas:
    /// sessions, signals, tokens, keys, proposals, templates and the records of the 1.x API key. It counts with the conditions
    /// the steps use, on the schema of 1.7.0 and later, and on a database whose upgrade was interrupted it counts what is
    /// left. Reads only. Stateless and thread safe.
    /// </summary>
    internal static class UpgradeCheckMoves
    {
        #region Internal-Methods

        /// <summary>
        /// Add the counts and findings of those steps to a report.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="report">Report to extend.</param>
        /// <param name="personas">The plan of the persona move, or null when the persona table is gone.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">The connection or the report is missing.</exception>
        internal static async Task AddAsync(SchemaStepContext context, UpgradeCheckReport report, PersonaMovePlan? personas, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(report);
            SystemTenantLayout layout = await SystemTenantLayout.ReadAsync(context, token).ConfigureAwait(false);
            if (personas != null)
            {
                Add(report, "pipeline stages to get a duty", await context.CountAsync("SELECT COUNT(*) FROM pipeline_stages" + (layout.Has("pipeline_stages", "duty") ? " WHERE duty IS NULL" : ""), token).ConfigureAwait(false));
                Add(report, "captain duties to write", personas.Captains.Sum(c => c.Duties.Count));
            }

            await AddConversationsAsync(context, report, layout, token).ConfigureAwait(false);
            await AddCredentialsAsync(context, report, layout, token).ConfigureAwait(false);
            await AddCommandRulesAsync(context, report, layout, token).ConfigureAwait(false);
            await AddStoredTextAsync(context, report, layout, token).ConfigureAwait(false);
            if (!layout.Columns.ContainsKey("schema_migrations") || await SystemTenantMoveStep.HasRunAsync(context, token).ConfigureAwait(false)) return;
            await AddSystemTenantAsync(context, report, layout, personas, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private static async Task AddConversationsAsync(SchemaStepContext context, UpgradeCheckReport report, SystemTenantLayout layout, CancellationToken token)
        {
            bool renamed = layout.Columns.ContainsKey("conversations");
            foreach (PlanningCarrySource source in PlanningCarryStep.Sources)
            {
                if (!layout.Columns.ContainsKey(source.Sessions)) continue;
                string open = PlanningCarryStep.CarriedCondition(source) + (renamed ? " AND NOT EXISTS (SELECT 1 FROM conversations c WHERE c.id = s.id)" : "");
                Add(report, source.Sessions + " to carry over as conversations", await context.CountAsync("SELECT COUNT(*) FROM " + source.Sessions + " s WHERE " + open, token).ConfigureAwait(false));
                Add(report, source.Messages + " to carry over as conversation messages", await context.CountAsync("SELECT COUNT(*) FROM " + source.Messages + " m JOIN " + source.Sessions + " s ON s.id = m."
                    + source.SessionColumn + " WHERE " + open, token).ConfigureAwait(false));
                UpgradeFinding? orphaned = await PlanningCarryStep.FindOrphanedAsync(context, source, token).ConfigureAwait(false);
                if (orphaned != null) report.Findings.Add(orphaned);
            }

            if (layout.Has("voyages", "source_planning_session_id"))
            {
                Add(report, "voyages to link to the conversation they came from", await context.CountAsync("SELECT COUNT(*) FROM voyages WHERE source_planning_session_id IS NOT NULL"
                    + (layout.Has("voyages", "source_conversation_id") ? " AND source_conversation_id IS NULL" : ""), token).ConfigureAwait(false));
            }

            if (layout.Has("objectives", "planning_session_ids_json") && !layout.Has("objectives", "conversation_ids_json"))
                Add(report, "objectives whose sessions become conversations", await PlanningCarryStep.CountObjectivesAsync(context, token).ConfigureAwait(false));
            Add(report, "captains to free from a session", await context.CountAsync("SELECT COUNT(*) FROM captains WHERE " + PlanningCarryStep.BusyCaptains, token).ConfigureAwait(false));

            // The removal names the table by its 2.0 name, so the list of pending removals misses it on a 1.x database.
            if (layout.Has("ask_threads", "auto_approve")) report.Drops.Add("column conversations.auto_approve");

            if (layout.Columns.ContainsKey("signals"))
                Add(report, "signals to carry over as events", await context.CountAsync("SELECT COUNT(*) FROM signals s WHERE " + SignalCarryStep.Waiting, token).ConfigureAwait(false));

            string proposals = renamed ? "proposals" : "ask_action_proposals";
            if (!layout.Has(proposals, "tool_name")) return;
            HashSet<string> tools = new HashSet<string>(McpToolAuthorizationRegistry.GetDeclaredTools(), StringComparer.Ordinal);
            List<string> pending = await context.ReadColumnAsync("SELECT tool_name FROM " + proposals + " WHERE status = 'Pending'", token).ConfigureAwait(false);
            Add(report, "open proposals to close because their tool is gone", pending.Count(tool => !tools.Contains(tool)));
        }

        private static async Task AddCredentialsAsync(SchemaStepContext context, UpgradeCheckReport report, SystemTenantLayout layout, CancellationToken token)
        {
            AutoApprovePlan switches = await AutoApprovePlan.ReadAsync(context, token).ConfigureAwait(false);
            Add(report, "captains to give a command policy", switches.Captains.Count(c => c.Policy != null));
            if (!layout.Columns.ContainsKey("conversations")) Add(report, "vessels to give a command rule", switches.Vessels.Count);

            if (layout.Has("credentials", "bearer_token"))
            {
                string open = layout.Has("credentials", "token_hash") ? " AND token_hash IS NULL" : "";
                Add(report, "tokens to hash", await context.CountAsync("SELECT COUNT(*) FROM credentials WHERE bearer_token <> '" + Constants.DefaultBearerToken + "'" + open, token).ConfigureAwait(false));
                Add(report, "default tokens to retire", await context.CountAsync("SELECT COUNT(*) FROM credentials WHERE bearer_token = '" + Constants.DefaultBearerToken + "'" + open, token).ConfigureAwait(false));
            }

            List<string> passwords = await context.ReadColumnAsync("SELECT password_sha256 FROM users WHERE LOWER(email) = '" + Constants.DefaultUserEmail.ToLowerInvariant() + "'", token).ConfigureAwait(false);
            Add(report, "default passwords to disable", passwords.Count(PasswordHasher.MatchesDefaultPassword));

            long keys = 0;
            foreach (EntitySecretColumn column in EntitySecretColumn.All)
            {
                if (!layout.Has(column.Table, column.ClearColumn)) continue;
                List<string> values = await context.ReadColumnAsync("SELECT " + column.ClearColumn + " FROM " + column.Table + " WHERE " + column.ClearColumn + " IS NOT NULL AND " + column.ClearColumn + " <> ''"
                    + (layout.Has(column.Table, column.SecretIdColumn) ? " AND " + column.SecretIdColumn + " IS NULL" : ""), token).ConfigureAwait(false);
                keys += values.Count(value => !String.IsNullOrWhiteSpace(value));
            }

            Add(report, "keys to move into the vault", keys);
        }

        // A rule that allows or denies a tool 2.0 no longer has matches nothing from then on, so a person has to write it again.
        private static async Task AddCommandRulesAsync(SchemaStepContext context, UpgradeCheckReport report, SystemTenantLayout layout, CancellationToken token)
        {
            const string server = "mcp__armada__";
            if (!layout.Has("cli_permission_rules", "pattern")) return;
            List<string[]> rules = await context.QueryAsync("SELECT pattern, action FROM cli_permission_rules WHERE pattern LIKE '" + server + "%' ORDER BY pattern, action",
                reader => new[] { reader.GetString(0), reader.GetString(1) }, token).ConfigureAwait(false);
            foreach (string[] rule in rules)
            {
                string tool = rule[0].Substring(server.Length).Split('(')[0].Trim();
                RetiredSurfaceEntry? retired = RetiredSurface.Find(RetiredSurfaceKindEnum.Tool, tool) ?? RetiredSurface.Find(RetiredSurfaceKindEnum.Tool, tool.StartsWith("armada_", StringComparison.Ordinal) ? tool.Substring("armada_".Length) : null);
                if (retired == null) continue;
                report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.AutoApprove, UpgradeFindingSeverityEnum.Warning, "command rule " + rule[0],
                    "The rule (" + rule[1] + ") names the Armada tool " + tool + ", which 2.0 does not have, so it matches nothing any more. Use instead: " + retired.Replacement + ". Write the rule again for that and delete this one."));
            }
        }

        private static async Task AddStoredTextAsync(SchemaStepContext context, UpgradeCheckReport report, SystemTenantLayout layout, CancellationToken token)
        {
            Add(report, "prompt templates to rename", await context.CountAsync("SELECT COUNT(*) FROM prompt_templates WHERE " + EmployeeTemplatesDataStep.HasOldName, token).ConfigureAwait(false));
            if (layout.Has(WorkflowInputsSchema.Table, WorkflowInputsSchema.LegacyColumn))
            {
                Add(report, "workflow profiles whose secrets become inputs", await context.CountAsync("SELECT COUNT(*) FROM " + WorkflowInputsSchema.Table + " WHERE " + WorkflowInputsSchema.LegacyColumn + " IS NOT NULL AND "
                    + WorkflowInputsSchema.LegacyColumn + " NOT IN ('', '[]')" + (layout.Has(WorkflowInputsSchema.Table, WorkflowInputsSchema.Column) ? " AND " + WorkflowInputsSchema.Column + " IS NULL" : ""), token).ConfigureAwait(false));
            }
        }

        private static async Task AddSystemTenantAsync(SchemaStepContext context, UpgradeCheckReport report, SystemTenantLayout layout, PersonaMovePlan? personas, CancellationToken token)
        {
            if (await context.CountAsync("SELECT COUNT(*) FROM tenants WHERE id IN (" + SystemTenantMoveStep.FromLiteral + ", " + SystemTenantMoveStep.ToLiteral + ")", token).ConfigureAwait(false) < 2) return;
            long moved = 0;
            foreach (string table in layout.TenantTables().Where(t => !SystemTenantMoveStep.Stays.Contains(t)))
                moved += await context.CountAsync("SELECT COUNT(*) FROM " + table + " WHERE " + SystemTenantMoveStep.MovingRows(table, layout), token).ConfigureAwait(false);
            Add(report, "records to move from " + Constants.SystemTenantId + " to " + Constants.DefaultTenantId, moved);

            long renamed = await SystemTenantNames.RunAsync(context, layout, report.Findings, false, token).ConfigureAwait(false);
            long removed = 0;
            foreach (LegacyPersona clash in personas == null ? new List<LegacyPersona>() : SystemClashes(personas))
            {
                bool used = personas!.Uses.Values.SelectMany(uses => uses).Any(u => u.TenantId == Constants.SystemTenantId && personas.Personas.Resolve(u.TenantId, u.Name, out bool _) == clash);
                bool standsIn = personas.Personas.OfTenant(Constants.DefaultTenantId).Any(d => d.Employee.IsBuiltIn && d.Employee.Name == clash.Employee.Name);
                if (clash.Employee.IsBuiltIn && standsIn && !used)
                {
                    report.Findings.Add(SystemTenantEmployees.Removed(clash.Employee.Name));
                    removed++;
                    continue;
                }

                report.Findings.Add(SystemTenantEmployees.RenamedTo(clash.Employee.Name, FreeName(personas, clash.Employee.Name), clash.Employee.IsBuiltIn));
                renamed++;
            }

            Add(report, "records of " + Constants.SystemTenantId + " to rename in " + Constants.DefaultTenantId, renamed);
            Add(report, "unused copies of built-in employees to remove", removed);
            if (layout.Has("captain_selection_policy_revisions", "fingerprint"))
                Add(report, "identical captain selection policies to join", (await context.ReadColumnAsync(SystemTenantMoveStep.SamePolicies, token).ConfigureAwait(false)).Count);
        }

        private static List<LegacyPersona> SystemClashes(PersonaMovePlan personas)
        {
            List<LegacyPersona> defaults = personas.Personas.OfTenant(Constants.DefaultTenantId);
            return personas.Personas.OfTenant(Constants.SystemTenantId).Where(s => defaults.Any(d => d.Employee.Name == s.Employee.Name)).OrderBy(s => s.Employee.Name, StringComparer.Ordinal).ToList();
        }

        private static string FreeName(PersonaMovePlan personas, string name)
        {
            HashSet<string> taken = personas.Personas.OfTenant(Constants.DefaultTenantId).Concat(personas.Personas.OfTenant(Constants.SystemTenantId)).Select(p => p.Employee.Name).ToHashSet(StringComparer.Ordinal);
            for (int i = 1; ; i++)
            {
                string candidate = SystemTenantEmployees.Candidate(name, i);
                if (!taken.Contains(candidate)) return candidate;
            }
        }

        private static void Add(UpgradeCheckReport report, string name, long count)
        {
            if (count > 0) report.Moves.Add(new UpgradeCount(name, count));
        }

        #endregion
    }
}
