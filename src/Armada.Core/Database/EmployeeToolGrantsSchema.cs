namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 249 (2.0.0, AG-6.10): employee_tool_grants, the tool servers each employee holds under UseToolServer.
    /// </summary>
    internal static class EmployeeToolGrantsSchema
    {
        internal const int Version = 249;

        internal const string Table = "employee_tool_grants";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add employee tool grants")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tool_server_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("granted_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "employee_id", "tool_server_id"))
            .CreateIndex(new SchemaIndex("idx_employee_tool_grants_server", Table, false, "tool_server_id"))
            .CreateIndex(new SchemaIndex("idx_employee_tool_grants_tenant", Table, false, "tenant_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
