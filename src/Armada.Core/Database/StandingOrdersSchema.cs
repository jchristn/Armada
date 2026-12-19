namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 236 (2.0.0, AG-5.5): standing orders, with the state the wake scheduler keeps for each, and their revisions.
    /// </summary>
    internal static class StandingOrdersSchema
    {
        internal const int Version = 236;

        internal const string OrdersTable = "standing_orders";

        internal const string RevisionsTable = "standing_order_revisions";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add standing orders and their revisions")
            .CreateTable(new SchemaTable(OrdersTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("title", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("objective", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("healthy", SchemaColumnTypeEnum.Text),
                new SchemaColumn("may_do", SchemaColumnTypeEnum.Text),
                new SchemaColumn("escalate_to", SchemaColumnTypeEnum.Text),
                new SchemaColumn("schedule", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("min_interval_minutes", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("max_interval_minutes", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("cron_expression", SchemaColumnTypeEnum.Text),
                new SchemaColumn("time_zone", SchemaColumnTypeEnum.Text),
                new SchemaColumn("action", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("vessel_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("pipeline", SchemaColumnTypeEnum.Text),
                new SchemaColumn("instructions", SchemaColumnTypeEnum.Text),
                new SchemaColumn("catch_up", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("revision", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "1"),
                new SchemaColumn("origin", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("requested_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("current_interval_minutes", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "15"),
                new SchemaColumn("next_due_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_wake_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_outcome", SchemaColumnTypeEnum.Text),
                new SchemaColumn("last_wake_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("consecutive_failures", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("held_by_wake_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("held_condition", SchemaColumnTypeEnum.Text),
                new SchemaColumn("held_item_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("paused_reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_standing_orders_state_due", OrdersTable, false, "state", "next_due_utc"))
            .CreateIndex(new SchemaIndex("idx_standing_orders_tenant_due", OrdersTable, false, "tenant_id", "next_due_utc"))
            .CreateIndex(new SchemaIndex("idx_standing_orders_tenant_created", OrdersTable, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_standing_orders_employee", OrdersTable, false, "employee_id", "state"))
            .CreateTable(new SchemaTable(RevisionsTable, new[]
            {
                new SchemaColumn("standing_order_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("revision_number", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("origin", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("change_text", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("definition_json", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "standing_order_id", "revision_number"))
            .CreateIndex(new SchemaIndex("idx_standing_order_revisions_tenant_created", RevisionsTable, false, "tenant_id", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
