namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 233 (2.0.0, AG-5.4 and AG-5.10): reports and briefs, which are never changed once filed, and the stored desk of
    /// each executive and manager.
    /// </summary>
    internal static class ReportsSchema
    {
        internal const int Version = 233;

        internal const string ReportsTable = "reports";

        internal const string DesksTable = "desks";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add reports and desks")
            .CreateTable(new SchemaTable(ReportsTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("health", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("audience", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("title", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("body", SchemaColumnTypeEnum.Text),
                new SchemaColumn("metrics_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("issues_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("decisions_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("locale", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("turn_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("wake_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("period_start_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_reports_tenant_created", ReportsTable, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_reports_employee_kind", ReportsTable, false, "employee_id", "kind", "created_utc"))
            .CreateTable(new SchemaTable(DesksTable, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("content_json", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("stale", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("built_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_desks_tenant", DesksTable, false, "tenant_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
