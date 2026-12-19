namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Compares the converted inputs of every workflow profile with the legacy column before it is dropped (AG-8.23).
    /// </summary>
    internal sealed class WorkflowInputsVerification : ISchemaVerification
    {
        internal static readonly WorkflowInputsVerification Instance = new WorkflowInputsVerification();

        /// <inheritdoc />
        public string Name => "inputs of workflow profiles";

        private WorkflowInputsVerification()
        {
        }

        /// <inheritdoc />
        public async Task<List<string>> VerifyAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            List<string> problems = new List<string>();
            if (!await context.ColumnExistsAsync(WorkflowInputsSchema.Table, WorkflowInputsSchema.LegacyColumn, token).ConfigureAwait(false)) return problems;
            foreach (StoredWorkflowInputs row in await WorkflowInputsStep.ReadAsync(context, token).ConfigureAwait(false))
            {
                try
                {
                    if (!String.Equals(LegacyWorkflowInput.Convert(row.Legacy), row.Current, StringComparison.Ordinal)) problems.Add("the inputs of workflow profile " + row.Id + " were not converted");
                }
                catch (JsonException)
                {
                    problems.Add("the inputs of workflow profile " + row.Id + " are not readable in " + WorkflowInputsSchema.LegacyColumn);
                }
            }

            return problems;
        }
    }
}
