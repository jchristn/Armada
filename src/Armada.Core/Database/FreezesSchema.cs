namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 181 (2.0.0, AG-2.20): freezes, one row per hold with who placed it, who released it, from which client and why.
    /// </summary>
    internal static class FreezesSchema
    {
        internal const int Version = 181;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add freezes")
            .CreateTable(new SchemaTable("freezes", new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("scope_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scope_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("cancel_running", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("placed_by_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("placed_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("placed_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("guard", SchemaColumnTypeEnum.Text),
                new SchemaColumn("placed_from", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("released_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("released_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("released_from", SchemaColumnTypeEnum.Text),
                new SchemaColumn("release_reason", SchemaColumnTypeEnum.Text)
            }))
            .CreateIndex(new SchemaIndex("idx_freezes_scope", "freezes", false, "tenant_id", "scope_kind", "scope_id", "released_utc"))
            .CreateIndex(new SchemaIndex("idx_freezes_released", "freezes", false, "released_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
