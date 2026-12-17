namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 164 (2.0.0, AG-1.9): the columns that hold a persona name become employee_name, the name at the time, and
    /// the columns about moving a mission up the captain ladder say tier-up. The duty of the work is stored beside the name,
    /// because an employee with several duties does not answer it, and a stage outcome holds the revision it ran under. An
    /// index keeps its name when its column is renamed, so the two with an old word are made again.
    /// </summary>
    internal static class EmployeeNamesSchema
    {
        internal const int Version = 164;

        internal static readonly string[] NamedTables = new[]
        {
            "missions", "stage_outcomes", "stage_submissions", "handoff_artifacts", "fleet_actions", "fleet_action_runs",
            "battery_task_results", "model_alerts", "voyage_captain_assignments"
        };

        internal static readonly string[] DutyTables = new[] { "missions", "stage_outcomes", "fleet_actions", "fleet_action_runs", "model_alerts" };

        internal static readonly SchemaMigrationDefinition Definition = Define();

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }

        private static SchemaMigrationDefinition Define()
        {
            SchemaMigrationDefinition definition = new SchemaMigrationDefinition(Version, "Rename the persona and captain escalation columns, and store the duty beside the employee name");
            foreach (string table in NamedTables) definition.RenameColumn(table, "persona", "employee_name");
            foreach (string table in DutyTables) definition.AddColumn(table, new SchemaColumn("duty", SchemaColumnTypeEnum.Text));
            return definition
                .AddColumn("stage_outcomes", new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text))
                .RenameColumn("pipeline_stages", "persona_name", "employee_name")
                .RenameColumn("project_profiles", "persona_overrides_json", "employee_overrides_json")
                .RenameColumn("missions", "rework_escalated", "rework_tiered_up")
                .RenameColumn("missions", "escalation_count", "tier_up_count")
                .RenameColumn("missions", "escalated_from_captain_id", "tiered_up_from_captain_id")
                .RenameColumn("missions", "escalated_from_model", "tiered_up_from_model")
                .RenameColumn("missions", "escalated_from_login_id", "tiered_up_from_login_id")
                .RenameColumn("model_profiles", "recovery_escalate_after_resumes", "recovery_tier_up_after_resumes")
                .DropIndex("missions", "idx_missions_persona")
                .CreateIndex(new SchemaIndex("idx_missions_employee_name", "missions", false, "employee_name"))
                .DropIndex("pipeline_stages", "idx_pipeline_stages_persona")
                .CreateIndex(new SchemaIndex("idx_pipeline_stages_employee_name", "pipeline_stages", false, "employee_name"));
        }
    }
}
