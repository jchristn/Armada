namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 220 (2.0.0, AG-3.12): manifest_applies, one row per apply of an organization manifest with what each step
    /// did and how a revert undoes it.
    /// </summary>
    internal static class ManifestAppliesSchema
    {
        internal const int Version = 220;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add manifest applies")
            .CreateTable(new SchemaTable("manifest_applies", new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("manifest_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("api_version", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("manifest_hash", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("status", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("steps_json", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("checklist_json", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("proposal_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("reverted_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("reverted_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revert_reason", SchemaColumnTypeEnum.Text)
            }))
            .CreateIndex(new SchemaIndex("idx_manifest_applies_tenant_created", "manifest_applies", false, "tenant_id", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
