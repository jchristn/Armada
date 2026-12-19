namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 319 (2.0.0, AG-16.8): whether people who are not linked may wake the employee of a channel, the wake that
    /// read a message, and the channel and the sender a trigger of the kind Chat takes.
    /// </summary>
    internal static class ChatListeningSchema
    {
        internal const int Version = 319;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add listening to chat channels")
            .AddColumn(ChatLinksSchema.Table, new SchemaColumn("outsiders_may_wake", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn(ChatEventsSchema.Table, new SchemaColumn("wake_id", SchemaColumnTypeEnum.Text))
            .AddColumn(TriggersSchema.Table, new SchemaColumn("chat_link_id", SchemaColumnTypeEnum.Text))
            .AddColumn(TriggersSchema.Table, new SchemaColumn("chat_sender", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_chat_events_heard", ChatEventsSchema.Table, false, "state", "link_id", "received_utc"))
            .CreateIndex(new SchemaIndex("idx_chat_events_wake", ChatEventsSchema.Table, false, "wake_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
