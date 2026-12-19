namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 282 (2.0.0, AG-8.9): registries, where packages are published, and registry_packages, the packages each vessel publishes there.
    /// </summary>
    internal static class RegistriesSchema
    {
        internal const int Version = 282;

        internal const string Table = "registries";

        internal const string PackagesTable = "registry_packages";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add registries and their packages")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("url", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("publish_url", SchemaColumnTypeEnum.Text),
                new SchemaColumn("key_page_url", SchemaColumnTypeEnum.Text),
                new SchemaColumn("secret_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("key_reach", SchemaColumnTypeEnum.Text),
                new SchemaColumn("key_issued_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("key_expires_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("key_state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("key_suspect_reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("brokered", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("enabled", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_registries_tenant_name", Table, true, "tenant_id", "name"))
            .CreateIndex(new SchemaIndex("idx_registries_secret", Table, false, "secret_id"))
            .CreateTable(new SchemaTable(PackagesTable, new[]
            {
                new SchemaColumn("registry_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("package", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("artifact_pattern", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("publish_command", SchemaColumnTypeEnum.Text),
                new SchemaColumn("install_command", SchemaColumnTypeEnum.Text),
                new SchemaColumn("withdraw_command", SchemaColumnTypeEnum.Text),
                new SchemaColumn("platforms", SchemaColumnTypeEnum.Text)
            }, "registry_id", "vessel_id", "package"))
            .CreateIndex(new SchemaIndex("idx_registry_packages_vessel", PackagesTable, false, "vessel_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
