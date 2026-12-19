namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 285 (2.0.0, AG-8.11): vessel_release_settings, how a vessel is tagged and smoke tested, and version_locations, the places its version is written.
    /// </summary>
    internal static class VesselReleaseSettingsSchema
    {
        internal const int Version = 285;

        internal const string Table = "vessel_release_settings";

        internal const string LocationsTable = "version_locations";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add vessel release settings and version locations")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tag_pattern", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("smoke_command", SchemaColumnTypeEnum.Text),
                new SchemaColumn("changelog_path", SchemaColumnTypeEnum.Text),
                new SchemaColumn("guard_versions", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateTable(new SchemaTable(LocationsTable, new[]
            {
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("ordinal", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("path", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("pattern", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("description", SchemaColumnTypeEnum.Text)
            }, "vessel_id", "ordinal"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
