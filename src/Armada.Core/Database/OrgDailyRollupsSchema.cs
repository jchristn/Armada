namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 301 (2.0.0, AG-9.2): what each organization did each day: the sums of its employees, and what belongs to no employee.
    /// </summary>
    internal static class OrgDailyRollupsSchema
    {
        internal const int Version = 301;

        internal const string Table = "org_daily_rollups";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add the daily rollups of organizations")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("day", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "''"),
                new SchemaColumn("measure", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("breakdown", SchemaColumnTypeEnum.Text, nullable: false, defaultSql: "''"),
                new SchemaColumn("amount", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("estimated", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("time_zone", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("rolled_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_org_daily_rollups_key", Table, true, "tenant_id", "day", "measure", "breakdown", "executive_id", "estimated"))
            .CreateIndex(new SchemaIndex("idx_org_daily_rollups_measure", Table, false, "tenant_id", "measure", "day"))
            .CreateIndex(new SchemaIndex("idx_org_daily_rollups_day", Table, false, "day"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
