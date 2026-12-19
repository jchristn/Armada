namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 316 (2.0.0, AG-16.5): chat_threads, the conversation or the piece of work a thread of a chat is.
    /// </summary>
    internal static class ChatThreadsSchema
    {
        internal const int Version = 316;

        internal const string Table = "chat_threads";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add chat threads")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("connection_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("link_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("channel_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("thread_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("conversation_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_chat_threads_thread", Table, true, "connection_id", "channel_id", "thread_id"))
            .CreateIndex(new SchemaIndex("idx_chat_threads_conversation", Table, false, "conversation_id"))
            .CreateIndex(new SchemaIndex("idx_chat_threads_lineage", Table, false, "lineage_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
