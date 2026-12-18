namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 246 (2.0.0, AG-6.9): artifacts, the outputs that are not commits; artifact_attachments, what each is
    /// attached to; and artifact_contents, the bytes of an artifact kept on the Database storage target. An artifact on an
    /// external target keeps only its key here. An artifact carries the attribution columns (AG-2.26, AG-6.29).
    /// </summary>
    internal static class ArtifactsSchema
    {
        internal const int Version = 246;

        internal const string Table = "artifacts";

        internal const string AttachmentsTable = "artifact_attachments";

        internal const string ContentsTable = "artifact_contents";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add artifacts, their attachments and their contents")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("media_type", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("size_bytes", SchemaColumnTypeEnum.BigInteger, nullable: false),
                new SchemaColumn("sha256", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("origin", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("run_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("run_token_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("storage_target", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("storage_key", SchemaColumnTypeEnum.Text),
                new SchemaColumn("retention_days", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("expires_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("written_by_agent", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("objective_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text),
                new SchemaColumn("trigger_kind", SchemaColumnTypeEnum.Text),
                new SchemaColumn("login_id", SchemaColumnTypeEnum.Text)
            }))
            .CreateIndex(new SchemaIndex("idx_artifacts_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_artifacts_mission", Table, false, "mission_id"))
            .CreateIndex(new SchemaIndex("idx_artifacts_lineage", Table, false, "lineage_id"))
            .CreateIndex(new SchemaIndex("idx_artifacts_expires", Table, false, "expires_utc"))
            .CreateTable(new SchemaTable(AttachmentsTable, new[]
            {
                new SchemaColumn("artifact_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("target_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "artifact_id", "kind", "target_id"))
            .CreateIndex(new SchemaIndex("idx_artifact_attachments_target", AttachmentsTable, false, "kind", "target_id"))
            .CreateTable(new SchemaTable(ContentsTable, new[]
            {
                new SchemaColumn("artifact_id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("data", SchemaColumnTypeEnum.Blob, nullable: false)
            }));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
