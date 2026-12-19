namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 318 (2.0.0, AG-16.13): chat_posts, what Armada posts to a chat. A source key is unique in a connection, so
    /// nothing is posted twice.
    /// </summary>
    internal static class ChatPostsSchema
    {
        internal const int Version = 318;

        internal const string Table = "chat_posts";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add chat posts")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("connection_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("link_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("channel_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("thread_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("source_key", SchemaColumnTypeEnum.Text),
                new SchemaColumn("text", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("mentions", SchemaColumnTypeEnum.Text),
                new SchemaColumn("thread_post_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("message_thread_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("item_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("card", SchemaColumnTypeEnum.Text),
                new SchemaColumn("card_version", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("card_open", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("update_due_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("author_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("conversation_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("attempts", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("next_attempt_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("provider_message_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("error_code", SchemaColumnTypeEnum.Text),
                new SchemaColumn("error", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("sent_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateIndex(new SchemaIndex("idx_chat_posts_source", Table, true, "connection_id", "source_key"))
            .CreateIndex(new SchemaIndex("idx_chat_posts_state", Table, false, "connection_id", "state", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_chat_posts_channel", Table, false, "connection_id", "channel_id", "sent_utc"))
            .CreateIndex(new SchemaIndex("idx_chat_posts_message", Table, false, "connection_id", "provider_message_id"))
            .CreateIndex(new SchemaIndex("idx_chat_posts_message_thread", Table, false, "message_thread_id"))
            .CreateIndex(new SchemaIndex("idx_chat_posts_card", Table, false, "link_id", "item_id", "card_open"))
            .CreateIndex(new SchemaIndex("idx_chat_posts_update", Table, false, "connection_id", "update_due_utc"))
            .CreateIndex(new SchemaIndex("idx_chat_posts_link", Table, false, "link_id", "lineage_id"))
            .CreateIndex(new SchemaIndex("idx_chat_posts_tenant_created", Table, false, "tenant_id", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
