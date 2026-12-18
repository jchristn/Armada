namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 171 (2.0.0, AG-2.11): turns, one row per reasoning run of an employee that is not a mission.
    /// </summary>
    internal static class TurnsSchema
    {
        internal const int Version = 171;

        internal const string Table = "turns";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add turns")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("kind", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("conversation_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("inbox_item_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("reply_message_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("hop", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("depth", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("run_token_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("captain_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("wait_reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("wait_detail", SchemaColumnTypeEnum.Text),
                new SchemaColumn("end_reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("told_by_turn_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("started_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("ended_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_turns_state_created", Table, false, "state", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_turns_captain_state", Table, false, "captain_id", "state"))
            .CreateIndex(new SchemaIndex("idx_turns_lineage", Table, false, "lineage_id"))
            .CreateIndex(new SchemaIndex("idx_turns_employee_created", Table, false, "tenant_id", "employee_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_turns_conversation_created", Table, false, "conversation_id", "created_utc"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
