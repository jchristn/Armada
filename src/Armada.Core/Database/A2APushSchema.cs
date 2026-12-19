namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 225 (2.0.0, AG-4.11): the push notification configurations of A2A tasks, kept across restarts with their
    /// credentials in the vault, and the log of every delivery attempt.
    /// </summary>
    internal static class A2APushSchema
    {
        internal const int Version = 225;

        internal const string ConfigsTable = "a2a_push_configs";

        internal const string DeliveriesTable = "a2a_push_deliveries";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add A2A push notification configurations and deliveries")
            .CreateTable(new SchemaTable(ConfigsTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("agent_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("protocol_task_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("config_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("principal", SchemaColumnTypeEnum.Text),
                new SchemaColumn("url", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("secret_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_a2a_push_configs_task", ConfigsTable, true, "agent_id", "protocol_task_id", "config_id"))
            .CreateTable(new SchemaTable(DeliveriesTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("agent_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("protocol_task_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("config_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("delivery_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("attempt", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "1"),
                new SchemaColumn("succeeded", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("status_code", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("error", SchemaColumnTypeEnum.Text),
                new SchemaColumn("will_retry", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("duration_ms", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_a2a_push_deliveries_task", DeliveriesTable, false, "agent_id", "protocol_task_id", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
