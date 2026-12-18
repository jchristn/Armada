namespace Armada.Core.Database
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Gives rows from before 2.0.0 the employee, revision and duty of their mission, whose employee the persona move found
    /// wherever a persona name stood for exactly one. Every other row is marked Unattributed. What started the work and who
    /// was over it was not recorded then, so those columns stay empty.
    /// </summary>
    internal sealed class AttributionDataStep : ISchemaDataStep
    {
        /// <inheritdoc />
        public string Name { get; } = "attribute rows to the employee of their mission";

        /// <inheritdoc />
        public int Revision { get; } = 1;

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            foreach (string table in AttributionSchema.Tables)
            {
                string mission = table == "token_usage" ? "m.id = token_usage.source_id AND token_usage.source = 'mission'" : "m.id = " + table + ".mission_id";
                await context.ExecuteAsync("UPDATE " + table + " SET employee_id = m.employee_id, revision_id = m.revision_id, duty = m.duty FROM missions m WHERE "
                    + mission + " AND m.employee_id IS NOT NULL AND " + table + ".employee_id IS NULL;", token).ConfigureAwait(false);
            }

            await context.ExecuteAsync("UPDATE captain_selection_decisions SET login_id = selected_login_id WHERE login_id IS NULL AND selected_login_id IS NOT NULL;", token).ConfigureAwait(false);
            foreach (string table in AttributionSchema.Tables)
            {
                string trigger = table == "captain_selection_decisions" ? AttributionColumns.DecisionTriggerColumn : AttributionColumns.TriggerColumn;
                await MarkAsync(context, table, trigger, token).ConfigureAwait(false);
            }

            await MarkAsync(context, "stage_outcomes", AttributionColumns.TriggerColumn, token).ConfigureAwait(false);
        }

        private static async Task MarkAsync(SchemaStepContext context, string table, string trigger, CancellationToken token)
        {
            await context.ExecuteAsync("UPDATE " + table + " SET " + trigger + " = 'Unattributed' WHERE employee_id IS NULL AND " + trigger + " IS NULL;", token).ConfigureAwait(false);
        }
    }
}
