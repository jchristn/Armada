namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The data step of migration 221 (AG-3.17): every planning session and objective refinement session of 1.x becomes an
    /// archived conversation with the same id, owned by the person who held it, so that the links from voyages and objectives
    /// still open their transcripts. The built-in executive takes the conversations at the next start, as it took the Ask
    /// threads. A voyage's source session becomes its source conversation, an objective's two lists of sessions become its
    /// list of conversations, and a captain that a session still held is idle again. A second run adds nothing.
    /// Stateless and thread safe.
    /// </summary>
    internal sealed class PlanningCarryStep : ISchemaDataStep
    {
        #region Public-Members

        /// <inheritdoc />
        public string Name => "carry planning and refinement sessions over as conversations";

        /// <inheritdoc />
        public int Revision => 1;

        #endregion

        #region Internal-Members

        /// <summary>
        /// The two kinds of session, each with its message table and the column that names the session.
        /// </summary>
        internal static readonly IReadOnlyList<PlanningCarrySource> Sources = new List<PlanningCarrySource>
        {
            new PlanningCarrySource("planning_sessions", "planning_session_messages", "planning_session_id", false),
            new PlanningCarrySource("objective_refinement_sessions", "objective_refinement_messages", "objective_refinement_session_id", true)
        };

        /// <summary>
        /// The captains that a session still holds.
        /// </summary>
        internal const string BusyCaptains = "state IN ('Planning', 'Refining')";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            UpgradeReportDetail done = new UpgradeReportDetail();
            foreach (PlanningCarrySource source in Sources)
            {
                if (!await context.TableExistsAsync(source.Sessions, token).ConfigureAwait(false)) continue;
                int conversations = await CarrySessionsAsync(context, source, token).ConfigureAwait(false);
                int messages = await CarryMessagesAsync(context, source, token).ConfigureAwait(false);
                done.Counts.Add(new UpgradeCount(source.Sessions + " carried over as conversations", conversations));
                done.Counts.Add(new UpgradeCount(source.Messages + " carried over as conversation messages", messages));

                UpgradeFinding? orphaned = await FindOrphanedAsync(context, source, token).ConfigureAwait(false);
                if (orphaned != null) done.Findings.Add(orphaned);
            }

            if (await context.ColumnExistsAsync("voyages", "source_planning_session_id", token).ConfigureAwait(false))
            {
                int voyages = await context.ExecuteAsync("UPDATE voyages SET source_conversation_id = source_planning_session_id, source_message_id = source_planning_message_id "
                    + "WHERE source_conversation_id IS NULL AND source_planning_session_id IS NOT NULL", token).ConfigureAwait(false);
                done.Counts.Add(new UpgradeCount("voyages linked to the conversation they came from", voyages));
            }

            done.Counts.Add(new UpgradeCount("objectives whose sessions became conversations", await MergeObjectiveListsAsync(context, token).ConfigureAwait(false)));

            int captains = await context.ExecuteAsync("UPDATE captains SET state = 'Idle', current_session_id = NULL, process_id = NULL WHERE " + BusyCaptains, token).ConfigureAwait(false);
            done.Counts.Add(new UpgradeCount("captains freed from a session", captains));

            await UpgradeReportRows.RecordAsync(context, done, token).ConfigureAwait(false);
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The sessions of a source that can be carried: they have a tenant, and an owner or a user of the tenant to own them.
        /// </summary>
        /// <param name="source">Source.</param>
        /// <returns>The condition, on the alias s.</returns>
        internal static string CarriedCondition(PlanningCarrySource source)
        {
            ArgumentNullException.ThrowIfNull(source);
            return "s.tenant_id IS NOT NULL AND (s.user_id IS NOT NULL OR EXISTS (SELECT 1 FROM users u WHERE u.tenant_id = s.tenant_id))";
        }

        /// <summary>
        /// The finding about the sessions of a source that cannot be carried.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="source">Source.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The finding, or null when every session can be carried.</returns>
        internal static async Task<UpgradeFinding?> FindOrphanedAsync(SchemaStepContext context, PlanningCarrySource source, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            long orphaned = await context.CountAsync("SELECT COUNT(*) FROM " + source.Sessions + " s WHERE NOT (" + CarriedCondition(source) + ")", token).ConfigureAwait(false);
            return orphaned == 0 ? null : new UpgradeFinding(UpgradeFindingKindEnum.Schema, UpgradeFindingSeverityEnum.Warning, source.Sessions,
                "Sessions with no tenant, or whose tenant has no user left, cannot be private to anyone and are not carried over. The backup holds them.", orphaned);
        }

        /// <summary>
        /// Count the objectives of a 1.x database that name a session.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The objectives.</returns>
        internal static async Task<int> CountObjectivesAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            List<int> lists = await context.QueryAsync("SELECT planning_session_ids_json, refinement_session_ids_json FROM objectives WHERE planning_session_ids_json IS NOT NULL OR refinement_session_ids_json IS NOT NULL",
                reader => Merge(Read(reader.GetValue(0)), Read(reader.GetValue(1))).Count, token).ConfigureAwait(false);
            return lists.Count(ids => ids > 0);
        }

        #endregion

        #region Private-Methods

        private static async Task<int> CarrySessionsAsync(SchemaStepContext context, PlanningCarrySource source, CancellationToken token)
        {
            // A session whose owner was deleted goes to the tenant's first administrator, or else its first user.
            string owner = "COALESCE(s.user_id, (SELECT u.id FROM users u WHERE u.tenant_id = s.tenant_id ORDER BY u.is_tenant_admin DESC, u.created_utc, u.id LIMIT 1))";
            string objective = source.HasObjective ? "s.objective_id" : "NULL";
            string sql = "INSERT INTO conversations (id, tenant_id, user_id, title, captain_id, vessel_id, objective_id, archived, pinned, shared, message_count, unread_count, created_utc, last_update_utc, last_message_utc) "
                + "SELECT s.id, s.tenant_id, " + owner + ", s.title, s.captain_id, s.vessel_id, " + objective + ", @yes, @no, 0, "
                + "(SELECT COUNT(*) FROM " + source.Messages + " m WHERE m." + source.SessionColumn + " = s.id), 0, s.created_utc, s.last_update_utc, "
                + "(SELECT MAX(m.created_utc) FROM " + source.Messages + " m WHERE m." + source.SessionColumn + " = s.id) "
                + "FROM " + source.Sessions + " s WHERE " + CarriedCondition(source) + " AND NOT EXISTS (SELECT 1 FROM conversations c WHERE c.id = s.id)";
            return await context.ExecuteAsync(sql, command =>
            {
                SchemaStepContext.Add(command, "@yes", true);
                SchemaStepContext.Add(command, "@no", false);
            }, token).ConfigureAwait(false);
        }

        private static async Task<int> CarryMessagesAsync(SchemaStepContext context, PlanningCarrySource source, CancellationToken token)
        {
            // Refinement transcripts never had a unique sequence, so each transcript is numbered again in its own order.
            string sql = "INSERT INTO conversation_messages (id, tenant_id, user_id, conversation_id, sequence, role, kind, content_text, created_utc, last_update_utc) "
                + "SELECT m.id, c.tenant_id, m.user_id, c.id, ROW_NUMBER() OVER (PARTITION BY m." + source.SessionColumn + " ORDER BY m.sequence, m.created_utc, m.id), "
                + "CASE WHEN LOWER(m.role) = 'assistant' THEN 'Assistant' WHEN LOWER(m.role) = 'system' THEN 'System' ELSE 'User' END, 'Text', COALESCE(m.content, ''), m.created_utc, m.last_update_utc "
                + "FROM " + source.Messages + " m JOIN conversations c ON c.id = m." + source.SessionColumn + " "
                + "WHERE NOT EXISTS (SELECT 1 FROM conversation_messages x WHERE x.conversation_id = c.id)";
            return await context.ExecuteAsync(sql, token).ConfigureAwait(false);
        }

        private static async Task<int> MergeObjectiveListsAsync(SchemaStepContext context, CancellationToken token)
        {
            if (!await context.ColumnExistsAsync("objectives", "planning_session_ids_json", token).ConfigureAwait(false)) return 0;
            List<ObjectiveLists> rows = await context.QueryAsync("SELECT id, planning_session_ids_json, refinement_session_ids_json, conversation_ids_json FROM objectives "
                + "WHERE planning_session_ids_json IS NOT NULL OR refinement_session_ids_json IS NOT NULL",
                reader => new ObjectiveLists(
                    Convert.ToString(reader.GetValue(0)) ?? String.Empty,
                    Merge(Read(reader.GetValue(3)), Read(reader.GetValue(1)), Read(reader.GetValue(2)))),
                token).ConfigureAwait(false);
            int changed = 0;
            foreach (ObjectiveLists row in rows.Where(r => r.Ids.Count > 0))
            {
                changed += await context.ExecuteAsync("UPDATE objectives SET conversation_ids_json = @ids WHERE id = @id", command =>
                {
                    SchemaStepContext.Add(command, "@ids", JsonSerializer.Serialize(row.Ids));
                    SchemaStepContext.Add(command, "@id", row.Id);
                }, token).ConfigureAwait(false);
            }

            return changed;
        }

        internal static List<string> Read(object value)
        {
            if (value == null || value == DBNull.Value) return new List<string>();
            string text = Convert.ToString(value) ?? String.Empty;
            if (String.IsNullOrWhiteSpace(text)) return new List<string>();
            try
            {
                return JsonSerializer.Deserialize<List<string>>(text) ?? new List<string>();
            }
            catch (JsonException)
            {
                return new List<string>();
            }
        }

        internal static List<string> Merge(params List<string>[] lists)
        {
            List<string> merged = new List<string>();
            foreach (List<string> list in lists)
            {
                foreach (string id in list)
                {
                    if (!String.IsNullOrWhiteSpace(id) && !merged.Contains(id.Trim(), StringComparer.OrdinalIgnoreCase)) merged.Add(id.Trim());
                }
            }

            return merged;
        }

        #endregion
    }
}
