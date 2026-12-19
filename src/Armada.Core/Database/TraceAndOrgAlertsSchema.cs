namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 310 (2.0.0, AG-9.7, AG-9.11): the trace context of a lineage, of a trigger's delivery and of an outbound
    /// notification, and the alerts an organization raises to its owners.
    /// </summary>
    internal static class TraceAndOrgAlertsSchema
    {
        internal const int Version = 310;

        internal const string AlertsTable = "org_alerts";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add trace contexts and organization alerts")
            .AddColumn("lineages", new SchemaColumn("trace_parent", SchemaColumnTypeEnum.Text))
            .AddColumn(TriggersSchema.FiresTable, new SchemaColumn("trace_parent", SchemaColumnTypeEnum.Text))
            .AddColumn(NotificationEndpointsSchema.DeliveriesTable, new SchemaColumn("trace_parent", SchemaColumnTypeEnum.Text))
            .CreateTable(new SchemaTable(AlertsTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("alert_key", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("rule", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("status", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("escalation_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("guard", SchemaColumnTypeEnum.Text),
                new SchemaColumn("numerator", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("denominator", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("previous_numerator", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("previous_denominator", SchemaColumnTypeEnum.BigInteger, nullable: false, defaultSql: "0"),
                new SchemaColumn("raised_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("resolved_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_org_alerts_key", AlertsTable, true, "alert_key"))
            .CreateIndex(new SchemaIndex("idx_org_alerts_tenant_status", AlertsTable, false, "tenant_id", "status", "raised_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
