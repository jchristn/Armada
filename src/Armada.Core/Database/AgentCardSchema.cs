namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 218 (2.0.0, AG-3.10): what a person or a manager wrote over an employee's generated Agent Card.
    /// </summary>
    internal static class AgentCardSchema
    {
        internal const int Version = 218;

        internal const string FieldsTable = "employee_card_fields";

        internal const string SkillsTable = "employee_card_skills";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add Agent Card overrides")
            .CreateTable(new SchemaTable(FieldsTable, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("field", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("value", SchemaColumnTypeEnum.Text),
                new SchemaColumn("updated_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("updated_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "employee_id", "field"))
            .CreateIndex(new SchemaIndex("idx_employee_card_fields_tenant", FieldsTable, false, "tenant_id"))
            .CreateTable(new SchemaTable(SkillsTable, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("skill_key", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("position", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("description", SchemaColumnTypeEnum.Text),
                new SchemaColumn("tags", SchemaColumnTypeEnum.Text),
                new SchemaColumn("examples", SchemaColumnTypeEnum.Text),
                new SchemaColumn("hidden", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("updated_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("updated_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "employee_id", "skill_key"))
            .CreateIndex(new SchemaIndex("idx_employee_card_skills_tenant", SkillsTable, false, "tenant_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
