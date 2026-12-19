namespace Armada.Core.Database
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// The data step of migration 305. The organization is read from the tree as it is now, because the tree of that day was not
    /// kept. Work from before 2.0.0 has no lineage, so what started it is not known: it is marked Unattributed, and rows
    /// written about it later do not claim that a person did. A second run changes nothing. Stateless and thread safe.
    /// </summary>
    internal sealed class AttributionBackfillDataStep : ISchemaDataStep
    {
        /// <inheritdoc />
        public string Name { get; } = "fill in who earlier work was for";

        /// <inheritdoc />
        public int Revision { get; } = 1;

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            await context.ExecuteAsync("UPDATE missions SET executive_id = " + AttributionColumns.Executive("missions.employee_id", "missions.requested_by_employee_id", "missions.lineage_id") + " WHERE executive_id IS NULL AND lineage_id IS NOT NULL;", token).ConfigureAwait(false);
            await context.ExecuteAsync("UPDATE missions SET objective_id = " + AttributionColumns.Objective("missions.lineage_id") + " WHERE objective_id IS NULL AND lineage_id IS NOT NULL;", token).ConfigureAwait(false);
            await context.ExecuteAsync("UPDATE missions SET trigger_kind = CASE WHEN requested_by_employee_id IS NOT NULL THEN 'Employee' WHEN lineage_id IS NULL THEN 'Unattributed' ELSE " + AttributionColumns.StartedBy("missions.lineage_id") + " END WHERE trigger_kind IS NULL;", token).ConfigureAwait(false);
            foreach (string table in AttributionSchema.Tables.Append("stage_outcomes").Append("findings"))
            {
                string mission = table == "token_usage" ? "m.id = token_usage.source_id AND token_usage.source = 'mission'" : "m.id = " + table + (table == "findings" ? ".author_mission_id" : ".mission_id");
                foreach (string column in new[] { "executive_id", "objective_id" })
                    await context.ExecuteAsync("UPDATE " + table + " SET " + column + " = m." + column + " FROM missions m WHERE " + mission + " AND m." + column + " IS NOT NULL AND " + table + "." + column + " IS NULL;", token).ConfigureAwait(false);
            }

            await context.ExecuteAsync("UPDATE findings SET trigger_kind = 'Employee' WHERE trigger_kind IS NULL AND author_employee_id IS NOT NULL;", token).ConfigureAwait(false);
        }
    }
}
