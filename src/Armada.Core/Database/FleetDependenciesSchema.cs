namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 290 (2.0.0, AG-8.16): the packages each vessel publishes and uses, as its manifests say, and when they were read.
    /// </summary>
    internal static class FleetDependenciesSchema
    {
        internal const int Version = 290;

        internal const string PackagesTable = "fleet_packages";

        internal const string Table = "fleet_dependencies";

        internal const string ScansTable = "fleet_manifest_scans";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add fleet dependencies")
            .CreateTable(new SchemaTable(PackagesTable, new[]
            {
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("ecosystem", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("package_name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("package_key", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("package_version", SchemaColumnTypeEnum.Text),
                new SchemaColumn("manifest_path", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scanned_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "vessel_id", "ecosystem", "package_key", "manifest_path"))
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("ecosystem", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("package_name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("package_key", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("version_spec", SchemaColumnTypeEnum.Text),
                new SchemaColumn("manifest_path", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scanned_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "vessel_id", "ecosystem", "package_key", "manifest_path"))
            .CreateTable(new SchemaTable(ScansTable, new[]
            {
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("scanned_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_fleet_packages_tenant_key", PackagesTable, false, "tenant_id", "ecosystem", "package_key"))
            .CreateIndex(new SchemaIndex("idx_fleet_dependencies_tenant_key", Table, false, "tenant_id", "ecosystem", "package_key"))
            .CreateIndex(new SchemaIndex("idx_fleet_manifest_scans_tenant", ScansTable, false, "tenant_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
