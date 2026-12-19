namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 251 (2.0.0, AG-6.14): fan-outs, several assignments made in one act of assign_work and joined by a policy,
    /// and the fan-out each task belongs to.
    /// </summary>
    internal static class AgentTaskFanOutsSchema
    {
        internal const int Version = 251;

        internal const string Table = "agent_task_fan_outs";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add fan-outs of agent tasks and the fan-out of each task")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("caller_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("caller_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("caller_conversation_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("title", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("join_policy", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("required", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "1"),
                new SchemaColumn("branches", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("deadline_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("result_text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("completed_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateIndex(new SchemaIndex("idx_agent_task_fan_outs_state_deadline", Table, false, "state", "deadline_utc"))
            .CreateIndex(new SchemaIndex("idx_agent_task_fan_outs_caller", Table, false, "caller_employee_id", "state"))
            .AddColumn(AgentTasksSchema.TasksTable, new SchemaColumn("fan_out_id", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_agent_tasks_fan_out", AgentTasksSchema.TasksTable, false, "fan_out_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
