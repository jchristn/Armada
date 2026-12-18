namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 256 (2.0.0, AG-7.4): the questions employees ask each other.
    /// </summary>
    internal static class ConsultsSchema
    {
        internal const int Version = 256;

        internal const string Table = "consults";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add consults")
            .CreateTable(new SchemaTable(Table, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("asker_employee_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("asker_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("asker_conversation_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("asker_turn_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("asker_mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("question_text", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("references_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("parent_consult_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("depth", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "1"),
                new SchemaColumn("hop", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("task_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("turn_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("answer_text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("error_text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("inbox_item_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("objective_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text),
                new SchemaColumn("trigger_kind", SchemaColumnTypeEnum.Text),
                new SchemaColumn("login_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("ticketed_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("started_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("completed_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_consults_tenant_created", Table, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_consults_asker", Table, false, "asker_employee_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_consults_employee", Table, false, "employee_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_consults_lineage", Table, false, "lineage_id"))
            .CreateIndex(new SchemaIndex("idx_consults_turn", Table, false, "turn_id"))
            .CreateIndex(new SchemaIndex("idx_consults_state", Table, false, "state"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
