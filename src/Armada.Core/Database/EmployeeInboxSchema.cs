namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 200 (2.0.0, AG-2.15): the inboxes of employees, and who spoke to a turn.
    /// </summary>
    internal static class EmployeeInboxSchema
    {
        internal const int Version = 200;

        internal const string ItemsTable = "employee_inbox_items";

        internal const string SpeakersTable = "turn_speakers";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add employee inbox items and turn speakers")
            .CreateTable(new SchemaTable(ItemsTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("outcome", SchemaColumnTypeEnum.Text),
                new SchemaColumn("conversation_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("message_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("sender_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("sender_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("tracked_work_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("body", SchemaColumnTypeEnum.Text),
                new SchemaColumn("show_thinking", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("after_sequence", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("dedupe_key", SchemaColumnTypeEnum.Text),
                new SchemaColumn("delivery_count", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("turn_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("delivered_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("done_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_employee_inbox_items_employee", ItemsTable, false, "employee_id", "state", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_employee_inbox_items_conversation", ItemsTable, false, "conversation_id", "state", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_employee_inbox_items_turn", ItemsTable, false, "turn_id"))
            .CreateIndex(new SchemaIndex("idx_employee_inbox_items_dedupe", ItemsTable, true, "dedupe_key"))
            .CreateTable(new SchemaTable(SpeakersTable, new[]
            {
                new SchemaColumn("turn_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }, "turn_id", "user_id"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
