namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 237 (2.0.0, AG-5.6 and AG-5.9): wakes, one row per standing order and due instant, with the attribution
    /// columns.
    /// </summary>
    internal static class WakesSchema
    {
        internal const int Version = 237;

        internal const string WakesTable = "wakes";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add wakes")
            .CreateTable(new SchemaTable(WakesTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("standing_order_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("due_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("source", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("source_reference", SchemaColumnTypeEnum.Text),
                new SchemaColumn("request_note", SchemaColumnTypeEnum.Text),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("outcome", SchemaColumnTypeEnum.Text),
                new SchemaColumn("summary", SchemaColumnTypeEnum.Text),
                new SchemaColumn("condition_text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("requested_next_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("attempt", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "1"),
                new SchemaColumn("claimed_by", SchemaColumnTypeEnum.Text),
                new SchemaColumn("inbox_item_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("turn_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("voyage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("requested_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("interval_minutes", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("objective_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text),
                new SchemaColumn("trigger_kind", SchemaColumnTypeEnum.Text),
                new SchemaColumn("login_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("started_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("ended_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_wakes_order_due", WakesTable, true, "standing_order_id", "due_utc"))
            .CreateIndex(new SchemaIndex("idx_wakes_state_due", WakesTable, false, "state", "due_utc"))
            .CreateIndex(new SchemaIndex("idx_wakes_tenant_created", WakesTable, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_wakes_employee_created", WakesTable, false, "employee_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_wakes_inbox_item", WakesTable, false, "inbox_item_id"))
            .CreateIndex(new SchemaIndex("idx_wakes_lineage", WakesTable, false, "lineage_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
