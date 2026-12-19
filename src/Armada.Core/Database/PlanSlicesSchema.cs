namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 242 (2.0.0, AG-6.2, AG-6.3): plan_slices, the slice fields of a plan as the Admiral keeps them: who was
    /// chosen and by whom, on what captain and tier, the estimate, the verifier, the fit, and the mission that runs it.
    /// A slice is named by its plan (the Plan stage mission, or the voyage dispatched with slices) and its number.
    /// </summary>
    internal static class PlanSlicesSchema
    {
        internal const int Version = 242;

        internal const string Table = "plan_slices";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add plan slices")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("plan_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("slice_number", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("title", SchemaColumnTypeEnum.Text),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("target_kind", SchemaColumnTypeEnum.Text),
                new SchemaColumn("target_captain_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("target_login_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("target_runtime", SchemaColumnTypeEnum.Text),
                new SchemaColumn("target_model", SchemaColumnTypeEnum.Text),
                new SchemaColumn("tier", SchemaColumnTypeEnum.Text),
                new SchemaColumn("estimate_files", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("estimate_steps", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("estimate_context_tokens", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("verifier", SchemaColumnTypeEnum.Text),
                new SchemaColumn("fit_result", SchemaColumnTypeEnum.Text),
                new SchemaColumn("chosen_by", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("chosen_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("chosen_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("objective_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("trigger_kind", SchemaColumnTypeEnum.Text),
                new SchemaColumn("login_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "plan_id", "slice_number"))
            .CreateIndex(new SchemaIndex("idx_plan_slices_mission", Table, false, "mission_id"))
            .CreateIndex(new SchemaIndex("idx_plan_slices_employee", Table, false, "tenant_id", "employee_id", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
