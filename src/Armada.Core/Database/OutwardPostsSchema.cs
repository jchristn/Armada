namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 292 (2.0.0, AG-8.18): outward_posts, every post that was made where outsiders read.
    /// </summary>
    internal static class OutwardPostsSchema
    {
        internal const int Version = 292;

        internal const string Table = "outward_posts";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add outward posts")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("channel", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("target", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("release_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("post_text", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("text_hash", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("redacted", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("url", SchemaColumnTypeEnum.Text),
                new SchemaColumn("message", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("conversation_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("after_untrusted", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("completed_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateIndex(new SchemaIndex("idx_outward_posts_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_outward_posts_channel", Table, false, "tenant_id", "channel", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_outward_posts_employee", Table, false, "employee_id", "channel", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_outward_posts_release", Table, false, "release_id"))
            .CreateIndex(new SchemaIndex("idx_outward_posts_lineage", Table, false, "lineage_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
