namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 317 (2.0.0, AG-16.13): chat_events, what arrived from a linked channel. The key is unique in a connection,
    /// so an event that is sent twice is handled once.
    /// </summary>
    internal static class ChatEventsSchema
    {
        internal const int Version = 317;

        internal const string Table = "chat_events";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add chat events")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("connection_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("event_key", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("channel_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("thread_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("message_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("is_direct", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("account_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("account_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("text", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("mentioned", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("has_files", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("note", SchemaColumnTypeEnum.Text),
                new SchemaColumn("link_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("conversation_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("conversation_message_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("edited_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("deleted_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("received_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("handled_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateIndex(new SchemaIndex("idx_chat_events_key", Table, true, "connection_id", "event_key"))
            .CreateIndex(new SchemaIndex("idx_chat_events_state", Table, false, "connection_id", "state", "received_utc"))
            .CreateIndex(new SchemaIndex("idx_chat_events_message", Table, false, "conversation_message_id"))
            .CreateIndex(new SchemaIndex("idx_chat_events_received", Table, false, "received_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
