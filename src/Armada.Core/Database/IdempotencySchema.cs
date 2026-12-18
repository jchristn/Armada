namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 187 (AG-2.27): idempotency_keys, which takes over from tenant_create_requests.
    /// </summary>
    internal static class IdempotencySchema
    {
        /// <summary>
        /// Schema version.
        /// </summary>
        internal const int Version = 187;

        /// <summary>
        /// The table.
        /// </summary>
        internal const string Table = "idempotency_keys";

        /// <summary>
        /// The migration.
        /// </summary>
        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add idempotency keys for every creating call")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("caller", SchemaColumnTypeEnum.Text, nullable: false, length: 256),
                new SchemaColumn("idempotency_key", SchemaColumnTypeEnum.Text, nullable: false, length: 128),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("operation", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("request_hash", SchemaColumnTypeEnum.Text, nullable: false, length: 64),
                new SchemaColumn("claimed_by", SchemaColumnTypeEnum.Text, nullable: false, length: 64),
                new SchemaColumn("status_code", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("answer", SchemaColumnTypeEnum.Text),
                new SchemaColumn("subject_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("completed_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("expires_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "caller", "idempotency_key"))
            .CreateIndex(new SchemaIndex("idx_idempotency_keys_expires", Table, false, "expires_utc"));

        /// <summary>
        /// Build the migration for a provider.
        /// </summary>
        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
