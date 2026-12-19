namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 239 (2.0.0, AG-5.7, AG-5.8): triggers, with the authority kinds a person chose for their runs, the event
    /// types they take and the label mappings of an intake rule as child rows, and trigger_fires, every delivery a trigger
    /// received. A fire's delivery id is set only on an accepted delivery, so the unique index drops a repeat and a refused
    /// delivery never blocks the real one.
    /// </summary>
    internal static class TriggersSchema
    {
        internal const int Version = 239;

        internal const string Table = "triggers";

        internal const string AuthorityKindsTable = "trigger_authority_kinds";

        internal const string EventTypesTable = "trigger_event_types";

        internal const string LabelMappingsTable = "trigger_label_mappings";

        internal const string FiresTable = "trigger_fires";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add triggers and their fires")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("name", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("enabled", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "1"),
                new SchemaColumn("target_kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("standing_order_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("pipeline_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("intake_action", SchemaColumnTypeEnum.Text),
                new SchemaColumn("filter_value", SchemaColumnTypeEnum.Text),
                new SchemaColumn("secret_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("rate_per_minute", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "60"),
                new SchemaColumn("created_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("updated_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("last_fired_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_outcome", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_triggers_tenant_name", Table, true, "tenant_id", "name"))
            .CreateIndex(new SchemaIndex("idx_triggers_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_triggers_kind", Table, false, "kind", "enabled"))
            .CreateIndex(new SchemaIndex("idx_triggers_employee", Table, false, "employee_id"))
            .CreateTable(new SchemaTable(AuthorityKindsTable, new[]
            {
                new SchemaColumn("trigger_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false)
            }, "trigger_id", "kind"))
            .CreateTable(new SchemaTable(EventTypesTable, new[]
            {
                new SchemaColumn("trigger_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("event_type", SchemaColumnTypeEnum.Text, nullable: false)
            }, "trigger_id", "event_type"))
            .CreateTable(new SchemaTable(LabelMappingsTable, new[]
            {
                new SchemaColumn("trigger_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("sort_order", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("label", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("objective_kind", SchemaColumnTypeEnum.Text),
                new SchemaColumn("objective_priority", SchemaColumnTypeEnum.Text)
            }, "trigger_id", "sort_order"))
            .CreateTable(new SchemaTable(FiresTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("trigger_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("outcome", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("result", SchemaColumnTypeEnum.Text),
                new SchemaColumn("result_message", SchemaColumnTypeEnum.Text),
                new SchemaColumn("started_kind", SchemaColumnTypeEnum.Text),
                new SchemaColumn("started_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("batch_fire_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("is_test", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("delivery_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("event_name", SchemaColumnTypeEnum.Text),
                new SchemaColumn("event_action", SchemaColumnTypeEnum.Text),
                new SchemaColumn("source_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("summary", SchemaColumnTypeEnum.Text),
                new SchemaColumn("payload_bytes", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("payload", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("objective_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text),
                new SchemaColumn("trigger_kind", SchemaColumnTypeEnum.Text),
                new SchemaColumn("login_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("delivered_utc", SchemaColumnTypeEnum.Timestamp)
            }))
            .CreateIndex(new SchemaIndex("idx_trigger_fires_trigger_created", FiresTable, false, "trigger_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_trigger_fires_tenant_created", FiresTable, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_trigger_fires_delivery", FiresTable, true, "trigger_id", "delivery_id"))
            .CreateIndex(new SchemaIndex("idx_trigger_fires_waiting", FiresTable, false, "result", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_trigger_fires_lineage", FiresTable, false, "lineage_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
