namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 158 (2.0.0, AG-1.1, AG-1.2, AG-1.10): a nullable employee_id beside every column that names a persona, the
    /// duty of a pipeline stage, and the revision a mission ran under. The upgrade's data step fills them (AG-1.5).
    /// </summary>
    internal static class EmployeeReferencesSchema
    {
        internal const int Version = 158;

        internal static readonly string[] EmployeeIdTables = new[]
        {
            "missions", "pipeline_stages", "stage_outcomes", "stage_submissions", "handoff_artifacts", "fleet_actions",
            "fleet_action_runs", "battery_task_results", "model_alerts", "voyage_captain_assignments"
        };

        internal static readonly SchemaMigrationDefinition Definition = Define();

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }

        private static SchemaMigrationDefinition Define()
        {
            SchemaMigrationDefinition definition = new SchemaMigrationDefinition(Version, "Add employee ids wherever a persona is named, the duty of a pipeline stage and the revision of a mission");
            foreach (string table in EmployeeIdTables) definition.AddColumn(table, new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text));
            return definition
                .AddColumn("pipeline_stages", new SchemaColumn("duty", SchemaColumnTypeEnum.Text))
                .AddColumn("missions", new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text))
                .CreateIndex(new SchemaIndex("idx_missions_employee_created", "missions", false, "employee_id", "created_utc"))
                .CreateIndex(new SchemaIndex("idx_stage_outcomes_employee_created", "stage_outcomes", false, "employee_id", "created_utc"));
        }
    }
}
