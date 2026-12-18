namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 182 (2.0.0, AG-2.19): guard_events, one row per trip of a guard.
    /// </summary>
    internal static class GuardEventsSchema
    {
        internal const int Version = 182;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add guard events")
            .CreateTable(new SchemaTable("guard_events", new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("guard", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("action", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("root_lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("freeze_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("limit_value", SchemaColumnTypeEnum.BigInteger, nullable: false),
                new SchemaColumn("used_value", SchemaColumnTypeEnum.BigInteger, nullable: false),
                new SchemaColumn("detail", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_guard_events_tenant_created", "guard_events", false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_guard_events_lineage", "guard_events", false, "lineage_id"))
            .CreateIndex(new SchemaIndex("idx_guard_events_root", "guard_events", false, "root_lineage_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
