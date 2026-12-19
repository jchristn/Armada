namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 300 (2.0.0, AG-9.2): what each employee did each day, one row per measure and key, with the chain of managers of that day.
    /// </summary>
    internal static class EmployeeDailyRollupsSchema
    {
        internal const int Version = 300;

        internal const string Table = "employee_daily_rollups";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the daily rollups of employees")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("day", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "''"),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "''"),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "''"),
                new SchemaColumn("captain_id", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "''"),
                new SchemaColumn("login_id", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "''"),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "''"),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "''"),
                new SchemaColumn("measure", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("breakdown", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "''"),
                new SchemaColumn("amount", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("estimated", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("manager_chain", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "''"),
                new SchemaColumn("time_zone", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("rolled_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_employee_daily_rollups_key", Table, true, "tenant_id", "day", "measure", "breakdown", "executive_id", "employee_id", "duty", "captain_id", "login_id", "vessel_id", "revision_id", "estimated"))
            .CreateIndex(new SchemaIndex("idx_employee_daily_rollups_measure", Table, false, "tenant_id", "measure", "day"))
            .CreateIndex(new SchemaIndex("idx_employee_daily_rollups_employee", Table, false, "tenant_id", "employee_id", "day"))
            .CreateIndex(new SchemaIndex("idx_employee_daily_rollups_day", Table, false, "day"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
