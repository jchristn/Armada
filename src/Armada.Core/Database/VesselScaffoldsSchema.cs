namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 252 (2.0.0, AG-6.16): vessel scaffolds, new repositories that the Admiral scaffolds, creates under an account,
    /// pushes and registers as vessels.
    /// </summary>
    internal static class VesselScaffoldsSchema
    {
        internal const int Version = 252;

        internal const string Table = "vessel_scaffolds";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add vessel scaffolds")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("account", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("visibility", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("fleet_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("template", SchemaColumnTypeEnum.Text),
                new SchemaColumn("description", SchemaColumnTypeEnum.Text),
                new SchemaColumn("instructions", SchemaColumnTypeEnum.Text),
                new SchemaColumn("default_branch", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("directory", SchemaColumnTypeEnum.Text),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("remote_url", SchemaColumnTypeEnum.Text),
                new SchemaColumn("web_url", SchemaColumnTypeEnum.Text),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("authority_item_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("error_text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("completed_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateIndex(new SchemaIndex("idx_vessel_scaffolds_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_vessel_scaffolds_mission", Table, false, "mission_id"))
            .CreateIndex(new SchemaIndex("idx_vessel_scaffolds_state", Table, false, "state"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
