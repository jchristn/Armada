namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services;

    /// <summary>
    /// Proof that the clear key and token columns may go (AG-8.3): the vault secret each record names opens to exactly the
    /// value its column holds. A problem names the record and never a value. Stateless and thread safe.
    /// </summary>
    internal sealed class EntitySecretsVerification : ISchemaVerification
    {
        /// <summary>
        /// The one instance.
        /// </summary>
        internal static readonly EntitySecretsVerification Instance = new EntitySecretsVerification();

        /// <inheritdoc />
        public string Name => "endpoint keys and vessel tokens against the vault";

        private EntitySecretsVerification()
        {
        }

        /// <inheritdoc />
        public async Task<List<string>> VerifyAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            List<string> problems = new List<string>();
            foreach (EntitySecretColumn column in EntitySecretColumn.All)
            {
                if (!await context.ColumnExistsAsync(column.Table, column.ClearColumn, token).ConfigureAwait(false)) continue;
                List<StoredClearSecret> rows = await context.QueryAsync("SELECT r.id, r." + column.ClearColumn + ", r." + column.SecretIdColumn + ", s.encrypted_value FROM " + column.Table
                    + " r LEFT JOIN " + SecretsSchema.Table + " s ON s.id = r." + column.SecretIdColumn + " WHERE r." + column.ClearColumn + " IS NOT NULL AND r." + column.ClearColumn + " <> ''",
                    reader => new StoredClearSecret { Id = reader.GetString(0), Value = reader.GetString(1), SecretId = reader.IsDBNull(2) ? null : reader.GetString(2), EncryptedValue = reader.IsDBNull(3) ? null : reader.GetString(3) }, token).ConfigureAwait(false);
                foreach (StoredClearSecret row in rows)
                {
                    if (String.IsNullOrWhiteSpace(row.Value)) continue;
                    string what = column.Describe(row.Id);
                    if (row.SecretId == null || row.EncryptedValue == null)
                    {
                        problems.Add(what + " is not in the vault");
                        continue;
                    }

                    string? opened = context.Secrets == null ? null : await context.Secrets.RevealAsync(SecretStore.Purpose, row.SecretId, row.EncryptedValue, token).ConfigureAwait(false);
                    if (!String.Equals(opened, row.Value, StringComparison.Ordinal)) problems.Add(what + " does not open from the vault to the value the column holds");
                }
            }

            return problems;
        }
    }
}
