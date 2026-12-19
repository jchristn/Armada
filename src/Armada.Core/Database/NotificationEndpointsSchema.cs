namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 234 (2.0.0, AG-5.11): notification endpoints, the events each one wants, and the log of deliveries to them.
    /// </summary>
    internal static class NotificationEndpointsSchema
    {
        internal const int Version = 234;

        internal const string EndpointsTable = "notification_endpoints";

        internal const string EventsTable = "notification_endpoint_events";

        internal const string DeliveriesTable = "notification_deliveries";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add notification endpoints and deliveries")
            .CreateTable(new SchemaTable(EndpointsTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("url", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("min_severity", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("secret_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("credential_secret_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("cooldown_seconds", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "300"),
                new SchemaColumn("active", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "1"),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_notification_endpoints_tenant", EndpointsTable, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_notification_endpoints_name", EndpointsTable, true, "tenant_id", "name"))
            .CreateTable(new SchemaTable(EventsTable, new[]
            {
                new SchemaColumn("endpoint_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("event_name", SchemaColumnTypeEnum.Text, nullable: false)
            }, "endpoint_id", "event_name"))
            .CreateTable(new SchemaTable(DeliveriesTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("endpoint_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("event_name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("severity", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("subject_type", SchemaColumnTypeEnum.Text),
                new SchemaColumn("subject_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("dedupe_key", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("payload", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("attempts", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("next_attempt_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("status_code", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("error", SchemaColumnTypeEnum.Text),
                new SchemaColumn("is_test", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("delivered_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_notification_deliveries_dedupe", DeliveriesTable, true, "endpoint_id", "dedupe_key"))
            .CreateIndex(new SchemaIndex("idx_notification_deliveries_due", DeliveriesTable, false, "state", "next_attempt_utc"))
            .CreateIndex(new SchemaIndex("idx_notification_deliveries_endpoint", DeliveriesTable, false, "endpoint_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_notification_deliveries_cooldown", DeliveriesTable, false, "endpoint_id", "event_name", "subject_id", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
