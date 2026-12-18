namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Proof that the planning and refinement tables and the session columns may go (AG-3.17): every session that could be
    /// carried has a conversation with its id and as many messages, every voyage that named a session names it as its
    /// conversation, and every objective lists each of its sessions among its conversations. Stateless and thread safe.
    /// </summary>
    internal sealed class PlanningCarryVerification : ISchemaVerification
    {
        /// <summary>
        /// The one instance.
        /// </summary>
        internal static readonly PlanningCarryVerification Instance = new PlanningCarryVerification();

        /// <inheritdoc />
        public string Name => "planning and refinement sessions against their conversations";

        private PlanningCarryVerification()
        {
        }

        /// <inheritdoc />
        public async Task<List<string>> VerifyAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            List<string> mismatches = new List<string>();
            foreach (PlanningCarrySource source in PlanningCarryStep.Sources)
            {
                if (!await context.TableExistsAsync(source.Sessions, token).ConfigureAwait(false)) continue;
                List<string> missing = await context.ReadColumnAsync("SELECT s.id FROM " + source.Sessions + " s WHERE " + PlanningCarryStep.CarriedCondition(source)
                    + " AND NOT EXISTS (SELECT 1 FROM conversations c WHERE c.id = s.id)", token).ConfigureAwait(false);
                mismatches.AddRange(missing.Select(id => "session " + id + " has no conversation"));
                List<string> short_ = await context.ReadColumnAsync("SELECT s.id FROM " + source.Sessions + " s JOIN conversations c ON c.id = s.id WHERE "
                    + "(SELECT COUNT(*) FROM " + source.Messages + " m WHERE m." + source.SessionColumn + " = s.id) <> (SELECT COUNT(*) FROM conversation_messages x WHERE x.conversation_id = s.id)", token).ConfigureAwait(false);
                mismatches.AddRange(short_.Select(id => "the conversation of session " + id + " does not hold every message"));
            }

            if (await context.ColumnExistsAsync("voyages", "source_planning_session_id", token).ConfigureAwait(false))
            {
                List<string> voyages = await context.ReadColumnAsync("SELECT id FROM voyages WHERE source_planning_session_id IS NOT NULL "
                    + "AND (source_conversation_id IS NULL OR source_conversation_id <> source_planning_session_id)", token).ConfigureAwait(false);
                mismatches.AddRange(voyages.Select(id => "voyage " + id + " lost its source session"));
            }

            if (await context.ColumnExistsAsync("objectives", "planning_session_ids_json", token).ConfigureAwait(false))
            {
                List<ObjectiveLists> rows = await context.QueryAsync("SELECT id, planning_session_ids_json, refinement_session_ids_json, conversation_ids_json FROM objectives "
                    + "WHERE planning_session_ids_json IS NOT NULL OR refinement_session_ids_json IS NOT NULL",
                    reader =>
                    {
                        List<string> kept = PlanningCarryStep.Read(reader.GetValue(3));
                        List<string> old = PlanningCarryStep.Merge(PlanningCarryStep.Read(reader.GetValue(1)), PlanningCarryStep.Read(reader.GetValue(2)));
                        return new ObjectiveLists(Convert.ToString(reader.GetValue(0)) ?? String.Empty, old.Where(id => !kept.Contains(id, StringComparer.OrdinalIgnoreCase)).ToList());
                    }, token).ConfigureAwait(false);
                mismatches.AddRange(rows.Where(r => r.Ids.Count > 0).Select(r => "objective " + r.Id + " lost " + r.Ids.Count + " linked sessions"));
            }

            return mismatches;
        }
    }
}
