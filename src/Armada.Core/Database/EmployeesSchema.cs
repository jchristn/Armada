namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 156 (2.0.0, AG-1.1): employees, and as child rows their duties, captain priorities and ladder rungs. The
    /// priority and rung columns are those of persona_captain_priorities and persona_escalation_rungs. Child rows carry the
    /// tenant, so that purging a tenant removes them. Flags are integers (0 or 1) on both providers.
    /// </summary>
    internal static class EmployeesSchema
    {
        internal const int Version = 156;

        internal const string EmployeesTable = "employees";

        internal const string DutiesTable = "employee_duties";

        internal const string PrioritiesTable = "employee_captain_priorities";

        internal const string RungsTable = "employee_ladder_rungs";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add employees with their duties, captain priorities and ladder rungs")
            .CreateTable(new SchemaTable(EmployeesTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("scope", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("title", SchemaColumnTypeEnum.Text),
                new SchemaColumn("description", SchemaColumnTypeEnum.Text),
                new SchemaColumn("parent_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("owner_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("status", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("shared", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("has_office", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("is_built_in", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("runtime_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("exposure", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("current_revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("prompt_template_name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("default_captain_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("priority_availability", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("priority_exhaustion", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("selection_strategy", SchemaColumnTypeEnum.Text),
                new SchemaColumn("first_response_timeout_ms", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("stage_budget_minutes", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("overrun_action", SchemaColumnTypeEnum.Text),
                new SchemaColumn("change_number", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateTable(new SchemaTable(DutiesTable, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false)
            }, "employee_id", "duty"))
            .CreateTable(MatcherTable(PrioritiesTable, "priority_order"))
            .CreateTable(MatcherTable(RungsTable, "rung_order"))
            .CreateIndex(new SchemaIndex("idx_employees_tenant_parent", EmployeesTable, false, "tenant_id", "parent_employee_id"))
            .CreateIndex(new SchemaIndex("idx_employees_tenant_status", EmployeesTable, false, "tenant_id", "status"))
            .CreateIndex(new SchemaIndex("idx_employees_tenant_name", EmployeesTable, true, "tenant_id", "name"))
            .CreateIndex(new SchemaIndex("idx_employee_duties_duty", DutiesTable, false, "duty", "employee_id"))
            .CreateIndex(new SchemaIndex("idx_employee_duties_tenant", DutiesTable, false, "tenant_id"))
            .CreateIndex(new SchemaIndex("idx_employee_captain_priorities_tenant", PrioritiesTable, false, "tenant_id"))
            .CreateIndex(new SchemaIndex("idx_employee_ladder_rungs_tenant", RungsTable, false, "tenant_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }

        private static SchemaTable MatcherTable(string name, string orderColumn)
        {
            return new SchemaTable(name, new[]
            {
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn(orderColumn, SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("runtime", SchemaColumnTypeEnum.Text),
                new SchemaColumn("model", SchemaColumnTypeEnum.Text),
                new SchemaColumn("endpoint", SchemaColumnTypeEnum.Text),
                new SchemaColumn("minimum_tier", SchemaColumnTypeEnum.Text),
                new SchemaColumn("captain_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("login_id", SchemaColumnTypeEnum.Text)
            }, "employee_id", orderColumn);
        }
    }
}
