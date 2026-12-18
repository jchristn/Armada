namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 211 (2.0.0, AG-3.2): employee_templates, the job descriptions an employee is hired from. A tenant's list
    /// starts with the built-in employees, which are not stored; a row is a role added from the library, imported or written.
    /// </summary>
    internal static class EmployeeTemplateTableSchema
    {
        internal const int Version = 211;

        internal const string Table = "employee_templates";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add employee templates")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("title", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("description", SchemaColumnTypeEnum.Text),
                new SchemaColumn("category", SchemaColumnTypeEnum.Text),
                new SchemaColumn("duties", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("planned_duties", SchemaColumnTypeEnum.Text),
                new SchemaColumn("instructions", SchemaColumnTypeEnum.Text),
                new SchemaColumn("prompt_template_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("suggested_skills_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("suggested_envelope", SchemaColumnTypeEnum.Text),
                new SchemaColumn("suggested_routing_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("reports_to", SchemaColumnTypeEnum.Text),
                new SchemaColumn("source", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("library_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_employee_templates_tenant_name", Table, true, "tenant_id", "name"))
            .CreateIndex(new SchemaIndex("idx_employee_templates_tenant_created", Table, false, "tenant_id", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
