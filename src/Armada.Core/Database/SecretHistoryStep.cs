namespace Armada.Core.Database
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// The data step of migration 270 (AG-8.1): the history of every stored value starts with the write that is on record. A
    /// second run finds nothing. Stateless and thread safe.
    /// </summary>
    internal sealed class SecretHistoryStep : ISchemaDataStep
    {
        /// <inheritdoc />
        public string Name => "start the history of stored secret values";

        /// <inheritdoc />
        public int Revision => 1;

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            await context.ExecuteAsync("INSERT INTO " + SecretPlacementSchema.ChangesTable + " (secret_id, change_number, tenant_id, set_by_user_id, set_utc) "
                + "SELECT s.id, 1, s.tenant_id, s.value_set_by_user_id, s.value_set_utc FROM " + SecretsSchema.Table + " s WHERE s.value_set_utc IS NOT NULL "
                + "AND NOT EXISTS (SELECT 1 FROM " + SecretPlacementSchema.ChangesTable + " c WHERE c.secret_id = s.id)", _ => { }, token).ConfigureAwait(false);
        }
    }
}
