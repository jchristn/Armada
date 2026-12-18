namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 221 (2.0.0, AG-3.13 and AG-3.17): a voyage names the conversation and message it was dispatched from, an
    /// objective lists its conversations, and a conversation on a vessel keeps its reading dock and the playbooks a person
    /// chose for it. Its data step carries every planning and refinement session over as an archived conversation with the
    /// same id (see <see cref="PlanningCarryStep"/>); the closing phase then drops the session tables and the old columns.
    /// </summary>
    internal static class ConversationCarrySchema
    {
        internal const int Version = 221;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Carry planning and refinement sessions over as conversations and give a conversation on a vessel its reading dock")
            .AddColumn("voyages", new SchemaColumn("source_conversation_id", SchemaColumnTypeEnum.Text))
            .AddColumn("voyages", new SchemaColumn("source_message_id", SchemaColumnTypeEnum.Text))
            .AddColumn("objectives", new SchemaColumn("conversation_ids_json", SchemaColumnTypeEnum.Text))
            .AddColumn("conversations", new SchemaColumn("dock_id", SchemaColumnTypeEnum.Text))
            .AddColumn("conversations", new SchemaColumn("selected_playbooks_json", SchemaColumnTypeEnum.Text))
            .DataStep(new PlanningCarryStep())
            .CreateIndex(new SchemaIndex("idx_conversations_dock", "conversations", false, "dock_id"))
            .CreateIndex(new SchemaIndex("idx_voyages_source_conversation", "voyages", false, "source_conversation_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
