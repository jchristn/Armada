namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 230 (2.0.0, AG-5.1, AG-5.2): employee, team and organization scopes on memories, the pinned set, and who wrote
    /// a note, in which lineage, for which member and whether it came from untrusted content. Every 1.x memory is a tenant memory.
    /// </summary>
    internal static class EmployeeMemorySchema
    {
        internal const int Version = 230;

        internal const string Table = "memories";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add employee, team and organization scopes, pins and provenance to memories")
            .AddColumn(Table, new SchemaColumn("memory_scope", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "'Tenant'"))
            .AddColumn(Table, new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn(Table, new SchemaColumn("pinned", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn(Table, new SchemaColumn("from_untrusted", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"))
            .AddColumn(Table, new SchemaColumn("written_by_employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn(Table, new SchemaColumn("written_by_user_id", SchemaColumnTypeEnum.Text))
            .AddColumn(Table, new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text))
            .AddColumn(Table, new SchemaColumn("requested_by_user_id", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_memories_employee_scope", Table, false, "employee_id", "memory_scope", "pinned"))
            .CreateIndex(new SchemaIndex("idx_memories_tenant_scope", Table, false, "tenant_id", "memory_scope"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
