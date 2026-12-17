namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 161 (2.0.0, for AG-1.5 and AG-1.7): upgrade_reports, one row per upgrade run. report_json holds the whole
    /// report (what moved, the pairs of old and new ids, what did not resolve), which is read as one document. An upgrade
    /// covers the server, so the row belongs to no tenant.
    /// </summary>
    internal static class UpgradeReportsSchema
    {
        internal const int Version = 161;

        internal const string Table = "upgrade_reports";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add upgrade reports")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("from_schema_version", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("to_schema_version", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("from_product_version", SchemaColumnTypeEnum.Text),
                new SchemaColumn("to_product_version", SchemaColumnTypeEnum.Text),
                new SchemaColumn("status", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("failure_reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("report_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("started_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("completed_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateIndex(new SchemaIndex("idx_upgrade_reports_started", Table, false, "started_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
