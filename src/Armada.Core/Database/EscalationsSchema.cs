namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 259 (2.0.0, AG-7.7): escalations and their history.
    /// </summary>
    internal static class EscalationsSchema
    {
        internal const int Version = 259;

        internal const string EscalationsTable = "escalations";

        internal const string StepsTable = "escalation_steps";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add escalations and their history")
            .CreateTable(new SchemaTable(EscalationsTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("question", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("context_text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("options_json", SchemaColumnTypeEnum.Text),
                new SchemaColumn("recommendation", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("severity", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("blocking", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("language", SchemaColumnTypeEnum.Text),
                new SchemaColumn("level", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("holder_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("held_since_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("voyage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("conversation_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("turn_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("question_key", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("answer_option", SchemaColumnTypeEnum.Integer),
                new SchemaColumn("answer_text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("answered_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("answered_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("answered_utc", SchemaColumnTypeEnum.Timestamp),
                new SchemaColumn("employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("revision_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("executive_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("lineage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("objective_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("duty", SchemaColumnTypeEnum.Text),
                new SchemaColumn("trigger_kind", SchemaColumnTypeEnum.Text),
                new SchemaColumn("login_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("last_update_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateTable(new SchemaTable(StepsTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("escalation_id", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("sequence", SchemaColumnTypeEnum.Integer, nullable: false),
                new SchemaColumn("step", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("to_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("created_utc", SchemaColumnTypeEnum.Timestamp, nullable: false)
            }))
            .CreateIndex(new SchemaIndex("idx_escalations_tenant_created", EscalationsTable, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_escalations_state", EscalationsTable, false, "state", "held_since_utc"))
            .CreateIndex(new SchemaIndex("idx_escalations_mission", EscalationsTable, false, "mission_id"))
            .CreateIndex(new SchemaIndex("idx_escalations_lineage", EscalationsTable, false, "lineage_id", "question_key"))
            .CreateIndex(new SchemaIndex("idx_escalation_steps_escalation", StepsTable, true, "escalation_id", "sequence"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
