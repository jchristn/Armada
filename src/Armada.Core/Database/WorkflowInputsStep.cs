namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// The data step of migration 273 (AG-8.23). A row whose text is not JSON is left for the verification, which stops the upgrade
    /// before anything is dropped. A second run finds nothing. Stateless and thread safe.
    /// </summary>
    internal sealed class WorkflowInputsStep : ISchemaDataStep
    {
        /// <inheritdoc />
        public string Name => "convert the inputs of workflow profiles";

        /// <inheritdoc />
        public int Revision => 1;

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (!await context.ColumnExistsAsync(WorkflowInputsSchema.Table, WorkflowInputsSchema.LegacyColumn, token).ConfigureAwait(false)) return;
            foreach (StoredWorkflowInputs row in await ReadAsync(context, token).ConfigureAwait(false))
            {
                if (row.Current != null) continue;
                string converted;
                try
                {
                    converted = LegacyWorkflowInput.Convert(row.Legacy);
                }
                catch (JsonException)
                {
                    continue;
                }

                await context.ExecuteAsync("UPDATE " + WorkflowInputsSchema.Table + " SET " + WorkflowInputsSchema.Column + " = @inputs WHERE id = @id", command =>
                {
                    SchemaStepContext.Add(command, "@inputs", converted);
                    SchemaStepContext.Add(command, "@id", row.Id);
                }, token).ConfigureAwait(false);
            }
        }

        internal static Task<List<StoredWorkflowInputs>> ReadAsync(SchemaStepContext context, CancellationToken token)
        {
            return context.QueryAsync("SELECT id, " + WorkflowInputsSchema.LegacyColumn + ", " + WorkflowInputsSchema.Column + " FROM " + WorkflowInputsSchema.Table
                + " WHERE " + WorkflowInputsSchema.LegacyColumn + " IS NOT NULL AND " + WorkflowInputsSchema.LegacyColumn + " <> ''",
                reader => new StoredWorkflowInputs { Id = reader.GetString(0), Legacy = reader.GetString(1), Current = reader.IsDBNull(2) ? null : reader.GetString(2) }, token);
        }
    }
}
