namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 314 (2.0.0, AG-16.3): chat_links ties a channel to an office, a team, a lineage or Needs You, and
    /// chat_link_users names who may post when a link names people.
    /// </summary>
    internal static class ChatLinksSchema
    {
        internal const int Version = 314;

        internal const string Table = "chat_links";

        internal const string UsersTable = "chat_link_users";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add chat links")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("connection_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("channel_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("channel_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("posters", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("listen", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("show", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("has_outside_people", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("enabled", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("answer_kinds", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_chat_links_channel", Table, true, "connection_id", "channel_id", "kind"))
            .CreateIndex(new SchemaIndex("idx_chat_links_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_chat_links_employee", Table, false, "employee_id"))
            .CreateIndex(new SchemaIndex("idx_chat_links_lineage", Table, false, "lineage_id"))
            .CreateTable(new SchemaTable(UsersTable, new[]
            {
                new SchemaColumn("link_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false)
            }, "link_id", "user_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
