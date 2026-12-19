namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 257 (2.0.0, AG-7.5): message threads, their messages, and who each message went to.
    /// </summary>
    internal static class AgentMessagesSchema
    {
        internal const int Version = 257;

        internal const string ThreadsTable = "message_threads";

        internal const string MessagesTable = "agent_messages";

        internal const string RecipientsTable = "agent_message_recipients";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add message threads, messages and their recipients")
            .CreateTable(new SchemaTable(ThreadsTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("subject", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("closed_reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("message_count", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("created_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_message_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_message_threads_tenant_created", ThreadsTable, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_message_threads_lineage", ThreadsTable, false, "lineage_id"))
            .CreateTable(new SchemaTable(MessagesTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("thread_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("sequence", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("sender_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("sender_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("body_text", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("urgency", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("hop", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("objective_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text),
                new SchemaColumn("trigger_kind", SchemaColumnTypeEnum.Text),
                new SchemaColumn("login_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_agent_messages_thread", MessagesTable, true, "thread_id", "sequence"))
            .CreateIndex(new SchemaIndex("idx_agent_messages_tenant_created", MessagesTable, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_agent_messages_sender", MessagesTable, false, "sender_employee_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_agent_messages_lineage", MessagesTable, false, "lineage_id"))
            .CreateTable(new SchemaTable(RecipientsTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("message_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("thread_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("inbox_item_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("delivered_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_agent_message_recipients_message", RecipientsTable, false, "message_id"))
            .CreateIndex(new SchemaIndex("idx_agent_message_recipients_thread", RecipientsTable, false, "thread_id", "employee_id"))
            .CreateIndex(new SchemaIndex("idx_agent_message_recipients_employee", RecipientsTable, false, "employee_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_agent_message_recipients_inbox", RecipientsTable, false, "inbox_item_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
