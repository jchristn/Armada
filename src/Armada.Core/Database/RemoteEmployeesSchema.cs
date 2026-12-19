namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 228 (2.0.0, AG-4.13 and AG-4.14): what Armada knows of the agent behind a remote employee (protocol, endpoint,
    /// the accepted and a pending Agent Card, the credential by its secret, an announcement and its lifetime), one row per
    /// remote employee beside its <c>employees</c> row; and the task an outside agent runs for a task of Armada's.
    /// </summary>
    internal static class RemoteEmployeesSchema
    {
        internal const int Version = 228;

        internal const string Table = "employee_remote_agents";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the remote agents of employees and the remote task of an agent task")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("protocol", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("endpoint", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("mcp_tool", SchemaColumnTypeEnum.Text),
                new SchemaColumn("credential_secret_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("card_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("card_etag", SchemaColumnTypeEnum.Text),
                new SchemaColumn("card_signed", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("card_verified", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("card_note", SchemaColumnTypeEnum.Text),
                new SchemaColumn("pending_card_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("pending_card_verified", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("card_fetched_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("card_refresh_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("announced_by_peer_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("announcement_expires_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("accepted_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_error", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_employee_remote_agents_tenant", Table, false, "tenant_id", "state"))
            .CreateIndex(new SchemaIndex("idx_employee_remote_agents_refresh", Table, false, "card_refresh_utc"))
            .AddColumn(AgentTasksSchema.TasksTable, new SchemaColumn("remote_task_id", SchemaColumnTypeEnum.Text))
            .AddColumn(AgentTasksSchema.TasksTable, new SchemaColumn("remote_context_id", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_agent_tasks_remote_context", AgentTasksSchema.TasksTable, false, "remote_context_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
