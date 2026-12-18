namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 189 (2.0.0, AG-2.12): the five Ask tables become conversations and what hangs on them. Rows keep their ids,
    /// because people hold links to them. An index keeps its name when its table is renamed, so each is made again.
    /// </summary>
    internal static class ConversationNamesSchema
    {
        internal const int Version = 189;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Rename the Ask tables to conversations, conversation messages and tool calls, proposals and tracked work")
            .DropIndex("ask_threads", "idx_ask_threads_owner")
            .DropIndex("ask_threads", "idx_ask_threads_tenant_last_message")
            .DropIndex("ask_messages", "idx_ask_messages_thread_sequence")
            .DropIndex("ask_messages", "idx_ask_messages_tenant_thread")
            .DropIndex("ask_message_tool_calls", "idx_ask_message_tool_calls_message")
            .DropIndex("ask_message_tool_calls", "idx_ask_message_tool_calls_thread")
            .DropIndex("ask_action_proposals", "idx_ask_action_proposals_thread_status")
            .DropIndex("ask_action_proposals", "idx_ask_action_proposals_status_created")
            .DropIndex("ask_tracked_work", "idx_ask_tracked_work_thread_entity")
            .DropIndex("ask_tracked_work", "idx_ask_tracked_work_tenant_thread")
            .DropIndex("ask_tracked_work", "idx_ask_tracked_work_state")
            .DropIndex("ask_tracked_work", "idx_ask_tracked_work_entity")
            .DropIndex("cli_permission_requests", "idx_cli_permission_requests_thread")
            .RenameTable("ask_threads", "conversations")
            .RenameTable("ask_messages", "conversation_messages")
            .RenameTable("ask_message_tool_calls", "conversation_tool_calls")
            .RenameTable("ask_action_proposals", "proposals")
            .RenameTable("ask_tracked_work", "tracked_work")
            .RenameColumn("conversation_messages", "thread_id", "conversation_id")
            .RenameColumn("conversation_tool_calls", "thread_id", "conversation_id")
            .RenameColumn("proposals", "thread_id", "conversation_id")
            .RenameColumn("tracked_work", "thread_id", "conversation_id")
            .RenameColumn("cli_permission_requests", "thread_id", "conversation_id")
            .CreateIndex(new SchemaIndex("idx_conversations_owner", "conversations", false, "tenant_id", "user_id", "archived", "pinned"))
            .CreateIndex(new SchemaIndex("idx_conversations_tenant_last_message", "conversations", false, "tenant_id", "last_message_utc"))
            .CreateIndex(new SchemaIndex("idx_conversation_messages_sequence", "conversation_messages", true, "conversation_id", "sequence"))
            .CreateIndex(new SchemaIndex("idx_conversation_messages_tenant", "conversation_messages", false, "tenant_id", "conversation_id"))
            .CreateIndex(new SchemaIndex("idx_conversation_tool_calls_message", "conversation_tool_calls", false, "tenant_id", "message_id"))
            .CreateIndex(new SchemaIndex("idx_conversation_tool_calls_conversation", "conversation_tool_calls", false, "tenant_id", "conversation_id"))
            .CreateIndex(new SchemaIndex("idx_proposals_conversation_status", "proposals", false, "tenant_id", "conversation_id", "status"))
            .CreateIndex(new SchemaIndex("idx_proposals_status_created", "proposals", false, "status", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_tracked_work_conversation_entity", "tracked_work", true, "conversation_id", "entity_type", "entity_id"))
            .CreateIndex(new SchemaIndex("idx_tracked_work_tenant_conversation", "tracked_work", false, "tenant_id", "conversation_id"))
            .CreateIndex(new SchemaIndex("idx_tracked_work_state", "tracked_work", false, "state"))
            .CreateIndex(new SchemaIndex("idx_tracked_work_entity", "tracked_work", false, "entity_type", "entity_id"))
            .CreateIndex(new SchemaIndex("idx_cli_permission_requests_conversation", "cli_permission_requests", false, "conversation_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
