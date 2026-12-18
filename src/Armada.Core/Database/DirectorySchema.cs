namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 217 (2.0.0, AG-3.8, AG-3.10): the handle of an employee, the reach of a skill and the skills of an employee.
    /// <see cref="EmployeeHandleDataStep"/> gives every employee that exists a handle before the unique index is made.
    /// </summary>
    internal static class DirectorySchema
    {
        internal const int Version = 217;

        internal const string EmployeeSkillsTable = "employee_skills";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add employee handles, skill reach and employee skills")
            .AddColumn("employees", new SchemaColumn("handle", SchemaColumnTypeEnum.Text))
            .DataStep(new EmployeeHandleDataStep())
            .CreateIndex(new SchemaIndex("idx_employees_tenant_handle", "employees", true, "tenant_id", "handle"))
            .AddColumn("skills", new SchemaColumn("reach", SchemaColumnTypeEnum.Text))
            .AddColumn("skills", new SchemaColumn("reach_employee_id", SchemaColumnTypeEnum.Text))
            .AddColumn("skills", new SchemaColumn("created_by_employee_id", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_skills_reach_employee", "skills", false, "reach_employee_id"))
            .CreateTable(new SchemaTable(EmployeeSkillsTable, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("skill_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "employee_id", "skill_id"))
            .CreateIndex(new SchemaIndex("idx_employee_skills_skill", EmployeeSkillsTable, false, "skill_id"))
            .CreateIndex(new SchemaIndex("idx_employee_skills_tenant", EmployeeSkillsTable, false, "tenant_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
