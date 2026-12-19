namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 248 (2.0.0, AG-6.10): tool_servers, the MCP servers registered with Armada. Environment variables and
    /// headers are stored as references to secrets in the vault, never as values.
    /// </summary>
    internal static class ToolServersSchema
    {
        internal const int Version = 248;

        internal const string Table = "tool_servers";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add tool servers")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("description", SchemaColumnTypeEnum.Text),
                new SchemaColumn("transport", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("command", SchemaColumnTypeEnum.Text),
                new SchemaColumn("arguments", SchemaColumnTypeEnum.Text),
                new SchemaColumn("url", SchemaColumnTypeEnum.Text),
                new SchemaColumn("environment", SchemaColumnTypeEnum.Text),
                new SchemaColumn("headers", SchemaColumnTypeEnum.Text),
                new SchemaColumn("allowed_tools", SchemaColumnTypeEnum.Text),
                new SchemaColumn("hosts", SchemaColumnTypeEnum.Text),
                new SchemaColumn("effect_class", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("health", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("health_message", SchemaColumnTypeEnum.Text),
                new SchemaColumn("probed_tools", SchemaColumnTypeEnum.Text),
                new SchemaColumn("last_probe_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_tool_servers_tenant_name", Table, true, "tenant_id", "name"))
            .CreateIndex(new SchemaIndex("idx_tool_servers_tenant_created", Table, false, "tenant_id", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
