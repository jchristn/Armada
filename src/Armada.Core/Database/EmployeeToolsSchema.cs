namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 229 (2.0.0, AG-4.15): the employees offered as tools on the Admiral's MCP server, each under a name unique in
    /// its tenant.
    /// </summary>
    internal static class EmployeeToolsSchema
    {
        internal const int Version = 229;

        internal const string Table = "employee_mcp_tools";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the employees offered as MCP tools")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tool_name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("description", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_employee_mcp_tools_name", Table, true, "tenant_id", "tool_name"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
