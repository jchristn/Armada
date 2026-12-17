namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 168 (2.0.0, AG-1.13): the persona.* prompt templates become employee.*, in place, and each revision holds
    /// the text of its template. employee_revisions.prompt_template_hash is the SHA-256 of that text, so the employees whose
    /// revision is behind their template are found without reading every revision. <see cref="EmployeeTemplatesDataStep"/>
    /// does the rewrite.
    /// </summary>
    internal static class EmployeeTemplatesSchema
    {
        internal const int Version = 168;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Rename the persona prompt templates and hold the template text in employee revisions")
            .AddColumn(EmployeeRevisionsSchema.Table, new SchemaColumn("prompt_template_hash", SchemaColumnTypeEnum.Text))
            .CreateIndex(new SchemaIndex("idx_employees_prompt_template", EmployeesSchema.EmployeesTable, false, "prompt_template_name"))
            .DataStep(new EmployeeTemplatesDataStep());

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
