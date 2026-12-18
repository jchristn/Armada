namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 245 (2.0.0, AG-6.7, AG-6.8): the workspace kind of a mission and of a stage outcome (Dock for every row an
    /// upgrade keeps), and
    /// scratch_workspaces, the plain directories missions of kind Scratch and None work in.
    /// </summary>
    internal static class WorkspaceKindsSchema
    {
        internal const int Version = 245;

        internal const string Table = "scratch_workspaces";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add mission workspace kinds and scratch workspaces")
            .AddColumn("missions", new SchemaColumn("workspace_kind", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "'Dock'"))
            .AddColumn("stage_outcomes", new SchemaColumn("workspace_kind", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "'Dock'"))
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("status", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("voyage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("harbor_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("path", SchemaColumnTypeEnum.Text),
                new SchemaColumn("template", SchemaColumnTypeEnum.Text),
                new SchemaColumn("seed_artifact_ids_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("max_bytes", SchemaColumnTypeEnum.BigInteger, nullable: false),
                new SchemaColumn("bytes_used", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("measured_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("retention_days", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "7"),
                new SchemaColumn("expires_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("cleaned_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("note", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_scratch_workspaces_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_scratch_workspaces_mission", Table, false, "mission_id"))
            .CreateIndex(new SchemaIndex("idx_scratch_workspaces_lineage", Table, false, "lineage_id"))
            .CreateIndex(new SchemaIndex("idx_scratch_workspaces_employee_kind", Table, false, "employee_id", "kind"))
            .CreateIndex(new SchemaIndex("idx_scratch_workspaces_status_expires", Table, false, "status", "expires_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
