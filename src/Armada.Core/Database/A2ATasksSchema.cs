namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 224 (2.0.0, AG-4.7): how a task record is reached over A2A. A binding row names the protocol's task id, the
    /// agent (tenant and handle) and the principal that made the task; a claim row makes a repeated message id return the task
    /// it made; the history gains message and artifact steps that a stream replays.
    /// </summary>
    internal static class A2ATasksSchema
    {
        internal const int Version = 224;

        internal const string BindingsTable = "a2a_task_bindings";

        internal const string ClaimsTable = "a2a_message_claims";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add A2A task bindings, message claims and history payloads")
            .CreateTable(new SchemaTable(BindingsTable, new[]
            {
                new SchemaColumn("task_id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("protocol_task_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("agent_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("principal", SchemaColumnTypeEnum.Text),
                new SchemaColumn("context_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("binding", SchemaColumnTypeEnum.Text),
                new SchemaColumn("protocol_state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("proposal_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("metadata", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_a2a_task_bindings_protocol", BindingsTable, true, "agent_id", "protocol_task_id"))
            .CreateIndex(new SchemaIndex("idx_a2a_task_bindings_caller", BindingsTable, false, "agent_id", "principal", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_a2a_task_bindings_proposal", BindingsTable, false, "proposal_id"))
            .CreateTable(new SchemaTable(ClaimsTable, new[]
            {
                new SchemaColumn("claim_key", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("protocol_task_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .AddColumn(AgentTasksSchema.EventsTable, new SchemaColumn("kind", SchemaColumnTypeEnum.Text))
            .AddColumn(AgentTasksSchema.EventsTable, new SchemaColumn("payload", SchemaColumnTypeEnum.Text));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
