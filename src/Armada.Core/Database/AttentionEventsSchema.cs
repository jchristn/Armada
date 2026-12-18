namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 186 (AG-2.26): attention_events, one row per act of a person.
    /// </summary>
    internal static class AttentionEventsSchema
    {
        /// <summary>
        /// Schema version.
        /// </summary>
        internal const int Version = 186;

        /// <summary>
        /// The table.
        /// </summary>
        internal const string Table = "attention_events";

        /// <summary>
        /// The migration.
        /// </summary>
        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the attention ledger")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, length: 64, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("act_class", SchemaColumnTypeEnum.Text, nullable: false, length: 32),
                new SchemaColumn("act", SchemaColumnTypeEnum.Text, nullable: false, length: 32),
                new SchemaColumn("item_kind", SchemaColumnTypeEnum.Text, nullable: false, length: 32),
                new SchemaColumn("item_id", SchemaColumnTypeEnum.Text, nullable: false, length: 128),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("objective_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("waited_ms", SchemaColumnTypeEnum.BigInteger),
                new SchemaColumn("open_ms", SchemaColumnTypeEnum.BigInteger),
                new SchemaColumn("followed_link", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("client", SchemaColumnTypeEnum.Text, nullable: false, length: 32),
                new SchemaColumn("credential_kind", SchemaColumnTypeEnum.Text, length: 32),
                new SchemaColumn("credential_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("counts_as_attention", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "1"),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_attention_events_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_attention_events_lineage", Table, false, "lineage_id"));

        /// <summary>
        /// Build the migration for a provider.
        /// </summary>
        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
