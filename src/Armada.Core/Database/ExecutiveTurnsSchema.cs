namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 201 (2.0.0, AG-2.13): the template of executives gets its name, and an executive can carry its own turn settings.
    /// </summary>
    internal static class ExecutiveTurnsSchema
    {
        internal const int Version = 201;

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Rename ask.system to executive.system and add turn settings to employees")
            .DataStep(new ExecutiveTemplateDataStep())
            .AddColumn(EmployeesSchema.EmployeesTable, new SchemaColumn("turn_history_turns", SchemaColumnTypeEnum.Integer))
            .AddColumn(EmployeesSchema.EmployeesTable, new SchemaColumn("turn_timeout_minutes", SchemaColumnTypeEnum.Integer))
            .AddColumn(EmployeesSchema.EmployeesTable, new SchemaColumn("turn_narrate_milestones", SchemaColumnTypeEnum.Integer))
            .AddColumn(EmployeesSchema.EmployeesTable, new SchemaColumn("turn_narration_timeout_seconds", SchemaColumnTypeEnum.Integer))
            .AddColumn(EmployeesSchema.EmployeesTable, new SchemaColumn("turn_report_results", SchemaColumnTypeEnum.Integer));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
