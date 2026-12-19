namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 293 (2.0.0, AG-8.19, AG-8.20): who publishes the releases of a vessel, and the workflow runs that published one.
    /// </summary>
    internal static class ReleaseWorkflowsSchema
    {
        internal const int Version = 293;

        internal const string Table = "release_workflows";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add who publishes a vessel and release workflows")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("release_id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("publisher", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("workflow", SchemaColumnTypeEnum.Text),
                new SchemaColumn("version", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("commit_hash", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tag_name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("approval_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("run_id", SchemaColumnTypeEnum.BigInteger),
                new SchemaColumn("run_url", SchemaColumnTypeEnum.Text),
                new SchemaColumn("message", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("completed_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .AddColumn("vessels", new SchemaColumn("release_publisher", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "'Agent'"))
            .AddColumn("vessels", new SchemaColumn("release_workflow", SchemaColumnTypeEnum.Text))
            .AddColumn("vessels", new SchemaColumn("release_tag_pattern", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_release_workflows_state", Table, false, "state", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_release_workflows_tenant_vessel", Table, false, "tenant_id", "vessel_id"))
            .CreateIndex(new SchemaIndex("idx_release_workflows_vessel_version", Table, true, "vessel_id", "version"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
