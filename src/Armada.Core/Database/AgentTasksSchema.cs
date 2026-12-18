namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 215 (2.0.0, AG-3.4 and AG-3.5): the task record with its history, and the conversation in which an employee
    /// with no office runs its management turns.
    /// </summary>
    internal static class AgentTasksSchema
    {
        internal const int Version = 215;

        internal const string TasksTable = "agent_tasks";

        internal const string EventsTable = "agent_task_events";

        internal const string ThreadsTable = "management_threads";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add agent tasks, their history and management threads")
            .CreateTable(new SchemaTable(TasksTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("caller_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("caller_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("caller_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("caller_conversation_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("context_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("title", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("instructions", SchemaColumnTypeEnum.Text),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("voyage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("conversation_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("inbox_item_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("turn_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("parent_task_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("hop", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("depth", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "1"),
                new SchemaColumn("result_text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("error_text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("request_key", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("objective_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text),
                new SchemaColumn("trigger_kind", SchemaColumnTypeEnum.Text),
                new SchemaColumn("login_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("completed_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateIndex(new SchemaIndex("idx_agent_tasks_tenant_created", TasksTable, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_agent_tasks_employee", TasksTable, false, "employee_id", "state"))
            .CreateIndex(new SchemaIndex("idx_agent_tasks_caller", TasksTable, false, "caller_employee_id", "state"))
            .CreateIndex(new SchemaIndex("idx_agent_tasks_voyage", TasksTable, false, "voyage_id"))
            .CreateIndex(new SchemaIndex("idx_agent_tasks_lineage", TasksTable, false, "lineage_id"))
            .CreateIndex(new SchemaIndex("idx_agent_tasks_inbox_item", TasksTable, false, "inbox_item_id"))
            .CreateIndex(new SchemaIndex("idx_agent_tasks_request_key", TasksTable, true, "request_key"))
            .CreateTable(new SchemaTable(EventsTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("task_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("sequence", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("turn_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_agent_task_events_task", EventsTable, true, "task_id", "sequence"))
            .CreateTable(new SchemaTable(ThreadsTable, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("conversation_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
