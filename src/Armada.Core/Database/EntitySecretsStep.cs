namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;

    /// <summary>
    /// The data step of migration 271 (AG-8.3). It encrypts each API key and GitHub token that a 1.x installation kept in the
    /// clear as a secret of its tenant, and names that secret on the record. The clear column stays until
    /// <see cref="EntitySecretsVerification"/> has read every value back. Everything happens in the migration's transaction, so
    /// an interrupted upgrade leaves the old database as it was. Stateless and thread safe.
    /// </summary>
    internal sealed class EntitySecretsStep : ISchemaDataStep
    {
        /// <inheritdoc />
        public string Name => "move endpoint keys and vessel tokens into the vault";

        /// <inheritdoc />
        public int Revision => 1;

        /// <inheritdoc />
        public async Task RunAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            int moved = 0;
            foreach (EntitySecretColumn column in EntitySecretColumn.All)
            {
                if (!await context.ColumnExistsAsync(column.Table, column.ClearColumn, token).ConfigureAwait(false)) continue;
                List<StoredClearSecret> rows = await context.QueryAsync("SELECT id, tenant_id, " + column.ClearColumn + " FROM " + column.Table
                    + " WHERE " + column.SecretIdColumn + " IS NULL AND " + column.ClearColumn + " IS NOT NULL AND " + column.ClearColumn + " <> ''",
                    reader => new StoredClearSecret { Id = reader.GetString(0), TenantId = reader.IsDBNull(1) || reader.GetString(1).Length == 0 ? Constants.DefaultTenantId : reader.GetString(1), Value = reader.GetString(2) }, token).ConfigureAwait(false);
                foreach (StoredClearSecret row in rows)
                {
                    // 1.x read a blank value as none.
                    if (String.IsNullOrWhiteSpace(row.Value)) continue;
                    if (context.Secrets == null)
                        throw new MasterKeyUnavailableException("This database holds keys and tokens of a 1.x release, which the upgrade encrypts with the Admiral's master key. Start the Admiral of this installation to upgrade it.");
                    await MoveAsync(context, column, row, token).ConfigureAwait(false);
                    moved++;
                }
            }

            if (moved == 0) return;
            UpgradeReportDetail report = new UpgradeReportDetail();
            report.Counts.Add(new UpgradeCount("keys moved into the vault", moved));
            report.Findings.Add(new UpgradeFinding(UpgradeFindingKindEnum.TokensInBackup, UpgradeFindingSeverityEnum.Warning, "endpoint keys and vessel tokens",
                "The backup taken before the upgrade holds these keys in the clear, and they still work. Delete the backup when you no longer need it, or replace the keys where they were issued.", moved));
            await UpgradeReportRows.RecordAsync(context, report, token).ConfigureAwait(false);
        }

        private static async Task MoveAsync(SchemaStepContext context, EntitySecretColumn column, StoredClearSecret row, CancellationToken token)
        {
            string secretId = Constants.IdGenerator.GenerateKSortable(Constants.SecretIdPrefix, 24);
            string encrypted = await context.Secrets!.ProtectAsync(SecretStore.Purpose, secretId, row.Value, token).ConfigureAwait(false);
            DateTime now = DateTime.UtcNow;
            await context.ExecuteAsync("INSERT INTO " + SecretsSchema.Table + " (id, tenant_id, name, kind, description, encrypted_value, value_preview, value_set_utc, created_utc, last_update_utc, provider) "
                + "VALUES (@id, @tenant_id, @name, @kind, @description, @encrypted_value, @value_preview, @now, @now, @now, @provider)", command =>
                {
                    SchemaStepContext.Add(command, "@id", secretId);
                    SchemaStepContext.Add(command, "@tenant_id", row.TenantId);
                    SchemaStepContext.Add(command, "@name", column.SecretName(row.Id));
                    SchemaStepContext.Add(command, "@kind", SecretKindEnum.Token.ToString());
                    SchemaStepContext.Add(command, "@description", column.Describe(row.Id));
                    SchemaStepContext.Add(command, "@encrypted_value", encrypted);
                    SchemaStepContext.Add(command, "@value_preview", Secret.PreviewOf(row.Value));
                    context.AddDate(command, "@now", now);
                    SchemaStepContext.Add(command, "@provider", SecretProviderEnum.Stored.ToString());
                }, token).ConfigureAwait(false);
            await context.ExecuteAsync("INSERT INTO " + SecretPlacementSchema.ChangesTable + " (secret_id, change_number, tenant_id, set_utc) VALUES (@id, 1, @tenant_id, @now)", command =>
            {
                SchemaStepContext.Add(command, "@id", secretId);
                SchemaStepContext.Add(command, "@tenant_id", row.TenantId);
                context.AddDate(command, "@now", now);
            }, token).ConfigureAwait(false);
            await context.ExecuteAsync("UPDATE " + column.Table + " SET " + column.SecretIdColumn + " = @secret_id WHERE id = @id", command =>
            {
                SchemaStepContext.Add(command, "@secret_id", secretId);
                SchemaStepContext.Add(command, "@id", row.Id);
            }, token).ConfigureAwait(false);
        }
    }
}
