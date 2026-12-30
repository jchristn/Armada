namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 324 (2.1.0): conversation_messages.from_run, 1 for a message with the role User that a run wrote and no person
    /// did. The role alone cannot tell, and a message of a person starts the backoff of one-time wakes again. Messages from
    /// before it count as a person's.
    /// </summary>
    internal static class MessageOriginSchema
    {
        internal const int Version = 324;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add whether a run wrote a conversation message")
            .AddColumn("conversation_messages", new SchemaColumn("from_run", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
