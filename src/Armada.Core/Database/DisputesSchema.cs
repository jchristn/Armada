namespace Armada.Core.Database
{
    using Armada.Core.Enums;

    /// <summary>
    /// Migration 260 (2.0.0, AG-7.6): the disputes over findings. The id is the id of the finding.
    /// </summary>
    internal static class DisputesSchema
    {
        internal const int Version = 260;

        internal const string DisputesTable = "disputes";

        internal static readonly SchemaMigrationDefinition Definition = new SchemaMigrationDefinition(Version, "Add disputes")
            .CreateTable(new SchemaTable(DisputesTable, new[]
            {
                new SchemaColumn("id", SchemaColumnTypeEnum.Text, nullable: false, primaryKey: true),
                new SchemaColumn("tenant_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("state", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("subject", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("blocking", SchemaColumnTypeEnum.Integer, nullable: false, defaultSql: "0"),
                new SchemaColumn("author_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("author_text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("author_evidence", SchemaColumnTypeEnum.Text),
                new SchemaColumn("addressee_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("addressee_text", SchemaColumnTypeEnum.Text),
                new SchemaColumn("addressee_evidence", SchemaColumnTypeEnum.Text),
                new SchemaColumn("level", SchemaColumnTypeEnum.Text, nullable: false),
                new SchemaColumn("holder_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("held_since_utc", SchemaColumnTypeEnum.Timestamp, nullable: false),
                new SchemaColumn("mission_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("voyage_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("finding_key", SchemaColumnTypeEnum.Text),
                new SchemaColumn("decision", SchemaColumnTypeEnum.Text),
                new SchemaColumn("decision_reason", SchemaColumnTypeEnum.Text),
                new SchemaColumn("decided_by_employee_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("decided_by_user_id", SchemaColumnTypeEnum.Text),
                new SchemaColumn("decided_utc", SchemaColumnTypeEnum.Timestamp),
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
            .CreateIndex(new SchemaIndex("idx_disputes_tenant_created", DisputesTable, false, "tenant_id", "created_utc"))
            .CreateIndex(new SchemaIndex("idx_disputes_state", DisputesTable, false, "state", "held_since_utc"))
            .CreateIndex(new SchemaIndex("idx_disputes_lineage", DisputesTable, false, "lineage_id", "finding_key"));

        internal static SchemaMigration Migration(DatabaseTypeEnum provider)
        {
            return Definition.Build(provider);
        }
    }
}
