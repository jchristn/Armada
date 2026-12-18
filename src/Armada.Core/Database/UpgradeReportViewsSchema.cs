namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 208 (2.0.0, AG-2.31): upgrade_report_views, which upgrade report a person has seen on each kind of client,
    /// so that the What Changed page opens by itself once per person on each client.
    /// </summary>
    internal static class UpgradeReportViewsSchema
    {
        internal const int Version = 208;

        internal const string Table = "upgrade_report_views";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add who has seen the upgrade report")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("client", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("report_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("seen_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "user_id", "client"))
            .CreateIndex(new SchemaIndex("idx_upgrade_report_views_tenant", Table, false, "tenant_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
