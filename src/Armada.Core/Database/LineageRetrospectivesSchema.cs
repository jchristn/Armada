namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 265 (2.0.0, AG-7.13): what a lineage took, counted when it closed.
    /// </summary>
    internal static class LineageRetrospectivesSchema
    {
        internal const int Version = 265;

        internal const string Table = "lineage_retrospectives";

        internal const string EmployeesTable = "lineage_retrospective_employees";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the retrospectives of closed lineages")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("root_lineage_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("root_employee_id", SchemaColumnTypeEnum.Text),
                Count("lineages"),
                Count("missions"),
                Count("missions_failed"),
                Count("turns"),
                Count("rework_rounds"),
                Count("findings"),
                Count("findings_fixed"),
                Count("findings_rejected"),
                Count("findings_deferred"),
                Count("findings_duplicate"),
                Count("findings_open"),
                Count("findings_upheld"),
                new SchemaColumn("findings_recorded", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                Count("disputes"),
                Count("escalations"),
                Count("guard_trips"),
                Count("attention_acts"),
                Count("attention_waited_ms"),
                Count("tokens"),
                new SchemaColumn("opened_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("closed_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_lineage_retrospectives_lineage", Table, true, "lineage_id"))
            .CreateIndex(new SchemaIndex("idx_lineage_retrospectives_tenant", Table, false, "tenant_id", "created_utc"))
            .CreateTable(new SchemaTable(EmployeesTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("retrospective_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_lineage_retrospective_employees_pair", EmployeesTable, true, "retrospective_id", "employee_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }

        private static SchemaColumn Count(string name)
        {
            return new SchemaColumn(name, SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0");
        }
    }
}
